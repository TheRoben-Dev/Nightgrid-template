#!/usr/bin/env bash
# UI smoke test: a fake $HOME, then drives the Godot app with scripted controller, keyboard, mouse
# and touch input (--smoke, see src/Nightgrid.App/Scripts/SmokeTest.cs) under Xvfb and saves a
# screenshot per step. Fails on any exception, failed step (wrong tab or focus) or missing screenshots.
#
#   tools/smoke/run-ui-smoke.sh <godot-mono-editor | exported Nightgrid.x86_64> <out-dir>
#
# SMOKE_DRIVER=opengl3 to test the GLX path instead of EGL (opengl3_es, the default on Linux).
# SMOKE_THEME=<id> to start in another theme.
set -euo pipefail
GODOT=$(realpath "$1")
OUT=$(realpath -m "$2")
ROOT=$(cd "$(dirname "$0")/../.." && pwd)
WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT

# Every XDG dir inside the fake home: CI runners set XDG_CONFIG_HOME.
export HOME="$WORK/home" XDG_RUNTIME_DIR="$WORK/run"
export XDG_CONFIG_HOME="$HOME/.config" XDG_DATA_HOME="$HOME/.local/share" XDG_CACHE_HOME="$HOME/.cache"
mkdir -p "$HOME" "$XDG_RUNTIME_DIR" "$OUT"
chmod 700 "$XDG_RUNTIME_DIR"

if [ -n "${SMOKE_THEME:-}" ]; then
  mkdir -p "$XDG_CONFIG_HOME/nightgrid"
  printf '{"Theme":"%s"}\n' "$SMOKE_THEME" > "$XDG_CONFIG_HOME/nightgrid/settings.json"
fi

cd "$ROOT/src/Nightgrid.App"
PROJECT=(--path .)
[ "$(basename "$GODOT")" = "Nightgrid.x86_64" ] && PROJECT=()  # exported build: project is embedded
set +e
timeout 300 xvfb-run -a -s "-screen 0 1280x800x24" "$GODOT" "${PROJECT[@]}" --rendering-driver "${SMOKE_DRIVER:-opengl3_es}" \
  -- --windowed --smoke "$OUT" 2>&1 | tee "$OUT/godot.log"
code=${PIPESTATUS[0]}
set -e
cp "$XDG_DATA_HOME"/nightgrid/logs/app.log "$OUT/app.log" 2>/dev/null || true
if grep -qE "Unhandled exception|System\.[A-Za-z.]*Exception|smoke: step .* failed" "$OUT/godot.log"; then
  echo "::error::exceptions or failed steps during the UI smoke test (see godot.log)"
  exit 1
fi
shots=$(ls "$OUT"/*.png 2>/dev/null | wc -l)
echo "exit=$code screenshots=$shots"
[ "$code" -eq 0 ] && [ "$shots" -ge 20 ]
