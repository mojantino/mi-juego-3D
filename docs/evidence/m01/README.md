# Mission 01 — Android verification evidence

This folder preserves the proof that the M01 APK was built, signed, installed and actually
run on BlueStacks. The raw 1600x900 PNG captures and full logcat files are in the ignored
`logs/` folder for this session; the 1280x720 JPEGs here are thumbnails of the key frames.

## Deliverable

| Item | Value |
|---|---|
| APK | `builds/OpenEmpires-M01.apk` (ignored by git; present on disk) |
| Size | 148,913,545 bytes (141.9 MB) |
| SHA-256 | `FEB82793A8A431AE3829A14F6DE6A904EC83572967AC3193C7122AD21672DD4D` |
| Built | 2026-12-17 13:49:01 UTC by Unity 6000.5.9f1 (`b57deb96f08d`) |
| Build type | Development player (`BuildOptions.Development`) |
| Package | `com.openempires.game`, version 0.1.0, versionCode 1 |
| Backend / ABI | IL2CPP (ARM64), native code `arm64-v8a` only |
| min / target SDK | 26 / 36 |
| Orientation | landscape (`android:screenOrientation=0` in the manifest; phone is held landscape) |
| Graphics | OpenGL ES 3, URP 17.5.0, Android quality 0 "Mobile" -> `Mobile_RPAsset` |
| Signing | APK Signature Scheme v2 (single signer, dev keystore) |
| Signer cert SHA-256 | `856932bd5f8a82e240dc82aaa6ceb51879f27ab360f8c666c1a47ba2dedd1652` |
| Certificate DN | `CN=OpenEmpires Development, OU=Development, O=OpenEmpires, L=Dev, ST=Dev, C=ES` |

See `apk-sha256.txt`, `apk-signing.txt`, `apk-manifest.txt` and `build-result.json` in this
folder for the raw tool output. The keystore is development-only
(`tools/keystore/openempires-dev.keystore`, passwords documented in
`docs/BUILD_ANDROID.md`); it is not for production.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File tools\build-android.ps1
```

- Unity exit code 0, build result **Succeeded**, 0 errors, 75 warnings, 143.1 s (incremental;
  the first clean import+IL2CPP+Gradle build took 21.3 minutes / 1051 s).
- Gradle 9.1.0 / Android Gradle Plugin 9.0.0, NDK r27c (27.2.12479018), OpenJDK 17.0.18+8,
  Android SDK build-tools 36.0.0 / platforms 34,36,37.0.
- The wrapper now exits 0 on success. (The first build's outer shell job reported exit 1
  because Windows PowerShell 5.1 treats native stderr as error records with
  `$ErrorActionPreference='Stop'`; the scripts now use `Continue` and check exit codes/files
  explicitly.)

## Unity tests

`powershell -ExecutionPolicy Bypass -File tools\run-tests.ps1`:

- **17 total, 17 passed, 0 failed, 0 skipped, 0 inconclusive** (EditMode).
- Full NUnit XML: `editmode-tests.xml`.

## BlueStacks device/runtime run

Device: BlueStacks Desktop 16.0.3.1018, instance `Baklava64_u1`, Android 16 (API 36),
1600x900, density 240, `ro.product.cpu.abilist = x86_64,x86,arm64-v8a`, ADB at
`127.0.0.1:6610`. Launch via the correct `--guest --present=embed --chrome=windows` args.

Commands (see `docs/ROADMAP.md` and `docs/BUILD_ANDROID.md` for details):

```powershell
# launch, hold-tap Single Player, hold-tap 1v1, poll for the local match marker,
# screenshot the match
powershell -ExecutionPolicy Bypass -File tools\test-bluestacks.ps1 -Serial 127.0.0.1:6610 `
  -Taps "531,594;531,519" -ExpectGameStart -LaunchWaitSeconds 30 -TapWaitSeconds 5 `
  -GameStartTimeoutSeconds 90 -TapDurationMs 80
