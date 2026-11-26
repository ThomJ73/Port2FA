//
//  Port2FAProtocol.swift
//  Port2FAClient
//
//  Port2FA Protokoll v2 (reines Protokoll, keine Netzwerk- oder UI-Logik).
//  Spezifikation: docs/PROTOCOL.md, Referenzimplementierung: tools/port2fa_client.py
//
//  - Alle Zahlen sind Big-Endian.
//  - H(K, label, data) = HMAC-SHA256(K, label || data)
//  - Anfrage: genau 62 Byte, Antwort: 58 Byte (Status 1: 90 Byte)
//

import Foundation
import CryptoKit

enum Port2FA {

    // MARK: - Typen

    /// Gepruefte Antwort des Servers.
    typealias Response = (status: UInt8, serverTime: Int64, newSecret: Data?)

    /// Inhalt eines p2fa2://-Bereitstellungs-Links.
    typealias Link = (host: String, port: UInt16, id: UInt32, name: String, secret: Data)

    // MARK: - Konstanten

    static let version: UInt8 = 0xA2
    static let typeKnock: UInt8 = 0x01
    static let requestLength = 62
    static let nonceLength = 16
    static let secretLength = 32
    static let defaultPort: UInt16 = 3390

    static let statusOK: UInt8 = 0
    static let statusNew: UInt8 = 1
    static let statusClock: UInt8 = 2
    static let statusDisabled: UInt8 = 3

    private static let labelReq: [UInt8] = Array("P2FA2-REQ".utf8)
    private static let labelRsp: [UInt8] = Array("P2FA2-RSP".utf8)
    private static let labelEnc: [UInt8] = Array("P2FA2-ENC".utf8)

    // MARK: - Hilfsfunktionen

    /// HMAC-SHA256(key, label || data) als 32 Byte.
    private static func hmac(key: [UInt8], label: [UInt8], data: [UInt8]) -> [UInt8] {
        let symmetricKey = SymmetricKey(data: Data(key))
        let message = Data(label + data)
        let mac = HMAC<SHA256>.authenticationCode(for: message, using: symmetricKey)
        return Array(mac)
    }

    /// Vergleich in konstanter Zeit (bei gleicher Laenge).
    static func constantTimeEqual(_ a: [UInt8], _ b: [UInt8]) -> Bool {
        if a.count != b.count {
            return false
        }
        var diff: UInt8 = 0
        for i in 0..<a.count {
            diff |= a[i] ^ b[i]
        }
        return diff == 0
    }

    /// Big-Endian-Bytes der unteren `bytes` Byte von `value`.
    private static func bigEndian(_ value: UInt64, bytes: Int) -> [UInt8] {
        var out = [UInt8]()
        var shift = (bytes - 1) * 8
        while shift >= 0 {
            out.append(UInt8(truncatingIfNeeded: value >> UInt64(shift)))
            shift -= 8
        }
        return out
    }

    /// Liest 8 Byte Big-Endian ab `offset`.
    private static func readUInt64(_ d: [UInt8], offset: Int) -> UInt64 {
        var v: UInt64 = 0
        for i in 0..<8 {
            v = (v << 8) | UInt64(d[offset + i])
        }
        return v
    }

    /// 16 Zufallsbytes (neue Nonce pro Paket).
    static func randomNonce() -> Data {
        var bytes = [UInt8]()
        for _ in 0..<nonceLength {
            bytes.append(UInt8.random(in: 0...255))
        }
        return Data(bytes)
    }

    // MARK: - Anfrage

    /// Baut die 62-Byte-Anfrage:
    /// [0]=0xA2, [1..4]=Lease-Id, [5..12]=Zeitstempel, [13..28]=Nonce, [29]=0x01, [30..61]=Tag
    /// Tag = H(K, "P2FA2-REQ", Bytes[0..29]).
    /// Bei ungueltiger Nonce-Laenge wird leeres Data zurueckgegeben.
    static func buildRequest(leaseId: UInt32, secret: Data, timestamp: Int64, nonce: Data) -> Data {
        let n = [UInt8](nonce)
        guard n.count == nonceLength else {
            return Data()
        }
        var head = [UInt8]()
        head.reserveCapacity(30)
        head.append(version)
        head.append(contentsOf: bigEndian(UInt64(leaseId), bytes: 4))
        head.append(contentsOf: bigEndian(UInt64(bitPattern: timestamp), bytes: 8))
        head.append(contentsOf: n)
        head.append(typeKnock)
        let tag = hmac(key: [UInt8](secret), label: labelReq, data: head)
        return Data(head + tag)
    }

