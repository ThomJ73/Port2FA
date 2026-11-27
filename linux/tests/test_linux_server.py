"""Automated unit & live UDP end-to-end tests for Port2FA v2 Linux Server."""

from __future__ import annotations

import os
import socket
import sys
import tempfile
import threading
import time
import unittest

LINUX_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPO_ROOT = os.path.dirname(LINUX_DIR)
sys.path.insert(0, LINUX_DIR)
sys.path.insert(0, os.path.join(REPO_ROOT, "tools"))

import port2fa_client  # noqa: E402
from port2fa_server import cli, config, firewall, processor, protocol  # noqa: E402


class TestProtocolVectors(unittest.TestCase):
    """Verify exact byte-for-byte compliance with docs/PROTOCOL.md test vectors."""

    def test_official_vectors(self):
        k = bytes.fromhex("000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f")
        nonce = bytes.fromhex("101112131415161718191a1b1c1d1e1f")
        new_k = bytes.fromhex("6465666768696a6b6c6d6e6f707172737475767778797a7b7c7d7e7f80818283")

        expected_req = (
            "a200000007000000006553f100101112131415161718191a1b1c1d1e1f01"
            "967f9b7d5c93dbfac0073e0958b309690c922e30fb8384f6c052bc38a4b042c9"
        )
        expected_new = (
            "a201101112131415161718191a1b1c1d1e1f000000006553f101"
            "a1d797ec91e070c99c508238d8fcbbc39c232d9bb30b4f7bfb610fbbd0816553"
            "afafc7babb72d80ae6b268838b371df414dfddb087714efe5bcaeabb5693d4d3"
        )
        expected_ok = (
            "a200101112131415161718191a1b1c1d1e1f000000006553f101"
            "918b4e2b8f466ac5377c2448f5f14aa3d2ffde143fa632e9107975832039d7aa"
        )
        expected_clock = (
            "a202101112131415161718191a1b1c1d1e1f000000006553f101"
            "283ef1d6e44c4642ce632982fb1216b37872df32e5a3db3872815c7c377a4984"
        )

        req = protocol.build_request(7, k, 1700000000, nonce)
        self.assertEqual(req.hex(), expected_req)

        resp_new = protocol.build_response(protocol.ST_NEW, nonce, 1700000001, k, new_k)
        self.assertEqual(resp_new.hex(), expected_new)

        resp_ok = protocol.build_response(protocol.ST_OK, nonce, 1700000001, k)
        self.assertEqual(resp_ok.hex(), expected_ok)

        resp_clock = protocol.build_response(protocol.ST_CLOCK, nonce, 1700000001, k)
        self.assertEqual(resp_clock.hex(), expected_clock)

    def test_ip_normalization(self):
        self.assertEqual(protocol.normalize_source_ip("203.1.113.5"), "203.1.113.5")
        self.assertEqual(protocol.normalize_source_ip("::ffff:203.1.113.5"), "203.1.113.5")
        self.assertEqual(
            protocol.normalize_source_ip("2001:db8:abcd:0012:dead:beef:1234:5678"),
            "2001:db8:abcd:12::/64",
        )

    def test_provisioning_uri_roundtrip(self):
        secret = bytes(range(32))
        uri = protocol.build_provisioning_uri("firma-x.ch", 60000, 42, "Homeoffice Max", secret)
        parsed_srv = protocol.parse_provisioning_uri(uri)
        parsed_cli = port2fa_client.parse_uri(uri)
        self.assertEqual(parsed_srv, parsed_cli)
        self.assertEqual(parsed_srv["host"], "firma-x.ch")
        self.assertEqual(parsed_srv["port"], 60000)
        self.assertEqual(parsed_srv["id"], 42)
        self.assertEqual(parsed_srv["name"], "Homeoffice Max")
        self.assertEqual(parsed_srv["secret"], secret)


