#!/usr/bin/env bash
# Source only inside the disposable test install. All settings, including
# audio routing, belong to the child process and disappear with this copy.
[[ $HOME == "$PWD" && $XDG_CONFIG_HOME == "$PWD/config" ]] || {
    echo "Refusing to write test preferences outside the temporary player." >&2
    exit 1
}
export PULSE_SERVER="unix:$PWD/no-pulse" PIPEWIRE_REMOTE=necked-heart-test-no-audio
export SDL_AUDIODRIVER=dummy ALSA_CONFIG_PATH="$PWD/alsa-null.conf"
echo 'pcm.!default { type null }' > "$ALSA_CONFIG_PATH"
# Unity may use unknown/unknown when started in batch mode.
for profile in "DefaultCompany/Balloon Pump Simulator" "unknown/unknown"; do
    dir="$XDG_CONFIG_HOME/unity3d/$profile"
    mkdir -p "$dir"
    cat > "$dir/prefs" <<'EOF'
<unity_prefs version_major="1" version_minor="1">
    <pref name="Balloon.MasterVolume" type="float">0</pref>
    <pref name="Balloon.MusicVolume" type="float">0</pref>
</unity_prefs>
EOF
done