    // MARK: - Antwort

    /// Prueft eine Antwort. Reihenfolge wie im Python-Referenzclient:
    /// Laenge/Version, Tag, Nonce-Echo, erst danach (bei Status 1) Entschluesselung.
    /// Gibt nil zurueck, wenn die Antwort ungueltig ist.
    static func parseResponse(_ data: Data, key: Data, nonce: Data) -> Response? {
        let d = [UInt8](data)
        let n = [UInt8](nonce)
        let k = [UInt8](key)
        guard n.count == nonceLength else {
            return nil
        }
        guard d.count == 58 || d.count == 90, d[0] == version else {
            return nil
        }
        let payload = Array(d[0..<(d.count - 32)])
        let tag = Array(d[(d.count - 32)..<d.count])
        let expectedTag = hmac(key: k, label: labelRsp, data: payload)
        guard constantTimeEqual(tag, expectedTag) else {
            return nil
        }
        let status = d[1]
        guard constantTimeEqual(Array(d[2..<18]), n) else {
            return nil
        }
        let serverTime = Int64(bitPattern: readUInt64(d, offset: 18))
        if status == statusNew {
            guard d.count == 90 else {
                return nil
            }
            let keyStream = hmac(key: k, label: labelEnc, data: n)
            var secret = [UInt8]()
            secret.reserveCapacity(secretLength)
            for i in 0..<secretLength {
                secret.append(d[26 + i] ^ keyStream[i])
            }
            return (status: status, serverTime: serverTime, newSecret: Data(secret))
        }
        guard d.count == 58 else {
            return nil
        }
        return (status: status, serverTime: serverTime, newSecret: nil)
    }

    // MARK: - Bereitstellungs-Link

    /// Parst p2fa2://<host>:<port>/<leaseId>?name=<urlencoded>&key=<base64url, 32 Byte>
    /// Port ist optional (Standard 3390), IPv6 in eckigen Klammern. Gibt nil bei Fehlern.
    static func parseLink(_ text: String) -> Link? {
        let trimmed = text.trimmingCharacters(in: .whitespacesAndNewlines)
        let scheme = "p2fa2://"
        guard trimmed.lowercased().hasPrefix(scheme) else {
            return nil
        }
        var rest = String(trimmed.dropFirst(scheme.count))
        if let hash = rest.firstIndex(of: "#") {
            rest = String(rest[..<hash])
        }
        var query = ""
        if let q = rest.firstIndex(of: "?") {
            query = String(rest[rest.index(after: q)...])
            rest = String(rest[..<q])
        }
        guard let slash = rest.firstIndex(of: "/") else {
            return nil
        }
        let authority = String(rest[..<slash])
        let idText = String(rest[rest.index(after: slash)...]).trimmingCharacters(in: CharacterSet(charactersIn: "/"))
        guard !authority.contains("@"), let leaseId = UInt32(idText) else {
            return nil
        }

        var host = ""
        var portText = ""
        if authority.hasPrefix("[") {
            guard let close = authority.firstIndex(of: "]") else {
                return nil
            }
            host = String(authority[authority.index(after: authority.startIndex)..<close])
            let after = String(authority[authority.index(after: close)...])
            if !after.isEmpty {
                guard after.hasPrefix(":") else {
                    return nil
                }
                portText = String(after.dropFirst())
            }
        } else if let colon = authority.lastIndex(of: ":") {
            host = String(authority[..<colon])
            portText = String(authority[authority.index(after: colon)...])
            if host.contains(":") {
                return nil
            }
        } else {
            host = authority
        }
        host = host.lowercased()
        guard !host.isEmpty, host.rangeOfCharacter(from: .whitespacesAndNewlines) == nil else {
            return nil
        }
        var port = defaultPort
        if !portText.isEmpty {
            guard let p = UInt16(portText), p > 0 else {
                return nil
            }
            port = p
        }

        var name = ""
        var haveName = false
        var keyText: String? = nil
        for part in query.split(separator: "&") {
            let kv = part.split(separator: "=", maxSplits: 1, omittingEmptySubsequences: false)
            guard kv.count == 2 else {
                continue
            }
            let k = String(kv[0])
            let v = String(kv[1])
            if k == "name" && !haveName {
                name = percentDecode(v, plusAsSpace: true)
                haveName = true
            } else if k == "key" && keyText == nil {
                keyText = v
            }
        }
        guard let kt = keyText,
              let secret = decodeBase64URL(percentDecode(kt, plusAsSpace: false)),
              secret.count == secretLength else {
            return nil
        }
        name = name.trimmingCharacters(in: .whitespacesAndNewlines)
        return (host: host, port: port, id: leaseId, name: name, secret: secret)
    }

