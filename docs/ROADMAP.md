# OpenEmpires Android Roadmap

> **M01 status: complete.** M01 APK validated on BlueStacks; see `docs/HANDOFF.md` and
> `docs/evidence/m01/`. The M02/M03 Valley art pilots are also complete, and the current
> visual iteration is **M04 (ronda artística)** in this file and in `docs/HANDOFF.md`.
> The later "M04 — Online multiplayer" heading is the older future platform plan and was
> not part of this art pass.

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

## M04 (ronda artística) — Calidad visual del Valle del Fresno

Iteración sobre el piloto ValleyM03. No añade funciones, escenarios, personajes, edificios ni sistemas; no inicia GameBootstrapper ni toca los mapas jugables. Usa el mismo paquete com.mojantino.valle y conserva M01, M02 y M03.

- [x] Reconstruir follaje de frondosos, abeto y pino con tarjetas Blender de 1024, dos LOD, corteza y raíces; actualizar arbustos, juncos y helechos.
- [x] Rehacer cragas y frente de acantilado con lechos parciales, repisas, grietas, cierres, musgo y materiales de roca; empedrado irregular y musgo en el suelo.
- [x] Mejorar cascada, poza, espuma, vetas y bruma; conservar la transparencia y el contacto con las rocas.
- [x] Enriquecer pradera (matas altas, espigas, flores), transiciones de terreno e iluminación cálida/fría con posproceso ACES.
- [x] Añadir vistas de revisión (forest, rocks, water, zoomout, zoomin), generadores reproducibles y aliases -M04.
- [x] Compilar y observar M04 a 1600 × 900 en BlueStacks; pruebas EditMode 17/17; movimiento y Pan/Pinch.
- [ ] Medir en teléfono ARM64 real durante dos minutos con zoom: térmica, GPU/CPU, lotes y estabilidad.
- [ ] Reducir el APK (texturas de detalle 512/comprimidas) sin perder calidad de follaje.
- [x] Revisar el LOD lejano, añadir RockNormal e importarlo lineal y subir el detalle de la tarjeta frondosa; mantener LOD0 hasta 0,15 en Medio/Alto.
- [ ] Revisar a máximo acercamiento la construcción de tarjetas y los cierres del acantilado; valorar AO horneado y medir el zoom máximo en Android.
- [ ] En una fase posterior, integrar adornos con huellas y rutas validadas solo tras decisión de producto.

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
M04.1 Tarjetas de follaje, coníferas propias, arbustos, juncos y helechos con textura.
M04.2 Gneiss de lechos parciales y frente de acantilado continuo; se conserva la secuencia aleatoria del resto de la escena.
M04.3 Shaders de roca y suelo con musgo, cavidades, empedrado irregular y más variación.
M04.4 Cascada más vertical, sombreado de láminas, espuma rota y bruma; vistas forest/rocks/water/zoomout/zoomin.
M04.5 Iluminación cálida/fría, ACES, split toning y mayor variedad de pradera.
M04.6 APK M04 observado a pantalla completa 1600 × 900: 1201/1167/1081 fotogramas por 20 s, movimiento y gestos. Pendientes el teléfono ARM64 físico, el tamaño del APK y el perfilado de lotes/sombras.
M04.7 CanopyBroadleaf más fina, LOD0 0,15 en Medio/Alto, RockNormal lineal, cascada con más contraste. APK 175729 observado a 1600 × 900: 1202/1162/1068 fotogramas por 20 s, movimiento y gestos, 0 errores y 4 avisos. Pendiente el zoom máximo en dispositivo.
M04 R3.1 Comparación de nitidez y primer ajuste de coníferas.
M04 R3.2 Primer pase de hábitats y claros revisado.
M04 R3 · Cuatro pasadas en ValleyM03.unity. Validado en BlueStacks en los tres niveles. [Comparación](evidence/m04-r3/README.md). Pendientes el recorrido largo en dispositivo físico y el ajuste de las siluetas a corta distancia.
R4 · Biblioteca geológica de Blender y laboratorio de materiales en Unity. Pendiente integración y validación.
R4 · Integración en el piloto tras dos revisiones de laboratorio y dos de conjunto. Falta perfilado.
