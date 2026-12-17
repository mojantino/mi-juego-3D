# M04 — Evidencia de la ronda artística del Valle del Fresno

Capturas de la ronda M04 sobre la escena `ValleyM03.unity`. El piloto no inicia partida ni HUD; edificios, unidades, cámara y distribución de vegetación son los de M03. La pared rocosa se reconstruyó en la misma franja.

## Imágenes

| Archivo | Origen |
|---|---|
| `comparison-m03-m04.jpg` | Lado a lado: `before-m03.jpg` (M03) y `editor.jpg` (M04) |
| `before-m03.jpg` | Captura M03 previa, tomada de `docs/evidence/m03/editor.png` |
| `editor.jpg` | Encuadre RTS, `ValleyPreview.Render`, 1600 × 900 |
| `close.jpg`, `forest.jpg`, `rocks.jpg`, `water.jpg` | Vistas de revisión a tamaño ortográfico 5–6,9 |
| `zoomout.jpg`, `zoomin.jpg` | Tamaño ortográfico máximo (13) y mínimo (5) |
| `android-low.jpg`, `android-medium.jpg`, `android-high.jpg` | `screencap` del APK M04 a pantalla completa, 1600 × 900 |
| `motion-*.jpg` | Capturas de `tools/check-valley-motion.ps1`: cámara fija y gestos |

Los JPG son conversiones de los PNG de `logs/` para ocupar menos; conservan el encuadre 16:9.

## Validación M04

- APK: `builds/OpenEmpires-M04-20261217-172519.apk`, etiqueta `Valle del Fresno M04`, paquete `com.mojantino.valle`, 180127994 bytes. SHA-256 `A938369EF4D4E2222977FAF38D3563D71E05298590E5028D36AA23BF6E4D6A13`.
- Compilación: 0 errores, 4 avisos, 240,7 s de build. JSON en `build-result.json`.
- Pruebas EditMode: 17/17; XML en `editmode-tests.xml`.
- BlueStacks: Android 16, ARM64 traducido, GLES 3, pantalla completa 1600 × 900. Se descartó una pasada inicial en ventana 900 × 458.
- Muestreo fijo de 20 s, convención M03 (fotogramas de la capa / 20 s): Bajo 1201 (60,05 FPS), Medio 1167 (58,35 FPS), Alto 1081 (54,05 FPS); 0 fotogramas perdidos; sin intervalos de 50 ms. PSS 578999 / 584125 / 591736 KB. Datos de SurfaceFlinger en `level0-stats.txt`, `level1-stats.txt` y `level2-stats.txt`.
- Movimiento en Alto, dos segundos: 1818/2500 píxeles cambiados en la caída, 1555/2500 en el cauce y 115/2500 junto a los aldeanos (umbral de suma RGB > 12). Después se enviaron Pan y Pinch con éxito.
- El APK M04 creció frente a M03 (148853892 → 180127994 bytes) por las tarjetas de 1024 px y los mapas de 512 px. La comparación de FPS con M03 no es un A/B controlado; ver `docs/PERFORMANCE.md`.

## Límites y siguiente revisión

No hay teléfono ARM64 físico, recorrido largo, prueba térmica, batalla ni HUD en esta evidencia. El frente de roca mantiene un aspecto de arenisca estilizada sin AO/normales horneados; la construcción en tarjetas del follaje se aprecia en zoom máximo. El detalle de cada decisión está en `docs/ART_DIRECTION.md`, `docs/GRAPHICS_PIPELINE.md` y la cabecera de `docs/HANDOFF.md`.
