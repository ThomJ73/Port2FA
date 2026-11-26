# Port2FA v2 – Protokollspezifikation

Port2FA ist ein Torwächter: Ein Dienst auf dem Server hält Ports per Windows-Firewall geschlossen. Ein Client „klopft" mit einem einzigen authentifizierten UDP-Paket an. Der Server schaltet die **Quell-IP** des Clients für die Ports (Gates) des Leases frei.

## Konzept

- Ein **Lease** gehört einem Client-Gerät (oder Partner). Er hat eine `Id` (uint32), einen `Name`, ein **32-Byte-Geheimnis**, eine Liste erlaubter **Gates** und genau eine **aktuell freigeschaltete IP**.
- Ein Lease hat **kein Zeitlimit**. Er gilt, bis sich die IP des Clients ändert. Dann klopft der Client erneut an. Der Server ersetzt die alte IP und gibt die neue frei. Die alte IP ist sofort gesperrt.
- Alle Geräte hinter derselben öffentlichen IP (NAT) gelten damit als freigeschaltet. Das ist gewollt. IPv6 wird als `/64`-Präfix freigeschaltet.
- Ein **Gate** ist eine benannte Port-Gruppe (z. B. `RDP` = TCP 3389, `Web` = TCP 443). Jedes Gate hat eine eigene Firewall-Regel.
- Der Server antwortet **nur auf gültig authentifizierte Pakete**. Alles andere wird still verworfen. Der Dienst ist für Port-Scans unsichtbar.

## Transport

UDP auf dem `ServicePort` (Standard 3390). Jedes Paket ist ein Datagramm. Alle Zahlen sind Big-Endian.

## Kryptografie

Es wird nur **HMAC-SHA256** benutzt. Das Geheimnis `K` hat 32 Zufallsbytes. Es gibt drei Domänen-Labels (ASCII, ohne Trennzeichen vor den Daten):

| Zweck | Label |
|---|---|
| Anfrage-Tag | `P2FA2-REQ` |
| Antwort-Tag | `P2FA2-RSP` |
| Schlüsselstrom | `P2FA2-ENC` |

`H(K, label, data) = HMAC-SHA256(K, label ‖ data)`

## Anfrage (Client → Server, genau 62 Byte)

| Offset | Länge | Inhalt |
|---|---|---|
| 0 | 1 | Version `0xA2` |
| 1 | 4 | Lease-Id (uint32) |
| 5 | 8 | Zeitstempel (int64, Unix-Sekunden UTC) |
| 13 | 16 | Nonce (Zufall, bei jedem Paket neu) |
| 29 | 1 | Typ `0x01` (Klopfen) |
| 30 | 32 | Tag = `H(K, "P2FA2-REQ", Bytes[0..29])` |

Der Client verwendet bei jedem Versuch (auch Wiederholungen) eine **neue Nonce**.

## Antwort (Server → Client)

| Offset | Länge | Inhalt |
|---|---|---|
| 0 | 1 | Version `0xA2` |
| 1 | 1 | Status |
| 2 | 16 | Nonce der Anfrage (Echo) |
| 18 | 8 | Serverzeit (int64, Unix-Sekunden UTC) |
| 26 | 32 | nur bei Status `1`: neues Geheimnis, XOR-verschlüsselt |
| Ende−32 | 32 | Tag = `H(K, "P2FA2-RSP", alle Bytes davor)` |

| Status | Bedeutung |
|---|---|
| `0` OK | Quell-IP war schon freigeschaltet, nichts geändert. |
| `1` NEU | Quell-IP ist jetzt freigeschaltet, und es gibt ein **neues Geheimnis**. |
| `2` UHR | Zeitstempel außerhalb von ±120 s (oder älter als der Dienststart). |
| `3` AUS | Lease ist deaktiviert. |

Länge: Status `1` = 90 Byte, alle anderen 58 Byte.

`K` in der Antwort ist der Schlüssel, mit dem die Anfrage geprüft wurde.

Verschlüsseltes neues Geheimnis: `C = Neu ⊕ H(K, "P2FA2-ENC", Nonce)` (32 Byte). Der Client prüft **zuerst** Tag und Nonce-Echo und entschlüsselt erst dann.

## Ablauf auf dem Server

