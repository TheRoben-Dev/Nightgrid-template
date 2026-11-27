#!/usr/bin/env bash
# Installs Nightgrid for this user: ~/Applications/Nightgrid, a menu entry and
# (when Steam is closed, or with --restart-steam) a Steam shortcut with Nightgrid's art.
# Run from the unpacked release folder:  ./install.sh   (re-run to repair; updates happen in-app)
set -euo pipefail
SRC=$(cd "$(dirname "$0")" && pwd)
DEST="${NIGHTGRID_INSTALL_DIR:-$HOME/Applications/Nightgrid}"
mkdir -p "$(dirname "$DEST")"
if [ "$SRC" != "$DEST" ]; then
  rm -rf "$DEST.installing"
  cp -a "$SRC" "$DEST.installing"
  rm -rf "$DEST"
  mv "$DEST.installing" "$DEST"
fi
chmod +x "$DEST/Nightgrid.x86_64" "$DEST/nightgrid"
if ! "$DEST/nightgrid" probe >/dev/null 2>&1; then
  echo "Note: the playback engine didn't pass its self-check. Run $DEST/nightgrid probe for details."
fi

APPS="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
mkdir -p "$APPS"
cat > "$APPS/nightgrid.desktop" <<DESK
[Desktop Entry]
Type=Application
Name=Nightgrid
Comment=Controller-first app
Exec="$DEST/Nightgrid.x86_64"
Icon=$DEST/steam-art/icon.png
Terminal=false
Categories=AudioVideo;Video;Player;
Keywords=movies;tv;music;jellyfin;plex;
DESK
command -v update-desktop-database >/dev/null && update-desktop-database "$APPS" || true

echo "Installed to $DEST"
if [ "${1:-}" = "--restart-steam" ]; then
  "$DEST/nightgrid" steam-add --restart || true
else
  "$DEST/nightgrid" steam-add || echo "Add Nightgrid to Steam later from Nightgrid → Settings → Updates, or run: $DEST/install.sh --restart-steam"
fi
