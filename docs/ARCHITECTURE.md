# OpenEmpires Architecture (Mission 01 view)

Upstream: <https://github.com/Chilly5/OpenEmpires> at commit `f0390e2`
(tag `upstream-original-f0390e2`). This document describes the code as it exists after
Mission 01's Android adaptation; upstream architecture is unchanged apart from the
additions called out under **Android layer**.

## 1. High-level shape

```
Unity client ("Open Empires/")                Rust backend ("backend/")
  rendering, input, UI, audio, assets   <->     Axum/Tokio relay + matchmaking,
  deterministic simulation in C#                 PostgreSQL, WebSockets
  fixed-point math (Q16.16)                     (only used for online multiplayer)
```

The M01 target is the **local single-player path**, which never talks to the backend:

- `NetworkManager` builds the whole runtime menu (uGUI + TextMeshPro).
- "Single Player" -> "1v1/2v2/3v3/4v4" calls `StartSinglePlayerWithBots(mode)`.
- That fills slots with AI names (no server calls), sets `IsMultiplayer = false`,
  `LocalPlayerId = 0`, teams, civilizations, then `GameStarted = true`.
- `GameBootstrapper.Update` creates `GameSimulation` on the first frame after
  `GameStarted`, calls `GameSetup.InitializeGame()`, and then advances the simulation
  with `Simulation.Tick()` driven purely by local time. `networkManager.IsMultiplayer`
  being false bypasses all lockstep/relay code (`ProcessMultiplayerTick`).
- Commands issued by the local player are still pushed through the same
  `Simulation.CommandBuffer` and executed deterministically; this is why local play
  exercises the same systems as online play.

## 2. Simulation / render split

- **Pure simulation**: `Core/GameSimulation.cs`, `GameSetup.cs`, `SimulationConfig.cs`,
  `Units/UnitData.cs`, `Buildings/BuildingData.cs`, `Map/MapData.cs`,
  `Commands/*`, `Math/Fixed32.cs`, `FixedVector3.cs`, pathfinding, AI. These do not
  read Unity components for state; results are deterministic.
- **Views / presentation**: `Units/UnitView.cs`, `SoldierView`, `Buildings/BuildingView.cs`,
  `Map/MapRenderer.cs`, `SquadView`, fog renderers, projectiles, etc. They read sim state
  and update transforms/materials each frame.
- **Bootstrap**: `GameBootstrapper` owns the sim instance. `GameSetup` creates starting
  entities/buildings. `SimulationConfig` is a ScriptableObject asset.

Key data flow per frame:

```
Touch/mouse/keyboard -> RTSInputActions / VirtualCursor -> UnitSelectionManager
    -> CommandBuffer.EnqueueCommand(...) -> GameBootstrapper tick loop
        -> Simulation.Tick(commands) -> registries/data -> Views read & render
```

## 3. Input architecture (important for Android)

All gameplay input is built from standalone `InputAction` objects in
`Assets/Scripts/RTSInputActions.cs` (not the `InputSystem_Actions` asset):

- `CameraPan` (arrow keys), `CameraMousePan` (`<Mouse>/delta`), `CameraZoom` (`<Mouse>/scroll/y`),
  `CameraRotateEnable` (`<Mouse>/middleButton`), `CameraRotateDelta` (`<Mouse>/delta`)
- `Select` (`<Mouse>/leftButton`), `Command` (`<Mouse>/rightButton`)
- `MultiSelect` (Shift), `DeselectAll` (Esc), `AttackMove` (rebindable, default A),
  `DeleteEntity` (X), `ControlGroups[0..9]`
- `MousePosition` exists but mouse position is read through `Mouse.current` in
  `VirtualCursor` and cached by `UnitSelectionManager.currentMousePos`.

Important consequences:

1. **A virtual Mouse device satisfies every binding and `Mouse.current` read.** That is the
   approach chosen for Android; no gameplay input path was rewritten.
