"""Port2FA v2 Linux Server Admin CLI (`port2fa-ctl`).

Manages gates, leases, provisioning links / .p2fa files, and nftables sync.
"""

from __future__ import annotations

import argparse
import os
import sys
import time
from typing import List

from . import __version__
from .config import (
    DEFAULT_CONFIG_PATH,
    DEFAULT_SERVICE_PORT,
    Gate,
    Lease,
    ServerConfig,
    load_config,
    parse_ports,
    save_config,
    validate_gate_name,
)
from .firewall import create_firewall, render_nftables_script
from .protocol import build_provisioning_uri, generate_secret


def _write_p2fa_file(path: str, uri: str) -> None:
    flags = os.O_WRONLY | os.O_CREAT | os.O_TRUNC
    fd = os.open(path, flags, 0o600)
    with os.fdopen(fd, "w", encoding="utf-8") as f:
        f.write(uri + "\n")


def _cmd_init(args: argparse.Namespace) -> int:
    if os.path.exists(args.config) and not args.force:
        print(f"Config already exists: {args.config} (use --force to overwrite)", file=sys.stderr)
        return 1
    cfg = ServerConfig(
        service_port=args.port,
        public_host=args.host or "",
        firewall_backend=args.firewall,
    )
    save_config(cfg, args.config)
    print(f"Initialized {args.config} (UDP port={cfg.service_port}, host={cfg.public_host or '<unset>'})")
    return 0


