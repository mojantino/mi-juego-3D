# M03 — Valle del Fresno · 17 de diciembre de 2026

Estado validado en BlueStacks. Último código del jugador ee73db0 sobre 5599a26, etiqueta local m03-before-refinement. Los commits de M03 permanecen locales. El proyecto conserva Valley.unity, los APK M01/M02 y los sistemas de simulación. El piloto gráfico no inicia una partida.

- Abrir Open Empires/Assets/Scenes/ValleyM03.unity y pulsar Play. Cámara ortográfica, botón central y rueda o dos dedos. En el Inspector, Detail selecciona el perfil y shadowRange la distancia de sombras.
- APK builds/OpenEmpires-M03-20261217-161755.apk, com.mojantino.valle, 148853892 bytes, SHA-256 B13CF92A8B4B5CCFA29082394A75DBF30F269A5FF2FD73CDBC8992F3A3A44863. Instalación limpia y observación mediante logcat y capturas. 0 errores y 5 avisos de compilación. Se conserva la excepción de inicio AssetPackManager, sin bloqueo observado. Pruebas EditMode 17/17.
- Muestras de 20 segundos en BlueStacks a 1600 × 900. Bajo 59,85 FPS, medio 48,90 y alto 46,90. Un intervalo de 50 ms en medio y otro en alto. Queda por comprobar estabilidad en un teléfono. Pan y Pinch comprobados en alto, también el movimiento del agua con cámara fija.
- En la raíz ejecutar powershell -ExecutionPolicy Bypass -File tools/build-valley.ps1 -M03. Ver GRAPHICS_PIPELINE.md para Blender, capturas y validación. Comprobar el movimiento con tools/check-valley-motion.ps1. Abrir evidence/m03/comparar.html en un navegador local para alternar los tres perfiles. Datos en PERFORMANCE.md y modelos en ASSET_INVENTORY.md.
- Cambios en Assets/Valley/M03, Grove.cs, River.cs, ValleyBatch.cs, ValleyPilot.cs, Editor/ValleyPreview.cs, Assets/Editor/AndroidBuild.cs y tools. Las variantes de árboles y las rocas admiten instancing. Falta medir los lotes efectivos de URP. No se añadió ocultación dinámica. Las unidades y los edificios son los originales.
- Próxima tarea para DeepSeek: perfilar el APK en un teléfono ARM64 en modo medio durante un recorrido de dos minutos con zoom. Registrar tiempo de CPU, GPU y lotes. Comparar una variante con menos tarjetas en el LOD lejano y otra con sombras más cortas, conservando el mismo encuadre. Revisar también el musgo en los salientes y el cruce de tarjetas a zoom máximo. No trasladar aún los adornos al mapa de partida.

## Registro de iteraciones

M03.1 Canopy.cs y Vale.shader. Doce variantes, dos LOD, instancing habilitado. Primer render 67 ms para cinco vistas y lectura. Corregir ápices que atraviesan la copa, estratos y cascada.
M03.2 Blender 5.3 con tools/sculpt-crags.py produjo art/m03/Gneiss.blend y seis OBJ de 266 triángulos. Gneiss.cs y Vale.shader. Vista de estratos 100 ms. Bajar el contraste repetitivo y corregir roca flotante en el salto.
M03.3 Flow.cs, River.cs, Current.shader y cambios de escarpe. Dos láminas, máscara de contacto con rocas y ondas de impacto. 90 ms en editor, río demasiado oscuro. Siguiente: aclarar remansos, acercar detalle al suelo y revisar iluminación.
M03.4 Meadow.cs, ValleyBatch.cs, iluminación y perfiles. Vista con hierba 79 ms. El acercamiento muestra el depósito de piedra parcialmente oculto. Siguiente paso: despejarlo y romper contorno de caída. Compilar con tools/build-valley.ps1 -M03.
M03.5 Editor verificado. Piedra desplazada y repisas laterales en el salto. 84 ms, 327 celdas de río y 134 de acantilado comprobadas. Siguiente paso: instalar y observar los tres perfiles del APK com.mojantino.valle.
M03.6 Validación terminada en BlueStacks. Ver resultados arriba.

