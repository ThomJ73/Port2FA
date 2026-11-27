# Port2FA v2 – Torwächter für Windows- & Linux-Server

[![Projektvorstellung](https://img.shields.io/badge/Projektvorstellung-Live%20ansehen-0284c7?style=for-the-badge&logo=githubpages&logoColor=white)](https://thomj73.github.io/Port2FA/)
[![GitHub Releases](https://img.shields.io/github/v/release/ThomJ73/Port2FA?style=for-the-badge&label=Downloads&color=7c3aed)](https://github.com/ThomJ73/Port2FA/releases)
[![Open Source](https://img.shields.io/badge/Open%20Source-Pay--what--you--want-10b981?style=for-the-badge)](LICENSE.txt)

> **Projektvorstellung mit Architektur, Funktionsprinzip & Plattform-Übersicht:**
> **[thomj73.github.io/Port2FA](https://thomj73.github.io/Port2FA/)**

Port2FA hält beliebige Ports (RDP, Web, Datenbank …) per **Firewall geschlossen**. Nur Clients, die sich mit einem einzigen authentifizierten UDP-Paket anmelden („Anklopfen“), werden mit ihrer aktuellen IP freigeschaltet. Das ist ein eigener zweiter Faktor vor dem eigentlichen Login (RDP-Passwort, Web-Login, API-Key …).

## Architektur & Oberflächen

![Port2FA Architekturdiagramm](docs/images/port2fa-architektur2.svg)

**So funktioniert es:**
Am Firmennetz-Router (`62.10.17.62 / firma-x.ch`) sind der **2FA-Service-Port (60000)** sowie der **geschützte Ziel-Port (z. B. RDP 3389)** an das Windows-System weitergeleitet.
Meldet sich der Port2FA-Client (Schlüssel für `firma-x.ch`) über Port 60000 an, trägt der 2FA-Service die **öffentliche IP des Client-Routers** (`203.1.113.5`) automatisch in die Windows-Firewall für den `managed Port 3389` ein – erst dadurch kann sich `mstsc` über **RDP** verbinden. Alle anderen IPs bleiben ausgesperrt.

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/manager-gui.png" alt="Port2FA Server Manager GUI" width="100%">
      <br><strong>Port2FA Server Manager (Windows)</strong><br>
      <sub>Geräte und Standorte für ausgewählte Ports erlauben – automatische IP-Whitelist direkt in der Firewall.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/client-gui.png" alt="Port2FA Client GUI" width="100%">
      <br><strong>Port2FA Client (Windows &amp; macOS)</strong><br>
      <sub>Beliebige Server verwalten, Schlüssel-Datei importieren und automatisch freischalten lassen.</sub>
    </td>
  </tr>
</table>

## Konzept

- **Zugang (Lease)** = ein Gerät oder Partner mit Id, Name, 32-Byte-Geheimnis und erlaubten **Gates**.
- **Gate** = benannte Port-Gruppe mit eigener Firewall-Regel, z. B. `RDP` = TCP 3389, `Web` = TCP 443, `DB` = TCP 5432. Beliebig viele Gates, beliebige Ports (auch Bereiche, z. B. `8000-8100`). RDP kann auf einen beliebigen Port gelegt werden.
- **Kein Ablauf.** Ein Zugang bleibt gültig, bis sich die IP des Clients ändert. Dann klopft der Client erneut an; der Server gibt die neue IP frei und sperrt die alte sofort. Der Client macht das automatisch (Start, Netzwerkwechsel, Intervall).
- **Alle Geräte hinter derselben öffentlichen IP** (NAT) gelten als freigeschaltet. IPv6 wird als `/64` freigeschaltet.
- **Unsichtbar.** Der Dienst antwortet nur auf gültig authentifizierte Pakete. Ungültiges wird still verworfen, Port-Scans sehen nichts.
- **Sicher gegen Replay, Mitlesen und Manipulation:** HMAC-SHA256 mit Zeitstempel und Nonce, neues Geheimnis pro IP-Wechsel (verschlüsselt, mit Tag), Geheimnis geht bei verlorener Antwort nicht verloren. Details: [docs/PROTOCOL.md](docs/PROTOCOL.md).

## Bestandteile

| Ordner | Inhalt |
|---|---|
| `Windows\Port2FA.Core` | Protokoll, Konfiguration, Firewall-Steuerung (Bibliothek) |
| `Windows\Port2FA.Service` | Windows-Dienst `Port2FAService` (UDP-Listener, Firewall) |
| `Windows\Port2FA.Manager` | Verwaltung: Zugänge, Gates, Status und Prüfung |
| `Windows\Port2FA.Client` | Windows-Client (GUI mit Tray-Symbol und CLI `/knock`) |
| `Windows\Port2FA.Tests` | Testprogramm (93 Prüfungen) |
| `mac\Port2FA\Port2FAClient` | macOS-Client (Swift, **noch nicht in Xcode gebaut**) |
| `tools\port2fa_client.py` | Referenzclient für Linux/B2B-Server (nur Python-Standardbibliothek) |
| `_legacy_v1` | alte Version 1 (nur zur Referenz, nicht mehr verwenden) |

## Lizenz, Haftungsausschluss & Pay-what-you-want

> **Haftungsausschluss:** Diese Software wird „wie besehen“ ohne jegliche Gewährleistung bereitgestellt. Die gesamte Verantwortung und das volle Risiko für Installation, Firewall-Konfiguration, mögliche Aussperrungen (Lockout), Sicherheit oder Schäden liegen ausschließlich beim Nutzer. Vollständiger Text: [LICENSE.txt](LICENSE.txt).

**Pay-what-you-want:** Port2FA darf frei genutzt werden. Wenn du Port2FA im geschäftlichen Umfeld (Business) einsetzt, bitten wir um eine Spende von **100 $ pro gesichertem Server** über [PayPal (paypal.me/thomj73)](https://paypal.me/thomj73) oder [GitHub Sponsors](https://github.com/sponsors/ThomJ73).

## Installation auf dem Server

1. `tools\build.ps1` ausführen – erzeugt die fertigen WiX-Installer `dist\Port2FAServer.msi` und `dist\Port2FAClient.msi` (sowie die portablen Dateien unter `dist\Server` und `dist\Client`).
2. `Port2FAServer.msi` auf dem Server ausführen (installiert Dienst `Port2FAService`, Manager und Startmenü-Eintrag; der Rechtehinweis muss akzeptiert werden). Alternativ portabel als Administrator: `Port2FAService.exe /install`.
3. **Wichtig – bestehende Freigaben schließen:** Windows bringt eigene Eingangsregeln mit (z. B. „Remotedesktop"), die den Port für alle öffnen. Diese abschalten, sonst schützt Port2FA nichts:
   ```powershell
   Disable-NetFirewallRule -DisplayGroup "Remotedesktop"      # englisches Windows: "Remote Desktop"
   ```
   Der Manager (Tab „Status & Prüfung → Firewall prüfen") und der Dienst-Start melden solche Regeln.
4. `Port2FAManager.exe` starten (als Administrator):
   - Tab **Gates & Server:** Klopf-Port (UDP, Standard 3390), **Servername/IP für Clients** eintragen, Gates anlegen. Das Standard-Gate `RDP` (3389) ist schon da.
   - Tab **Zugänge:** „Neuer Zugang" erzeugt einen **Link** `p2fa2://…`. Er enthält das Geheimnis, wird **nur einmal** gezeigt und nur über einen sicheren Kanal weitergegeben.
5. Auf dem Router/der Cloud-Firewall den Klopf-Port (UDP) zum Server weiterleiten. Der Dienst legt die Windows-Firewall-Regeln selbst an (`!Port2FA_Service`, `!Port2FA_<Name>`, Standard: `!Port2FA_ControlledPorts`).

Änderungen im Manager übernimmt der Dienst nach ca. 2 Sekunden. Ein Neustart ist nie nötig. Beim Beenden des Dienstes bleiben die Regeln bestehen (geschlossen = sicher). `Port2FAService.exe /removerules` löscht alle Port2FA-Regeln.

Die Konfiguration liegt in `C:\ProgramData\Port2FA\` (nur SYSTEM und Administratoren, Geheimnisse zusätzlich per DPAPI geschützt).

## Clients

- **Windows:** `Port2FAClient.exe` starten, Link importieren. Optional „Automatisch freischalten" und „Mit Windows starten". Ohne GUI (z. B. geplante Aufgabe auf einem B2B-Server): `Port2FAClient.exe /knock` (Exitcode 0 = freigeschaltet).
- **macOS:** Projekt in Xcode öffnen, bauen, Link importieren. Siehe Hinweise unten.
- **Linux/B2B-Server:** `python3 port2fa_client.py knock "p2fa2://…" --state ~/.p2fa-state.json` per cron alle 5 Minuten. Die Statusdatei enthält das Geheimnis im Klartext (Rechte `0600`).

## Beispiel: B2B-Web-Zugang absichern

1. Gate `Web`: Ports `443`, TCP, „Immer erlaubt" **leer** (niemand außer Freigeschalteten).
2. Pro Partner einen Zugang mit Gate `Web` anlegen und den Link sicher übergeben.
3. Der Partner richtet den Client (oder den Python-Client per cron) auf seinem ausgehenden Server ein. Ändert sich dessen IP, wird sie automatisch neu freigeschaltet.
4. Den Zugang eines Partners sperren: im Manager „Freischaltung entziehen" (IP sofort gesperrt) oder den Zugang deaktivieren oder löschen.

## Tests

```powershell
.\tools\build.ps1                    # bauen (C# + WiX MSIs), 93 Tests, dist\ erzeugen
.\tools\test-all.ps1                 # alle Tests (93 Unit-Tests, WinForms-Designer-Check, E2E, macOS-Vektoren)
.\tools\e2e-test.ps1                 # nur Dienst (Trockenlauf) gegen den Python-Referenzclient
python .\tools\mac_vector_check.py   # nur Swift-Protokollcode gegen die Testvektoren
```

## Bekannte Grenzen

- **Quell-IP wird nicht mitsigniert** (Clients hinter NAT kennen ihre öffentliche IP nicht). Ein Angreifer, der ein Paket auf dem Weg abfängt und früher weitersendet, kann kurz seine IP freischalten lassen. Sobald der echte Client erneut klopft, wird seine IP ersetzt. Das neue Geheimnis bekommt der Angreifer nicht.
- **Wer hinter derselben öffentlichen IP sitzt**, ist mit freigeschaltet (gewollt).
- Port2FA ersetzt **nicht** den Login des geschützten Dienstes. Es ist ein vorgeschalteter zweiter Faktor. RDP sollte weiterhin Netzwerkauthentifizierung (NLA) und starke Passwörter verwenden.
- Der macOS-Client ist ungebaut und ungetestet (kein Xcode hier). Ein Build in Xcode und die Prüfliste (`Port2FA selfTest: OK`, Link importieren, Test) stehen noch aus.
- Das MSI-Setup der Version 1 entfällt; installiert wird per `/install`.