class TestKnockProcessor(unittest.TestCase):
    def setUp(self):
        self.now = 1700000100.0
        self.key1 = bytes(range(32))
        self.key2 = bytes(range(100, 132))
        self.key3 = bytes(range(200, 232))
        self.next_keys = iter([self.key2, self.key3])

        self.cfg = config.ServerConfig(
            service_port=60000,
            public_host="firma-x.ch",
            firewall_backend="noop",
            gates=[
                config.Gate("ssh", "tcp", ["22"]),
                config.Gate("web", "tcp", ["80", "443"]),
            ],
            leases=[
                config.Lease(
                    id=1,
                    name="Homeoffice",
                    secret_hex=self.key1.hex(),
                    gates=["ssh", "web"],
                )
            ],
        )
        self.fw = firewall.NoopFirewall()
        self.proc = processor.KnockProcessor(
            self.cfg,
            self.fw,
            clock=lambda: self.now,
            secret_factory=lambda: next(self.next_keys),
        )

    def test_full_knock_rotation_and_ip_change(self):
        # 1. First knock from IP 203.1.113.5 -> ST_NEW + key2
        n1 = os.urandom(16)
        req1 = protocol.build_request(1, self.key1, int(self.now), n1)
        rsp1 = self.proc.handle_packet(req1, "203.1.113.5")
        self.assertIsNotNone(rsp1)
        st, _, got_new = port2fa_client.parse_response(rsp1, self.key1, n1)
        self.assertEqual(st, protocol.ST_NEW)
        self.assertEqual(got_new, self.key2)
        self.assertIn("203.1.113.5", self.fw.applied_scripts[-1])

        # 2. Lost-reply retry with old key1 -> re-delivers same pending key2
        n2 = os.urandom(16)
        req2 = protocol.build_request(1, self.key1, int(self.now), n2)
        rsp2 = self.proc.handle_packet(req2, "203.1.113.5")
        st2, _, got_new2 = port2fa_client.parse_response(rsp2, self.key1, n2)
        self.assertEqual(st2, protocol.ST_NEW)
        self.assertEqual(got_new2, self.key2)

        # 3. Client adopts key2 and knocks again from same IP -> promoted + ST_OK
        n3 = os.urandom(16)
        req3 = protocol.build_request(1, self.key2, int(self.now), n3)
        rsp3 = self.proc.handle_packet(req3, "203.1.113.5")
        st3, _, got_new3 = port2fa_client.parse_response(rsp3, self.key2, n3)
        self.assertEqual(st3, protocol.ST_OK)
        self.assertIsNone(got_new3)
        self.assertEqual(self.cfg.get_lease(1).secret, self.key2)
        self.assertEqual(self.cfg.get_lease(1).pending_secret, None)

        # 4. IP changes to 198.51.100.9 -> old IP removed, new IP allowed, key3 issued
        n4 = os.urandom(16)
        req4 = protocol.build_request(1, self.key2, int(self.now), n4)
        rsp4 = self.proc.handle_packet(req4, "198.51.100.9")
        st4, _, got_new4 = port2fa_client.parse_response(rsp4, self.key2, n4)
        self.assertEqual(st4, protocol.ST_NEW)
        self.assertEqual(got_new4, self.key3)
        self.assertIn("198.51.100.9", self.fw.applied_scripts[-1])
        self.assertNotIn("203.1.113.5", self.fw.applied_scripts[-1])

    def test_replay_clock_disabled_rate_limit_and_fw_failure(self):
        # Replay drop
        n = os.urandom(16)
        req = protocol.build_request(1, self.key1, int(self.now), n)
        self.assertIsNotNone(self.proc.handle_packet(req, "203.1.113.5"))
        self.assertIsNone(self.proc.handle_packet(req, "203.1.113.5"))

        # Clock skew -> ST_CLOCK
        n_clk = os.urandom(16)
        req_clk = protocol.build_request(1, self.key1, int(self.now) + 500, n_clk)
        rsp_clk = self.proc.handle_packet(req_clk, "203.1.113.5")
        st_clk, _, _ = port2fa_client.parse_response(rsp_clk, self.key1, n_clk)
        self.assertEqual(st_clk, protocol.ST_CLOCK)

        # Disabled -> ST_DISABLED
        self.cfg.get_lease(1).enabled = False
        n_dis = os.urandom(16)
        req_dis = protocol.build_request(1, self.key1, int(self.now), n_dis)
        rsp_dis = self.proc.handle_packet(req_dis, "203.1.113.5")
        st_dis, _, _ = port2fa_client.parse_response(rsp_dis, self.key1, n_dis)
        self.assertEqual(st_dis, protocol.ST_DISABLED)

        # Firewall failure -> no response, dirty flag set
        self.cfg.get_lease(1).enabled = True
        self.fw.fail_next = True
        n_fw = os.urandom(16)
        req_fw = protocol.build_request(1, self.key1, int(self.now), n_fw)
        self.assertIsNone(self.proc.handle_packet(req_fw, "198.51.100.44"))
        self.assertTrue(self.proc.firewall_dirty)
        self.proc.retry_firewall_if_dirty()
        self.assertFalse(self.proc.firewall_dirty)

        # Rate limit (30/10s)
        for i in range(35):
            pkt = protocol.build_request(999, self.key1, int(self.now), os.urandom(16))
            self.proc.handle_packet(pkt, "192.0.2.77")
        # 36th valid packet from same flooded IP must be dropped
        req_rl = protocol.build_request(1, self.key1, int(self.now), os.urandom(16))
        self.assertIsNone(self.proc.handle_packet(req_rl, "192.0.2.77"))


