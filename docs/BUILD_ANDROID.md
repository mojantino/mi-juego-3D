# Building OpenEmpires for Android (Mission 01)

Exact, tested recipe for this machine and the reusable scripts for reproducing it.
The Unity project is `Open Empires/` (repo root is **not** a Unity project).

## 0. Required versions

| Item | Value |
|---|---|
| Unity Editor | **6000.5.9f1** (`b57deb96f08d`), from `Open Empires/ProjectSettings/ProjectVersion.txt` |
| Android Build Support | for the same Unity version (player module) |
| Android SDK | platforms 34/36/37.0, build-tools 36.0.0, platform-tools 36.0.0, cmake 3.22.1, cmdline-tools 16.0 |
| Android NDK | r27c (`27.2.12479018`) — the version Unity 6000.5.9f1 expects |
| JDK | OpenJDK 17.0.18+8 — the version Unity 6000.5.9f1 expects |
| Output | `builds/OpenEmpires-M01.apk` (signed development APK) |

The machine initially had only Unity 6000.4.1f1 (Windows + WebGL modules), which is **not**
the project's version and was not used for the Android build. Unity 6000.5.9f1 was installed
standalone at `C:\Program Files\Unity 6000.5.9f1\Editor\Unity.exe` (the Hub can add it via
"Add installation" if desired; the scripts find it by version without the Hub).

## 1. One-time environment setup

### Option A — automated (recommended)

```powershell
powershell -ExecutionPolicy Bypass -File tools\setup-android-tools.ps1
```

What it does (idempotent):

1. Finds Unity 6000.5.9f1 or downloads/install the standalone Windows installer for it.
2. Installs the Android Build Support player module if
   `Editor\Data\PlaybackEngines\AndroidPlayer\UnityEditor.Android.Extensions.dll` is missing.
3. Downloads Unity's Android SDK/NDK/OpenJDK archives using the official release metadata
   endpoint and extracts them to `%LOCALAPPDATA%\OpenEmpires\AndroidTools`:
   - `SDK\` (platforms, build-tools, platform-tools, cmake, cmdline-tools, licenses)
   - `NDK\` (r27c)
   - `OpenJDK\` (17.0.18+8)
4. Verifies java/keytool, NDK clang, adb, aapt2, android-36/android-37.0 platforms, CMake.

The editor/module installers need Windows UAC elevation. The tool archives go to the user
profile and need no admin rights. If toolchain downloads fail, the Unity release API JSON is
saved under `%LOCALAPPDATA%\OpenEmpires\downloads` and can be inspected.

**Coverage note (M01):** the environment on this machine was installed with the manual
equivalent (Option B) before this script existed. `setup-android-tools.ps1` was then run in
idempotent mode and all verification checks passed; its fresh-machine download/install
branch has not been exercised end-to-end. Validate that branch the next time it is used on a
new machine.

### Option B — manual (what was done during M01)

1. From the Unity 6000.5.9f1 release metadata
   (`https://services.api.unity.com/unity/editor/release/v1/releases?limit=1&version=6000.5.9f1&platform=WINDOWS&architecture=X86_64`):
   - Editor: `https://download.unity3d.com/download_unity/b57deb96f08d/Windows64EditorInstaller/UnitySetup64-6000.5.9f1.exe`
   - Android player module:
     `https://download.unity3d.com/download_unity/b57deb96f08d/TargetSupportInstaller/UnitySetup-Android-Support-for-Editor-6000.5.9f1.exe`
2. Install both silently (`<installer>.exe /S`). The editor installs to
   `C:\Program Files\Unity 6000.5.9f1`; the module lands in
   `...\Editor\Data\PlaybackEngines\AndroidPlayer`.