# M02 — Valle del Fresno | 17 de diciembre de 2026

Piloto gráfico instalado y observado en BlueStacks. La integración con partidas y la revisión artística final siguen pendientes. Base recuperable badbcb0, etiqueta m02-before-valley. Último código de jugador validado 7956290. Las mejoras posteriores de verificación del editor y ADB no cambian el jugador.

- Abrir Open Empires/Assets/Scenes/Valley.unity y pulsar Play. La generación es determinista. No hay menú ni simulación en este APK. La escena ordinaria y los controles de la partida no cambian.
- builds/OpenEmpires-M02-20261217-154214.apk, paquete com.openempires.valley, 148816636 bytes. SHA-256 3AD7A7B290B2BF1D90E88F5282EA583674AD1AFF98C715080192E2369777FCEE. Se comprobó el hash original del APK M01. Unity 6000.5.9f1 informó 0 errores y 5 avisos de compilación.
- Instalación limpia con ADB. En evidence/m02 están M01.png, las iteraciones, las capturas level0 a level2, los registros de arranque y SurfaceFlinger y las pruebas Pan y Pinch. Las tres muestras de unos 20 s rondaron 60 FPS. Ver PERFORMANCE.md para resolución, limitaciones y excepción de Play Core. EditMode 17/17. El render de comprobación verifica 327 celdas de río y 134 de acantilado, centro transitable y MeshCollider compartido.
- Historial de trabajo: a5f8e74 auditoría, f2bbd96 relieve, c0935fc vegetación, 5bbf0fb río y materiales, 89cc485 atmósfera y perfiles, 7956290 composición y APK. Las rutas y comandos están en GRAPHICS_PIPELINE.md y ASSET_INVENTORY.md. La comparación visual está en ART_DIRECTION.md.
- Siguiente tarea exacta para DeepSeek: en Assets/Valley/Water.shader variar la anchura y el ritmo de la espuma de la caída. Comparar desde la cámara inicial y el zoom de Pinch.png con tools/preview-valley.ps1 y una nueva compilación fechada. Después refinar roca, copas y respuesta especular, separar afluentes y lagos y validar en ARM64 físico antes de trasladar a partida. En esa integración habrá que registrar huellas y recursos en MapData y comprobar rutas, sin alterar los mapas actuales.

---

# HANDOFF — Mission 01 (Android)

Last updated: 2026-12-17 (Europe/Madrid)

## Status: M01 COMPLETE (validated on BlueStacks)

- Repository audited; Unity project is `Open Empires/`.
- The required editor is **Unity 6000.5.9f1** (project version). Only 6000.4.1f1 existed
  initially; 6000.5.9f1 standalone + Android Build Support were installed, plus the missing
  SDK / NDK r27c / OpenJDK 17.0.18+8 in a user-writable folder.
- All existing scripts compile unchanged. One compile error in the new touch code
  (`MouseState` button bitfield) and one runtime input bug (fast taps missed by polling) were
  fixed.
- Minimal touch bridge implemented; desktop/WebGL paths untouched.
- **Deliverable APK**: `builds/OpenEmpires-M01.apk`,
  **148,913,545 bytes**, SHA-256
  `FEB82793A8A431AE3829A14F6DE6A904EC83572967AC3193C7122AD21672DD4D`.
  Development build, signed (v2, dev keystore), ARM64/IL2CPP, landscape, OpenGLES3, URP
  Mobile_RPAsset, min/target SDK 26/36.
- **BlueStacks validation (final APK)**: installed on BlueStacks Desktop 16 (Android 16,
  1600x900, arm64-v8a supported translation); menu opened; Single Player -> 1v1 started a
  local match with no relay server. Logcat markers:
  `[SyncCheck] Map=Albion Lowlands Players=2` and `[SyncCheck] Tick0 Checksum=0159C7A1`.
  Fast tap, box select, long-press move order, two-finger pan and pinch zoom were exercised
  on the final APK. See `docs/evidence/m01/README.md` and the images there.
