<p align="right">
  <strong>English</strong> &nbsp;|&nbsp; <a href="README.de.md">Deutsch</a>
</p>

# Port2FA v2 — Gatekeeper for Windows & Linux Servers

[![Project Overview](https://img.shields.io/badge/Project%20Overview-Live%20Demo-0284c7?style=for-the-badge&logo=githubpages&logoColor=white)](https://thomj73.github.io/Port2FA/)
[![GitHub Releases](https://img.shields.io/github/v/release/ThomJ73/Port2FA?style=for-the-badge&label=Downloads&color=7c3aed)](https://github.com/ThomJ73/Port2FA/releases)
[![Platforms](https://img.shields.io/badge/Platforms-Windows%20%7C%20Linux%20%7C%20macOS-0ea5e9?style=for-the-badge)](https://thomj73.github.io/Port2FA/)
[![Open Source](https://img.shields.io/badge/Open%20Source-Pay--what--you--want-10b981?style=for-the-badge)](LICENSE.txt)

> **Interactive Project Overview (Architecture, How It Works & Platforms):**
> **[thomj73.github.io/Port2FA](https://thomj73.github.io/Port2FA/)** *(EN & DE)* &nbsp;&bull;&nbsp; **[LinkedIn Carousel (PDF)](docs/Port2FA-LinkedIn-Carousel-EN.pdf)**

**Port2FA** is a lightweight **Single-Packet Authorization (SPA) gatekeeper** for on-premises servers. It keeps sensitive ports (RDP, HTTPS/Web, databases, B2B endpoints, …) **closed in the firewall by default**. Only clients that authenticate with a single encrypted **62-byte UDP packet** ("knock") have their current public IP automatically allowlisted.

It acts as an independent **second factor *before* the actual login** (RDP password, web login, API key) — leaving exposed ports invisible to port scanners and brute-force bots.

---

## Architecture & User Interfaces

![Port2FA Architecture Diagram](docs/images/port2fa-architektur2-en.svg)

**How it works (remote / home-office RDP example):**
On the company network router (`62.10.17.62 / company-x.com`), both the **2FA service port (60000)** and the **protected target port (e.g., RDP 3389)** are forwarded to the Windows server.
When the Port2FA client authenticates over port `60000`, the service automatically adds the **client router's public IP** (`203.1.113.5`) to the Windows Firewall rule for `managed Port 3389` — only then can `mstsc` connect over **RDP**. All other IPs remain completely blocked.

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/manager-gui.png" alt="Port2FA Server Manager GUI" width="100%">
      <br><strong>Port2FA Server Manager (Windows)</strong><br>
      <sub>Authorize devices and locations for selected ports, check firewall health, and generate one-time <code>.p2fa</code> key files — no service restart required.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/client-gui.png" alt="Port2FA Client GUI" width="100%">
      <br><strong>Port2FA Client (Windows &amp; macOS)</strong><br>
      <sub>Manage any number of servers, import generated <code>.p2fa</code> keys, and keep access unlocked automatically in the background.</sub>
    </td>
  </tr>
</table>

---

## How It Works — 4 Steps

1. **Ports stay closed:** The service locks down protected ports (e.g., RDP 3389 or HTTPS 443) via dedicated firewall rules (`!Port2FA_*` on Windows, `nftables` on Linux).
2. **Authenticated knock:** The client sends a single 62-byte UDP packet containing lease ID, timestamp, nonce, and **HMAC-SHA256**. Invalid packets are silently dropped.
3. **IP allowlisting & key rotation:** The server unlocks the client's current IP, immediately revokes the previous IP, and returns a fresh encrypted 32-byte secret.
4. **Valid until IP changes:** No artificial timeout — access stays open until the client IP changes. The client re-knocks automatically on startup, network change, or on a schedule.

---

## Security & Technical Highlights

| Area | Highlights |
|---|---|
| **Stealth & Replay Protection** | Silent drop of invalid packets (no port-scan echo), nonce cache, ±120 s time window, per-source-IP rate limiting. Protocol spec: [docs/PROTOCOL.md](docs/PROTOCOL.md). |
| **Fail-Safe Key Rotation** | 32-byte secrets from `RandomNumberGenerator`, stored with DPAPI (Windows) or Keychain (macOS). If a reply is lost in transit, the old key stays valid until confirmed. |
| **Named Gates & B2B Support** | Multiple independent gates (TCP/UDP, single ports or ranges like `8000-8100`), each with its own firewall rule — e.g., separate gates for admin RDP and B2B partners on port 443. |
| **NAT & IPv6 Ready** | All devices behind the same NAT IP are unlocked together; IPv6 clients are allowlisted as `/64`. |
| **Firewall Cross-Check** | Audits active Windows Firewall profiles and warns about conflicting third-party rules that leave protected gate ports open to everyone. |
| **Installers & Localization** | Ready-to-use WiX v5 MSIs (`Port2FAServer.msi`, `Port2FAClient.msi`), Linux `.deb` / `tar.gz` + `systemd`, and 5 UI languages (**EN · DE · FR · ES · IT**). |
| **Automated Test Suite** | 104 automated unit & integration tests (crypto vectors, replay, flood, firewall failure, concurrency), WinForms checks, E2E tests, and CI/CD via GitHub Actions. |

---

## Supported Platforms

*Shared wire protocol across all platforms: **UDP + HMAC-SHA256***

| Role | Platform | Stack & Packaging |
|---|---|---|
| **Server** | **Windows (Server & PC)** | C# / .NET 4.8 · Windows Service · Manager & Tray GUI · Windows Firewall · WiX v5 MSI · EN/DE/FR/ES/IT |
| **Server** | **Linux Server (CLI)** | Python 3 · `nftables` · `systemd` (`port2fad` + `port2fa-ctl`) · `.deb` & `tar.gz` · see [linux/README.md](linux/README.md) |
| **Client** | **Windows Client** | C# / .NET 4.8 · GUI with Tray & CLI (`/knock`) · WiX v5 MSI · EN/DE/FR/ES/IT |
| **Client** | **macOS Client** | Swift / AppKit GUI · Keychain · Menu-Bar Tray · EN/DE/FR/ES/IT *(source ready, Xcode build pending)* |
| **Client** | **Linux / B2B Client** | Python 3 CLI (standard library only) · ideal for Cron / `systemd` & B2B servers |

---

## Repository Structure

| Path | Description |
|---|---|
| `Windows\Port2FA.Core` | Protocol, configuration, crypto, i18n, and Windows Firewall control (shared library) |
| `Windows\Port2FA.Service` | Windows service `Port2FAService` (UDP listener & firewall automation) |
| `Windows\Port2FA.Manager` | Server administration GUI (leases, gates, live status & firewall check) |
| `Windows\Port2FA.ServerTray` | Windows Server system tray status monitor (`Port2FATray.exe`) |
| `Windows\Port2FA.Client` | Windows client (GUI with tray icon & headless CLI `/knock`) |
| `Windows\Port2FA.Tests` | Automated unit & integration test suite |
| `Windows\Setup` | WiX v5 MSI installer projects (`Port2FAServer.msi` & `Port2FAClient.msi`) |
| `linux\` | Linux server daemon (`port2fad`), CLI (`port2fa-ctl`), `nftables`, `systemd`, `.deb` packaging & tests |
| `mac\Port2FA\Port2FAClient` | macOS client (Swift / AppKit, **not yet built in Xcode**) |
| `tools\port2fa_client.py` | Reference client for Linux / B2B servers (Python 3 stdlib only) |
| `docs\` | GitHub Pages showcase (EN/DE), LinkedIn carousels, diagrams & [PROTOCOL.md](docs/PROTOCOL.md) |
| `_legacy_v1` | Legacy version 1 (reference only — do not use) |

---

## Quick Start — Server Installation

### Windows Server
1. Download **`Port2FAServer.msi`** from [GitHub Releases](https://github.com/ThomJ73/Port2FA/releases) (or build locally via `.\tools\build.ps1`).
2. Run `Port2FAServer.msi` on the server (installs `Port2FAService`, Manager, Server Tray, and Start Menu shortcuts). Alternatively, run portable as Administrator: `Port2FAService.exe /install`.
3. **Important — disable existing wide-open rules:** Windows ships with default inbound rules (e.g., *Remote Desktop*) that open the port to everyone. Disable them so Port2FA actually protects the port:
   ```powershell
   Disable-NetFirewallRule -DisplayGroup "Remote Desktop"     # German Windows: "Remotedesktop"
   ```
   The Manager (*Status & Check → Check Firewall*) and service startup automatically warn about any conflicting rules.
4. Launch `Port2FAManager.exe` as Administrator:
   - **Gates & Server** tab: configure the UDP knock port (default `3390`), enter the **Server hostname/IP for clients**, and review/add gates (`RDP` / TCP `3389` is preconfigured).
   - **Accesses** tab: click **New Access** to generate a one-time `p2fa2://…` link or `.p2fa` file containing the secret, and share it via a secure channel.
5. Forward the UDP knock port (and your protected target port) on your router / edge firewall to the server. The service manages its Windows Firewall rules automatically (`!Port2FA_Service`, `!Port2FA_<Gate>`).

Changes in the Manager take effect within ~2 seconds — no service restart required. When the service stops, firewall rules stay intact (fail-closed). Run `Port2FAService.exe /removerules` to remove all Port2FA rules. Configuration lives in `C:\ProgramData\Port2FA\` (restricted to `SYSTEM` and `Administrators`, secrets encrypted via DPAPI).

### Linux Server
See [linux/README.md](linux/README.md) for `.deb` installation, `nftables` integration, `port2fad`, and `port2fa-ctl`.

---

## Clients

- **Windows:** Install `Port2FAClient.msi` (or run `Port2FAClient.exe`), import the `.p2fa` file or `p2fa2://…` link, and enable *Auto unlock* / *Start with Windows*. Headless CLI (e.g., scheduled task on a B2B server): `Port2FAClient.exe /knock` (exit code `0` = unlocked).
- **macOS:** Open `mac/Port2FA/Port2FAClient` in Xcode, build, and import the link/file.
- **Linux / B2B Server:** Run via cron every 5 minutes:
  ```bash
  python3 port2fa_client.py knock "p2fa2://…" --state ~/.p2fa-state.json
  ```
  *(The state file stores the rotating secret with `0600` permissions.)*

### Example: Securing a B2B HTTPS Endpoint
1. Create gate `Web`: TCP port `443`, *Always allowed* left **empty**.
2. Create one access (lease) per partner assigned to gate `Web` and deliver the key securely.
3. The partner runs the Windows Client or `port2fa_client.py` via cron on their outbound server; IP changes are handled automatically.
4. Revoke access anytime in the Manager via **Revoke Access** (blocks the IP immediately) or by disabling/deleting the lease.

---

## Building & Testing

```powershell
.\tools\build.ps1                    # Build C# solution + WiX v5 MSIs, run tests, generate dist\
.\tools\test-all.ps1                 # Full test suite (unit/integration, WinForms check, E2E, macOS vectors)
.\tools\e2e-test.ps1                 # Dry-run Windows service against the Python reference client
python .\tools\mac_vector_check.py   # Verify Swift protocol implementation against crypto test vectors
```

---

## Known Limitations

- **Source IP is not signed** (clients behind NAT do not know their public IP). An on-path attacker who intercepts and races a packet ahead of the client could briefly unlock their own IP until the real client knocks again; the attacker cannot decrypt the rotated secret.
- **Shared NAT IP:** Devices sharing the same public IP are allowlisted together (by design).
- **Not a login replacement:** Port2FA is a pre-authentication second factor — continue using NLA and strong passwords/keys on protected services.
- **macOS build status:** The Swift macOS client is implemented and vector-tested, but has not yet been compiled/tested in Xcode on macOS.

---

## License, Disclaimer & Pay-what-you-want

> **Disclaimer:** This software is provided "as is", without warranty of any kind. You bear full responsibility and risk for installation, firewall configuration, potential lockouts, security, or damages. Full license text: [LICENSE.txt](LICENSE.txt).

**Open Source & Pay-what-you-want:** Port2FA is free to use, modify, and extend. If it helps secure your server — especially in a business environment — consider supporting my work (for example, around **$100 per secured server**):

[![PayPal](https://img.shields.io/badge/PayPal-paypal.me%2Fthomj73-00457C?style=for-the-badge&logo=paypal&logoColor=white)](https://paypal.me/thomj73)
[![GitHub Sponsors](https://img.shields.io/badge/GitHub%20Sponsors-ThomJ73-ea4aaa?style=for-the-badge&logo=githubsponsors&logoColor=white)](https://github.com/sponsors/ThomJ73)