    private static func percentDecode(_ s: String, plusAsSpace: Bool) -> String {
        let t = plusAsSpace ? s.replacingOccurrences(of: "+", with: " ") : s
        return t.removingPercentEncoding ?? t
    }

    /// Base64url (mit oder ohne Padding) -> Data.
    static func decodeBase64URL(_ s: String) -> Data? {
        var b = s.replacingOccurrences(of: "-", with: "+").replacingOccurrences(of: "_", with: "/")
        while b.hasSuffix("=") {
            b.removeLast()
        }
        let rem = b.count % 4
        if rem == 1 {
            return nil
        }
        if rem > 0 {
            b += String(repeating: "=", count: 4 - rem)
        }
        return Data(base64Encoded: b)
    }

    // MARK: - Hex (nur fuer Tests)

    private static func hexValue(_ c: UInt8) -> UInt8? {
        switch c {
        case 48...57: return c - 48      // 0-9
        case 97...102: return c - 87     // a-f
        case 65...70: return c - 55      // A-F
        default: return nil
        }
    }

    static func dataFromHex(_ hex: String) -> Data? {
        let chars = Array(hex.utf8)
        guard chars.count % 2 == 0 else {
            return nil
        }
        var out = [UInt8]()
        out.reserveCapacity(chars.count / 2)
        var i = 0
        while i < chars.count {
            guard let hi = hexValue(chars[i]), let lo = hexValue(chars[i + 1]) else {
                return nil
            }
            out.append((hi << 4) | lo)
            i += 2
        }
        return Data(out)
    }

    // MARK: - Selbsttest (Testvektoren aus docs/PROTOCOL.md)
    // Die Konstanten stehen bewusst je in einer Zeile; tools/mac_vector_check.py liest sie
    // aus dieser Datei und vergleicht sie mit PROTOCOL.md und dem Python-Referenzclient.

    static let vecKeyHex = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f"
    static let vecNonceHex = "101112131415161718191a1b1c1d1e1f"
    static let vecRequestHex = "a200000007000000006553f100101112131415161718191a1b1c1d1e1f01967f9b7d5c93dbfac0073e0958b309690c922e30fb8384f6c052bc38a4b042c9"
    static let vecNewSecretHex = "6465666768696a6b6c6d6e6f707172737475767778797a7b7c7d7e7f80818283"
    static let vecResponseNewHex = "a201101112131415161718191a1b1c1d1e1f000000006553f101a1d797ec91e070c99c508238d8fcbbc39c232d9bb30b4f7bfb610fbbd0816553afafc7babb72d80ae6b268838b371df414dfddb087714efe5bcaeabb5693d4d3"
    static let vecResponseOKHex = "a200101112131415161718191a1b1c1d1e1f000000006553f101918b4e2b8f466ac5377c2448f5f14aa3d2ffde143fa632e9107975832039d7aa"
    static let vecResponseClockHex = "a202101112131415161718191a1b1c1d1e1f000000006553f101283ef1d6e44c4642ce632982fb1216b37872df32e5a3db3872815c7c377a4984"
    static let vecLinkKey = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8"
    static let vecLink = "p2fa2://example.com:3390/7?name=Test%20Partner&key=AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8"
    static let vecLinkIPv6 = "p2fa2://[2001:db8::1]:4000/9?key=AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8"

