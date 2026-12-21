#!/usr/bin/env bash
set -euo pipefail
VERSION="${1:-1.0.1}"
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
REPO_ROOT="$(cd "$ROOT_DIR/.." && pwd)"
OUT_DIR="${2:-$REPO_ROOT/dist}"
mkdir -p "$OUT_DIR"

STAGE="$ROOT_DIR/build/cyberscrcpy-linux-$VERSION"
rm -rf "$STAGE"
mkdir -p "$STAGE"
cp -r "$ROOT_DIR/cyberscrcpy" "$ROOT_DIR/main.py" "$ROOT_DIR/run.sh" "$ROOT_DIR/install.sh" "$ROOT_DIR/uninstall.sh" "$ROOT_DIR/README.md" "$STAGE/"
if [ -f "$REPO_ROOT/assets/logo.png" ]; then
    cp "$REPO_ROOT/assets/logo.png" "$STAGE/icon.png"
fi
chmod +x "$STAGE/main.py" "$STAGE/run.sh" "$STAGE/install.sh" "$STAGE/uninstall.sh"

tar -czf "$OUT_DIR/cyberscrcpy-linux-portable-$VERSION.tar.gz" -C "$ROOT_DIR/build" "cyberscrcpy-linux-$VERSION"
rm -rf "$STAGE"
echo "CREATED: $OUT_DIR/cyberscrcpy-linux-portable-$VERSION.tar.gz"