3. The Android player module does **not** include SDK/NDK/JDK. The release metadata lists
   them as `android` submodules:
   - OpenJDK zip -> extract into `OpenJDK\`
   - `android-sdk-ndk-tools` submodules:
     - `android-ndk-r27c-windows.zip` -> extract, rename `android-ndk-r27c` to `NDK`
     - `cmake-3.22.1-windows.zip` -> `SDK\cmake\3.22.1`
     - `build-tools_r36_windows.zip` -> `SDK\build-tools\36.0.0` (zip root `android-16`)
     - `platform-tools_r36.0.0-win.zip` -> `SDK\` (keeps `platform-tools` folder)
     - `platform-34-ext7_r02.zip`, `platform-36_r02.zip`, `platform-37.0_r02.zip` -> `SDK\platforms\`
     - `commandlinetools-win-12266719_latest.zip` -> `SDK\cmdline-tools\16.0`
4. On this machine the shell is UAC-filtered and cannot write into Program Files, so the
   archives were extracted to `C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\` instead.
   Unity is pointed there via environment variables and EditorPrefs (see below).
5. Android SDK licenses were copied from `%LOCALAPPDATA%\Android\Sdk\licenses` into the new
   `SDK\licenses`.

Tools on this machine:

```
SDK  C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\SDK
NDK  C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\NDK
JDK  C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\OpenJDK
```

### How Unity finds the external tools

Unity 6000.5.9f1's Android player resolves tools (verified by inspecting
`UnityEditor.Android.Extensions.dll`):

- SDK: EditorPrefs `AndroidSdkRoot` / env `ANDROID_SDK_ROOT` (and `ANDROID_HOME`)
- NDK: EditorPrefs `AndroidNdkRootR27C` / env `ANDROID_NDK_ROOT` (or `ANDROID_NDK_HOME`)
- JDK: EditorPrefs `Jdk17.0.18+8Path` / env `JAVA_HOME`

`tools/build-android.ps1` sets the environment variables for the Unity process, and
`Assets/Editor/AndroidBuild.cs` writes the EditorPrefs keys if the tools are not embedded in
`AndroidPlayer\`. If you open Unity manually, run a build once through the script (or set the
paths in **Edit > Preferences > External Tools > Android**) so the Editor remembers them.

## 2. Open/import the project

Open `Open Empires/` in Unity Hub with Unity 6000.5.9f1, or run the CLI build directly (it
imports on first launch). First import resolves packages (URP 17.5.0, Input System 1.20.0,
uGUI/TMP 2.5.0, Entities 6.5.0, git packages) and can take 10-20 minutes. The M01 build
uses `-buildTarget Android`.

Compile status after M01 fixes: the only compile errors encountered were in the new touch
script (`MouseState` buttons are a bitmask, not `leftButton`/`rightButton` fields); that was
fixed by using `MouseState.WithButton(MouseButton.Left/Right)`. The original 154 scripts
compile unchanged.

Expected non-fatal log noise (present upstream / during import, not build failures):

- `Assembly reference Packages/com.unity.entities/Unity.Scenes.Editor/.../Unity.Properties.Internals.asmref has no target assembly definition` (Entities package/editor mismatch warning).
- UPM overrides in `logs/unity-android-build.log`: burst 1.8.30, scriptablebuildpipeline 2.6.1,
  test-framework.performance 3.5.0, nuget.newtonsoft-json 3.2.2, searcher 4.9.5 (the editor
  enforces newer minimums than the lock file).
- Licensing handshake messages `Failed to handshake to channel "LicenseClient-Betto"` at
  startup are transient; licensing subsequently initializes and resolves entitlements.
- Unity prints "requires Windows 10 Version 21H1 (build 19043)" on this machine
  (build 19041). The editor still runs; treat this as a host requirement warning.

## 3. Build the APK

```powershell
powershell -ExecutionPolicy Bypass -File tools\build-android.ps1 -CreateKeystoreIfMissing
```

- `-ReleaseBuild` builds a non-development player (M01 default is development, with readable
  Unity logs in logcat).
- `-AllowDebugging` adds `BuildOptions.AllowDebugging` (needed only for attaching a debugger).
- `-Output <path>` changes the APK path.
- The script deletes any stale APK before launching Unity and returns non-zero if Unity fails
  or no APK is produced.
- Unity is launched as:
  ```
  Unity.exe -batchmode -nographics -quit -accept-apiupdate
    -projectPath "<repo>\Open Empires" -buildTarget Android
    -executeMethod OpenEmpires.EditorTools.AndroidBuild.BuildFromCommandLine
    -logFile "<repo>\logs\unity-android-build.log"
  ```
- Outputs: `builds\OpenEmpires-M01.apk`, `logs\unity-android-build.log`,
  `logs\build-result.json`, `logs\build-wrapper-console.log`.
- The same build is available in the Editor menu: **OpenEmpires > Android > Build Development APK**.

Configured player settings (enforced by `AndroidBuild.cs`):

| Setting | Value |
|---|---|
| Application ID | `com.openempires.game` |
| Product / company | Open Empires / OpenEmpires |
| Version | 0.1.0, versionCode 1 |
| Scripting backend | IL2CPP |
| Architecture | ARM64 only (universal APK, no per-ABI split) |
| Orientation | LandscapeLeft default; landscape left+right allowed; portrait disabled |
| Graphics API | OpenGL ES 3 (URP) |
| Render pipeline | URP 17.5.0; Android default quality 0 "Mobile" -> `Mobile_RPAsset` |
| Min / target SDK | API 26 / API 36 (Unity 6000.5.9f1 raised the project's min SDK from 25 to 26 during the first settings save; target = automatic) |
| Package format | APK (`buildAppBundle = false`) |
| Build type | Development (`BuildOptions.Development`) |
| Signing | dev keystore if present, else Unity debug keystore |
| Internet permission | forced on (existing multiplayer feature; local play ignores it) |

### Development keystore

`tools/keystore/openempires-dev.keystore` (PKCS12, RSA 2048, 10000 days) is generated the
first time `-CreateKeystoreIfMissing` is used. Defaults (dev only, also documented in AGENTS.md):

- alias `openempires`
- store password / key password `openempires`
- DN `CN=OpenEmpires Development, OU=Development, O=OpenEmpires, L=Dev, ST=Dev, C=ES`

Override with `OPENEMPIRES_KEYSTORE`, `OPENEMPIRES_KEYALIAS`, `OPENEMPIRES_KEYSTORE_PASS`,
`OPENEMPIRES_KEYALIAS_PASS` environment variables. Never reuse this keystore for production.
It is committed only so development builds are reproducible.

Verify a built APK (SDK build-tools):

```powershell
& 'C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\SDK\build-tools\36.0.0\apksigner.bat' verify --verbose --print-certs builds\OpenEmpires-M01.apk
```

## 4. Install and test on BlueStacks

BlueStacks on this machine: **BlueStacks Desktop 16.0.3.1018**, Android 16 / API 36, user
instance `Baklava64_u1`, guest 1600x900, ABI list `x86_64,x86,arm64-v8a` (so the ARM64 APK
can be installed), ADB at **127.0.0.1:6610**. Other tooling available: Android Studio SDK/adb.

Important launch details (verified in M01):

- Launch BlueStacks with the Start Menu shortcut semantics
  `HD-Player.exe --guest --present=embed --chrome=windows`. Using
  `HD-Player.exe --instance Baklava64` only opens the shell (animated wallpaper, no Android
  guest, no ADB, non-functional settings), which is why it must not be used.
- ADB is a **per-instance** setting. Set
  `bst.instance.Baklava64_u1.enable_adb_access="1"` in
  `%LOCALAPPDATA%\BlueStacks_polar\instances\Baklava64_u1.conf` (close BlueStacks first),
  restart, and the guest ADB port in that file (currently `adb_port="6610"`) is forwarded
  from localhost. The global `bst.enable_adb_remote_access` should stay `0`.
- Connect: `adb connect 127.0.0.1:6610` (SDK platform-tools). `test-bluestacks.ps1` reads
  the instance conf and tries the per-instance port automatically.
- The Android 16 guest is fully booted only when the normal home screen (Play Store, O.A.D.,
  dock) is visible; the animated gradient wallpaper without launcher icons is the shell
  waiting for a guest, not a booted device.

```powershell
# Start BlueStacks if needed, wait for boot, install, launch, capture menu screenshot
powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -StartBlueStacks

