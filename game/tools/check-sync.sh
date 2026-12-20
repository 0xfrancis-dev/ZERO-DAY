#!/bin/sh
# Verifies the Unity engine copy is byte-identical to the canonical engine. Exit code 1 on drift.
cd "$(dirname "$0")/.." || exit 2
src=src/ZeroDay.Engine
dest=unity/Assets/Scripts/Engine
status=0
for f in $(cd "$src" && find . -type f \( -name '*.cs' -o -name '*.asmdef' \) | sort); do
  if [ ! -f "$dest/$f" ]; then echo "MISSING in Unity copy: $f"; status=1
  elif ! cmp -s "$src/$f" "$dest/$f"; then echo "DIFFERS: $f"; status=1; fi
done
for f in $(cd "$dest" && find . -type f \( -name '*.cs' -o -name '*.asmdef' \) | sort); do
  [ -f "$src/$f" ] || { echo "EXTRA in Unity copy: $f"; status=1; }
done
[ $status -eq 0 ] && echo "OK: Unity engine copy matches src/ZeroDay.Engine" || echo "DRIFT: run tools/sync-unity (never edit the Unity copy directly)"
exit $status
