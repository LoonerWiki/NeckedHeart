# Necked Heart 1.1.8

<img align="right" src="Unity/NeckedHeart.png" width="88" alt="Pink Necked Heart icon">

An extra heart balloon for **Balloon Pump Simulator**. The short, rounded neck at the hose stretches from **72% to 95%** fill. As the neck extends, the sides round out and the dip between the lobes softens. Letting air out brings the short neck back.

![The starting neck in 1.1.8 compared with 1.1.7, from rest to the fully extended shape](docs/Shape-reference.png)

## Install and play

1. Use the Unity Mono game with [BepInEx 5](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) installed. Close the game.
2. Extract the **Plugin ZIP** into the game directory, or copy `NeckedHeart.dll` into the active `BepInEx/plugins/` folder. Keep one copy of the DLL.
3. Start the game with your modded launcher. Press **Z** and choose **Necked Heart** immediately after **Heart**. You can also pass `-neckedHeart` at launch.

Use the **magic wand before the balloon pops** to pump past full. The gauge stops at full and hides any extra fill. Each new balloon needs its own wand tap.

The original Heart stays available. Necked Heart has its own color, gloss, opacity and print settings. It works independently and can share a picker with **Heart neck balloon Realistic**. To uninstall, close the game and remove only `NeckedHeart.dll`.

Tested on native Linux x64 with Unity 6000.5.4f1 Mono and BepInEx 5.4.23.6. Windows gameplay is unverified.

If the balloon is missing, check `BepInEx/LogOutput.log` for `Added Necked Heart`. The tested game build uses these settings in `BepInEx/config/BepInEx.cfg`:

```ini
[Preloader.Entrypoint]
Assembly = UnityEngine.CoreModule.dll
Type = SceneManager
Method = Internal_SceneLoaded
```

## Build and test

On Ubuntu 24.04, run from the repository root:

```bash
sudo apt-get install mono-devel curl unzip
bash build.sh
```

This produces `out/NeckedHeart.dll` with [the picker icon](Unity/NeckedHeart.png) embedded. The build verifies the BepInEx and Unity downloads with SHA-256 and uses [compile-only game declarations](.github/refs/Assembly-CSharp.cs). The [GitHub Actions workflow](.github/workflows/build.yml) packages the plugin and uploads a ZIP and its SHA-512 checksum to the run's **Artifacts** section.

To build offline with local assemblies and run the gameplay tests, set `GAME` to the game directory and `RUNTIME` to the directory containing `BepInEx/core/` and `libdoorstop.so`. Both paths can point to the same installation.

```bash
GAME="/path/to/BalloonPumpSimulator"
RUNTIME="/path/to/BepInEx_linux_x64"
bash build.sh ./out "$GAME" "$RUNTIME"
bash tests/verify-source.sh "$GAME" "$RUNTIME"
```

The tests need a Linux x64 player and a display. They build in a muted temporary copy with private preferences. To test an existing build, add the path to its DLL as the third test argument.

See the [Unity integration guide](docs/Integration.md) for the three poses, solver and measurements. The scripts under [launchers](launchers/) are for standalone packages with their own loader. Game files and loader binaries are separate.

## Support and contact

If you enjoy what you see here and would like to support me, you can use these links to donate to me: [Ko-fi](https://ko-fi.com/lnrwk), [Buy Me a Coffee](https://buymeacoffee.com/loonerwikif), or [PayPal](https://paypal.me/loonerwikisupport). Thank you for your consideration, and I do hope you enjoy what I did.

<p align="center">
  <img src="docs/Wiki%20tan%20Money.webp" alt="Wiki-tan with money" width="256">
</p>

**Contact LoonerWiki:** [GitHub](https://github.com/LoonerWiki) · [X](https://x.com/loonerwiki) · [Bluesky](https://bsky.app/profile/loonerwiki.bsky.social) · [Telegram channel](https://t.me/loonerwiki) · Discord: `loonerwiki`