- **Unity EditMode tests**: 17/17 passed (`logs/tests-EditMode.xml`, copy in
  `docs/evidence/m01/editmode-tests.xml`).
- No claim is made for online multiplayer, physical ARM64 devices, release builds, or
  minimap touch-drag — see Limitations.

## Environment (verified)

See `AGENTS.md` for the full table and `docs/BUILD_ANDROID.md` for the recipe.

- Unity: `C:\Program Files\Unity 6000.5.9f1\Editor\Unity.exe` (standalone; NOT registered in
  Unity Hub). The pre-existing 6000.4.1f1 editor was not used for this project.
- Android Build Support: `...\Editor\Data\PlaybackEngines\AndroidPlayer`
- Android SDK/NDK/JDK (user profile, no admin needed):
  `C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\{SDK,NDK,OpenJDK}`
  - SDK platforms 34/36/37.0, build-tools 36.0.0, platform-tools 36.0.0, cmake 3.22.1,
    cmdline-tools 16.0, licenses copied from the Android Studio SDK.
  - NDK r27c (27.2.12479018); OpenJDK 17.0.18+8.
- Build script exports `ANDROID_SDK_ROOT`, `ANDROID_NDK_ROOT`/`ANDROID_NDK_HOME`,
  `JAVA_HOME`; `AndroidBuild.cs` persists the matching EditorPrefs keys
  (`AndroidSdkRoot`, `AndroidNdkRootR27C`, `Jdk17.0.18+8Path`).
- BlueStacks: `C:\Program Files\BlueStacks_polar\HD-Player.exe` (Desktop 16.0.3.1018,
  Android 16/API 36, 1600x900, density 240, ABI `x86_64,x86,arm64-v8a`), instance
  `Baklava64_u1`, ADB `127.0.0.1:6610`.
- Windows 10 Pro 19041: Unity 6000.5.9f1 prints "requires Windows 10 21H1 (build 19043)";
  the editor still works. Treat as a host warning.

### Important BlueStacks gotchas (for future agents)

- **Launch with the shortcut args** `HD-Player.exe --guest --present=embed --chrome=windows`.
  `HD-Player.exe --instance Baklava64` opens only the shell (animated gradient wallpaper,
  no Android guest, no ADB, unresponsive settings).
- ADB is configured **per instance** in
  `%LOCALAPPDATA%\BlueStacks_polar\instances\Baklava64_u1.conf`:
  `bst.instance.Baklava64_u1.enable_adb_access="1"` and `adb_port="6610"`. Edit with
  BlueStacks closed, then launch. Global `bst.enable_adb_remote_access` stays `0`.
- Use Android SDK `adb.exe` (protocol 41). BlueStacks' bundled `HD-Adb.exe` is protocol 36
  and its auto-started server conflicts with the SDK adb server; the scripts avoid using it.
- A booted guest shows the real Android launcher (Play Store, O.A.D., dock). The animated
  color wallpaper with no launcher/status bar means the guest did not start.
- Unity is slow to show the first gameplay frame (~7-20 s after the 1v1 tap while the map is
  generated). The menu can still be on screen during that time. Poll logcat for
  `[SyncCheck] Tick0 Checksum=`; do not judge startup from an immediate screenshot.
- `adb shell input tap` (down+up inside one frame) is occasionally missed by uGUI. The test
  script uses 80 ms held taps by default (`input swipe x y x y 80`) and polls for the match
  marker. The in-game bridge also handles fast taps (see below).

## What changed

### Runtime (Android only at runtime)

