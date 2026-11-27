#!/usr/bin/env bash
# Build port2fa-server_<version>_all.deb and port2fa-linux-server_<version>.tar.gz
# Requires: dpkg-deb, tar (standard on Ubuntu/Debian & GitHub Actions ubuntu-latest)
set -euo pipefail

VERSION="${1:-2.0.0}"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LINUX_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"
REPO_ROOT="$(cd "${LINUX_DIR}/.." && pwd)"
OUT_DIR="${REPO_ROOT}/dist"
STAGE="$(mktemp -d)"
trap 'rm -rf "${STAGE}"' EXIT

mkdir -p "${OUT_DIR}"

# ---- 1. Build Debian package (.deb) ----
PKG="${STAGE}/deb"
mkdir -p "${PKG}/DEBIAN" \
         "${PKG}/opt/port2fa/port2fa_server" \
         "${PKG}/opt/port2fa/bin" \
         "${PKG}/usr/local/bin" \
         "${PKG}/lib/systemd/system"

cp -f "${LINUX_DIR}"/port2fa_server/*.py "${PKG}/opt/port2fa/port2fa_server/"
install -m 0755 "${LINUX_DIR}/bin/port2fad" "${PKG}/opt/port2fa/bin/port2fad"
install -m 0755 "${LINUX_DIR}/bin/port2fa-ctl" "${PKG}/opt/port2fa/bin/port2fa-ctl"
ln -s /opt/port2fa/bin/port2fad "${PKG}/usr/local/bin/port2fad"
ln -s /opt/port2fa/bin/port2fa-ctl "${PKG}/usr/local/bin/port2fa-ctl"
install -m 0644 "${SCRIPT_DIR}/port2fad.service" "${PKG}/lib/systemd/system/port2fad.service"

cat > "${PKG}/DEBIAN/control" <<EOF
Package: port2fa-server
Version: ${VERSION}
Section: net
Priority: optional
Architecture: all
Depends: python3 (>= 3.8), nftables
Maintainer: Thomas Jaisli <https://github.com/ThomJ73/Port2FA>
Description: Port2FA v2 Single-Packet Authorization Server for Linux
 Lightweight UDP knock gatekeeper that dynamically whitelists authorized
 client router IPs in nftables using HMAC-SHA256 key-chain rotation.
EOF

cat > "${PKG}/DEBIAN/postinst" <<'EOF'
#!/bin/sh
set -e
install -d -m 0700 /etc/port2fa
if [ ! -f /etc/port2fa/config.json ]; then
  /usr/local/bin/port2fa-ctl init --port 3390 --config /etc/port2fa/config.json >/dev/null
fi
if command -v systemctl >/dev/null 2>&1; then
  systemctl daemon-reload || true
  systemctl enable port2fad.service || true
fi
EOF
chmod 0755 "${PKG}/DEBIAN/postinst"

cat > "${PKG}/DEBIAN/prerm" <<'EOF'
#!/bin/sh
set -e
if command -v systemctl >/dev/null 2>&1; then
  systemctl stop port2fad.service || true
  systemctl disable port2fad.service || true
fi
if command -v nft >/dev/null 2>&1; then
  nft delete table inet port2fa 2>/dev/null || true
fi
EOF
chmod 0755 "${PKG}/DEBIAN/prerm"

DEB_FILE="${OUT_DIR}/port2fa-server_${VERSION}_all.deb"
dpkg-deb --build --root-owner-group "${PKG}" "${DEB_FILE}"
echo "Built ${DEB_FILE}"

# ---- 2. Build universal tar.gz (Server + CLI Client + install.sh) ----
TAR_STAGE="${STAGE}/port2fa-linux-${VERSION}"
mkdir -p "${TAR_STAGE}/port2fa_server" "${TAR_STAGE}/bin" "${TAR_STAGE}/packaging"
cp -f "${LINUX_DIR}"/port2fa_server/*.py "${TAR_STAGE}/port2fa_server/"
install -m 0755 "${LINUX_DIR}/bin/port2fad" "${TAR_STAGE}/bin/port2fad"
install -m 0755 "${LINUX_DIR}/bin/port2fa-ctl" "${TAR_STAGE}/bin/port2fa-ctl"
install -m 0755 "${REPO_ROOT}/tools/port2fa_client.py" "${TAR_STAGE}/bin/port2fa_client.py"
install -m 0644 "${SCRIPT_DIR}/port2fad.service" "${TAR_STAGE}/packaging/port2fad.service"
install -m 0755 "${SCRIPT_DIR}/install.sh" "${TAR_STAGE}/packaging/install.sh"
install -m 0755 "${SCRIPT_DIR}/uninstall.sh" "${TAR_STAGE}/packaging/uninstall.sh"
cp -f "${LINUX_DIR}/README.md" "${TAR_STAGE}/README.md"
cp -f "${REPO_ROOT}/LICENSE.txt" "${TAR_STAGE}/LICENSE.txt"

TAR_FILE="${OUT_DIR}/port2fa-linux-${VERSION}.tar.gz"
tar -C "${STAGE}" -czf "${TAR_FILE}" "port2fa-linux-${VERSION}"
echo "Built ${TAR_FILE}"