1. Datagramm ist nicht 62 Byte oder Version falsch → still verwerfen.
2. Ratenbegrenzung pro Quell-IP (30 Pakete / 10 s) → bei Überschreitung verwerfen.
3. Lease zur Id suchen. Tag mit dem **aktuellen** Geheimnis prüfen. Falls das scheitert und ein **ausstehendes** Geheimnis existiert, mit diesem prüfen. Keiner passt → still verwerfen.
4. Wurde mit dem ausstehenden Geheimnis geprüft, wird es **zum aktuellen befördert** (der Client hat es also gespeichert).
5. Zeitstempel prüfen (±120 s und nicht vor dem Dienststart). Sonst Antwort `2`.
6. Nonce schon gesehen (pro Lease, 240 s gemerkt) → still verwerfen (Replay).
7. Lease deaktiviert → Antwort `3`.
8. Quell-IP normalisieren (IPv4 einzeln, IPv6 als `/64`).
   - **Gleich** der gespeicherten IP: gibt es ein ausstehendes Geheimnis (Antwort ging verloren), wird dasselbe nochmals ausgeliefert (Status `1`). Sonst Status `0`.
   - **Anders**: IP speichern, Firewall-Regeln aktualisieren, falls nötig neues Geheimnis erzeugen (als ausstehend), Status `1`.
9. Schlägt die Firewall-Änderung fehl, gibt es keine Antwort. Der Dienst versucht die Änderung später erneut. Die nächste Wiederholung des Clients bekommt dann die Antwort.

Dadurch geht ein Lease nicht verloren, wenn eine Antwort verloren geht: Das alte Geheimnis bleibt gültig, bis der Client das neue zum ersten Mal benutzt hat.

## Client-Verhalten

- Beim Start, bei jeder Netzwerkänderung und optional alle N Minuten klopfen.
- Antwort nur akzeptieren, wenn Tag **und** Nonce-Echo stimmen.
- Bei Status `1` das neue Geheimnis **sofort dauerhaft speichern** (Windows: DPAPI, macOS: Keychain).
- 3 Versuche mit je 3 s Timeout, jedes Mal mit neuer Nonce.

## Bereitstellung eines Leases (Provisionierung)

Der Manager erzeugt einen Link. Er enthält das **Geheimnis im Klartext** und muss über einen sicheren Kanal zum Client:

```
p2fa2://<host>:<port>/<leaseId>?name=<urlencoded>&key=<base64url, 32 Byte, ohne Padding>
```

Der Link wird einmal beim Anlegen gezeigt und nicht gespeichert. Das Geheimnis liegt auf dem Server nur DPAPI-geschützt (LocalMachine), die Datei ist per ACL auf SYSTEM und Administratoren beschränkt.

## Testvektoren

```
K        = 000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f
Nonce    = 101112131415161718191a1b1c1d1e1f
Lease-Id = 7, Zeitstempel = 1700000000 (0x6553F100), Serverzeit = 1700000001

Anfrage  = a200000007000000006553f100101112131415161718191a1b1c1d1e1f01
           967f9b7d5c93dbfac0073e0958b309690c922e30fb8384f6c052bc38a4b042c9

Neu      = 6465666768696a6b6c6d6e6f707172737475767778797a7b7c7d7e7f80818283
Antwort NEU  = a201101112131415161718191a1b1c1d1e1f000000006553f101
               a1d797ec91e070c99c508238d8fcbbc39c232d9bb30b4f7bfb610fbbd0816553
               afafc7babb72d80ae6b268838b371df414dfddb087714efe5bcaeabb5693d4d3
Antwort OK   = a200101112131415161718191a1b1c1d1e1f000000006553f101
               918b4e2b8f466ac5377c2448f5f14aa3d2ffde143fa632e9107975832039d7aa
Antwort UHR  = a202101112131415161718191a1b1c1d1e1f000000006553f101
               283ef1d6e44c4642ce632982fb1216b37872df32e5a3db3872815c7c377a4984
```

(Zeilenumbrüche nur zur Lesbarkeit. Die Bytes sind lückenlos hintereinander.)

## Grenzen (bewusst)

- Ein Angreifer **auf dem Weg**, der das Anfrage-Paket abfängt und selbst früher weitersendet, könnte seine IP freischalten lassen. Er bekommt das neue Geheimnis aber nicht (Antwort geht an seine IP, ist aber für den echten Schlüssel verschlüsselt und er kann es nicht lesen). Der echte Client bekommt keine Antwort und klopft neu.
- Mit der Quell-IP wird nichts signiert, weil Clients hinter NAT ihre öffentliche IP nicht kennen.
- Wer hinter derselben öffentlichen IP sitzt wie ein freigeschalteter Client, kommt ebenfalls durch (siehe Konzept).
