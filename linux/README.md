# Port2FA v2 – Linux Server & CLI (Python 3)

Schlanker Single-Packet-Authorization-Torwächter für Linux-Server – 100 % kompatibel zum [Port2FA v2 Protokoll](../docs/PROTOCOL.md) und zu allen Clients (Windows-GUI, macOS-App, Python-CLI).

- **Keine externen Python-Abhängigkeiten** (reine Python-3-Standardbibliothek)
- **Atomare Firewall-Steuerung über `nftables`** (eigene Tabelle `inet port2fa`, kein Eingriff in bestehende Regeln)
- **IPv4 & IPv6 (`/64`-Präfixe)**, Replay-Schutz, Ratenbegrenzung und automatische Schlüsselrotation
- **Live-Reload (~2 s)** nach Änderungen per `port2fa-ctl` ohne Dienst-Neustart

## Installation

### Option 1: Debian / Ubuntu (`.deb`-Paket)
```bash
sudo apt install ./port2fa-server_2.0.0_all.deb
```

### Option 2: Universelles Installationsskript (alle Linux-Distros)
```bash
tar -xzf port2fa-linux-2.0.0.tar.gz
cd port2fa-linux-2.0.0
sudo ./packaging/install.sh
```

## Schnellstart

```bash
# 1. Öffentlichen Hostnamen / Service-Port setzen
sudo port2fa-ctl config --host firma-x.ch --port 60000

# 2. Geschützte Ports (Gates) definieren
sudo port2fa-ctl gate add ssh --protocol tcp --ports 22
sudo port2fa-ctl gate add web --protocol tcp --ports 80,443

# 3. Client-Zugang (Lease) anlegen & .p2fa-Schlüsseldatei erzeugen
sudo port2fa-ctl lease add "Homeoffice Max" --gates ssh,web --out max.p2fa

# 4. Dienst starten & Status prüfen
sudo systemctl start port2fad
sudo port2fa-ctl status
sudo port2fa-ctl gate list
sudo port2fa-ctl lease list
```

> **Wichtig bei Remote-SSH-Servern:** Vor dem Aktivieren eines SSH-Gates (`22`) sicherstellen, dass der UDP-Service-Port (z. B. `60000`) am vorgelagerten Router/Cloud-Firewall offen ist und der erste Client-Knock getestet wurde – oder eine Konsolen-Session offen halten!

## Nützliche CLI-Befehle

```bash
sudo port2fa-ctl firewall show       # Generiertes nftables-Skript anzeigen
sudo port2fa-ctl lease disable 1     # Zugang sofort sperren
sudo port2fa-ctl lease rekey 1 --out max_neu.p2fa
sudo port2fa-ctl lease remove 1
```

## Deinstallation

```bash
# Bei .deb-Installation:
sudo apt remove port2fa-server

# Bei install.sh-Installation:
sudo ./packaging/uninstall.sh          # behält /etc/port2fa
sudo ./packaging/uninstall.sh --purge  # entfernt auch /etc/port2fa
```