- `Assets/Scripts/Core/MobileTouchInput.cs` — virtual Mouse bridge created only on
  `Application.isMobilePlatform`:
  - tap = left click; one-finger drag = box select/placement drag
  - 0.5 s long press = right click (move/gather/attack/cancel placement)
  - two-finger drag = camera pan; pinch = zoom
  - UI touches ignored (uGUI handles them natively)
  - fast taps that fall between two Update calls are caught by an InputAction on
    `<Touchscreen>/primaryTouch/press` and synthesized as left click+release
  - fading Spanish gesture hint for the first 30 s of a match
- `Assets/Scripts/Core/VirtualCursor.cs` — added `SetPositionImmediate`.
- `Assets/Scripts/Units/UnitSelectionManager.cs` — added `SyncPointerPosition` and
  `CancelCurrentSelectGesture`.
- `Assets/Scripts/Camera/RTSCameraController.cs` — added `PanByScreenDelta` and
  `AddZoomInput`; mobile disables edge scroll.

### Build/tooling

- `Assets/Editor/AndroidBuild.cs` — menu/CLI build, settings enforcement, external tool
  configuration, `logs/build-result.json` (reports the Android quality-0 pipeline, i.e.
  `Mobile_RPAsset`).
- `tools/build-android.ps1`, `tools/setup-android-tools.ps1`, `tools/run-tests.ps1`,
  `tools/collect-logs.ps1`, `tools/test-bluestacks.ps1`,
  `tools/invoke-android-multitouch.ps1`, `tools/_common.ps1`,
  dev keystore under `tools/keystore/`.
- Android config enforced: bundle `com.openempires.game`, ARM64, IL2CPP, landscape,
  OpenGLES3, APK, development build, version 0.1.0/code 1, dev-keystore signing.
  Unity 6.5 raised min SDK from 25 to 26 automatically during the first settings save.
- URP remains active: Android default quality 0 "Mobile" uses `Mobile_RPAsset` (URP 17.5.0);
  no graphics assets were redesigned.
- Windows PowerShell 5.1 pitfall fixed: the scripts now keep `$ErrorActionPreference =
  'Continue'` and check exit codes/produced files explicitly, because native stderr (adb,
  keytool, curl, tar) otherwise becomes error records. Unity is launched with
  `Start-Process -Wait` (it is a GUI-subsystem exe; `&` does not wait).
- `tools/test-bluestacks.ps1` now: auto-connects BlueStacks per-instance ADB ports, starts
  the guest correctly, accepts `-Taps "x,y;x,y"`, holds taps for `-TapDurationMs` (80 ms by
  default), polls up to `-GameStartTimeoutSeconds` for the local-match marker, and saves
  `menu.png`, `after-taps.png`, `match.png` plus logcat/screenshots.
- `tools/invoke-android-multitouch.ps1` sends a two-finger Pan/Pinch through raw
  `/dev/input/event4` protocol-B events (auto-detects device and coordinate range). Test-only;
  production devices usually need root.

### Docs / evidence

- `AGENTS.md`, `docs/BUILD_ANDROID.md`, `docs/ARCHITECTURE.md`, `docs/ROADMAP.md`, this file.
- `docs/evidence/m01/` — APK hash/signing/manifest outputs, build result, NUnit XML, logcat
  excerpt, 10 verification screenshots and a README with the exact commands/results.
- `.gitignore` now ignores `*.utmp/` (the NDK/Gradle temp folder created by the Android build).

## Verified record

| Check | Command | Result |
|---|---|---|
| Build | `tools\build-android.ps1` | exit 0, 0 errors, 75 warnings, 143.1 s (incremental); first clean build 1051 s |
| Signature | `apksigner verify --verbose --print-certs` | Verifies, v2 scheme, dev cert SHA-256 `856932bd…d1652` |
| Manifest | `aapt2 dump badging/xmltree` | `com.openempires.game`, v0.1.0/code1, arm64-v8a only, min26/target36, landscape, launchable `UnityPlayerGameActivity` |
| Tests | `tools\run-tests.ps1` | 17/17 passed |
| Install/launch | `tools\test-bluestacks.ps1` | install Success, PID alive, main menu rendered |
| Local match | held taps Single Player + 1v1, logcat poll | PASS; `[SyncCheck]` Tick0 checksum `0159C7A1`; no relay server |
| Touch: tap/box/long-press | adb input + screenshots | Town Center and villager selected; 6 villagers box-selected; long-press issued move order |
| Touch: pan/pinch | `tools\invoke-android-multitouch.ps1` | camera panned and zoomed; selection preserved |
| Runtime errors | logcat scan of the match | 0 red errors in the in-game debug overlay; only `E Unity` line is a non-fatal Play Core `AssetPackManager` ClassNotFoundException |