2. Input System callbacks fire during the input update, *before* `MonoBehaviour.Update`.
   `UnitSelectionManager` caches `currentMousePos` in `Update` from `VirtualCursor.Position`.
   A touch teleports the pointer, so the Android bridge pushes the position into both
   `VirtualCursor` and `UnitSelectionManager` immediately before queuing button state.
   Otherwise a tap after moving the finger would click the previous position.
3. Touching the minimap / info panel / settings must suppress selection. Those scripts set
   `UnitSelectionManager.UIInputSuppressed`; the bridge also avoids generating mouse input
   for touches that begin over any uGUI raycast target.

uGUI uses an `InputSystemUIInputModule` EventSystem created at runtime by `UnitInfoUI`.
All panels are constructed in code, with 1280x720 CanvasScalers, so the existing layout
scales to 16:9 Android screens without new mobile UI.

## 4. Android layer (Mission 01 additions)

### 4.1 Touch bridge — `Assets/Scripts/Core/MobileTouchInput.cs`

- Auto-created with `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` only when
  `Application.isMobilePlatform`. Desktop/WebGL/Editor are untouched.
- Creates `Mouse` device `OpenEmpiresVirtualTouchMouse` via `InputSystem.AddDevice<Mouse>`
  and queues `MouseState` events (position, delta, scroll, button bitmask).
- Polls `Touchscreen.current.touches`. Per-finger state machine:
  - `Gesture.None` -> first non-UI finger goes down: reset virtual mouse position, left
    button down.
  - `Gesture.Single`: one-finger motion updates mouse position (box-select uses the
    existing drag threshold in `UnitSelectionManager`). If no second/finger movement
    happens for 0.5 s, the bridge calls `CancelCurrentSelectGesture()`, releases the left
    button and emits right-button press/release -> existing `Command` path.
  - A second non-UI finger cancels the current select gesture, releases left, and enters
    `Gesture.Multi`: midpoint delta -> `RTSCameraController.PanByScreenDelta`, finger
    distance delta -> `AddZoomInput`. No click is generated when fingers lift.
  - After a tap ends, the left release is queued and the existing selection code handles
    click/box-select.
  - A tap that begins and ends between two `Update` calls is missed by polling (a fast
    BlueStacks mouse click, for example). To catch those, a standalone `InputAction`
    bound to `<Touchscreen>/primaryTouch/press` is enabled by the bridge. Its `performed`
    callback resets a "seen by polling" flag; every `Update` that observes the primary
    touch down sets the flag. If the `canceled` callback arrives while the flag is still
    clear, the whole press+release happened between two Updates and the bridge synthesizes
    a left click through the virtual mouse. This covers quick taps without changing normal
    press/drag/release handling.
  - A touch that started over UI is marked `ignored`; it never reaches the virtual mouse,
    so uGUI touch handling is unaffected.
- `IsPointerOverUI` uses `EventSystem.RaycastAll` (not `IsPointerOverGameObject`) because it
  gives a deterministic answer at the moment of touch-down.
- Disables edge-scrolling on mobile (`RTSCameraController.EnableEdgeScroll = false`);
  two-finger drag replaces it.
- Draws a small fading IMGUI hint during the first 30 s of a match.

### 4.2 Supporting hooks (small, mobile-agnostic)

- `VirtualCursor.SetPositionImmediate(Vector2)` — publish the pointer position before the
  next input callback.
- `UnitSelectionManager.SyncPointerPosition(Vector2)` — update its cached pointer.
- `UnitSelectionManager.CancelCurrentSelectGesture()` — drop `selectHeld`, drag state,
  `placementConsumedClick`, and the box preview without invoking a click.
- `RTSCameraController.PanByScreenDelta(Vector2)` — orthographic pan using
  `2 * orthoSize / Screen.height` world-units per pixel, clamped to map bounds.
- `RTSCameraController.AddZoomInput(float)` — routes pinch to the existing `OnZoom`.

### 4.3 Build configuration — `Assets/Editor/AndroidBuild.cs`

