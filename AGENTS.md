# OpenEmpires — Agent Guide (Mission 01: Android)

This file is the entry point for any agent continuing this work (Codex, Claude, etc.).
**Read `docs/HANDOFF.md` and `docs/BUILD_ANDROID.md` before changing anything.**

## Upstream reference (do not lose this)

- Origin: <https://github.com/Chilly5/OpenEmpires.git> (branch `main`)
- Original, unmodified state: commit `f0390e2` (2026-08-24, "Merge branch 'walls-assets'")
- Local annotated tag for that state: **`upstream-original-f0390e2`**
- Mission 01 work is committed incrementally on top of that commit on `main`.
- Compare against the original with `git diff upstream-original-f0390e2 --stat` and
  `git diff upstream-original-f0390e2 -- "Open Empires/Assets"`.

## Mission constraints (non-negotiable)

- Do **not** redesign the main game's graphics, change civilizations, or add new gameplay mechanics.
  The isolated Valley art pilots (M02–M04) are explicitly authorized visual experiments; they
  must stay separate from the playable game and must not start `GameBootstrapper`.
- Do **not** move decorative Valley content into playable maps until a product decision and a
  validated integration milestone exist. **M05 (17 Dec 2026) is that product decision for
  the environment library**; see `docs/evidence/m05/README.md`. It integrates environment
  art only and must not change simulation, characters or buildings.
- Do **not** use paid services or install paid assets.
- Do **not** modify the old 0 A.D. project.
- Do **not** hide errors. An APK is only "validated" when it has actually been
  installed and observed running (logs + screenshot); say so explicitly when not.
- Preserve desktop and WebGL behaviour: all Android code is gated to mobile players.
- Local single-player must never require the Rust relay server.

## Repository layout

```
OpenEmpires/                       repo root (working directory)
  AGENTS.md                        this file
  docs/BUILD_ANDROID.md            exact Windows/Android build recipe
  docs/ARCHITECTURE.md             code/architecture map incl. Android additions
  docs/ROADMAP.md                  milestone breakdown
  docs/HANDOFF.md                  current verified state + next actions
  Open Empires/                    Unity project root (open THIS folder in Unity)
    Assets/Scripts/                runtime code (OpenEmpires.Runtime asmdef)
    Assets/Editor/AndroidBuild.cs  CLI/menu Android build entry point
    Assets/Scenes/SampleScene.unity
    Packages/manifest.json         Unity packages (URP 17.5.0, Input System 1.20.0, ...)
    ProjectSettings/ProjectVersion.txt  Unity 6000.5.9f1 (b57deb96f08d)
  backend/                         Rust relay/matchmaking server (unchanged)
  tools/                           Mission 01 automation (PowerShell)
    build-android.ps1              build + sign APK from CLI
    setup-android-tools.ps1        install exact Unity + Android module + SDK/NDK/JDK
    run-tests.ps1                  Unity Test Framework CLI runner
    collect-logs.ps1               copy Unity logs + adb diagnostics
    test-bluestacks.ps1            install/launch/tap/screenshot on BlueStacks
    invoke-android-multitouch.ps1  raw two-finger Pan/Pinch helper for gesture tests
    keystore/                      development keystore (dev-only credentials)
    _common.ps1                    shared helpers
  builds/                          ignored by git; deliverable APK location
  logs/                            ignored by git; build/capture logs
```

## Environment (this machine, verified in Mission 01)

| Component | Path / value |
|---|---|
| Required Unity | **6000.5.9f1 (b57deb96f08d)** — from `ProjectSettings/ProjectVersion.txt` |
| Unity used for M01 | `C:\Program Files\Unity 6000.5.9f1\Editor\Unity.exe` (standalone install; NOT registered in Hub) |
| Pre-existing editor | `C:\Program Files\Unity\Hub\Editor\6000.4.1f1` — **wrong version**, do not use for this project |
| Android Build Support | `C:\Program Files\Unity 6000.5.9f1\Editor\Data\PlaybackEngines\AndroidPlayer` |
| Android SDK | `C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\SDK` (platforms 34/36/37.0, build-tools 36.0.0, platform-tools, cmake 3.22.1, cmdline-tools 16.0) |
| Android NDK | `C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\NDK` (r27c, 27.2.12479018) |
| OpenJDK | `C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\OpenJDK` (17.0.18+8) |
| BlueStacks | `C:\Program Files\BlueStacks_polar\HD-Player.exe` (BlueStacks Desktop 16.0.3.1018, Android 16/API 36, guest ABI includes `arm64-v8a`, 1600x900). User instance `Baklava64_u1`, ADB `127.0.0.1:6610` (per-instance port in `%LOCALAPPDATA%\BlueStacks_polar\instances\Baklava64_u1.conf`, `enable_adb_access="1"`). Launch it with the Start Menu shortcut args: `HD-Player.exe --guest --present=embed --chrome=windows`; `--instance Baklava64` only opens the shell without booting the guest or ADB. |
| Windows | Windows 10 Pro 19041 (Unity 6.5 warns it wants 21H1/19043; it still runs) |