def _cmd_config(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    changed = False
    if args.port is not None:
        if not (1 <= args.port <= 65535):
            print("Invalid port (1-65535).", file=sys.stderr)
            return 1
        cfg.service_port = args.port
        changed = True
    if args.host is not None:
        cfg.public_host = args.host.strip()
        changed = True
    if args.firewall is not None:
        cfg.firewall_backend = args.firewall
        changed = True
    if changed:
        save_config(cfg, args.config)
        print("Configuration updated.")
    else:
        print(f"Config:   {args.config}")
        print(f"Port:     UDP {cfg.service_port}")
        print(f"Host:     {cfg.public_host or '<unset>'}")
        print(f"Firewall: {cfg.firewall_backend}")
    return 0


def _cmd_gate_add(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    name = validate_gate_name(args.name)
    ports = parse_ports(args.ports)
    existing = cfg.get_gate(name)
    if existing:
        existing.protocol = args.protocol
        existing.ports = ports
        action = "Updated"
    else:
        cfg.gates.append(Gate(name=name, protocol=args.protocol, ports=ports))
        action = "Added"
    save_config(cfg, args.config)
    print(f"{action} gate '{name}': {args.protocol.upper()} {', '.join(ports)}")
    return 0


def _cmd_gate_list(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    if not cfg.gates:
        print("No gates configured.")
        return 0
    allowed = cfg.allowed_ips_by_gate()
    print(f"{'GATE':<18} {'PROTO':<6} {'PORTS':<22} ALLOWED IPS")
    print("-" * 72)
    for g in cfg.gates:
        v4, v6 = allowed.get(g.name, ([], []))
        ips = ", ".join(v4 + v6) if (v4 or v6) else "<closed>"
        print(f"{g.name:<18} {g.protocol.upper():<6} {','.join(g.ports):<22} {ips}")
    return 0


def _cmd_gate_remove(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    before = len(cfg.gates)
    cfg.gates = [g for g in cfg.gates if g.name.lower() != args.name.lower()]
    if len(cfg.gates) == before:
        print(f"Gate not found: {args.name}", file=sys.stderr)
        return 1
    for l in cfg.leases:
        l.gates = [g for g in l.gates if g.lower() != args.name.lower()]
    save_config(cfg, args.config)
    print(f"Removed gate '{args.name}'.")
    return 0


def _cmd_lease_add(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    gate_names: List[str] = []
    for raw in args.gates:
        for part in raw.split(","):
            part = part.strip()
            if not part:
                continue
            g = cfg.get_gate(part)
            if not g:
                print(f"Unknown gate: {part} (create it first with 'port2fa-ctl gate add')", file=sys.stderr)
                return 1
            if g.name not in gate_names:
                gate_names.append(g.name)
    if not gate_names:
        print("Specify at least one --gates value.", file=sys.stderr)
        return 1

    host = args.host or cfg.public_host
    if not host:
        print(
            "Warning: no --host specified and public_host not set; using '<SERVER-HOST>' placeholder in URI.",
            file=sys.stderr,
        )
        host = "<SERVER-HOST>"

    secret = generate_secret()
    lease_id = cfg.next_lease_id()
    lease = Lease(
        id=lease_id,
        name=args.name.strip(),
        secret_hex=secret.hex(),
        gates=gate_names,
        enabled=True,
    )
    cfg.leases.append(lease)
    save_config(cfg, args.config)

    uri = build_provisioning_uri(host, cfg.service_port, lease.id, lease.name, secret)
    print(f"Created lease #{lease.id} '{lease.name}' (gates: {', '.join(lease.gates)})")
    print("")
    print("One-time provisioning URI (transfer securely to client):")
    print(f"  {uri}")
    if args.out:
        _write_p2fa_file(args.out, uri)
        print(f"\nSaved .p2fa file (chmod 600): {args.out}")
    return 0


def _cmd_lease_list(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    if not cfg.leases:
        print("No leases configured.")
        return 0
    print(f"{'ID':<5} {'STATUS':<10} {'NAME':<22} {'GATES':<18} {'CURRENT IP':<22} LAST KNOCK")
    print("-" * 96)
    for l in cfg.leases:
        st = "enabled" if l.enabled else "disabled"
        ts = time.strftime("%Y-%m-%d %H:%M:%S", time.gmtime(l.last_knock_utc)) + "Z" if l.last_knock_utc else "-"
        print(
            f"{l.id:<5} {st:<10} {l.name[:21]:<22} {','.join(l.gates)[:17]:<18} "
            f"{(l.current_ip or '-'):<22} {ts}"
        )
    return 0


def _cmd_lease_toggle(args: argparse.Namespace, enabled: bool) -> int:
    cfg = load_config(args.config)
    lease = cfg.get_lease(args.id)
    if not lease:
        print(f"Lease #{args.id} not found.", file=sys.stderr)
        return 1
    lease.enabled = enabled
    save_config(cfg, args.config)
    print(f"Lease #{lease.id} '{lease.name}' {'enabled' if enabled else 'disabled'}.")
    return 0


def _cmd_lease_rekey(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    lease = cfg.get_lease(args.id)
    if not lease:
        print(f"Lease #{args.id} not found.", file=sys.stderr)
        return 1
    host = args.host or cfg.public_host or "<SERVER-HOST>"
    secret = generate_secret()
    lease.secret_hex = secret.hex()
    lease.pending_secret_hex = ""
    lease.current_ip = ""
    save_config(cfg, args.config)
    uri = build_provisioning_uri(host, cfg.service_port, lease.id, lease.name, secret)
    print(f"Rotated secret and cleared IP for lease #{lease.id} '{lease.name}'.")
    print(f"  {uri}")
    if args.out:
        _write_p2fa_file(args.out, uri)
        print(f"Saved .p2fa file (chmod 600): {args.out}")
    return 0


def _cmd_lease_remove(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    before = len(cfg.leases)
    cfg.leases = [l for l in cfg.leases if l.id != args.id]
    if len(cfg.leases) == before:
        print(f"Lease #{args.id} not found.", file=sys.stderr)
        return 1
    save_config(cfg, args.config)
    print(f"Removed lease #{args.id}.")
    return 0


def _cmd_firewall(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    if args.action == "show":
        print(render_nftables_script(cfg), end="")
        return 0
    fw = create_firewall(cfg.firewall_backend)
    if args.action == "apply":
        fw.apply(cfg)
        print(f"Applied firewall rules ({cfg.firewall_backend}).")
        return 0
    if args.action == "flush":
        fw.cleanup()
        print(f"Removed Port2FA firewall table ({cfg.firewall_backend}).")
        return 0
    return 2


def _cmd_status(args: argparse.Namespace) -> int:
    cfg = load_config(args.config)
    active = sum(1 for l in cfg.leases if l.enabled and l.current_ip)
    print(f"Port2FA Linux Server {__version__}")
    print(f"  Config:        {args.config}")
    print(f"  Service Port:  UDP {cfg.service_port}")
    print(f"  Public Host:   {cfg.public_host or '<unset>'}")
    print(f"  Firewall:      {cfg.firewall_backend}")
    print(f"  Gates:         {len(cfg.gates)}")
    print(f"  Leases:        {len(cfg.leases)} ({active} currently open)")
    return 0


def build_parser() -> argparse.ArgumentParser:
    p = argparse.ArgumentParser(
        prog="port2fa-ctl",
        description="Port2FA v2 Linux Server Management CLI",
    )
    p.add_argument(
        "-c",
        "--config",
        default=DEFAULT_CONFIG_PATH,
        help=f"Config file path (default: {DEFAULT_CONFIG_PATH})",
    )
    sub = p.add_subparsers(dest="cmd", required=True)

    # init
    s_init = sub.add_parser("init", help="Initialize a new server configuration")
    s_init.add_argument("--port", type=int, default=DEFAULT_SERVICE_PORT, help="UDP knock port (default 3390)")
    s_init.add_argument("--host", default="", help="Public DNS name or IP for client links (e.g. firma-x.ch)")
    s_init.add_argument("--firewall", choices=["nftables", "noop"], default="nftables")
    s_init.add_argument("--force", action="store_true", help="Overwrite existing config")
    s_init.set_defaults(func=_cmd_init)

    # config
    s_cfg = sub.add_parser("config", help="Show or update server settings")
    s_cfg.add_argument("--port", type=int, default=None)
    s_cfg.add_argument("--host", default=None)
    s_cfg.add_argument("--firewall", choices=["nftables", "noop"], default=None)
    s_cfg.set_defaults(func=_cmd_config)

    # status
    s_st = sub.add_parser("status", help="Show server configuration summary")
    s_st.set_defaults(func=_cmd_status)

    # gate
    s_gate = sub.add_parser("gate", help="Manage protected port groups (gates)")
    sub_g = s_gate.add_subparsers(dest="gate_cmd", required=True)

    sg_add = sub_g.add_parser("add", help="Add or update a gate")
    sg_add.add_argument("name", help="Gate name (e.g. ssh, web, rdp)")
    sg_add.add_argument("--protocol", choices=["tcp", "udp"], default="tcp")
    sg_add.add_argument("--ports", nargs="+", required=True, help="Ports or ranges (e.g. 22 or 80,443 or 8000-8010)")
    sg_add.set_defaults(func=_cmd_gate_add)

    sg_ls = sub_g.add_parser("list", help="List gates and currently allowed IPs")
    sg_ls.set_defaults(func=_cmd_gate_list)

    sg_rm = sub_g.add_parser("remove", help="Remove a gate")
    sg_rm.add_argument("name")
    sg_rm.set_defaults(func=_cmd_gate_remove)

    # lease
    s_lease = sub.add_parser("lease", help="Manage authorized client leases")
    sub_l = s_lease.add_subparsers(dest="lease_cmd", required=True)

    sl_add = sub_l.add_parser("add", help="Create a new client lease and output provisioning link")
    sl_add.add_argument("name", help="Client/location name (e.g. 'Homeoffice Max')")
    sl_add.add_argument("--gates", nargs="+", required=True, help="Gate names (e.g. ssh web)")
    sl_add.add_argument("--host", default="", help="Override public_host in generated URI")
    sl_add.add_argument("--out", default="", help="Write provisioning link to a .p2fa file (chmod 600)")
    sl_add.set_defaults(func=_cmd_lease_add)

    sl_ls = sub_l.add_parser("list", help="List all leases")
    sl_ls.set_defaults(func=_cmd_lease_list)

    sl_en = sub_l.add_parser("enable", help="Enable a lease")
    sl_en.add_argument("id", type=int)
    sl_en.set_defaults(func=lambda a: _cmd_lease_toggle(a, True))

    sl_dis = sub_l.add_parser("disable", help="Disable a lease (immediately revokes firewall access)")
    sl_dis.add_argument("id", type=int)
    sl_dis.set_defaults(func=lambda a: _cmd_lease_toggle(a, False))

    sl_rk = sub_l.add_parser("rekey", help="Generate a new secret and reset IP for a lease")
    sl_rk.add_argument("id", type=int)
    sl_rk.add_argument("--host", default="")
    sl_rk.add_argument("--out", default="")
    sl_rk.set_defaults(func=_cmd_lease_rekey)

    sl_rm = sub_l.add_parser("remove", help="Delete a lease")
    sl_rm.add_argument("id", type=int)
    sl_rm.set_defaults(func=_cmd_lease_remove)

    # firewall
    s_fw = sub.add_parser("firewall", help="Inspect or apply nftables rules")
    s_fw.add_argument("action", choices=["show", "apply", "flush"])
    s_fw.set_defaults(func=_cmd_firewall)

    return p


def main(argv=None) -> int:
    parser = build_parser()
    args = parser.parse_args(argv)
    try:
        return args.func(args)
    except ValueError as exc:
        print(f"Error: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
