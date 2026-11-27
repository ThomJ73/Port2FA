#!/usr/bin/env bash
# Uninstaller for Port2FA v2 Linux Server
set -euo pipefail

if [[ "${EUID}" -ne 0 ]]; then
  echo "Please run as root (e.g. sudo ./uninstall.sh [--purge])" >&2
  exit 1
fi

PURGE=0
if [[ "${1:-}" == "--purge" ]]; then
  PURGE=1
fi

if command -v systemctl >/dev/null 2>&1; then
  systemctl stop port2fad.service 2>/dev/null || true
  systemctl disable port2fad.service 2>/dev/null || true
  rm -f /etc/systemd/system/port2fad.service
  systemctl daemon-reload
fi

if command -v nft >/dev/null 2>&1; then
  nft delete table inet port2fa 2>/dev/null || true
fi

rm -f /usr/local/bin/port2fad /usr/local/bin/port2fa-ctl
rm -rf /opt/port2fa

if [[ "${PURGE}" -eq 1 ]]; then
  rm -rf /etc/port2fa
  echo "Port2FA Linux Server and /etc/port2fa purged."
else
  echo "Port2FA Linux Server removed. Config kept at /etc/port2fa (use --purge to delete)."
fi