Why tools are under `%LOCALAPPDATA%`: the shell runs as a standard (UAC-filtered) user and
cannot write into `C:\Program Files`. The editor/module installers elevate themselves, but
the SDK/NDK/JDK archives must be extracted to a user-writable folder. `build-android.ps1`
exports `ANDROID_SDK_ROOT`, `ANDROID_NDK_ROOT`/`ANDROID_NDK_HOME` and `JAVA_HOME` for Unity;
`AndroidBuild.cs` persists the matching Unity EditorPrefs keys
(`AndroidSdkRoot`, `AndroidNdkRootR27C`, `Jdk17.0.18+8Path`).

## Commands

```powershell
# One-time setup (idempotent): exact Unity + Android module + SDK/NDK/JDK
powershell -ExecutionPolicy Bypass -File tools\setup-android-tools.ps1

# Build signed development APK -> builds\OpenEmpires-M01.apk
powershell -ExecutionPolicy Bypass -File tools\build-android.ps1 -CreateKeystoreIfMissing

# Release player (not the M01 deliverable)
powershell -ExecutionPolicy Bypass -File tools\build-android.ps1 -ReleaseBuild

# Unity tests (EditMode by default)
powershell -ExecutionPolicy Bypass -File tools\run-tests.ps1

# Valley art pilots: M04 uses the ValleyM03 scene and the com.mojantino.valle package.
# The Bajo/Medio/Alto profile is selected with app extra "detail" (0/1/2).
powershell -ExecutionPolicy Bypass -File tools\preview-valley.ps1 -M04
powershell -ExecutionPolicy Bypass -File tools\build-valley.ps1 -M04
powershell -ExecutionPolicy Bypass -File tools\test-valley.ps1 -M04 -Apk "builds\OpenEmpires-M04-<stamp>.apk"
powershell -ExecutionPolicy Bypass -File tools\check-valley-motion.ps1

# BlueStacks: install, launch, optional taps, screenshots + logs
# (script starts the guest with the correct BlueStacks Desktop args and auto-connects
#  the per-instance ADB port recorded in instances\*.conf, e.g. 6610)
powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -StartBlueStacks
powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -Taps "531,594;531,519" -ExpectGameStart
# 1600x900 BlueStacks menu: "531,594" = Single Player, "531,519" = 1v1; these start a local match.

# Synthetic two-finger Pan / Pinch through raw /dev/input multitouch events (test-only)
powershell -ExecutionPolicy Bypass -File tools\invoke-android-multitouch.ps1 -Gesture Pan
powershell -ExecutionPolicy Bypass -File tools\invoke-android-multitouch.ps1 -Gesture Pinch

# Manual ADB (SDK platform-tools)
adb connect 127.0.0.1:6610
adb -s 127.0.0.1:6610 shell getprop ro.product.cpu.abilist

# Collect Unity logs + adb logcat/screenshot
powershell -ExecutionPolicy Bypass -File tools\collect-logs.ps1
```

Notes:
- Unity.exe is a GUI-subsystem binary; Windows PowerShell does not wait when it is invoked
  with `&`. The scripts wrap it in `Start-Process -Wait`. Keep that behaviour.
- The scripts are Windows PowerShell 5.1 compatible; avoid PS7-only syntax.
- Logs are in `logs/` (ignored) and captures in `logs/captures/<timestamp>/` (ignored).

## Android specifics added in Mission 01

- `Assets/Scripts/Core/MobileTouchInput.cs` (auto-created only when
  `Application.isMobilePlatform`): adds a **virtual Mouse device**, translates touch into it,
  so all existing `RTSInputActions`/`Mouse.current` gameplay input works unchanged.
  - tap = left click; one-finger drag = left-drag (box select/placement)
  - long press (0.5 s) = right click (move/gather/attack/cancel placement)
  - two-finger drag = camera pan; pinch = zoom
  - touches that begin over uGUI are ignored by the bridge (buttons/minimap/panels keep
    native touch through `InputSystemUIInputModule`)
- `VirtualCursor.SetPositionImmediate`, `UnitSelectionManager.SyncPointerPosition` and
  `CancelCurrentSelectGesture` exist so Input System callbacks see the touch position and
  don't turn pan/long-press releases into unintended clicks.
- `RTSCameraController.PanByScreenDelta/AddZoomInput` are the two-finger camera hooks;
  edge scrolling is disabled on mobile.
- `Assets/Editor/AndroidBuild.cs`: menu `OpenEmpires/Android/Build Development APK` and CLI
  entry `OpenEmpires.EditorTools.AndroidBuild.BuildFromCommandLine`. It forces bundle id
  `com.openempires.game`, ARM64, IL2CPP, landscape, OpenGLES3, version 0.1.0 (code 1) and
  signing with the dev keystore if present.
- Android quality level 0 ("Mobile") already uses `Mobile_RPAsset` (URP 17.5.0). URP is not
  replaced.
- Build output is an APK (not AAB) for sideloading. Development builds (`BuildOptions.Development`)
  are the M01 default so Unity logs are readable in logcat.

## Valley art pilots (M02–M04)

