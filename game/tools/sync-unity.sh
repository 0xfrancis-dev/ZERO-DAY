#!/bin/sh
# Copies the canonical engine (src/ZeroDay.Engine) into the Unity project (unity/Assets/Scripts/Engine).
# Run after ANY change under src/ZeroDay.Engine. NEVER edit the Unity copy by hand.
# Unlike the original version this does NOT delete the destination folder, so Unity's .meta files
# (and the GUIDs that scenes/assemblies reference) survive. Stale .cs/.asmdef files are removed with their .meta.
set -e
cd "$(dirname "$0")/.."
src=src/ZeroDay.Engine
dest=unity/Assets/Scripts/Engine
mkdir -p "$dest"
for d in Core Commands Missions Narrative Campaign Server Persistence Presentation Training; do
  mkdir -p "$dest/$d"
  cp -r "$src/$d/." "$dest/$d/"
done
cp "$src/ZeroDay.Engine.asmdef" "$dest/"
# remove files that no longer exist in the canonical source
( cd "$dest" && find . -type f \( -name '*.cs' -o -name '*.asmdef' \) ) | while read -r f; do
  if [ ! -f "$src/$f" ]; then rm -f "$dest/$f" "$dest/$f.meta"; echo "removed stale $f"; fi
done
echo "Engine synced to $dest"
sh tools/check-sync.sh
