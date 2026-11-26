#!/usr/bin/env python3
"""
Port2FA v2 - Referenz-Client (nur Python-Standardbibliothek).

Dient als Referenz fuer die Protokoll-Implementierungen, als Testwerkzeug und
als kleiner Headless-Client fuer Linux/B2B-Server (z.B. per cron alle paar Minuten).

  python port2fa_client.py selftest
  python port2fa_client.py knock  "p2fa2://host:3390/7?name=Partner&key=BASE64URL"  [--state datei.json]

ACHTUNG: --state speichert das Geheimnis im Klartext (nur mit Dateirechten 0600 benutzen).
Spezifikation: docs/PROTOCOL.md
"""
import base64, hashlib, hmac, json, os, socket, struct, sys, time
from urllib.parse import urlparse, parse_qs, unquote

VERSION = 0xA2
REQ_LEN = 62
ST_OK, ST_NEW, ST_CLOCK, ST_DISABLED = 0, 1, 2, 3


def _hmac(key: bytes, label: bytes, data: bytes) -> bytes:
    return hmac.new(key, label + data, hashlib.sha256).digest()


def build_request(lease_id: int, secret: bytes, ts: int, nonce: bytes) -> bytes:
    head = struct.pack(">BIq", VERSION, lease_id, ts) + nonce + b"\x01"
    assert len(head) == 30
    return head + _hmac(secret, b"P2FA2-REQ", head)


def build_response(status: int, nonce: bytes, server_time: int, key: bytes, new_secret: bytes = None) -> bytes:
    payload = struct.pack(">BB", VERSION, status) + nonce + struct.pack(">q", server_time)
    if status == ST_NEW:
        ks = _hmac(key, b"P2FA2-ENC", nonce)
        payload += bytes(a ^ b for a, b in zip(new_secret, ks))
    return payload + _hmac(key, b"P2FA2-RSP", payload)


def parse_response(data: bytes, key: bytes, nonce: bytes):
    """Gibt (status, server_time, new_secret|None) zurueck oder None, wenn ungueltig."""
    if len(data) not in (58, 90) or data[0] != VERSION:
        return None
    payload, tag = data[:-32], data[-32:]
    if not hmac.compare_digest(tag, _hmac(key, b"P2FA2-RSP", payload)):
        return None
    status = data[1]
    if data[2:18] != nonce:
        return None
    server_time = struct.unpack(">q", data[18:26])[0]
    if status == ST_NEW:
        if len(data) != 90:
            return None
        ks = _hmac(key, b"P2FA2-ENC", nonce)
        return status, server_time, bytes(a ^ b for a, b in zip(data[26:58], ks))
    if len(data) != 58:
        return None
    return status, server_time, None


def parse_uri(uri: str):
    u = urlparse(uri)
    if u.scheme != "p2fa2":
        raise ValueError("kein p2fa2:// Link")
    q = parse_qs(u.query)
    key = q["key"][0]
    key += "=" * (-len(key) % 4)
    return dict(host=u.hostname, port=u.port or 3390, id=int(u.path.strip("/")),
                name=unquote(q.get("name", [""])[0]), secret=base64.urlsafe_b64decode(key))


def knock(host, port, lease_id, secret, timeout=3.0, retries=3):
    for _ in range(retries):
        nonce = os.urandom(16)
        pkt = build_request(lease_id, secret, int(time.time()), nonce)
        infos = socket.getaddrinfo(host, port, type=socket.SOCK_DGRAM)
        fam, typ, proto, _, addr = infos[0]
        s = socket.socket(fam, typ, proto)
        s.settimeout(timeout)
        try:
            s.sendto(pkt, addr)
            data, _ = s.recvfrom(2048)
        except socket.timeout:
            continue
        finally:
            s.close()
        r = parse_response(data, secret, nonce)
        if r:
            return r
    return None


def selftest():
    secret = bytes(range(32))
    nonce = bytes(range(16, 32))
    req = build_request(7, secret, 1700000000, nonce)
    new = bytes(range(100, 132))
    print("secret      =", secret.hex())
    print("nonce       =", nonce.hex())
    print("request     =", req.hex())
    print("newsecret   =", new.hex())
    print("resp_new    =", build_response(ST_NEW, nonce, 1700000001, secret, new).hex())
    print("resp_ok     =", build_response(ST_OK, nonce, 1700000001, secret).hex())
    print("resp_clock  =", build_response(ST_CLOCK, nonce, 1700000001, secret).hex())


def main(argv):
    if len(argv) < 2:
        print(__doc__); return 2
    if argv[1] == "selftest":
        selftest(); return 0
    if argv[1] == "knock":
        uri = argv[2]
        state = argv[argv.index("--state") + 1] if "--state" in argv else None
        cfg = parse_uri(uri)
        if state and os.path.exists(state):
            with open(state) as f:
                cfg["secret"] = bytes.fromhex(json.load(f)["secret"])
        r = knock(cfg["host"], cfg["port"], cfg["id"], cfg["secret"])
        if not r:
            print("keine gueltige Antwort (Server nicht erreichbar, falscher Schluessel oder Lease unbekannt)")
            return 1
        status, st, new = r
        names = {ST_OK: "OK", ST_NEW: "NEUER SCHLUESSEL", ST_CLOCK: "UHRZEIT FALSCH", ST_DISABLED: "DEAKTIVIERT"}
        print("Status:", names.get(status, status), "Serverzeit:", st)
        if status == ST_NEW and state:
            tmp = state + ".tmp"
            with open(tmp, "w") as f:
                json.dump({"secret": new.hex()}, f)
            os.replace(tmp, state)
        return 0 if status in (ST_OK, ST_NEW) else 3
    print(__doc__); return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