class TestCliAndLiveUdpE2E(unittest.TestCase):
    def test_cli_workflow_and_nftables_render(self):
        with tempfile.TemporaryDirectory() as td:
            cfg_path = os.path.join(td, "config.json")
            p2fa_path = os.path.join(td, "max.p2fa")

            self.assertEqual(cli.main(["-c", cfg_path, "init", "--port", "60000", "--host", "firma-x.ch", "--firewall", "noop"]), 0)
            self.assertEqual(cli.main(["-c", cfg_path, "gate", "add", "ssh", "--protocol", "tcp", "--ports", "22"]), 0)
            self.assertEqual(cli.main(["-c", cfg_path, "gate", "add", "web", "--protocol", "tcp", "--ports", "80,443"]), 0)
            self.assertEqual(cli.main(["-c", cfg_path, "lease", "add", "Homeoffice Max", "--gates", "ssh,web", "--out", p2fa_path]), 0)
            self.assertTrue(os.path.exists(p2fa_path))

            with open(p2fa_path, "r", encoding="utf-8") as f:
                uri = f.read().strip()
            parsed = port2fa_client.parse_uri(uri)
            self.assertEqual(parsed["host"], "firma-x.ch")
            self.assertEqual(parsed["port"], 60000)
            self.assertEqual(parsed["id"], 1)

            cfg = config.load_config(cfg_path)
            nft = firewall.render_nftables_script(cfg)
            self.assertIn("table inet port2fa", nft)
            self.assertIn("udp dport 60000 accept", nft)
            self.assertIn("tcp dport 22 ip saddr != @gate_ssh_v4 drop", nft)
            self.assertIn("tcp dport { 80, 443 } ip saddr != @gate_web_v4 drop", nft)

    def test_live_udp_knock_with_reference_client(self):
        with tempfile.TemporaryDirectory() as td:
            cfg_path = os.path.join(td, "config.json")
            p2fa_path = os.path.join(td, "client.p2fa")

            # Bind an ephemeral localhost UDP port
            sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
            sock.bind(("127.0.0.1", 0))
            port = sock.getsockname()[1]

            self.assertEqual(cli.main(["-c", cfg_path, "init", "--port", str(port), "--host", "127.0.0.1", "--firewall", "noop"]), 0)
            self.assertEqual(cli.main(["-c", cfg_path, "gate", "add", "ssh", "--protocol", "tcp", "--ports", "22"]), 0)
            self.assertEqual(cli.main(["-c", cfg_path, "lease", "add", "E2E", "--gates", "ssh", "--out", p2fa_path]), 0)

            cfg = config.load_config(cfg_path)
            fw = firewall.NoopFirewall()
            proc = processor.KnockProcessor(cfg, fw, config_path=cfg_path)

            stop = threading.Event()
            sock.settimeout(0.2)

            def serve():
                while not stop.is_set():
                    try:
                        data, addr = sock.recvfrom(2048)
                    except socket.timeout:
                        continue
                    reply = proc.handle_packet(data, addr[0])
                    if reply:
                        sock.sendto(reply, addr)

            t = threading.Thread(target=serve, daemon=True)
            t.start()
            try:
                with open(p2fa_path, "r", encoding="utf-8") as f:
                    uri = f.read().strip()
                parsed = port2fa_client.parse_uri(uri)

                # First knock -> ST_NEW + rotated secret
                r1 = port2fa_client.knock("127.0.0.1", port, parsed["id"], parsed["secret"], timeout=1.0, retries=1)
                self.assertIsNotNone(r1)
                self.assertEqual(r1[0], protocol.ST_NEW)
                new_secret = r1[2]
                self.assertEqual(len(new_secret), 32)
                self.assertIn("127.0.0.1", fw.applied_scripts[-1])

                # Second knock with new secret -> ST_OK
                r2 = port2fa_client.knock("127.0.0.1", port, parsed["id"], new_secret, timeout=1.0, retries=1)
                self.assertIsNotNone(r2)
                self.assertEqual(r2[0], protocol.ST_OK)
                self.assertIsNone(r2[2])
            finally:
                stop.set()
                t.join(timeout=2.0)
                sock.close()


if __name__ == "__main__":
    unittest.main(verbosity=2)
