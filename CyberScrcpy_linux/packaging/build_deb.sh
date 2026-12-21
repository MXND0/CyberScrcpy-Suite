#!/usr/bin/env bash
set -euo pipefail
VERSION="${1:-1.0.1}"
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
REPO_ROOT="$(cd "$ROOT_DIR/.." && pwd)"
OUT_DIR="${2:-$REPO_ROOT/dist}"
mkdir -p "$OUT_DIR"

PKG_DIR="$ROOT_DIR/build/deb_cyberscrcpy_${VERSION}_all"
rm -rf "$PKG_DIR"
mkdir -p "$PKG_DIR/DEBIAN" \
         "$PKG_DIR/usr/share/cyberscrcpy" \
         "$PKG_DIR/usr/bin" \
         "$PKG_DIR/usr/share/applications" \
         "$PKG_DIR/usr/share/icons/hicolor/256x256/apps"

cat > "$PKG_DIR/DEBIAN/control" <<EOF
Package: cyberscrcpy
Version: $VERSION
Section: utils
Priority: optional
Architecture: all
Depends: python3 (>= 3.8), python3-tk
Recommends: scrcpy, adb
Maintainer: MXND0 <https://github.com/MXND0/CyberScrcpy-Suite>
Description: Cyberpunk Control Deck for scrcpy (USB & Wi-Fi)
 Lightweight zero-dependency Python/Tkinter GUI for scrcpy with 7 presets,
 multi-device support, Wi-Fi QR pairing, dynamic encoder scanning, instant
 ES/EN language switching, and CyberLink Android companion server.
EOF

cp -r "$ROOT_DIR/cyberscrcpy" "$ROOT_DIR/main.py" "$ROOT_DIR/run.sh" "$PKG_DIR/usr/share/cyberscrcpy/"
chmod +x "$PKG_DIR/usr/share/cyberscrcpy/main.py" "$PKG_DIR/usr/share/cyberscrcpy/run.sh"
if [ -f "$REPO_ROOT/assets/logo.png" ]; then
    cp "$REPO_ROOT/assets/logo.png" "$PKG_DIR/usr/share/icons/hicolor/256x256/apps/cyberscrcpy.png"
fi
cp "$ROOT_DIR/packaging/cyberscrcpy.desktop" "$PKG_DIR/usr/share/applications/cyberscrcpy.desktop"

cat > "$PKG_DIR/usr/bin/cyberscrcpy" <<'EOF'
#!/usr/bin/env bash
exec python3 /usr/share/cyberscrcpy/main.py "$@"
EOF
chmod +x "$PKG_DIR/usr/bin/cyberscrcpy"

dpkg-deb --build --root-owner-group "$PKG_DIR" "$OUT_DIR/cyberscrcpy_${VERSION}_all.deb"
rm -rf "$PKG_DIR"
echo "CREATED: $OUT_DIR/cyberscrcpy_${VERSION}_all.deb"
