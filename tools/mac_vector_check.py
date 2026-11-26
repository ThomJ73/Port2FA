#!/usr/bin/env python3
"""
Cross-Check fuer den macOS-Client (Port2FAProtocol.swift) - laeuft ohne Mac/Xcode.

Prueft:
  1. Die Testvektoren aus docs/PROTOCOL.md gegen port2fa_client.py (verbindlich).
  2. Die in Port2FAProtocol.swift eingebetteten Vektor-Konstanten (vec*) gegen PROTOCOL.md.
  3. Eine 1:1-Python-Nachbildung der Swift-Logik (Byte-Offsets, XOR-Strom, Link-Parser)
     gegen port2fa_client.py (feste Vektoren + Zufallsfaelle + Manipulationen).
  4. Quelltext-Stichproben (Labels, Version, Laengen) in der Swift-Datei.

Aufruf:  python tools/mac_vector_check.py
Exitcode 0 = alles in Ordnung.
"""
import base64, hashlib, hmac, os, random, re, struct, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import port2fa_client as ref  # noqa: E402

DOC = os.path.join(HERE, "..", "docs", "PROTOCOL.md")
SWIFT = os.path.join(HERE, "..", "mac", "Port2FA", "Port2FAClient", "Port2FAClient", "Port2FAProtocol.swift")

errors = []


def check(cond, what):
    if not cond:
        errors.append(what)
        print("FEHLER:", what)


# ---------------------------------------------------------------- 1. PROTOCOL.md lesen
def read_doc_vectors():
    text = open(DOC, encoding="utf-8").read()
    m = re.search(r"## Testvektoren\s*```\s*\n(.*?)```", text, re.S)
    assert m, "Testvektor-Block in PROTOCOL.md nicht gefunden"
    vectors, current = {}, None
    for line in m.group(1).splitlines():
        s = line.strip()
        if not s:
            continue
        mm = re.match(r"^([^=]+?)\s*=\s*([0-9a-f]+)\s*$", s)
        if mm:
            current = mm.group(1).strip()
            vectors[current] = mm.group(2)
        elif current and re.fullmatch(r"[0-9a-f]+", s):
            vectors[current] += s
    meta = re.search(r"Lease-Id\s*=\s*(\d+),\s*Zeitstempel\s*=\s*(\d+).*?Serverzeit\s*=\s*(\d+)", m.group(1))
    assert meta, "Lease-Id/Zeitstempel/Serverzeit nicht gefunden"
    return vectors, int(meta.group(1)), int(meta.group(2)), int(meta.group(3))


# ---------------------------------------------------------------- 3. Nachbildung der Swift-Logik
LABEL_REQ, LABEL_RSP, LABEL_ENC = b"P2FA2-REQ", b"P2FA2-RSP", b"P2FA2-ENC"


def s_hmac(key, label, data):
    return hmac.new(bytes(key), bytes(label) + bytes(data), hashlib.sha256).digest()


def s_big_endian(value, nbytes):
    out, shift = [], (nbytes - 1) * 8
    while shift >= 0:
        out.append((value >> shift) & 0xFF)
        shift -= 8
    return out


def s_build_request(lease_id, secret, ts, nonce):
    n = list(nonce)
    if len(n) != 16:
        return b""
    head = [0xA2] + s_big_endian(lease_id, 4) + s_big_endian(ts & 0xFFFFFFFFFFFFFFFF, 8) + n + [0x01]
    tag = list(s_hmac(secret, LABEL_REQ, head))
    return bytes(head + tag)


def s_parse_response(data, key, nonce):
    d, n, k = list(data), list(nonce), list(key)
    if len(n) != 16:
        return None
    if not (len(d) == 58 or len(d) == 90) or d[0] != 0xA2:
        return None
    payload, tag = d[0:len(d) - 32], d[len(d) - 32:len(d)]
    if list(s_hmac(k, LABEL_RSP, payload)) != tag:
        return None
    status = d[1]
    if d[2:18] != n:
        return None
    v = 0
    for i in range(8):
        v = (v << 8) | d[18 + i]
    server_time = v - (1 << 64) if v >= (1 << 63) else v
    if status == 1:
        if len(d) != 90:
            return None
        ks = list(s_hmac(k, LABEL_ENC, n))
        return status, server_time, bytes(d[26 + i] ^ ks[i] for i in range(32))
    if len(d) != 58:
        return None
    return status, server_time, None


def s_decode_b64url(s):
    b = s.replace("-", "+").replace("_", "/").rstrip("=")
    rem = len(b) % 4
    if rem == 1:
        return None
    if rem:
        b += "=" * (4 - rem)
    try:
        return base64.b64decode(b, validate=True)
    except Exception:
        return None


