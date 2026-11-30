<p align="right">
  <a href="README.md">English</a> &nbsp;|&nbsp; <strong>Deutsch</strong>
</p>

# Port2FA v2 – Torwächter für Windows- & Linux-Server

[![Projektvorstellung](https://img.shields.io/badge/Projektvorstellung-Live%20ansehen-0284c7?style=for-the-badge&logo=githubpages&logoColor=white)](https://thomj73.github.io/Port2FA/de.html)
[![GitHub Releases](https://img.shields.io/github/v/release/ThomJ73/Port2FA?style=for-the-badge&label=Downloads&color=7c3aed)](https://github.com/ThomJ73/Port2FA/releases)
[![Plattformen](https://img.shields.io/badge/Plattformen-Windows%20%7C%20Linux%20%7C%20macOS-0ea5e9?style=for-the-badge)](https://thomj73.github.io/Port2FA/de.html)
[![Open Source](https://img.shields.io/badge/Open%20Source-Pay--what--you--want-10b981?style=for-the-badge)](LICENSE.txt)

> **Interaktive Projektvorstellung (Architektur, Funktionsprinzip & Plattformen):**
> **[thomj73.github.io/Port2FA/de.html](https://thomj73.github.io/Port2FA/de.html)** *(DE & EN)* &nbsp;&bull;&nbsp; **[LinkedIn-Karussell (PDF)](docs/Port2FA-LinkedIn-Carousel.pdf)**

**Port2FA** ist ein schlanker **Torwächter-Service (Single-Packet Authorization)** für On-Premises-Server. Sensible Ports (RDP, HTTPS/Web, Datenbanken, B2B-Schnittstellen …) bleiben **standardmäßig per Firewall geschlossen**. Erst wenn sich ein autorisierter Client mit einem einzigen verschlüsselten **62-Byte-UDP-Paket** anmeldet („Anklopfen“), wird seine aktuelle öffentliche IP automatisch freigeschaltet.

Das bildet einen eigenständigen **zweiten Faktor *vor* dem eigentlichen Login** (RDP-Passwort, Web-Login, API-Key) – geschützte Ports bleiben für Port-Scans und Brute-Force-Bots unsichtbar.

---

## Architektur & Oberflächen

![Port2FA Architekturdiagramm](docs/images/port2fa-architektur2.svg)

**So funktioniert es (Beispiel Terminalserver im Homeoffice):**
Am Firmennetz-Router (`62.10.17.62 / firma-x.ch`) sind der **2FA-Service-Port (60000)** sowie der **geschützte Ziel-Port (z. B. RDP 3389)** an das Windows-System weitergeleitet.
Meldet sich der Port2FA-Client über Port `60000` an, trägt der Service die **öffentliche IP des Client-Routers** (`203.1.113.5`) automatisch in die Windows-Firewall für den `managed Port 3389` ein – erst dadurch kann sich `mstsc` über **RDP** verbinden. Alle anderen IPs bleiben komplett ausgesperrt.

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/manager-gui.png" alt="Port2FA Server Manager GUI" width="100%">
      <br><strong>Port2FA Server Manager (Windows)</strong><br>
      <sub>Geräte und Standorte für ausgewählte Ports erlauben, Firewall prüfen und einmalige <code>.p2fa</code>-Schlüsseldateien erzeugen – ganz ohne Neustart.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/client-gui.png" alt="Port2FA Client GUI" width="100%">
      <br><strong>Port2FA Client (Windows &amp; macOS)</strong><br>
      <sub>Beliebige Server verwalten, generierte <code>.p2fa</code>-Schlüssel importieren und vollautomatisch im Hintergrund freischalten lassen.</sub>
    </td>
  </tr>
</table>

---

## Funktionsprinzip – 4 Schritte

1. **Ports bleiben dicht:** Der Dienst hält geschützte Ports (z. B. RDP 3389 oder HTTPS 443) über eigene Firewall-Regeln geschlossen (`!Port2FA_*` unter Windows, `nftables` unter Linux).
2. **Authentifiziertes Klopfen:** Der Client sendet ein einzelnes 62-Byte-UDP-Paket mit Lease-ID, Zeitstempel, Nonce und **HMAC-SHA256**. Ungültiges wird still verworfen.
3. **IP-Freischaltung & Key-Rotation:** Der Server schaltet die aktuelle Client-IP frei, sperrt sofort die alte IP und liefert ein neues verschlüsseltes 32-Byte-Geheimnis zurück.
4. **Gültig bis IP-Wechsel:** Kein künstlicher Ablauf – die Freischaltung gilt, bis sich die IP ändert. Der Client klopft bei Start, Netzwerkwechsel oder im Intervall automatisch nach.

---

## Sicherheits- & Technik-Highlights

| Bereich | Highlights |
|---|---|
| **Unsichtbar & Replay-sicher** | Stilles Verwerfen ungültiger Pakete (kein Port-Scan-Echo), Nonce-Speicher, ±120 s Zeitfenster und Ratenbegrenzung pro Quell-IP. Protokolldetails: [docs/PROTOCOL.md](docs/PROTOCOL.md). |
| **Ausfallsichere Schlüsselrotation** | 32-Byte-Geheimnisse aus `RandomNumberGenerator`, geschützt per DPAPI (Windows) bzw. Keychain (macOS). Geht eine Antwort verloren, bleibt der alte Schlüssel bis zur Bestätigung gültig. |
| **Benannte Gates & B2B** | Mehrere unabhängige Gates (TCP/UDP, Einzelports oder Bereiche wie `8000-8100`) mit eigener Firewall-Regel – z. B. getrennt für Admin-RDP und B2B-Partner auf Port 443. |
| **NAT- & IPv6-fähig** | Alle Geräte hinter derselben öffentlichen NAT-IP sind gemeinsam freigeschaltet; IPv6-Clients werden als `/64` freigeschaltet. |
| **Firewall-Gegenprüfung** | Prüft aktive Windows-Firewall-Profile und warnt vor fremden Regeln, die geschützte Gate-Ports für alle Adressen offen halten. |
| **Installer & 5 Sprachen** | Fertige WiX-v5-MSIs (`Port2FAServer.msi`, `Port2FAClient.msi`), Linux `.deb` / `tar.gz` + `systemd` sowie 5 UI-Sprachen (**EN · DE · FR · ES · IT**). |
| **Automatisiert getestet** | 104 automatisierte Unit- & Integrationstests (Krypto-Vektoren, Replay, Flut, Firewall-Ausfall, Parallelität), WinForms-Checks, E2E-Tests und CI/CD über GitHub Actions. |

---

## Unterstützte Plattformen

*Gemeinsames Protokoll über alle Plattformen: **UDP + HMAC-SHA256***

| Rolle | Plattform | Stack & Paketierung |
|---|---|---|
| **Server** | **Windows (Server & PC)** | C# / .NET 4.8 · Windows-Dienst · Manager- & Tray-GUI · Windows-Firewall · WiX v5 MSI · EN/DE/FR/ES/IT |
| **Server** | **Linux Server (CLI)** | Python 3 · `nftables` · `systemd` (`port2fad` + `port2fa-ctl`) · `.deb` & `tar.gz` · siehe [linux/README.md](linux/README.md) |
| **Client** | **Windows Client** | C# / .NET 4.8 · GUI mit Tray & CLI (`/knock`) · WiX v5 MSI · EN/DE/FR/ES/IT |
| **Client** | **macOS Client** | Swift / AppKit GUI · Keychain · Menu-Bar Tray · EN/DE/FR/ES/IT *(Quellcode fertig, Xcode-Build ausstehend)* |
| **Client** | **Linux / B2B Client** | Python 3 CLI (nur Standardbibliothek) · ideal für Cron / `systemd` & B2B-Server |

---

## Repository-Aufbau

| Pfad | Inhalt |
|---|---|
| `Windows\Port2FA.Core` | Protokoll, Konfiguration, Krypto, i18n und Firewall-Steuerung (Bibliothek) |
| `Windows\Port2FA.Service` | Windows-Dienst `Port2FAService` (UDP-Listener & Firewall-Automatisierung) |
| `Windows\Port2FA.Manager` | Server-Verwaltungs-GUI (Zugänge, Gates, Live-Status & Firewall-Prüfung) |
| `Windows\Port2FA.ServerTray` | Windows-Server-Tray-Statusanzeige (`Port2FATray.exe`) |
| `Windows\Port2FA.Client` | Windows-Client (GUI mit Tray-Symbol und CLI `/knock`) |
| `Windows\Port2FA.Tests` | Automatisierte Unit- & Integrationstests |
| `Windows\Setup` | WiX-v5-MSI-Installer-Projekte (`Port2FAServer.msi` & `Port2FAClient.msi`) |
| `linux\` | Linux-Server-Daemon (`port2fad`), CLI (`port2fa-ctl`), `nftables`, `systemd`, `.deb`-Paketierung & Tests |
| `mac\Port2FA\Port2FAClient` | macOS-Client (Swift / AppKit, **noch nicht in Xcode gebaut**) |
| `tools\port2fa_client.py` | Referenzclient für Linux-/B2B-Server (nur Python-3-Standardbibliothek) |
| `docs\` | GitHub-Pages-Vorstellung (EN/DE), LinkedIn-Karussells, Diagramme & [PROTOCOL.md](docs/PROTOCOL.md) |
| `_legacy_v1` | Alte Version 1 (nur zur Referenz, nicht mehr verwenden) |

---

## Schnellstart – Server-Installation

### Windows Server
1. **`Port2FAServer.msi`** unter [GitHub Releases](https://github.com/ThomJ73/Port2FA/releases) herunterladen (oder lokal per `.\tools\build.ps1` bauen).
2. `Port2FAServer.msi` auf dem Server ausführen (installiert `Port2FAService`, Manager, Server-Tray und Startmenü-Einträge). Alternativ portabel als Administrator: `Port2FAService.exe /install`.
3. **Wichtig – bestehende offene Regeln schließen:** Windows bringt eigene Eingangsregeln mit (z. B. *Remotedesktop*), die den Port für alle öffnen. Diese abschalten, sonst schützt Port2FA nichts:
   ```powershell
   Disable-NetFirewallRule -DisplayGroup "Remotedesktop"      # englisches Windows: "Remote Desktop"
   ```
   Der Manager (*Status & Prüfung → Firewall prüfen*) und der Dienst-Start warnen automatisch vor solchen Regeln.
4. `Port2FAManager.exe` als Administrator starten:
   - Tab **Gates & Server:** Klopf-Port (UDP, Standard `3390`) und **Servername/IP für Clients** eintragen, Gates prüfen/anlegen (`RDP` / TCP `3389` ist bereits vorhanden).
   - Tab **Zugänge:** Über **Neuer Zugang** einen einmaligen Link `p2fa2://…` bzw. eine `.p2fa`-Datei erzeugen und über einen sicheren Kanal weitergeben.
5. Auf dem Router / der Edge-Firewall den UDP-Klopf-Port (und den geschützten Ziel-Port) zum Server weiterleiten. Der Dienst legt seine Firewall-Regeln selbst an (`!Port2FA_Service`, `!Port2FA_<Gate>`).

Änderungen im Manager übernimmt der Dienst nach ca. 2 Sekunden – ein Neustart ist nie nötig. Beim Beenden des Dienstes bleiben die Regeln bestehen (geschlossen = sicher). `Port2FAService.exe /removerules` löscht alle Port2FA-Regeln. Die Konfiguration liegt in `C:\ProgramData\Port2FA\` (nur `SYSTEM` und `Administratoren`, Geheimnisse zusätzlich per DPAPI geschützt).

### Linux Server
Details zu `.deb`-Installation, `nftables`, `port2fad` und `port2fa-ctl` stehen in [linux/README.md](linux/README.md).

---

## Clients

- **Windows:** `Port2FAClient.msi` installieren (oder `Port2FAClient.exe` starten), `.p2fa`-Datei bzw. Link importieren, optional *Automatisch freischalten* und *Mit Windows starten* aktivieren. Ohne GUI (z. B. geplante Aufgabe auf einem B2B-Server): `Port2FAClient.exe /knock` (Exitcode `0` = freigeschaltet).
- **macOS:** Projekt `mac/Port2FA/Port2FAClient` in Xcode öffnen, bauen und Link/Datei importieren.
- **Linux / B2B-Server:** Per Cron alle 5 Minuten ausführen:
  ```bash
  python3 port2fa_client.py knock "p2fa2://…" --state ~/.p2fa-state.json
  ```
  *(Die Statusdatei speichert das rotierende Geheimnis mit Rechten `0600`.)*

### Beispiel: B2B-Web-Zugang (HTTPS) absichern
1. Gate `Web` anlegen: TCP Port `443`, *Immer erlaubt* **leer** lassen.
2. Pro Partner einen Zugang mit Gate `Web` anlegen und den Schlüssel sicher übergeben.
3. Der Partner richtet den Windows-Client oder `port2fa_client.py` per Cron auf seinem ausgehenden Server ein – IP-Wechsel werden automatisch aktualisiert.
4. Zugang jederzeit im Manager über **Freischaltung entziehen** (sperrt die IP sofort) oder durch Deaktivieren/Löschen beenden.

---

## Bauen & Testen

```powershell
.\tools\build.ps1                    # C#-Solution + WiX-v5-MSIs bauen, Tests ausführen, dist\ erzeugen
.\tools\test-all.ps1                 # Alle Tests (Unit-/Integrationstests, WinForms-Check, E2E, macOS-Vektoren)
.\tools\e2e-test.ps1                 # Dienst im Trockenlauf gegen den Python-Referenzclient testen
python .\tools\mac_vector_check.py   # Swift-Protokollcode gegen die Krypto-Testvektoren prüfen
```

---

## Bekannte Grenzen

- **Quell-IP wird nicht mitsigniert** (Clients hinter NAT kennen ihre öffentliche IP nicht). Ein Angreifer auf dem Netzweg, der ein Paket abfängt und früher weitersendet, könnte kurz seine IP freischalten, bis der echte Client erneut klopft; das neue Geheimnis kann er nicht entschlüsseln.
- **Gemeinsame NAT-IP:** Alle Geräte hinter derselben öffentlichen IP sind gemeinsam freigeschaltet (gewollt).
- **Kein Ersatz für den Login:** Port2FA ist ein vorgeschalteter zweiter Faktor – für RDP weiterhin NLA und starke Passwörter verwenden.
- **macOS-Build:** Der Swift-Client ist implementiert und gegen Testvektoren geprüft, aber mangels Xcode noch nicht auf macOS gebaut/getestet.

---

## Lizenz, Haftungsausschluss & Pay-what-you-want

> **Haftungsausschluss:** Diese Software wird „wie besehen“ ohne jegliche Gewährleistung bereitgestellt. Die gesamte Verantwortung und das volle Risiko für Installation, Firewall-Konfiguration, mögliche Aussperrungen (Lockout), Sicherheit oder Schäden liegen ausschließlich beim Nutzer. Vollständiger Text: [LICENSE.txt](LICENSE.txt).

**Open Source & Pay-what-you-want:** Port2FA darf frei genutzt, angepasst und erweitert werden. Wenn dir die Software hilft – besonders im geschäftlichen Umfeld – freue ich mich sehr über eine Unterstützung (z. B. rund **100 $ pro gesichertem Server**):

[![PayPal](https://img.shields.io/badge/PayPal-paypal.me%2Fthomj73-00457C?style=for-the-badge&logo=paypal&logoColor=white)](https://paypal.me/thomj73)
[![GitHub Sponsors](https://img.shields.io/badge/GitHub%20Sponsors-ThomJ73-ea4aaa?style=for-the-badge&logo=githubsponsors&logoColor=white)](https://github.com/sponsors/ThomJ73)