# Tap scripted menu coordinates, then require the local-match marker in logcat
powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -Taps "x,y","x,y" -ExpectGameStart
```

The script:

1. finds adb (Android SDK platform-tools, fall back BlueStacks HD-Adb),
2. optionally starts BlueStacks, tries common localhost ADB ports (5555, 5556, 5565, 5575, ...)
   when no device appears, waits for `sys.boot_completed=1`,
3. `adb install -r builds\OpenEmpires-M01.apk` (use `-Reinstall` to uninstall first),
4. clears logcat, launches via `monkey -p com.openempires.game`,
5. screenshots (`menu.png`, after taps `after-taps.png`), captures logcat/pid,
6. checks `[SyncCheck] Tick0 Checksum=` with `-ExpectGameStart`.

Touch controls (see `docs/ARCHITECTURE.md` for implementation):

| Gesture | Effect | Verified in M01 |
|---|---|---|
| Tap | Left click: select unit/building, place building, confirm cast | yes (Town Center + villager; includes brief adb `input tap`) |
| One-finger drag | Left-button drag: box select, wall/placement drag | yes (5 villagers box-selected) |
| Long press (~0.5 s) | Right click: move, gather, attack, set rally, cancel placement | yes (villager move order) |
| Two-finger drag | Pan camera | yes (raw multitouch event test, selection preserved) |
| Pinch | Zoom | yes (raw multitouch event test, selection preserved) |
| UI touch | Native uGUI touch (buttons, minimap, info panels) | yes (menu flow to Single Player -> 1v1) |

Tapping UI in-game does not move the camera; edge scrolling is disabled on mobile. The
minimap is a uGUI panel; touches starting on it are left to the UI layer (they are not
converted to the virtual mouse), so minimap mouse-drag behaviour is not part of the M01
validated set. Use two-finger pan instead.

Menu coordinates on the 1600x900 BlueStacks guest: **Single Player** is at about `531,594`
and **1v1** in the mode picker at about `531,519`. The auto-start command is:

```powershell
powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -Serial 127.0.0.1:6610 `
    -Reinstall -Taps "531,594;531,519" -ExpectGameStart
```