Notes:
- The final APK's local match was started by the automated test. Earlier auto-start
  attempts failed **in the harness**, not in the APK: it checked for the marker only 5 s
  after the 1v1 tap while BlueStacks needed longer to generate the map, and fast
  `input tap` was occasionally missed by uGUI. Both were fixed in the test script (80 ms
  held taps + logcat polling). In the first failed harness attempt the logcat still showed
  `StartAIFilledGame` and `GameSetup.InitializeGame` right after the 1v1 click, confirming
  the app had started loading the match.
- `tools/setup-android-tools.ps1` was executed in **idempotent verification mode** after
  the environment was in place (all checks OK). The clean-machine downloads/installers that
  this environment used were performed manually before the script existed, so the script's
  fresh-machine download branch has not been re-run end-to-end in M01. The tool versions
  and URLs are the verified ones; test that branch next time it is used on a new machine.
- The Unity `PerformanceTesting` package removes `Assets/Resources/PerformanceTestRunInfo.json`
  and `PerformanceTestRunSettings.json` during player builds/tests. Those are upstream
  generated artifacts; they were restored after the last Unity run and are not part of the
  M01 changes. If they disappear again after a build, run
  `git checkout -- "Open Empires/Assets/Resources/PerformanceTestRun*.json*"`. This is not a
  game regression.
- The first Unity import auto-upgraded serialization of a few project assets/settings
  (URP assets, TMP fallback font, ProjectSettings schema); no content/visual redesign. The
  `ProjectSettings.asset` keystore path is the absolute dev path on this machine; the build
  script sets it dynamically, so other machines only need the dev keystore file.
- Licensing handshake errors at Unity startup (`Failed to handshake to channel
  "LicenseClient-Betto"`) are transient; licensing initializes and the build completes.

## Limitations / not validated

- Only BlueStacks Desktop 16 (x86_64 host with arm64-v8a translation), not a physical ARM64
  device.
- Only local single-player validated. Online multiplayer/relay server, analytics endpoints,
  settings-menu edge cases, native text input (player name/chat), and minimap mouse-drag
  interactions were not validated. Touches that start over the minimap are deliberately left
  to uGUI and are not converted to the virtual mouse.
- No camera rotation gesture; advanced commands (attack-move, patrol, garrison, etc.) still
  require existing UI buttons or a keyboard. Long press replaces right-click.
- ARM64 only. No release build, performance profiling, AAB, or Play Store signing.
- APK is ~142 MB; art/assets were not redesigned or optimized.
- 75 build warnings and the Windows 10 21H1 host warning remain; none blocked the build.
- A full clean rebuild should be re-verified after any toolchain/package changes (use
  `tools\build-android.ps1`; the current verified APK hash is recorded above).

## Next steps (M02 suggestions)

1. Test on a physical ARM64 device and verify touch latency, thermal/performance, and
   backgrounding behavior.
2. Add an optional command-mode toggle / on-screen attack-move/patrol/garrison buttons for
   faster ordering (keep long-press).
3. Verify minimap touch behavior and add camera rotation if wanted.
4. Native keyboard support for name/chat fields; touch-friendly UI sizes if needed.
5. Triage the 75 build warnings, profile memory/FPS, test Vulkan vs GLES3.
6. Online multiplayer on Android (only if desired) and release signing/CI.
