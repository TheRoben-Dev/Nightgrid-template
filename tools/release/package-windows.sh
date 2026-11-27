#!/usr/bin/env bash
# Packages an exported Windows build into the release zip the in-app updater expects:
#   Nightgrid-windows-x86_64.zip (one folder, Nightgrid/), and adds it to SHA256SUMS in the out dir.
#   tools/release/package-windows.sh <export dir with Nightgrid.exe and nightgrid-cli.exe> <version> <out dir>
set -euo pipefail
BUILD=$(realpath "$1"); VERSION="$2"; OUT=$(realpath -m "$3")
ROOT=$(cd "$(dirname "$0")/../.." && pwd)
WORK=$(mktemp -d); trap 'rm -rf "$WORK"' EXIT
APP="$WORK/Nightgrid"
mkdir -p "$APP" "$OUT"
cp -a "$BUILD"/. "$APP/"
cp -a "$ROOT/data/steam-art" "$APP/steam-art"
cp "$ROOT/tools/release/windows/"* "$APP/"
cp "$ROOT/LICENSE" "$APP/LICENSE.txt" 2>/dev/null || true
printf 'Nightgrid %s (Windows x86_64)\r\n\r\nDouble-click "Install Nightgrid.cmd" to install for this user, or start Nightgrid.exe from here.\r\nhttps://github.com/TheRoben-Dev/Nightgrid\r\n' "$VERSION" > "$APP/README.txt"
test -f "$APP/Nightgrid.exe" && test -f "$APP/nightgrid-cli.exe"
rm -f "$OUT/Nightgrid-windows-x86_64.zip"
(cd "$WORK" && zip -qr -9 "$OUT/Nightgrid-windows-x86_64.zip" Nightgrid)
(cd "$OUT" && sha256sum Nightgrid-windows-x86_64.zip >> SHA256SUMS)
cat "$OUT/SHA256SUMS"
