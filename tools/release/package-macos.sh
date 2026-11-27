#!/usr/bin/env bash
# Packages the macOS export into the release zip the in-app updater expects:
#   Nightgrid-macos-universal.zip (Nightgrid.app at the root), and adds it to SHA256SUMS in the out dir.
# Runs on macOS (ditto, codesign, lipo-free: the CLI ships per architecture behind a small launcher).
#   tools/release/package-macos.sh <Godot's Nightgrid.zip> <dir with nightgrid-arm64, nightgrid-x64> <version> <out dir>
set -euo pipefail
EXPORT=$(cd "$(dirname "$1")" && pwd)/$(basename "$1"); CLI=$(cd "$2" && pwd); VERSION="$3"; OUT="$4"
mkdir -p "$OUT"; OUT=$(cd "$OUT" && pwd)
ROOT=$(cd "$(dirname "$0")/../.." && pwd)
WORK=$(mktemp -d); trap 'rm -rf "$WORK"' EXIT
ditto -x -k "$EXPORT" "$WORK"
APP="$WORK/Nightgrid.app"
test -x "$APP/Contents/MacOS/Nightgrid"
mkdir -p "$APP/Contents/Resources"
cp -R "$ROOT/data/steam-art" "$APP/Contents/Resources/steam-art"
cp "$ROOT/LICENSE" "$APP/Contents/Resources/LICENSE.txt" 2>/dev/null || true
printf 'Nightgrid %s (macOS universal)\n\nMove Nightgrid.app to Applications.\nhttps://github.com/TheRoben-Dev/Nightgrid-template\n' "$VERSION" > "$APP/Contents/Resources/README.txt"
# Headless CLI, one self-contained binary per architecture behind a launcher.
install -m 755 "$CLI/nightgrid-arm64" "$CLI/nightgrid-x64" "$APP/Contents/MacOS/"
# Named nightgrid-cli: "nightgrid" would overwrite the app binary on a case-insensitive file system.
cat > "$APP/Contents/MacOS/nightgrid-cli" <<'SH'
#!/bin/sh
here=$(cd "$(dirname "$0")" && pwd)
case "$(uname -m)" in arm64) exec "$here/nightgrid-arm64" "$@" ;; *) exec "$here/nightgrid-x64" "$@" ;; esac
SH
chmod 755 "$APP/Contents/MacOS/nightgrid-cli"
test "$(head -c 2 "$APP/Contents/MacOS/Nightgrid")" != "#!"   # the app binary is still the app
# Ad-hoc signature (no Apple Developer ID yet): Gatekeeper asks once, see README.
codesign --force --deep --sign - "$APP"
codesign --verify --deep --strict "$APP"
rm -f "$OUT/Nightgrid-macos-universal.zip"
ditto -c -k --keepParent "$APP" "$OUT/Nightgrid-macos-universal.zip"
(cd "$OUT" && shasum -a 256 Nightgrid-macos-universal.zip >> SHA256SUMS)
cat "$OUT/SHA256SUMS"
