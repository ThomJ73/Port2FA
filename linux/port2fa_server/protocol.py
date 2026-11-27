"""Port2FA v2 protocol implementation (docs/PROTOCOL.md).

Pure Python 3 standard library. Wire-compatible with Windows C#, macOS Swift,
and tools/port2fa_client.py.
"""

from __future__ import annotations

import base64
import hashlib
import hmac
import ipaddress
import os
import struct
from typing import Optional, Tuple
from urllib.parse import parse_qs, quote, unquote, urlparse

VERSION = 0xA2
REQ_LEN = 62
REQ_TYPE_KNOCK = 0x01
SECRET_LEN = 32
NONCE_LEN = 16

ST_OK = 0
ST_NEW = 1
ST_CLOCK = 2
ST_DISABLED = 3

LABEL_REQ = b"P2FA2-REQ"
LABEL_RSP = b"P2FA2-RSP"
LABEL_ENC = b"P2FA2-ENC"


def p2fa_hmac(key: bytes, label: bytes, data: bytes) -> bytes:
    """Compute H(K, label, data) = HMAC-SHA256(K, label || data)."""
    return hmac.new(key, label + data, hashlib.sha256).digest()


def generate_secret() -> bytes:
    """Generate a cryptographically secure 32-byte secret."""
    return os.urandom(SECRET_LEN)


def build_request(lease_id: int, secret: bytes, ts: int, nonce: bytes) -> bytes:
    """Build a 62-byte Port2FA v2 knock request."""
    if len(secret) != SECRET_LEN:
        raise ValueError("secret must be 32 bytes")
    if len(nonce) != NONCE_LEN:
        raise ValueError("nonce must be 16 bytes")
    head = struct.pack(">BIq", VERSION, lease_id, ts) + nonce + bytes([REQ_TYPE_KNOCK])
    return head + p2fa_hmac(secret, LABEL_REQ, head)


def parse_request_header(data: bytes) -> Optional[Tuple[int, int, bytes, bytes, bytes]]:
    """Parse structural fields of a 62-byte request without verifying HMAC.

    Returns (lease_id, timestamp, nonce, head, tag) or None if invalid.
    """
    if len(data) != REQ_LEN:
        return None
    if data[0] != VERSION or data[29] != REQ_TYPE_KNOCK:
        return None
    head = data[:30]
    tag = data[30:]
    _, lease_id, ts = struct.unpack(">BIq", head[:13])
    nonce = head[13:29]
    return lease_id, ts, nonce, head, tag


def verify_request_tag(head: bytes, tag: bytes, secret: bytes) -> bool:
    """Constant-time verification of the request HMAC-SHA256 tag."""
    if not secret or len(secret) != SECRET_LEN:
        return False
    expected = p2fa_hmac(secret, LABEL_REQ, head)
    return hmac.compare_digest(tag, expected)


def build_response(
    status: int,
    nonce: bytes,
    server_time: int,
    key: bytes,
    new_secret: Optional[bytes] = None,
) -> bytes:
    """Build a 58-byte (or 90-byte for ST_NEW) Port2FA v2 response."""
    if len(nonce) != NONCE_LEN:
        raise ValueError("nonce must be 16 bytes")
    if len(key) != SECRET_LEN:
        raise ValueError("key must be 32 bytes")
    payload = struct.pack(">BB", VERSION, status) + nonce + struct.pack(">q", server_time)
    if status == ST_NEW:
        if not new_secret or len(new_secret) != SECRET_LEN:
            raise ValueError("ST_NEW requires a 32-byte new_secret")
        keystream = p2fa_hmac(key, LABEL_ENC, nonce)
        encrypted = bytes(a ^ b for a, b in zip(new_secret, keystream))
        payload += encrypted
    return payload + p2fa_hmac(key, LABEL_RSP, payload)


def normalize_source_ip(ip_str: str) -> str:
    """Normalize source IP according to PROTOCOL.md:
    - IPv4-mapped IPv6 (::ffff:1.2.3.4) -> IPv4 single address ('1.2.3.4')
    - IPv4 -> single address ('203.0.113.5')
    - IPv6 -> /64 network prefix ('2001:db8:1:2::/64')
    """
    addr = ipaddress.ip_address(ip_str)
    if isinstance(addr, ipaddress.IPv6Address) and addr.ipv4_mapped is not None:
        addr = addr.ipv4_mapped
    if isinstance(addr, ipaddress.IPv4Address):
        return str(addr)
    net = ipaddress.IPv6Network(f"{addr}/64", strict=False)
    return str(net)


def build_provisioning_uri(
    host: str, port: int, lease_id: int, name: str, secret: bytes
) -> str:
    """Build a p2fa2:// provisioning URI compatible with Windows/macOS/Python clients."""
    if len(secret) != SECRET_LEN:
        raise ValueError("secret must be 32 bytes")
    key_b64 = base64.urlsafe_b64encode(secret).decode("ascii").rstrip("=")
    host_part = f"[{host}]" if ":" in host and not host.startswith("[") else host
    name_enc = quote(name or "", safe="")
    return f"p2fa2://{host_part}:{port}/{lease_id}?name={name_enc}&key={key_b64}"


def parse_provisioning_uri(uri: str) -> dict:
    """Parse a p2fa2:// URI into dict(host, port, id, name, secret)."""
    u = urlparse(uri.strip())
    if u.scheme.lower() != "p2fa2":
        raise ValueError("not a p2fa2:// URI")
    q = parse_qs(u.query)
    if "key" not in q or not q["key"]:
        raise ValueError("missing key parameter")
    key_raw = q["key"][0]
    key_raw += "=" * (-len(key_raw) % 4)
    secret = base64.urlsafe_b64decode(key_raw)
    if len(secret) != SECRET_LEN:
        raise ValueError("decoded key must be 32 bytes")
    lease_id = int(u.path.strip("/"))
    return {
        "host": u.hostname or "",
        "port": u.port or 3390,
        "id": lease_id,
        "name": unquote(q.get("name", [""])[0]),
        "secret": secret,
    }