Menu + CLI entry point. On every build it sets/verifies:

- Application id `com.openempires.game`, product "Open Empires", version 0.1.0 / code 1.
- Scripting backend **IL2CPP**, target architecture **ARM64** (single universal APK).
- Portrait disabled, landscape left/right allowed, default orientation LandscapeLeft.
- Graphics API **OpenGL ES 3** (URP; chosen for BlueStacks/Android compatibility).
- `buildAppBundle = false` (APK), `forceInternetPermission = true` (existing multiplayer
  feature; local play does not use it).
- Signing with `tools/keystore/openempires-dev.keystore` if present (fallback: Unity debug
  keystore).
- External Android tools: if embedded `AndroidPlayer\{SDK,NDK,OpenJDK}` are absent, it
  configures `AndroidSdkRoot`, `AndroidNdkRootR27C`, `Jdk17.0.18+8Path` EditorPrefs and the
  matching environment variables using `%LOCALAPPDATA%\OpenEmpires\AndroidTools`.

URP is already active:

- `GraphicsSettings.m_CustomRenderPipeline` -> `PC_RPAsset`
- Quality level 0 "Mobile" (Android default) uses `Mobile_RPAsset` (URP 17.5.0)
- Quality level 1 "PC" uses `PC_RPAsset`
- `m_DefaultMobileRenderingPath` is Forward; shadows on for Mobile quality.
No graphics assets/visual redesign were made.

## 5. Build pipeline (end to end)

```
tools/build-android.ps1
  -> locate Unity 6000.5.9f1 (ProjectVersion.txt)
  -> verify Android Build Support
  -> export ANDROID_SDK_ROOT / ANDROID_NDK_ROOT / JAVA_HOME
  -> ensure dev keystore (optional -CreateKeystoreIfMissing)
  -> remove stale APK
  -> Unity.exe -batchmode -nographics -quit -buildTarget Android \
        -executeMethod OpenEmpires.EditorTools.AndroidBuild.BuildFromCommandLine
  -> AndroidBuild.ApplySettings() -> BuildPipeline.BuildPlayer()
       Gradle project -> IL2CPP compile (ARM64) -> sign -> APK
  -> logs/build-result.json + APK SHA-256
```

The Unity project is at `Open Empires/` (repo root is not a Unity project). Package
versions are pinned by `Packages/packages-lock.json` (URP 17.5.0, Input System 1.20.0,
uGUI/TMP 2.5.0, Entities 6.5.0, Test Framework 1.7.0). `com.coplaydev.unity-mcp` and
`com.veriorpies.parrelsync` are editor tooling git packages and are left unchanged.

## 6. Network / backend boundaries

- `NetworkManager` is always present (creates the menu) and always starts the dashboard
  HTTP polling coroutine, but local single-player only sets `IsMultiplayer=false` and
  never connects a websocket. Dashboard failures are non-fatal.
- WebSocket transport has a WebGL jslib path and a non-WebGL path; Android uses the
  non-WebGL path (`System.Net.WebSockets`/UnityWebRequest). M01 does not test online play.
- `MatchmakingManager`/`NetworkManager` are only needed for online play; M01 leaves them
  as-is.
- AI teammate LLM features (`Scripts/AI/*`, Gemini client, `.env`) are optional and not
  exercised by M01; no API keys are stored in the repo.

## 7. Known architectural limitations relevant to Android

- Touch bridge is mouse-centric: there is no native on-screen keyboard for chat/name
  fields; text input on Android is not part of M01's tested path.
- Right-click semantics (move/gather/attack) are mapped to long press; attack-move and
  control groups still require keyboard or UI buttons. Camera rotation (middle mouse) is
  not mapped. See `docs/ROADMAP.md` M02.
- Some UI panels are designed for 1280x720 and may be small on phones; no redesign in M01.
- Mobile player is ARM64 only (no ARMv7/x86); BlueStacks must be an ARM64-capable instance
  or run via its ARM translation.
