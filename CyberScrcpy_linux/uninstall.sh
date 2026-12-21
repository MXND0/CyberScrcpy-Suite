#!/usr/bin/env bash
set -euo pipefail
APP_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/cyberscrcpy"
BIN_FILE="$HOME/.local/bin/cyberscrcpy"
DESKTOP_FILE="${XDG_DATA_HOME:-$HOME/.local/share}/applications/cyberscrcpy.desktop"
ICON_FILE="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor/256x256/apps/cyberscrcpy.png"

rm -rf "$APP_DIR" "$BIN_FILE" "$DESKTOP_FILE" "$ICON_FILE"
echo "CyberScrcpy Linux uninstalled. (Config kept in ~/.config/cyberscrcpy/)"