def s_pct(s, plus):
    from urllib.parse import unquote
    return unquote(s.replace("+", " ") if plus else s)


def s_parse_link(text):
    t = text.strip()
    if not t.lower().startswith("p2fa2://"):
        return None
    rest = t[len("p2fa2://"):]
    if "#" in rest:
        rest = rest[:rest.index("#")]
    query = ""
    if "?" in rest:
        i = rest.index("?")
        query, rest = rest[i + 1:], rest[:i]
    if "/" not in rest:
        return None
    i = rest.index("/")
    authority, id_text = rest[:i], rest[i + 1:].strip("/")
    if "@" in authority or not re.fullmatch(r"\+?\d+", id_text) or int(id_text) > 0xFFFFFFFF:
        return None
    host, port_text = "", ""
    if authority.startswith("["):
        if "]" not in authority:
            return None
        close = authority.index("]")
        host = authority[1:close]
        after = authority[close + 1:]
        if after:
            if not after.startswith(":"):
                return None
            port_text = after[1:]
    elif ":" in authority:
        c = authority.rindex(":")
        host, port_text = authority[:c], authority[c + 1:]
        if ":" in host:
            return None
    else:
        host = authority
    host = host.lower()
    if not host or re.search(r"\s", host):
        return None
    port = 3390
    if port_text:
        if not re.fullmatch(r"\d+", port_text) or not (0 < int(port_text) <= 65535):
            return None
        port = int(port_text)
    name, have_name, key_text = "", False, None
    for part in query.split("&"):
        if "=" not in part:
            continue
        k, v = part.split("=", 1)
        if k == "name" and not have_name:
            name, have_name = s_pct(v, True), True
        elif k == "key" and key_text is None:
            key_text = v
    if key_text is None:
        return None
    secret = s_decode_b64url(s_pct(key_text, False))
    if secret is None or len(secret) != 32:
        return None
    return dict(host=host, port=port, id=int(id_text), name=name.strip(), secret=secret)


