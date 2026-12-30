#!/usr/bin/env bash
# Test in an isolated player with external game and BepInEx installations.
set -euo pipefail
src=$(cd "$(dirname "$0")/.." && pwd)
mod=NeckedHeart
label="Necked Heart"
shape=Unity/NeckedHeartShape.cs
compare=tests/CompareClassic.cs
if [[ $# -lt 2 || $# -gt 3 ]]; then
    echo "Usage: bash tests/verify-source.sh GAME_FOLDER LINUX_BEPINEX_FOLDER [PLUGIN_DLL]" >&2
    exit 2
fi
game=$(cd "$1" && pwd)
runtime=$(cd "$2" && pwd)
if [[ ! -x "$game/BalloonPumpSimulator.x86_64" || ! -f "$game/BalloonPumpSimulator_Data/Managed/Assembly-CSharp.dll" ]]; then
    echo "First argument must be the native Linux game directory." >&2
    exit 2
fi
if [[ ! -f "$runtime/libdoorstop.so" || ! -f "$runtime/BepInEx/core/BepInEx.dll" ]]; then
    echo "Second argument must contain libdoorstop.so and BepInEx/core/." >&2
    exit 2
fi
if [[ $# == 3 ]]; then plugin=$(realpath -- "$3"); fi
tmp=$(mktemp -d "${TMPDIR:-/tmp}/necked-heart.XXXXXXXX")
trap 'rm -rf "$tmp"' EXIT
cd "$tmp"
mkdir -p BepInEx/{plugins,config} "$mod"
cp -a --reflink=auto "$game/BalloonPumpSimulator.x86_64" "$game/UnityPlayer.so" \
    "$game/BalloonPumpSimulator_Data" .
for lib in "$game"/libdecor*.so*; do
    if [[ -f $lib ]]; then cp -a "$lib" .; fi
done
cp "$src/launchers/Play $label.sh" .
cp -a "$runtime/BepInEx/core" BepInEx/
cp "$runtime/libdoorstop.so" "$mod/"
cat > BepInEx/config/BepInEx.cfg <<'EOF'
[Preloader.Entrypoint]
Assembly = UnityEngine.CoreModule.dll
Type = SceneManager
Method = Internal_SceneLoaded
EOF
if [[ $# == 3 ]]; then
    cp "$plugin" "BepInEx/plugins/$mod.dll"
else
    bash "$src/build.sh" BepInEx/plugins .
fi
sha256sum "BepInEx/plugins/$mod.dll"

managed=BalloonPumpSimulator_Data/Managed
compiler=(mcs -noconfig -nostdlib -langversion:7.2 -target:library -optimize+)
for name in mscorlib System System.Core netstandard UnityEngine UnityEngine.CoreModule; do
    compiler+=("-r:$managed/$name.dll")
done
# Compile the Unity helper independently first, with no loader or game references.
"${compiler[@]}" -out:Shape.dll "$src/$shape"
"${compiler[@]}" -out:BepInEx/plugins/CheckHeart.dll \
    -r:BepInEx/core/BepInEx.dll -r:BepInEx/core/0Harmony.dll \
    -r:"$managed/Assembly-CSharp.dll" -r:"$managed/UnityEngine.PhysicsModule.dll" -r:"$managed/UnityEngine.AudioModule.dll" \
    "$src/$shape" "$src/$compare" "$src/tests/CheckHeart.cs"
mv BepInEx "$mod/"
export XAUTHORITY="${XAUTHORITY:-$HOME/.Xauthority}"
export HOME="$PWD" XDG_CONFIG_HOME="$PWD/config"
source "$src/tests/mute.sh"
log="$mod/BepInEx/LogOutput.log"
if ! timeout 90 sh "Play $label.sh" -batchmode -noaudio -screen-fullscreen 0 \
    -screen-width 800 -screen-height 600 -logFile "$tmp/player.log" >console.log 2>&1 ||
    ! grep -q "^PASS" result.txt || ! grep -q "Unity helper matches" "$log"; then
    tail -n 30 console.log player.log "$log" >&2
    exit 1
fi
grep -E "Loading \\[$label|muted|Unity helper|original dial|PASS normal cap" "$log"
cat result.txt
