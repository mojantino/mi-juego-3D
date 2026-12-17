# OpenEmpires Android Roadmap

> **M01 status: complete.** M01 APK validated on BlueStacks; see `docs/HANDOFF.md` and
> `docs/evidence/m01/`. The next milestone is M02 below.

Upstream reference: Chilly5/OpenEmpires `main` at `f0390e2` (tag
`upstream-original-f0390e2`). M01 scope is deliberately a *working first Android APK*, not
a mobile redesign.

## M01 — First Android APK (this mission)

Goal: run the existing game locally on Android/BlueStacks with original mechanics/graphics,
driven by a minimal touch layer, built and signed reproducibly from the CLI.

| # | Task | Status |
|---|---|---|
| 1 | Audit repo, docs, packages, architecture | done |
| 2 | Locate Unity 6.5; install exact project version | done (installed 6000.5.9f1; pre-existing 6000.4.1f1 was wrong) |
| 3 | Verify Android Build Support + SDK/NDK/OpenJDK | done (see HANDOFF) |
| 4 | Import project in Unity 6000.5.9f1, fix compile errors | done (touch-script `MouseState` fix) |
| 5 | Confirm local single-player start without relay server | **done** — BlueStacks 1v1, `[SyncCheck] Tick0 Checksum=0159C7A1`, no backend running |
| 6 | Configure ARM64, IL2CPP, landscape, URP, GLES3 | **done** — verified in `build-result.json` and APK manifest |
| 7 | Minimal touch controls | **done and verified** — tap/drag/long-press/2-finger pan/pinch on BlueStacks |
| 8 | Build signed development APK (`builds/OpenEmpires-M01.apk`) | **done** — 141.9 MB, SHA-256 `FEB82793…72DD4D`, v2 dev-signed |
| 9 | Test on BlueStacks | **done** — installed, launched, menu, local match, controls; evidence in `docs/evidence/m01/` |
| 10 | Automation scripts (build, APK, logs, tests) | done under `tools/` (build, setup, logs, tests, BlueStacks, multitouch) |
| 11 | Maintain AGENTS/docs + incremental commits | done (AGENTS.md, docs/, evidence/, commits + upstream tag) |

Explicit non-goals for M01: graphics redesign, civilization changes, new mechanics, paid
services, changes to the old 0 A.D. project, online multiplayer validation, iOS.

## M02 — Piloto gráfico del Valle del Fresno

- [x] Auditoría, muestra de M01 y etiqueta previa.
- [x] Relieve, materiales, vegetación, iluminación, río, cascada y ambiente en escena aislada.
- [x] Iteraciones con cámara RTS, tres perfiles y APK independiente observado en BlueStacks.
- [ ] Refinar materiales, coníferas y espuma, separar lagos y afluentes, medir en teléfono ARM64.
- [ ] En una fase posterior, validar huellas, selección y rutas para la integración con partidas.

## Usable mobile control pass (deferred)

- Replace long-press-only command with an optional persistent "command mode" toggle for
  faster ordering; keep long-press as an alternative.
- Add on-screen attack-move / patrol / garrison toggles (existing UI buttons where available).
- Camera rotation gesture (e.g., two-finger twist) or on-screen rotate buttons.
- Touch-friendly text input for player name/chat (native keyboard).
- Confirm minimap interactions and settings menu usability on phones.
- Verify touch handling on at least one real ARM64 device (not only BlueStacks).

## M03 — Performance and compatibility

- Profile on device: shadows, fog-of-war, unit counts, memory.
- Validate ASTC/ETC2 texture support and per-quality URP mobile asset tuning.
- Vulkan vs GLES3 A/B, frame pacing, thermal behavior.
- Release build (non-development), R8/minify, smaller APK/AAB for distribution.
- Address IL2CPP stripping and crash reporting.

## M04 — Online multiplayer on Android (only if desired)

- Test WebSocket/relay connectivity on Android with the unchanged backend.
- NAT/region selection UX on mobile, certificate/network security config.
- Revalidate deterministic input delay/pauses (mobile backgrounding, touch latency).

## M05 — Release readiness

- Production signing key management outside the repo, Play Console AAB pipeline.
- Store metadata, age rating, privacy, analytics consent (existing analytics are optional).
- Automated CI (Unity license required) for Android builds and smoke tests.
M03.1 Refinamiento artístico en ValleyM03, primera revisión del arbolado.
M03.2 Seis rocas importadas, primera revisión del frente del acantilado.
M03.3 Dos capas en la caída y corriente revisadas en dos encuadres.
M03.4 Prado y luz revisados. Comandos de compilación independiente en GRAPHICS_PIPELINE.
M03.5 Vistas inicial y cercana revisadas, pendiente validación Android.
M03.6 APK de piloto validado en BlueStacks. Pendientes el perfilado en ARM64 físico, los tiempos de cuadro en movimiento y la revisión de LOD a zoom máximo.
