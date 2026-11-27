#!/usr/bin/env bash
# Turns this template into a new app: renames the C# projects, namespaces, files, executables,
# data folders, installers and the update source in one go.
#
#   tools/new-app.sh <Name> [owner/repo] [bundle.id]
#
#   Name        PascalCase, letters and digits only ("Starboard"). Used for namespaces, project and
#               file names, the window title and executables. The lower-case form ("starboard") is
#               the id: data folders, the command line helper, the Steam art markers.
#   owner/repo  GitHub repository whose Releases the in-app updater installs from
#               (default: TheRoben-Dev/<Name>).
#   bundle.id   macOS bundle identifier (default: dev.theroben.<id>).
#
# Run it once, on a fresh copy, from anywhere in the repository. It works on Linux, macOS and
# Windows (Git Bash): it only needs bash, find and perl. The Nightgrid *theme* keeps its name.
# Afterwards: edit src/<Name>.Core/AppInfo.cs (tagline, wordmark), rewrite README.md and
# CHANGELOG.md, regenerate the placeholder art (tools/art/make_steam_art.py) and build.
set -euo pipefail

NAME="${1:-}"
if [[ ! "$NAME" =~ ^[A-Z][A-Za-z0-9]*$ ]]; then
  echo "usage: tools/new-app.sh <PascalCaseName> [owner/repo] [bundle.id]" >&2
  exit 2
fi
ID=$(printf '%s' "$NAME" | tr '[:upper:]' '[:lower:]')
UPPER=$(printf '%s' "$NAME" | tr '[:lower:]' '[:upper:]')
REPO="${2:-TheRoben-Dev/$NAME}"
BUNDLE="${3:-dev.theroben.$ID}"
ROOT=$(cd "$(dirname "$0")/.." && pwd)
cd "$ROOT"

if [ ! -d src/Nightgrid.App ]; then
  echo "error: src/Nightgrid.App not found: already renamed?" >&2
  exit 1
fi
if [ "$NAME" = "Nightgrid" ]; then
  echo "error: pick a name other than Nightgrid" >&2
  exit 1
fi

echo "Renaming Nightgrid -> $NAME (id $ID), updates from $REPO, bundle id $BUNDLE"

# Text files to rewrite: everything tracked except binaries, build output, this script and the
# README (which describes the template; write your app's own).
files=()
while IFS= read -r -d '' f; do
  files+=("$f")
done < <(find . \( -name .git -o -name bin -o -name obj -o -name .godot -o -name build -o -name 'dist*' \) -prune -o \
  -type f \( -name '*.cs' -o -name '*.csproj' -o -name '*.sln' -o -name '*.props' -o -name '*.godot' -o -name '*.tscn' \
  -o -name '*.cfg' -o -name '*.sh' -o -name '*.ps1' -o -name '*.cmd' -o -name '*.yml' -o -name '*.md' -o -name '*.py' \
  -o -name '*.txt' -o -name '*.json' -o -name '.gitignore' \) \
  ! -path './tools/new-app.sh' ! -path './README.md' -print0)

export NAME ID UPPER REPO BUNDLE
for f in "${files[@]}"; do
  # The Nightgrid theme keeps its id, label and descriptions (they live in the app's Ui folder).
  case "$f" in */Scripts/Ui/*) THEME=1 ;; *) THEME=0 ;; esac
  THEME=$THEME perl -0pi -e '
    if ($ENV{THEME}) {
      s/"nightgrid"/"\x{1}THEME_ID\x{1}"/g;
      s/\bNightgrid\b(?!\.)/\x{1}THEME_LABEL\x{1}/g;
    }
    s/TheRoben-Dev\/Nightgrid-template/$ENV{REPO}/g;
    s/dev\.theroben\.nightgrid/$ENV{BUNDLE}/g;
    s/Nightgrid/$ENV{NAME}/g;
    s/nightgrid/$ENV{ID}/g;
    s/NIGHTGRID/$ENV{UPPER}/g;
    s/\x{1}THEME_ID\x{1}/nightgrid/g;
    s/\x{1}THEME_LABEL\x{1}/Nightgrid/g;
  ' "$f"
done

# File and folder names, deepest first.
find . \( -name .git -o -name bin -o -name obj -o -name .godot \) -prune -o -depth -name '*Nightgrid*' -print | while IFS= read -r p; do
  mv "$p" "$(dirname "$p")/$(basename "$p" | sed "s/Nightgrid/$NAME/g")"
done

# Godot's import cache and build output still carry the old names.
rm -rf "src/$NAME.App/.godot" src/*/bin src/*/obj tests/*/bin tests/*/obj

echo
echo "Done. Next:"
echo "  1. src/$NAME.Core/AppInfo.cs: tagline and wordmark."
echo "  2. src/$NAME.App/AppTabs.cs: your sections; replace the sample screens and Host/Samples."
echo "  3. README.md and CHANGELOG.md: your app's own."
echo "  4. python3 tools/art/make_steam_art.py (placeholder art with the new name), or your own art."
echo "  5. dotnet build $NAME.sln && dotnet test $NAME.sln"