    /// Prueft die Testvektoren aus PROTOCOL.md. Zur Nutzung per Debug-Aufruf
    /// (z. B. NSLog("selfTest: \(Port2FA.selfTest())")). Gibt true zurueck, wenn alles stimmt.
    static func selfTest() -> Bool {
        var ok = true
        func check(_ condition: Bool, _ what: String) {
            if !condition {
                ok = false
                NSLog("Port2FA selfTest FEHLER: \(what)")
            }
        }

        guard let key = dataFromHex(vecKeyHex),
              let nonce = dataFromHex(vecNonceHex),
              let expectedRequest = dataFromHex(vecRequestHex),
              let newSecret = dataFromHex(vecNewSecretHex),
              let respNew = dataFromHex(vecResponseNewHex),
              let respOK = dataFromHex(vecResponseOKHex),
              let respClock = dataFromHex(vecResponseClockHex) else {
            NSLog("Port2FA selfTest FEHLER: Testvektoren nicht lesbar")
            return false
        }

        // Anfrage
        let request = buildRequest(leaseId: 7, secret: key, timestamp: 1700000000, nonce: nonce)
        check(request.count == requestLength, "Anfrage hat nicht 62 Byte")
        check(request == expectedRequest, "Anfrage stimmt nicht mit Testvektor ueberein")
        check(buildRequest(leaseId: 7, secret: key, timestamp: 1700000000, nonce: Data([1, 2, 3])).isEmpty, "falsche Nonce-Laenge wurde akzeptiert")

        // Antwort NEU
        if let r = parseResponse(respNew, key: key, nonce: nonce) {
            check(r.status == statusNew, "NEU: Status")
            check(r.serverTime == 1700000001, "NEU: Serverzeit")
            check(r.newSecret == newSecret, "NEU: neues Geheimnis")
        } else {
            check(false, "Antwort NEU wurde abgelehnt")
        }

        // Antwort OK
        if let r = parseResponse(respOK, key: key, nonce: nonce) {
            check(r.status == statusOK, "OK: Status")
            check(r.serverTime == 1700000001, "OK: Serverzeit")
            check(r.newSecret == nil, "OK: darf kein Geheimnis enthalten")
        } else {
            check(false, "Antwort OK wurde abgelehnt")
        }

        // Antwort UHR
        if let r = parseResponse(respClock, key: key, nonce: nonce) {
            check(r.status == statusClock, "UHR: Status")
            check(r.serverTime == 1700000001, "UHR: Serverzeit")
            check(r.newSecret == nil, "UHR: darf kein Geheimnis enthalten")
        } else {
            check(false, "Antwort UHR wurde abgelehnt")
        }

        // Negative Tests: muessen alle nil liefern
        var wrongNonce = nonce
        wrongNonce[0] = wrongNonce[0] ^ 0xFF
        check(parseResponse(respOK, key: key, nonce: wrongNonce) == nil, "falsche Nonce wurde akzeptiert")

        var wrongKey = key
        wrongKey[0] = wrongKey[0] ^ 0xFF
        check(parseResponse(respOK, key: wrongKey, nonce: nonce) == nil, "falscher Schluessel wurde akzeptiert")

        var badTag = respOK
        badTag[badTag.count - 1] = badTag[badTag.count - 1] ^ 0x01
        check(parseResponse(badTag, key: key, nonce: nonce) == nil, "manipulierter Tag wurde akzeptiert")

        var badStatus = respOK
        badStatus[1] = statusNew
        check(parseResponse(badStatus, key: key, nonce: nonce) == nil, "manipulierter Status wurde akzeptiert")

        check(parseResponse(Data(respOK.prefix(57)), key: key, nonce: nonce) == nil, "zu kurze Antwort wurde akzeptiert")
        check(parseResponse(Data(), key: key, nonce: nonce) == nil, "leere Antwort wurde akzeptiert")

        // Link
        if let l = parseLink(vecLink) {
            check(l.host == "example.com", "Link: Host")
            check(l.port == 3390, "Link: Port")
            check(l.id == 7, "Link: Id")
            check(l.name == "Test Partner", "Link: Name")
            check(l.secret == key, "Link: Geheimnis")
        } else {
            check(false, "Link wurde abgelehnt")
        }
        if let l = parseLink(vecLinkIPv6) {
            check(l.host == "2001:db8::1", "Link IPv6: Host")
            check(l.port == 4000, "Link IPv6: Port")
            check(l.id == 9, "Link IPv6: Id")
            check(l.name == "", "Link IPv6: Name")
        } else {
            check(false, "IPv6-Link wurde abgelehnt")
        }
        check(parseLink("p2fa2://example.com/7?key=" + vecLinkKey)?.port == 3390, "Link ohne Port: Standardport")
        check(parseLink("p2fa2://example.com:3390/7?name=x&key=AAAA") == nil, "zu kurzer Schluessel wurde akzeptiert")
        check(parseLink("p2fa2://example.com:3390/7?name=x") == nil, "Link ohne Schluessel wurde akzeptiert")
        check(parseLink("p2fa2://example.com:3390/abc?key=" + vecLinkKey) == nil, "nicht numerische Id wurde akzeptiert")
        check(parseLink("https://example.com:3390/7?key=" + vecLinkKey) == nil, "fremdes Schema wurde akzeptiert")

        return ok
    }
}
