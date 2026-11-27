"""JSON configuration store for Port2FA Linux Server.

Default location: /etc/port2fa/config.json (permissions 0600, root-only).
Supports atomic writes and mtime-based live reload.
"""

from __future__ import annotations

import json
import os
import re
from dataclasses import dataclass, field
from typing import Dict, List, Optional, Tuple

DEFAULT_CONFIG_PATH = "/etc/port2fa/config.json"
DEFAULT_SERVICE_PORT = 3390

_GATE_NAME_RE = re.compile(r"^[A-Za-z0-9][A-Za-z0-9_-]{0,31}$")
_PORT_SPEC_RE = re.compile(r"^(\d+)(?:-(\d+))?$")


def validate_gate_name(name: str) -> str:
    name = (name or "").strip()
    if not _GATE_NAME_RE.match(name):
        raise ValueError(
            "Gate name must be 1-32 characters (letters, digits, '_' or '-', starting with letter/digit)."
        )
    return name


def parse_ports(port_specs: List[str]) -> List[str]:
    """Validate and normalize port specifications like ['22', '8000-8010']."""
    cleaned: List[str] = []
    for raw in port_specs:
        for part in str(raw).split(","):
            part = part.strip()
            if not part:
                continue
            m = _PORT_SPEC_RE.match(part)
            if not m:
                raise ValueError(f"Invalid port specification: {part!r}")
            start = int(m.group(1))
            end = int(m.group(2)) if m.group(2) else start
            if not (1 <= start <= 65535 and 1 <= end <= 65535 and start <= end):
                raise ValueError(f"Port out of range (1-65535): {part!r}")
            cleaned.append(f"{start}" if start == end else f"{start}-{end}")
    if not cleaned:
        raise ValueError("At least one port must be specified.")
    return cleaned


@dataclass
class Gate:
    name: str
    protocol: str  # "tcp" or "udp"
    ports: List[str]

    def to_dict(self) -> dict:
        return {
            "name": self.name,
            "protocol": self.protocol,
            "ports": list(self.ports),
        }

    @classmethod
    def from_dict(cls, d: dict) -> "Gate":
        proto = str(d.get("protocol", "tcp")).lower()
        if proto not in ("tcp", "udp"):
            raise ValueError(f"Unsupported gate protocol: {proto!r}")
        return cls(
            name=validate_gate_name(d["name"]),
            protocol=proto,
            ports=parse_ports(d.get("ports", [])),
        )


@dataclass
class Lease:
    id: int
    name: str
    secret_hex: str
    gates: List[str]
    enabled: bool = True
    current_ip: str = ""
    pending_secret_hex: str = ""
    last_knock_utc: int = 0

    @property
    def secret(self) -> bytes:
        return bytes.fromhex(self.secret_hex)

    @property
    def pending_secret(self) -> Optional[bytes]:
        return bytes.fromhex(self.pending_secret_hex) if self.pending_secret_hex else None

    def to_dict(self) -> dict:
        return {
            "id": self.id,
            "name": self.name,
            "secret_hex": self.secret_hex,
            "pending_secret_hex": self.pending_secret_hex,
            "gates": list(self.gates),
            "enabled": self.enabled,
            "current_ip": self.current_ip,
            "last_knock_utc": self.last_knock_utc,
        }

    @classmethod
    def from_dict(cls, d: dict) -> "Lease":
        return cls(
            id=int(d["id"]),
            name=str(d.get("name", "")),
            secret_hex=str(d["secret_hex"]),
            pending_secret_hex=str(d.get("pending_secret_hex", "")),
            gates=[str(g) for g in d.get("gates", [])],
            enabled=bool(d.get("enabled", True)),
            current_ip=str(d.get("current_ip", "")),
            last_knock_utc=int(d.get("last_knock_utc", 0)),
        )


@dataclass
class ServerConfig:
    service_port: int = DEFAULT_SERVICE_PORT
    public_host: str = ""
    firewall_backend: str = "nftables"  # "nftables" or "noop"
    gates: List[Gate] = field(default_factory=list)
    leases: List[Lease] = field(default_factory=list)

    def get_gate(self, name: str) -> Optional[Gate]:
        low = name.lower()
        for g in self.gates:
            if g.name.lower() == low:
                return g
        return None

    def get_lease(self, lease_id: int) -> Optional[Lease]:
        for l in self.leases:
            if l.id == lease_id:
                return l
        return None

    def next_lease_id(self) -> int:
        return max((l.id for l in self.leases), default=0) + 1

    def allowed_ips_by_gate(self) -> Dict[str, Tuple[List[str], List[str]]]:
        """Return {gate_name: (ipv4_list, ipv6_list)} for all enabled leases."""
        result: Dict[str, Tuple[List[str], List[str]]] = {
            g.name: ([], []) for g in self.gates
        }
        gate_lookup = {g.name.lower(): g.name for g in self.gates}
        for lease in self.leases:
            if not lease.enabled or not lease.current_ip:
                continue
            is_v6 = ":" in lease.current_ip
            for gname in lease.gates:
                canonical = gate_lookup.get(gname.lower())
                if not canonical:
                    continue
                v4, v6 = result[canonical]
                target = v6 if is_v6 else v4
                if lease.current_ip not in target:
                    target.append(lease.current_ip)
        return result

    def to_dict(self) -> dict:
        return {
            "version": 2,
            "service_port": self.service_port,
            "public_host": self.public_host,
            "firewall_backend": self.firewall_backend,
            "gates": [g.to_dict() for g in self.gates],
            "leases": [l.to_dict() for l in self.leases],
        }

    @classmethod
    def from_dict(cls, d: dict) -> "ServerConfig":
        port = int(d.get("service_port", DEFAULT_SERVICE_PORT))
        if not (1 <= port <= 65535):
            raise ValueError(f"Invalid service_port: {port}")
        backend = str(d.get("firewall_backend", "nftables")).lower()
        if backend not in ("nftables", "noop"):
            raise ValueError(f"Unsupported firewall_backend: {backend!r}")
        return cls(
            service_port=port,
            public_host=str(d.get("public_host", "")),
            firewall_backend=backend,
            gates=[Gate.from_dict(g) for g in d.get("gates", [])],
            leases=[Lease.from_dict(l) for l in d.get("leases", [])],
        )


def load_config(path: str = DEFAULT_CONFIG_PATH) -> ServerConfig:
    if not os.path.exists(path):
        return ServerConfig()
    with open(path, "r", encoding="utf-8") as f:
        data = json.load(f)
    return ServerConfig.from_dict(data)


def save_config(cfg: ServerConfig, path: str = DEFAULT_CONFIG_PATH) -> None:
    parent = os.path.dirname(os.path.abspath(path))
    if parent and not os.path.exists(parent):
        os.makedirs(parent, mode=0o700, exist_ok=True)
    tmp = f"{path}.tmp.{os.getpid()}"
    payload = json.dumps(cfg.to_dict(), indent=2, sort_keys=False) + "\n"
    flags = os.O_WRONLY | os.O_CREAT | os.O_TRUNC
    fd = os.open(tmp, flags, 0o600)
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as f:
            f.write(payload)
            f.flush()
            os.fsync(f.fileno())
    except Exception:
        try:
            os.unlink(tmp)
        except OSError:
            pass
        raise
    os.replace(tmp, path)
    try:
        os.chmod(path, 0o600)
    except OSError:
        pass