```

Install sequence: the final APK was installed after an `adb uninstall` of the previous
build in the preceding harness run (`20261217-145011-bluestacks/install.txt`: Success), so
its first launch used clean app data. The passing command above re-installed the same APK
over itself, launched it, started a local match and captured the evidence.

Result of the passing run: **PASS** — package running, local match marker found.

Evidence from logcat (full excerpt in `local-match-synccheck.txt`):

```
14:56:48.200 W Unity : [SyncCheck] Map=Albion Lowlands MapSeed=917850887 Players=2 Teams=[0,1] AI=[1]
14:56:48.206 W Unity : [SyncCheck] Tick0 Checksum=0159C7A1
14:56:48.207 I Unity : [SyncCheck] tick=0 units=40:E035F814 blds=2:00007D01 teams=00000001 resNodes=2214:DD9D2FED playerRes=26CBDC38
```

No relay server was running; the Rust backend was not started. The local match was created
by `NetworkManager.StartSinglePlayerWithBots` -> `IsMultiplayer=false` -> local
`Simulation.Tick()`. The in-game debug overlay showed 0 errors (the red error counter stayed
at 0). The only `E Unity` line found in logcat is a non-fatal Play Core asset-pack
`ClassNotFoundException` (asset packs are not used).

### Touch controls exercised (all on the final APK)

| Check | How | Result |
|---|---|---|
| Menu UI touch | 80 ms held taps on Single Player and 1v1 (`test-bluestacks.ps1`) | menu opens, local match starts |
| Fast tap selection | `adb shell input tap 800 280` on the Town Center | Town Center selected (info panel visible) |
| Fast tap selection | `adb shell input tap 880 335` on a villager | Villager selected (50/50 HP, build panel) |
| One-finger box select | `adb shell input swipe 850 280 995 360 500` | 6 villagers selected |
| Long-press command | `adb shell input swipe 1100 480 1100 480 750` | move order issued; selection kept; villagers move |
| Two-finger pan | `tools\invoke-android-multitouch.ps1 -Gesture Pan` (raw event4, 15 steps) | camera pans; selection kept |
| Pinch zoom | `tools\invoke-android-multitouch.ps1 -Gesture Pinch -ZoomDelta 250` | camera zooms in; selection kept |

The quick-tap path was fixed during M01: a tap that begins and ends between two Update calls
(the default `adb input tap`) was originally missed by polling. The bridge now uses an
InputAction on `<Touchscreen>/primaryTouch/press` to detect taps that polling did not see;
after rebuilding, the two fast-tap checks above passed.

## Screenshot index

1. `01-main-menu.jpg` — app launched, main menu.
2. `02-local-match-1v1.jpg` — local 1v1 match (0:02 game clock, touch hint).
3. `03-tap-select-town-center.jpg` — fast tap selected the Town Center.
4. `04-tap-select-villager.jpg` — fast tap selected a villager.
5. `05-drag-box-select.jpg` — one-finger drag selected 6 villagers.
6. `06-long-press-move-order.jpg` — long press issued a move order.
7. `07-pan-before.jpg` / `08-pan-after.jpg` — two-finger pan before/after.
8. `09-pinch-before.jpg` / `10-pinch-after.jpg` — pinch zoom before/after.

## Remaining limitations (not hidden)

- Verification was on BlueStacks Desktop 16 (x86_64 host with arm64-v8a translation), not on
  a physical ARM64 phone.
- Only local single-player was validated. Online multiplayer/relay, analytics endpoints,
  settings menus, the native on-screen keyboard for name/chat fields, and the minimap's
  mouse-drag interaction were not part of M01's validated set.
- No camera rotation gesture; advanced commands (attack-move, patrol, garrison, etc.) still
  need their existing UI buttons or keyboard. Long press maps right-click.
- ARM64 only; no ARMv7/x86_64 APK. No release build/performance profiling/AAB.
- APK is ~142 MB; graphics/assets were intentionally not redesigned or optimized.
- 75 build warnings and the Unity "Windows 10 21H1 required" host warning were not
  eliminated; they did not block this build.