The script requires the `[SyncCheck] Tick0 Checksum=` marker in logcat before declaring
the local match started. It polls for up to `-GameStartTimeoutSeconds` (default 60) because
the first gameplay frame on BlueStacks can take 10-20 s while the map is generated; a
screenshot taken immediately after tapping 1v1 can still show the mode picker. Each tap is
held for `-TapDurationMs` (default 80 ms, via `input swipe x y x y ms`) for reliable uGUI
touch handling; use `-TapDurationMs 0` for the fast `input tap` command.

### Synthetic multi-touch verification

`adb shell input` supports one pointer only. BlueStacks exposes a standard protocol-B
touchscreen at `/dev/input/event4` ("BlueStacks Virtual Touch"); the Android shell user is
in the `input` group. `tools\invoke-android-multitouch.ps1` auto-detects the device and
coordinate range and sends two-finger pan/pinch gestures with `sendevent`:

```powershell
powershell -ExecutionPolicy Bypass -File tools\invoke-android-multitouch.ps1 -Gesture Pan
powershell -ExecutionPolicy Bypass -File tools\invoke-android-multitouch.ps1 -Gesture Pinch
```

This is a test-only tool; real production devices usually require root to write the input
device. The verified M01 run used raw coordinates mapped as `pixel / screenSize * 32767`
(the device max is 32767), 15 steps of movement with 30 ms pauses, and screenshots
before/after.

### Performance-test JSON side effect

Unity's `com.unity.test-framework.performance` package cleans up
`Assets/Resources/PerformanceTestRunInfo.json` and `PerformanceTestRunSettings.json` during
player builds/tests. Those files exist upstream (tracked) but are generated artifacts; a
Unity build may delete or rewrite them. M01 restored them with
`git checkout -- "Open Empires/Assets/Resources/PerformanceTestRun*.json*"` after the last
Unity run. This has no effect on gameplay; do not treat their disappearance as a regression
of the Android changes.

## 5. Logs and diagnostics

```powershell
powershell -ExecutionPolicy Bypass -File tools\collect-logs.ps1            # local + device
powershell -ExecutionPolicy Bypass -File tools\collect-logs.ps1 -Bugreport
powershell -ExecutionPolicy Bypass -File tools\collect-logs.ps1 -NoDevice  # local only
```

Artifacts:

- `logs\unity-android-build.log` — full Unity import/build log
- `logs\build-result.json` — machine-readable result, sizes, signing/arch info
- `logs\build-wrapper-console.log` — wrapper script output
- `logs\captures\<timestamp>\` — logcat, filtered logcat, getprop, package/activity/window
  dumps, screenshot, local Unity logs
- `logs\unity-import.log` — first manual import (M01 audit)

Useful markers in logcat:

- `[SyncCheck] Map=... Players=...` and `[SyncCheck] Tick0 Checksum=...` => local match created
- `[AndroidBuild]` — editor-side only (Unity Editor log, not device)
- `SinglePlayerAnalytics`, `[Network]` — check no network dependency errors

## 6. Unity tests

```powershell
powershell -ExecutionPolicy Bypass -File tools\run-tests.ps1
```

Runs Unity `-batchmode -runTests -testPlatform EditMode` against
`Assets/Tests/EditMode`, writing `logs\tests-EditMode.xml` and `logs\unity-tests-EditMode.log`.
Results are recorded in `docs/HANDOFF.md`.

## 7. Common issues

| Symptom | Cause / fix |
|---|---|
| "Android Build Support is NOT installed" | The player module was not installed for the exact editor. Run `tools\setup-android-tools.ps1` or install the module for 6000.5.9f1. |
| "Project version mismatch" / editor offers downgrade | You opened the project with 6000.4.1f1. Use `C:\Program Files\Unity 6000.5.9f1\Editor\Unity.exe`. |
| SDK/NDK/JDK not found | Export `ANDROID_SDK_ROOT`, `ANDROID_NDK_ROOT`, `JAVA_HOME` to the `%LOCALAPPDATA%\OpenEmpires\AndroidTools` folders (the build script does this), or set them in Preferences > External Tools. |
| Access denied extracting archives into `AndroidPlayer` | The shell is not elevated. Use the user-writable AndroidTools folder (see above). |
| `adb` does not see BlueStacks | Make sure the guest is booted (real launcher, not the gradient shell), ADB access is enabled for the instance (`bst.instance.Baklava64_u1.enable_adb_access="1"` in `%LOCALAPPDATA%\BlueStacks_polar\instances\Baklava64_u1.conf`), then connect to the `adb_port` in that file (6610 here). The test/collect scripts auto-detect it; Android SDK adb is required. |
| Build hangs with `Application.AssetDatabase Initial Refresh Start` | First package resolution/import takes minutes (network + built-in package extraction). Do not kill it prematurely. |
| "Scripts have compiler errors" | Check `logs\unity-android-build.log` for `error CS`; fix and rerun. |

## 8. M01 verification record

See `docs/HANDOFF.md` for the exact commands run, APK hash, BlueStacks evidence and the
remaining limitations. `docs/evidence/m01/` contains the raw tool outputs, test XML,
logcat excerpt and screenshots.

## 9. References used during M01

- Unity 6000.5.9f1 release metadata (editor, Android module, SDK/NDK/OpenJDK URLs):
  <https://services.api.unity.com/unity/editor/release/v1/releases?version=6000.5.9f1&platform=WINDOWS&architecture=X86_64>
- Unity manual, Android environment setup: <https://docs.unity3d.com/Manual/android-sdksetup.html>
- BlueStacks support, "How to Use BlueStacks Desktop with AI Agents" (describes enabling
  "Connect to Android at 127.0.0.1" under Settings > Advanced, which maps to per-instance ADB
  access on BlueStacks Desktop 16):
  <https://support.bluestacks.com/hc/en-us/articles/50160237316237-How-to-Use-BlueStacks-Desktop-with-AI-Agents>

## 10. Valley art pilot builds (M02–M04)

The graphic pilots have their own wrappers and do not initialize gameplay; see
`docs/GRAPHICS_PIPELINE.md` for the scene, texture and Blender workflow. From the repository
root:

```powershell
powershell -ExecutionPolicy Bypass -File tools\preview-valley.ps1 -M04
powershell -ExecutionPolicy Bypass -File tools\build-valley.ps1 -M04
powershell -ExecutionPolicy Bypass -File tools\test-valley.ps1 -M04 -Apk "builds\OpenEmpires-M04-<stamp>.apk"
```

M04 uses the ValleyM03 scene and `com.mojantino.valle`; M03 build/test commands remain valid.
For BlueStacks profiling, keep the app in “Pantalla completa” so it logs `Valley ready ... 1600x900`
instead of the smaller windowed size, and repeat with `-Installed` when the APK is already
installed.
