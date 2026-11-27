"""Port2FA v2 knock packet processor.

Implements all 9 server steps from docs/PROTOCOL.md:
1. Validate 62-byte packet length & version.
2. Per-source-IP rate limiting (30 packets / 10 s).
3. Lookup lease, verify HMAC with current secret, fallback to pending secret.
4. Promote pending secret to current on match.
5. Timestamp check (+-120 s and >= service start time) -> ST_CLOCK.
6. Nonce replay cache (240 s per lease) -> silent drop.
7. Disabled lease -> ST_DISABLED.
8. Normalize source IP (IPv4 single, IPv6 /64), update IP & key rotation -> ST_OK / ST_NEW.
9. Apply firewall atomically; on failure, send no response and retry later.
"""

from __future__ import annotations

import logging
import time
from collections import deque
from typing import Callable, Deque, Dict, Optional, Tuple

from .config import ServerConfig, save_config
from .firewall import FirewallBackend
from .protocol import (
    ST_CLOCK,
    ST_DISABLED,
    ST_NEW,
    ST_OK,
    build_response,
    generate_secret,
    normalize_source_ip,
    parse_request_header,
    verify_request_tag,
)

log = logging.getLogger("port2fa.processor")

RATE_LIMIT_MAX = 30
RATE_LIMIT_WINDOW_SEC = 10.0
CLOCK_SKEW_SEC = 120
NONCE_TTL_SEC = 240.0


class KnockProcessor:
    def __init__(
        self,
        config: ServerConfig,
        firewall: FirewallBackend,
        config_path: Optional[str] = None,
        clock: Callable[[], float] = time.time,
        secret_factory: Callable[[], bytes] = generate_secret,
    ) -> None:
        self.config = config
        self.firewall = firewall
        self.config_path = config_path
        self.clock = clock
        self.secret_factory = secret_factory
        self.service_start_ts = int(clock())
        self.firewall_dirty = False

        self._rate_buckets: Dict[str, Deque[float]] = {}
        self._seen_nonces: Dict[int, Dict[bytes, float]] = {}

    def reload_config(self, new_config: ServerConfig) -> None:
        """Replace in-memory config (e.g. after CLI edit) and reconcile firewall."""
        self.config = new_config
        self._apply_firewall_safe()

    def retry_firewall_if_dirty(self) -> None:
        if self.firewall_dirty:
            self._apply_firewall_safe()

    def _apply_firewall_safe(self) -> bool:
        try:
            self.firewall.apply(self.config)
            self.firewall_dirty = False
            return True
        except Exception as exc:
            self.firewall_dirty = True
            log.error("Firewall update failed (will retry): %s", exc)
            return False

    def _persist(self) -> None:
        if self.config_path:
            save_config(self.config, self.config_path)

    def _check_rate_limit(self, source_ip: str, now: float) -> bool:
        bucket = self._rate_buckets.setdefault(source_ip, deque())
        cutoff = now - RATE_LIMIT_WINDOW_SEC
        while bucket and bucket[0] < cutoff:
            bucket.popleft()
        if len(bucket) >= RATE_LIMIT_MAX:
            return False
        bucket.append(now)
        # Periodic cleanup of stale buckets
        if len(self._rate_buckets) > 4096:
            stale = [ip for ip, b in self._rate_buckets.items() if not b or b[-1] < cutoff]
            for ip in stale:
                del self._rate_buckets[ip]
        return True

    def _check_and_record_nonce(self, lease_id: int, nonce: bytes, now: float) -> bool:
        cache = self._seen_nonces.setdefault(lease_id, {})
        cutoff = now - NONCE_TTL_SEC
        expired = [n for n, seen_at in cache.items() if seen_at < cutoff]
        for n in expired:
            del cache[n]
        if nonce in cache:
            return False
        cache[nonce] = now
        return True

    def handle_packet(self, data: bytes, raw_source_ip: str) -> Optional[bytes]:
        """Process a single UDP datagram. Returns response bytes or None (silent drop)."""
        now = self.clock()
        now_int = int(now)

        # 1. Packet structure
        parsed = parse_request_header(data)
        if parsed is None:
            return None

        # 2. Rate limit per source IP
        try:
            norm_ip = normalize_source_ip(raw_source_ip)
        except ValueError:
            return None
        if not self._check_rate_limit(norm_ip, now):
            log.warning("Rate limit exceeded for %s", norm_ip)
            return None

        lease_id, req_ts, nonce, head, tag = parsed

        # 3. Lookup lease & verify HMAC (current or pending secret)
        lease = self.config.get_lease(lease_id)
        if lease is None:
            return None

        used_key: Optional[bytes] = None
        promoted_pending = False

        if verify_request_tag(head, tag, lease.secret):
            used_key = lease.secret
        elif lease.pending_secret and verify_request_tag(head, tag, lease.pending_secret):
            used_key = lease.pending_secret
            promoted_pending = True
        else:
            return None

        # 4. Promote pending secret if matched
        if promoted_pending:
            lease.secret_hex = lease.pending_secret_hex
            lease.pending_secret_hex = ""
            self._persist()
            log.info("Lease #%d (%s): promoted pending key", lease.id, lease.name)

        # 5. Timestamp validation
        if abs(now_int - req_ts) > CLOCK_SKEW_SEC or req_ts < self.service_start_ts:
            log.warning(
                "Lease #%d (%s): clock skew (req=%d, now=%d, start=%d)",
                lease.id,
                lease.name,
                req_ts,
                now_int,
                self.service_start_ts,
            )
            return build_response(ST_CLOCK, nonce, now_int, used_key)

        # 6. Nonce replay protection
        if not self._check_and_record_nonce(lease.id, nonce, now):
            log.warning("Lease #%d (%s): replay nonce dropped", lease.id, lease.name)
            return None

        # 7. Disabled lease
        if not lease.enabled:
            log.info("Lease #%d (%s): disabled", lease.id, lease.name)
            return build_response(ST_DISABLED, nonce, now_int, used_key)

        # 8. Compare normalized IP
        lease.last_knock_utc = now_int

        if lease.current_ip == norm_ip:
            if lease.pending_secret:
                # Previous ST_NEW reply was likely lost: re-deliver same pending key
                self._persist()
                return build_response(
                    ST_NEW, nonce, now_int, used_key, lease.pending_secret
                )
            self._persist()
            return build_response(ST_OK, nonce, now_int, used_key)

        # IP changed: update lease, apply firewall, rotate key
        old_ip = lease.current_ip
        lease.current_ip = norm_ip
        if not lease.pending_secret_hex:
            lease.pending_secret_hex = self.secret_factory().hex()

        self._persist()

        # 9. Firewall update: if it fails, return None (no response) so client retries
        if not self._apply_firewall_safe():
            return None

        log.info(
            "Lease #%d (%s): IP updated %s -> %s (gates: %s)",
            lease.id,
            lease.name,
            old_ip or "<none>",
            norm_ip,
            ",".join(lease.gates) or "<none>",
        )
        return build_response(ST_NEW, nonce, now_int, used_key, lease.pending_secret)
