#!/usr/bin/env bash
# Universal Linux installer for Port2FA v2 Server (Python 3 + nftables + systemd)
set -euo pipefail

if [[ "${EUID}" -ne 0 ]]; then
  echo "Please run as root (e.g. sudo ./install.sh)" >&2
  exit 1
fi

command -v python3 >/dev/null 2>&1 || { echo "Error: python3 is required." >&2; exit 1; }
if ! command -v nft >/dev/null 2>&1; then
  echo "Warning: 'nft' (nftables) not found in PATH. Install nftables before enabling gates." >&2
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SRC_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"
INSTALL_DIR="/opt/port2fa"
CONFIG_DIR="/etc/port2fa"

echo "Installing Port2FA v2 Linux Server to ${INSTALL_DIR}..."
install -d -m 0755 "${INSTALL_DIR}/port2fa_server" "${INSTALL_DIR}/bin"
cp -f "${SRC_ROOT}"/port2fa_server/*.py "${INSTALL_DIR}/port2fa_server/"
install -m 0755 "${SRC_ROOT}/bin/port2fad" "${INSTALL_DIR}/bin/port2fad"
install -m 0755 "${SRC_ROOT}/bin/port2fa-ctl" "${INSTALL_DIR}/bin/port2fa-ctl"

ln -sf "${INSTALL_DIR}/bin/port2fad" /usr/local/bin/port2fad
ln -sf "${INSTALL_DIR}/bin/port2fa-ctl" /usr/local/bin/port2fa-ctl

install -d -m 0700 "${CONFIG_DIR}"
if [[ ! -f "${CONFIG_DIR}/config.json" ]]; then
  /usr/local/bin/port2fa-ctl init --port 3390 --config "${CONFIG_DIR}/config.json"
fi

if command -v systemctl >/dev/null 2>&1; then
  install -m 0644 "${SCRIPT_DIR}/port2fad.service" /etc/systemd/system/port2fad.service
  systemctl daemon-reload
  systemctl enable port2fad.service
  echo ""
  echo "Installed! Next steps:"
  echo "  1. Configure public host & port:  sudo port2fa-ctl config --host firma-x.ch --port 60000"
  echo "  2. Add a protected gate:          sudo port2fa-ctl gate add ssh --protocol tcp --ports 22"
  echo "  3. Add a client lease:            sudo port2fa-ctl lease add 'Admin' --gates ssh --out admin.p2fa"
  echo "  4. Start the service:             sudo systemctl start port2fad"
  echo "  5. Check status:                  sudo systemctl status port2fad && sudo port2fa-ctl status"
else
  echo "Installed binaries to /usr/local/bin/port2fad and /usr/local/bin/port2fa-ctl (systemd not detected)."
fi
