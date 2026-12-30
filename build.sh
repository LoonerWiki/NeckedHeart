#!/usr/bin/env bash
# With no game path, use the same public references as GitHub Actions.
set -euo pipefail
src=$(cd "$(dirname "$0")" && pwd)
if [[ $# -gt 3 || ${1:-} == --help ]]; then
    echo "Usage: bash build.sh [OUTPUT_FOLDER [GAME_FOLDER [BEPINEX_FOLDER]]]"
    if [[ $# -gt 3 ]]; then exit 2; fi
    exit 0
fi
out=${1:-"$src/out"}
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
if [[ $# -lt 2 ]]; then
    bash "$src/.github/refs/prepare.sh" "$tmp"
    game=$tmp
else
    game=$2
fi
runtime=${3:-"$game"}
managed="$game/BalloonPumpSimulator_Data/Managed"
core="$runtime/BepInEx/core"
refs=("-r:$core/BepInEx.dll" "-r:$core/0Harmony.dll")
for dll in mscorlib System System.Core netstandard Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.ImageConversionModule; do
    refs+=("-r:$managed/$dll.dll")
done
resources=("-resource:$src/Unity/NeckedHeart.png,necked-heart.png")
mcs -noconfig -nostdlib -langversion:7.2 -target:library -optimize+ \
    "${refs[@]}" "${resources[@]}" -out:"$tmp/NeckedHeart.dll" \
    "$src/NeckedHeart.cs" "$src/Classic.cs" "$src/Unity/NeckedHeartShape.cs"
mkdir -p "$out"
mv "$tmp/NeckedHeart.dll" "$out/"
echo "Built $out/NeckedHeart.dll"
