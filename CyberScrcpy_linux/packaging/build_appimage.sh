#!/usr/bin/env bash
set -euo pipefail
VERSION="${1:-1.0.1}"
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
REPO_ROOT="$(cd "$ROOT_DIR/.." && pwd)"
OUT_DIR="${2:-$REPO_ROOT/dist}"
mkdir -p "$OUT_DIR"

APPDIR="$ROOT_DIR/build/CyberScrcpy.AppDir"
rm -rf "$APPDIR"
mkdir -p "$APPDIR/usr/share/cyberscrcpy" "$APPDIR/usr/bin"
cp -r "$ROOT_DIR/cyberscrcpy" "$ROOT_DIR/main.py" "$ROOT_DIR/run.sh" "$APPDIR/usr/share/cyberscrcpy/"
chmod +x "$APPDIR/usr/share/cyberscrcpy/main.py" "$APPDIR/usr/share/cyberscrcpy/run.sh"
if [ -f "$REPO_ROOT/assets/logo.png" ]; then
    cp "$REPO_ROOT/assets/logo.png" "$APPDIR/cyberscrcpy.png"
    cp "$REPO_ROOT/assets/logo.png" "$APPDIR/.DirIcon"
fi
cp "$ROOT_DIR/packaging/cyberscrcpy.desktop" "$APPDIR/cyberscrcpy.desktop"

cat > "$APPDIR/AppRun" <<'EOF'
#!/usr/bin/env bash
HERE="$(dirname "$(readlink -f "$0")")"
exec python3 "$HERE/usr/share/cyberscrcpy/main.py" "$@"
EOF
chmod +x "$APPDIR/AppRun"

TOOL="$ROOT_DIR/build/appimagetool-x86_64.AppImage"
if ! command -v appimagetool >/dev/null 2>&1; then
    if [ ! -f "$TOOL" ]; then
        curl -fSL -o "$TOOL" "https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage"
        chmod +x "$TOOL"
    fi
    APPIMAGETOOL="$TOOL"
else
    APPIMAGETOOL="appimagetool"
fi

ARCH=x86_64 APPIMAGE_EXTRACT_AND_RUN=1 "$APPIMAGETOOL" "$APPDIR" "$OUT_DIR/CyberScrcpy-${VERSION}-x86_64.AppImage"
rm -rf "$APPDIR"
echo "CREATED: $OUT_DIR/CyberScrcpy-${VERSION}-x86_64.AppImage"