# ---------------------------------------------------------------- Pruefungen
def main():
    vec, lease_id, ts, server_time = read_doc_vectors()
    for name in ["K", "Nonce", "Anfrage", "Neu", "Antwort NEU", "Antwort OK", "Antwort UHR"]:
        check(name in vec, "Vektor fehlt in PROTOCOL.md: " + name)
    if errors:
        return finish()
    K, nonce, new = (bytes.fromhex(vec[x]) for x in ("K", "Nonce", "Neu"))
    req, r_new, r_ok, r_clock = (bytes.fromhex(vec[x]) for x in ("Anfrage", "Antwort NEU", "Antwort OK", "Antwort UHR"))
    check((len(K), len(nonce), len(new), len(req), len(r_new), len(r_ok), len(r_clock)) == (32, 16, 32, 62, 90, 58, 58),
          "Vektor-Laengen in PROTOCOL.md falsch")

    # 1. Referenz (port2fa_client.py) gegen PROTOCOL.md
    check(ref.build_request(lease_id, K, ts, nonce) == req, "Referenz: Anfrage != PROTOCOL.md")
    check(ref.build_response(ref.ST_NEW, nonce, server_time, K, new) == r_new, "Referenz: Antwort NEU != PROTOCOL.md")
    check(ref.build_response(ref.ST_OK, nonce, server_time, K) == r_ok, "Referenz: Antwort OK != PROTOCOL.md")
    check(ref.build_response(ref.ST_CLOCK, nonce, server_time, K) == r_clock, "Referenz: Antwort UHR != PROTOCOL.md")
    check(ref.parse_response(r_new, K, nonce) == (1, server_time, new), "Referenz: parse NEU")
    check(ref.parse_response(r_ok, K, nonce) == (0, server_time, None), "Referenz: parse OK")
    check(ref.parse_response(r_clock, K, nonce) == (2, server_time, None), "Referenz: parse UHR")

    # 2. Swift-Konstanten gegen PROTOCOL.md
    src = open(SWIFT, encoding="utf-8").read()
    consts = dict(re.findall(r'static let (vec\w+) = "([^"]*)"', src))
    expected = {
        "vecKeyHex": vec["K"], "vecNonceHex": vec["Nonce"], "vecRequestHex": vec["Anfrage"],
        "vecNewSecretHex": vec["Neu"], "vecResponseNewHex": vec["Antwort NEU"],
        "vecResponseOKHex": vec["Antwort OK"], "vecResponseClockHex": vec["Antwort UHR"],
    }
    for k, v in expected.items():
        check(consts.get(k) == v, "Swift-Konstante %s fehlt oder weicht von PROTOCOL.md ab" % k)
    link_key = base64.urlsafe_b64encode(K).decode().rstrip("=")
    check(consts.get("vecLinkKey") == link_key, "Swift vecLinkKey != base64url(K)")
    link = consts.get("vecLink", "")
    link6 = consts.get("vecLinkIPv6", "")
    check(link.endswith("key=" + link_key), "Swift vecLink: falscher Schluessel")
    check(link6.endswith("key=" + link_key), "Swift vecLinkIPv6: falscher Schluessel")

    # Links: Referenz-Parser und Swift-Nachbildung muessen dasselbe liefern
    for l, exp in ((link, dict(host="example.com", port=3390, id=7, name="Test Partner", secret=K)),
                   (link6, dict(host="2001:db8::1", port=4000, id=9, name="", secret=K))):
        r = ref.parse_uri(l)
        check(r == exp, "Referenz parse_uri weicht ab fuer " + l)
        check(s_parse_link(l) == exp, "Swift-Nachbildung parseLink weicht ab fuer " + l)
    check(ref.parse_uri("p2fa2://example.com/7?key=" + link_key)["port"] == 3390, "Standardport 3390")
    check(s_parse_link("p2fa2://example.com/7?key=" + link_key)["port"] == 3390, "Swift-Nachbildung: Standardport")
    for bad in ("p2fa2://example.com:3390/7?name=x&key=AAAA", "p2fa2://example.com:3390/7?name=x",
                "p2fa2://example.com:3390/abc?key=" + link_key, "https://example.com:3390/7?key=" + link_key):
        check(s_parse_link(bad) is None, "Swift-Nachbildung akzeptiert ungueltigen Link: " + bad)

    # 3. Swift-Nachbildung gegen Referenz: feste Vektoren
    check(s_build_request(lease_id, K, ts, nonce) == req, "Swift-Nachbildung: Anfrage != PROTOCOL.md")
    check(s_parse_response(r_new, K, nonce) == (1, server_time, new), "Swift-Nachbildung: parse NEU")
    check(s_parse_response(r_ok, K, nonce) == (0, server_time, None), "Swift-Nachbildung: parse OK")
    check(s_parse_response(r_clock, K, nonce) == (2, server_time, None), "Swift-Nachbildung: parse UHR")

    # ... und Zufallsfaelle inkl. Manipulationen (Referenz und Nachbildung muessen identisch urteilen)
    rnd = random.Random(2)
    for _ in range(300):
        key = bytes(rnd.getrandbits(8) for _ in range(32))
        n = bytes(rnd.getrandbits(8) for _ in range(16))
        lid = rnd.choice([0, 1, 7, 0xFFFFFFFF, rnd.getrandbits(32)])
        t = rnd.choice([0, 1700000000, rnd.getrandbits(40), -5])
        check(s_build_request(lid, key, t, n) == ref.build_request(lid, key, t, n), "Zufall: Anfrage weicht ab")
        status = rnd.choice([0, 1, 2, 3])
        ns = bytes(rnd.getrandbits(8) for _ in range(32)) if status == 1 else None
        st = rnd.choice([1700000001, rnd.getrandbits(40), -1])
        resp = ref.build_response(status, n, st, key, ns)
        variants = [resp, resp[:-1], resp + b"\x00", bytearray(resp)]
        mod = bytearray(resp)
        mod[rnd.randrange(len(mod))] ^= 1 << rnd.randrange(8)
        variants.append(bytes(mod))
        for v in variants:
            v = bytes(v)
            for k2, n2 in ((key, n), (key, bytes(16)), (bytes(32), n)):
                check(s_parse_response(v, k2, n2) == ref.parse_response(v, k2, n2), "Zufall: parse_response weicht ab")
        check(s_parse_response(resp, key, n) == (status, st, ns), "Zufall: Roundtrip")

    # 4. Quelltext-Stichproben
    for needle in ('"P2FA2-REQ"', '"P2FA2-RSP"', '"P2FA2-ENC"', "0xA2", "requestLength = 62",
                   "d.count == 58 || d.count == 90", "d.count == 90", "d.count == 58",
                   "bigEndian(UInt64(leaseId), bytes: 4)", "bigEndian(UInt64(bitPattern: timestamp), bytes: 8)",
                   "readUInt64(d, offset: 18)", "d[26 + i] ^ keyStream[i]", "d[2..<18]"):
        check(needle in src, "Swift-Quelltext enthaelt nicht: " + needle)

    return finish()


def finish():
    if errors:
        print("\n%d Fehler" % len(errors))
        return 1
    print("OK: Vektoren aus PROTOCOL.md, port2fa_client.py, Port2FAProtocol.swift (Konstanten + Logik-Nachbildung) stimmen ueberein.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
