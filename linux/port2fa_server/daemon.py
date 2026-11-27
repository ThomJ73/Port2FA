"""Port2FA v2 Linux UDP daemon (`port2fad`).

Runs dual-stack UDP listener (IPv6 + IPv4-mapped where supported, fallback IPv4),
reloads config live (~2 s) without restart, and keeps nftables rules synchronized.
"""

from __future__ import annotations

import argparse
import logging
import os
import select
import signal
import socket
import sys
import time
from typing import Optional

from . import __version__
from .config import DEFAULT_CONFIG_PATH, load_config
from .firewall import create_firewall
from .processor import KnockProcessor

log = logging.getLogger("port2fa.daemon")


def _open_udp_socket(port: int, bind_addr: str = "") -> socket.socket:
    if bind_addr:
        infos = socket.getaddrinfo(bind_addr, port, type=socket.SOCK_DGRAM)
        fam, typ, proto, _, addr = infos[0]
        sock = socket.socket(fam, typ, proto)
        sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        sock.bind(addr)
        return sock

    # Prefer dual-stack IPv6 socket accepting both IPv6 and IPv4-mapped clients
    try:
        sock = socket.socket(socket.AF_INET6, socket.SOCK_DGRAM)
        sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        sock.setsockopt(socket.IPPROTO_IPV6, socket.IPV6_V6ONLY, 0)
        sock.bind(("::", port))
        return sock
    except OSError:
        sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        sock.bind(("0.0.0.0", port))
        return sock


def _file_mtime(path: str) -> float:
    try:
        return os.path.getmtime(path)
    except OSError:
        return 0.0


def run_daemon(
    config_path: str = DEFAULT_CONFIG_PATH,
    bind_addr: str = "",
    firewall_override: Optional[str] = None,
    cleanup_on_exit: bool = False,
) -> int:
    cfg = load_config(config_path)
    backend_name = firewall_override or cfg.firewall_backend
    fw = create_firewall(backend_name)
    proc = KnockProcessor(cfg, fw, config_path=config_path)

    # Initial firewall sync
    proc.reload_config(cfg)

    sock = _open_udp_socket(cfg.service_port, bind_addr)
    sock.setblocking(False)
    active_port = cfg.service_port
    last_mtime = _file_mtime(config_path)
    last_check = time.monotonic()

    stop_requested = False
    reload_requested = False

    def _on_stop(signum, _frame):
        nonlocal stop_requested
        log.info("Received signal %d, shutting down...", signum)
        stop_requested = True

    def _on_reload(signum, _frame):
        nonlocal reload_requested
        log.info("Received SIGHUP, reloading config...")
        reload_requested = True

    signal.signal(signal.SIGTERM, _on_stop)
    signal.signal(signal.SIGINT, _on_stop)
    if hasattr(signal, "SIGHUP"):
        signal.signal(signal.SIGHUP, _on_reload)

    log.info(
        "port2fad %s listening on UDP port %d (backend=%s, config=%s)",
        __version__,
        active_port,
        backend_name,
        config_path,
    )

    try:
        while not stop_requested:
            readable, _, _ = select.select([sock], [], [], 1.0)
            if readable:
                try:
                    data, addr = sock.recvfrom(2048)
                except OSError:
                    continue
                src_ip = addr[0]
                reply = proc.handle_packet(data, src_ip)
                if reply is not None:
                    try:
                        sock.sendto(reply, addr)
                    except OSError as exc:
                        log.warning("Failed to send reply to %s: %s", src_ip, exc)
                last_mtime = _file_mtime(config_path)

            now_mono = time.monotonic()
            if reload_requested or (now_mono - last_check >= 2.0):
                last_check = now_mono
                cur_mtime = _file_mtime(config_path)
                if reload_requested or cur_mtime != last_mtime:
                    reload_requested = False
                    try:
                        new_cfg = load_config(config_path)
                        proc.reload_config(new_cfg)
                        last_mtime = cur_mtime
                        if new_cfg.service_port != active_port:
                            sock.close()
                            sock = _open_udp_socket(new_cfg.service_port, bind_addr)
                            sock.setblocking(False)
                            active_port = new_cfg.service_port
                            log.info("Rebound UDP listener to port %d", active_port)
                        log.info("Reloaded config from %s", config_path)
                    except Exception as exc:
                        log.error("Failed to reload config: %s", exc)
                proc.retry_firewall_if_dirty()
    finally:
        sock.close()
        if cleanup_on_exit:
            fw.cleanup()
        log.info("port2fad stopped.")
    return 0


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(
        prog="port2fad",
        description="Port2FA v2 Linux UDP Knock Daemon",
    )
    parser.add_argument(
        "-c",
        "--config",
        default=DEFAULT_CONFIG_PATH,
        help=f"Path to config JSON (default: {DEFAULT_CONFIG_PATH})",
    )
    parser.add_argument(
        "--bind",
        default="",
        help="Optional bind IP address (default: dual-stack :: / 0.0.0.0)",
    )
    parser.add_argument(
        "--firewall",
        choices=["nftables", "noop"],
        default=None,
        help="Override firewall backend from config",
    )
    parser.add_argument(
        "--cleanup-on-exit",
        action="store_true",
        help="Remove nftables table `inet port2fa` on exit",
    )
    parser.add_argument(
        "-v", "--verbose", action="store_true", help="Enable debug logging"
    )
    args = parser.parse_args(argv)

    logging.basicConfig(
        level=logging.DEBUG if args.verbose else logging.INFO,
        format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
    )
    return run_daemon(
        config_path=args.config,
        bind_addr=args.bind,
        firewall_override=args.firewall,
        cleanup_on_exit=args.cleanup_on_exit,
    )


if __name__ == "__main__":
    sys.exit(main())