- Scenes: `Open Empires/Assets/Scenes/Valley.unity` (M02) and
  `ValleyM03.unity` (M03/M04). Both are generated by `ValleyPilot` and do not initialize
  gameplay. The main game scene (`SampleScene.unity`) is untouched by these pilots.
- Art sources: `art/m03` (first crags) and `art/m04` (foliage cards, detail maps and
  Blender crags). Reproducible generators are `tools/render-foliage.py`,
  `tools/make-valley-textures.py` and `tools/sculpt-crags.py`.
- Build/check tools: `tools/preview-valley.ps1`, `build-valley.ps1`, `test-valley.ps1`
  and `check-valley-motion.ps1`; pass `-M03` for the Codex M03 pilot or `-M04` for the
  current art pass. M04 keeps the M03 scene and package and changes only the Android
  product label. `RockNormal.png` is kept linear by `Assets/Editor/ValleyTextureImport.cs`;
  `make-valley-textures.py` and `render-foliage.py` regenerate the source maps/cards.
- Documentation: `docs/GRAPHICS_PIPELINE.md` (scene, textures, commands),
  `docs/ART_DIRECTION.md` (visual decisions), `docs/PERFORMANCE.md` (samples),
  `docs/ASSET_INVENTORY.md` (assets), `docs/HANDOFF.md` (top section) and
  `docs/evidence/m03` / `docs/evidence/m04`.

### M05 — Integración del entorno Valley en partidas reales (17 Dec 2026)

- Overlay automático en `Assets/Valley/Map/` (instalado por `RuntimeInitializeOnLoadMethod`,
  solo fuera del piloto), máscaras, catálogo runtime, recursos, vegetación, rocas y luz.
- Shaders `Vale/Surface` y `Vale/MapWater` movidos a `Assets/Valley/Resources/Shaders`
  para que Unity los incluya en Android.
- APK final `builds/OpenEmpires-M05-20261217-231537.apk` (184 454 168 bytes, SHA-256
  `8F4EA698526132EC1F26F30FC64556040E38564DBE86F8B762E4F87AEBABB531`), paquete
  `com.openempires.game`, commit de código `b00beff`.
- Validado con instalación limpia en BlueStacks (Medium), más perfiles Low/High y varias
  semillas. FPS ~30,25–30,31 en M05 y ~30,33 en M01, limitado por el emulador. Evidencia:
  `docs/evidence/m05/`.
- Pendientes declarados: ríos/cascadas generados (el generador solo produce lagos/estanques
  con orillas suaves), catálogo como asset ScriptableObject, variantes de hora/clima y
  prueba en teléfono ARM64 físico.
- El piloto `ValleyM03.unity` sigue siendo el laboratorio; `tools/preview-valley.ps1 -M04`
  sigue pasando.

## Current state

**M06 · Single Player → Fresno 1v1 or Valle 1v1*.** The playable scene calls the shared
landscape builder while the ValleyM03 lab remains isolated. Read docs/evidence/m06/README.md
for APK, navigation constraints and Android checks. Preserve the standard M05 maps.

**Previous milestone: M05 environment integration, validated in real matches on BlueStacks.**
APK: `builds/OpenEmpires-M05-20261217-231537.apk` (package `com.openempires.game`).
See the M05 section above, `docs/HANDOFF.md` top and `docs/evidence/m05/`.

**Previous milestone: M04.7 art pass, validated on BlueStacks at 1600 × 900.** APK:
`builds/OpenEmpires-M04-20261217-175729.apk`, label `Valle del Fresno M04`, package
`com.mojantino.valle`, 180,129,570 bytes, SHA-256
`D0468FFB9F4F8F9CE09D7FBF711E092D5002FD0EA3CD5569F24885E1566E45FC`. Unity EditMode tests:
17/17. Full-screen samples counted 1202/1162/1068 frames per 20 s (Bajo/Medio/Alto);
water motion and Pan/Pinch were verified. The first M04 APK (`...172519.apk`) and the
M01, M02 and M03 APKs are preserved. See `docs/HANDOFF.md` top and `docs/evidence/m04/`
for limits and evidence.

**M01 is complete and device-validated on BlueStacks.** Delivered APK:
`builds/OpenEmpires-M01.apk` (141.9 MB, SHA-256 `FEB82793A8A431AE3829A14F6DE6A904EC83572967AC3193C7122AD21672DD4D`).
Unity EditMode tests: 17/17 passed. Local single-player 1v1 starts with no relay
server; fast tap, box select, long-press move order, two-finger pan and pinch were
verified. See `docs/HANDOFF.md` for details/limitations and `docs/evidence/m01/` for
proof. Do not duplicate the audit/install work.

## Ground rules for further work

- Keep every change small and buildable; commit after each coherent step.
- Update `docs/HANDOFF.md` (state/changelog) and `docs/ROADMAP.md` after each milestone.
- Add new automation to `tools/` instead of ad-hoc commands.
- Never commit secrets. The M01 keystore is a **development-only** keystore with the public
  password `openempires`; do not reuse it for production or store real credentials in the repo.
- Test on a clean install (`adb uninstall com.openempires.game`, or `com.mojantino.valle` for
  the Valley pilot, first) before claiming a build works.
