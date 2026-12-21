#!/usr/bin/env bash
set -euo pipefail

SRC_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
APP_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/cyberscrcpy"
BIN_DIR="$HOME/.local/bin"
DESKTOP_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
ICON_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor/256x256/apps"

echo "[1/3] Installing CyberScrcpy Linux into $APP_DIR ..."
rm -rf "$APP_DIR"
mkdir -p "$APP_DIR" "$BIN_DIR" "$DESKTOP_DIR" "$ICON_DIR"
cp -r "$SRC_DIR/cyberscrcpy" "$SRC_DIR/main.py" "$SRC_DIR/run.sh" "$APP_DIR/"
chmod +x "$APP_DIR/main.py" "$APP_DIR/run.sh"

if [ -f "$SRC_DIR/../assets/logo.png" ]; then
    cp "$SRC_DIR/../assets/logo.png" "$ICON_DIR/cyberscrcpy.png"
elif [ -f "$SRC_DIR/icon.png" ]; then
    cp "$SRC_DIR/icon.png" "$ICON_DIR/cyberscrcpy.png"
fi

echo "[2/3] Creating launcher $BIN_DIR/cyberscrcpy ..."
cat > "$BIN_DIR/cyberscrcpy" <<EOF
#!/usr/bin/env bash
exec python3 "$APP_DIR/main.py" "\$@"
EOF
chmod +x "$BIN_DIR/cyberscrcpy"

echo "[3/3] Installing desktop menu entry ..."
cat > "$DESKTOP_DIR/cyberscrcpy.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=CyberScrcpy
Comment=Cyberpunk Control Deck for scrcpy (USB & Wi-Fi)
Exec=$BIN_DIR/cyberscrcpy
Icon=cyberscrcpy
Terminal=false
Categories=Utility;AudioVideo;Development;
StartupWMClass=CyberScrcpy
EOF

echo "DONE! Run 'cyberscrcpy' or launch from your application menu."
echo "Make sure scrcpy, adb, and python3-tk are installed:"
echo "  Ubuntu/Debian/Mint: sudo apt install scrcpy adb python3-tk"
echo "  Fedora:             sudo dnf install scrcpy android-tools python3-tkinter"
echo "  Arch/Manjaro:       sudo pacman -S scrcpy android-tools tk"
echo "  openSUSE:           sudo zypper install scrcpy android-tools python3-tk"
