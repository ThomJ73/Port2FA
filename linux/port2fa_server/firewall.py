"""Firewall backends for Port2FA Linux Server.

Primary backend: nftables (atomic table `inet port2fa` via `nft -f -`).
Testing/dry-run backend: noop.
"""

from __future__ import annotations

import logging
import re
import shutil
import subprocess
from typing import List, Optional

from .config import ServerConfig

log = logging.getLogger("port2fa.firewall")

NFT_TABLE = "port2fa"


def _safe_set_suffix(gate_name: str) -> str:
    return re.sub(r"[^a-zA-Z0-9_]", "_", gate_name.lower())


def render_nftables_script(cfg: ServerConfig) -> str:
    """Render an atomic nftables ruleset for `table inet port2fa`.

    - Always accepts loopback (`lo`) and the UDP knock `service_port`.
    - For each gate, drops incoming packets to the gate's ports unless the
      source IP (or IPv6 /64 prefix) is in the gate's allowed set.
    - All other traffic is unaffected (`policy accept`).
    """
    allowed = cfg.allowed_ips_by_gate()
    lines: List[str] = [
        f"table inet {NFT_TABLE}",
        f"flush table inet {NFT_TABLE}",
        f"table inet {NFT_TABLE} {{",
    ]

    for gate in cfg.gates:
        suffix = _safe_set_suffix(gate.name)
        v4_ips, v6_ips = allowed.get(gate.name, ([], []))

        lines.append(f"    set gate_{suffix}_v4 {{")
        lines.append("        type ipv4_addr")
        lines.append("        flags interval")
        if v4_ips:
            lines.append(f"        elements = {{ {', '.join(sorted(v4_ips))} }}")
        lines.append("    }")

        lines.append(f"    set gate_{suffix}_v6 {{")
        lines.append("        type ipv6_addr")
        lines.append("        flags interval")
        if v6_ips:
            lines.append(f"        elements = {{ {', '.join(sorted(v6_ips))} }}")
        lines.append("    }")

    lines.append("    chain input {")
    lines.append("        type filter hook input priority -10; policy accept;")
    lines.append('        iifname "lo" accept')
    lines.append(f"        udp dport {cfg.service_port} accept")

    for gate in cfg.gates:
        suffix = _safe_set_suffix(gate.name)
        ports_expr = ", ".join(gate.ports)
        if len(gate.ports) > 1:
            ports_expr = f"{{ {ports_expr} }}"
        lines.append(
            f"        meta nfproto ipv4 {gate.protocol} dport {ports_expr} "
            f"ip saddr != @gate_{suffix}_v4 drop"
        )
        lines.append(
            f"        meta nfproto ipv6 {gate.protocol} dport {ports_expr} "
            f"ip6 saddr != @gate_{suffix}_v6 drop"
        )

    lines.append("    }")
    lines.append("}")
    return "\n".join(lines) + "\n"


class FirewallBackend:
    def apply(self, cfg: ServerConfig) -> None:
        raise NotImplementedError

    def cleanup(self) -> None:
        raise NotImplementedError


class NftablesFirewall(FirewallBackend):
    def __init__(self, nft_bin: Optional[str] = None) -> None:
        self.nft_bin = nft_bin or shutil.which("nft") or "/usr/sbin/nft"

    def apply(self, cfg: ServerConfig) -> None:
        script = render_nftables_script(cfg)
        proc = subprocess.run(
            [self.nft_bin, "-f", "-"],
            input=script,
            text=True,
            capture_output=True,
            check=False,
        )
        if proc.returncode != 0:
            raise RuntimeError(
                f"nftables apply failed (rc={proc.returncode}): {proc.stderr.strip()}"
            )
        log.debug("Applied nftables ruleset (%d gates)", len(cfg.gates))

    def cleanup(self) -> None:
        subprocess.run(
            [self.nft_bin, "delete", "table", "inet", NFT_TABLE],
            text=True,
            capture_output=True,
            check=False,
        )


class NoopFirewall(FirewallBackend):
    """Records rendered rulesets without touching the host firewall (for tests/dry-run)."""

    def __init__(self, fail_next: bool = False) -> None:
        self.fail_next = fail_next
        self.applied_scripts: List[str] = []
        self.cleaned_up = False

    def apply(self, cfg: ServerConfig) -> None:
        if self.fail_next:
            self.fail_next = False
            raise RuntimeError("Simulated firewall failure")
        self.applied_scripts.append(render_nftables_script(cfg))

    def cleanup(self) -> None:
        self.cleaned_up = True


def create_firewall(backend: str) -> FirewallBackend:
    if backend == "nftables":
        return NftablesFirewall()
    if backend == "noop":
        return NoopFirewall()
    raise ValueError(f"Unknown firewall backend: {backend!r}")
