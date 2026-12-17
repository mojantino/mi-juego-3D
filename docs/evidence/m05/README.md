# M05 — Integración del entorno Valley en partidas reales

**Estado:** integración base validada en una partida real (instalación limpia) en BlueStacks.
Quedan fuera de esta entrega los ríos y las cascadas generadas (ver «Límites»).

## APK de la misión

| Campo | Valor |
|---|---|
| APK | `builds/OpenEmpires-M05-20261217-231537.apk` |
| Tamaño | 184 454 168 bytes |
| SHA-256 | `8F4EA698526132EC1F26F30FC64556040E38564DBE86F8B762E4F87AEBABB531` |
| Paquete / etiqueta | `com.openempires.game` / Open Empires (desarrollo) |
| Versión / código | 0.1.0 / 1 |
| Backend / ABI | IL2CPP ARM64, OpenGLES3, URP Mobile_RPAsset |
| Firma | certificado de desarrollo habitual, SHA-256 `856932bd5f8a82e240dc82aaa6ceb51879f27ab360f8c666c1a47ba2dedd1652` |
| Compilación | Unity 6000.5.9f1, 0 errores, 9 avisos, 217,3 s |
| Commit de código | `b00beff` (Integrate Valley environment art into generated matches) |

Los APK M01–M04 siguen intactos. Los M05 de las 22:21 y 22:43 son iteraciones
intermedias y no deben entregarse ni instalarse: el primero no incluía los shaders en
el APK y el segundo se construyó antes de cerrar la integración.

## Qué se integró

- `ValleyMapOverlay` se instala solo al arrancar la escena de juego (no en el piloto),
  escucha `MapRenderer.MapInitialized` y sustituye terreno, agua, recursos, vegetación,
  rocas e iluminación sin copiar la escena `ValleyM03`.
- `ValleyMapMasks` genera máscaras reproducibles a partir de `MapData`, `MapSeed` y las
  bases: suelo, profundidad de agua, sombra de contacto, senderos y anillo de aldea.
- `ValleyMapArtCatalog` carga las tarjetas, texturas, mallas Talus, shaders y materiales
  de Valley. `Vale/Surface` y `Vale/MapWater` viven en `Resources/Shaders` para que
  Unity los incluya en Android aunque ninguna escena los referencie.
- `ValleyMapResourceArt` sustituye los billboards de madera, comida, oro y piedra por
  árboles LOD y grupos de roca Talus. Los nodos siguen siendo los originales con sus
  colliders, IDs, cantidades y huellas; `ResourceNode.AttachArtVisual` solo cambia la
  parte visual.
- `ValleyMapGroundCover` añade hierba de tarjeta, hierba geométrica cerca de la base,
  flores, helechos, arbustos, árboles secos, troncos, tocones, juncos y nenúfares.
  Todo va en lotes, sin colliders y sin escribir tiles.
- `ValleyMapRocks` coloca salientes Talus solo sobre tiles `Rock`/`Cliff` y unas pocas
  rocas sumergidas en `Water`: nunca introduce relieve falso sobre terreno transitable.
- `ValleyTreeFactory` nace de `Canopy.cs` para compartir la generación de árboles entre
  el piloto y las partidas reales.
- `Vale.shader` se generalizó con modo mapa, niebla de guerra, máscaras de suelo,
  sombras de nubes y oclusión de contacto. El agua de los lagos usa `ValleyMapWater`.
- Se conserva la iluminación cálida, el relleno frío, ACES, viñeta y sombras de la
  pasada M04, con perfiles Bajo/Medio/Alto y el extra de intención `detail`.
- `FogOfWarRenderer` activa `_FogActive` y asigna la textura de niebla a los materiales
  nuevos; `MapRenderer.TreeMaterials` los expone a `GameSetup`.
- No se modificaron personajes, edificios, simulación, controles ni la lógica de
  construcción/recolección.

## Validación en dispositivo (BlueStacks Desktop, 1600 × 900)

Instalación limpia realizada con `tools/test-m05.ps1 -Reinstall` sobre el APK final.
El marcador `[SyncCheck] Tick0` apareció y la partida local 1v1 quedó visible.

| Muestra | Semilla | Perfil | FPS medios | Fotogramas / 20 s | Caídos | PSS |
|---|---:|---|---:|---:|---:|---:|
| M01 base (referencia) | -1677133441 | — | 30,330 | 603 | 0 | 835 827 KB |
| M05 limpia | -1456412324 | Medio (por defecto) | 30,254 | 599 | 0 | 845 443 KB |
| M05 | 1988785415 | Bajo (`detail=0`) | 30,228 | — | — | 941 332 KB |
| M05 | -1857814295 | Alto (`detail=2`) | 30,305 | — | — | 905 843 KB |

BlueStacks entrega ~30,3 FPS también con el APK M01, por lo que el resultado no permite
medir una bajada o subida de rendimiento en este entorno; sirve para comprobar que la
integración no empeora el caso base de forma apreciable. La memoria PSS varía con la
semilla y el estado de la partida; la muestra limpia solo sube ~10 MB respecto a M01.

Semillas observadas en partidas reales (mapa Albion Lowlands, 1v1, Medium salvo que se
indique): -1456412324, 1681273405, 69728872, -21370060, -419401711, 1577828823,
1988785415 (Low), -1857814295 (High). El campo Map Seed del menú se puede editar y el
valor escrito apareció en `[SyncCheck] MapSeed=` (véase `05-menu-seed.png`).

Comprobaciones de juego con el APK final:

- Selección de aldea y de aldeano, con panel de construcción (06).
- Colocación de una casa mediante el panel normal de construcción: la madera bajó de
  200 a 150, apareció la barra de obra y el martillo (07, 08). No se esperó el final de
  la obra en la captura.
- Orden de recolección emitida con pulsación larga; se observó el desplazamiento del
  aldeano hacia el recurso (09), pero no se muestreó el ciclo completo de depósito.
- Combate: se usó el botón de depuración Spawn del propio juego (8 lanceros enemigos)
  para forzar el contacto; se vieron barras de vida, golpes y la respuesta de la aldea
  (10). Los botones de depuración no pertenecen a M05 y siguen disponibles.
- La IA del oponente construyó un molino según los registros `[Construct]` del mismo
  intervalo. No se hizo una partida larga completa para medir el comportamiento de la
  IA en producción.

El piloto `ValleyM03.unity` sigue siendo el laboratorio. `tools/preview-valley.ps1
-M04` terminó con 327 celdas de río y 134 de acantilado, y los APK de M04 no se tocaron.

## Límites y trabajo pendiente

- **Ríos y cascadas:** no se incorporaron. El generador actual produce estanques y lagos
  de orillas suaves (no hay cauce ni desnivel de acantilado contiguo al agua en las
  semillas probadas). Crear esos rasgos exige modificar `MapGenerator` y, por tanto, la
  navegación y el reparto de terreno; se dejó fuera para no alterar la simulación en
  esta entrega. El piloto M04 conserva su río y su cascada.
- **Montañas:** se reutiliza el relieve de `MapGenerator` (hills, `Rock`, `Cliff`) y se
  añaden salientes Talus de acento. No hay un sistema nuevo de montañas; los grandes
  bloques marrones de algunas semillas siguen siendo los acantilados del generador.
- **Catálogo:** `ValleyMapArtCatalog` es el catálogo central de arte en tiempo de
  ejecución (texturas, mallas, shaders, materiales y perfiles). No se creó un asset
  `ScriptableObject` ni prefabs nuevos de vegetación; los prefabs de recursos siguen
  siendo los de `MapRenderer`.
- **Variantes ambientales:** los perfiles Bajo/Medio/Alto cambian iluminación, sombras,
  postproceso y densidad, pero no hay un selector de hora del día o clima.
- **Cámara:** en algunas vistas alejadas aparece una banda negra bajo el mapa por la
  geometría de la cámara ortográfica; es un comportamiento previo y no se corrigió.
- **Primer fotograma:** una captura a los 5 s del marcador salió en blanco en una
  ejecución; a los 15 s la partida ya era correcta. El script de validación espera 15 s.
- **Alcance de dispositivo:** solo BlueStacks Desktop x86_64 con traducción ARM64; no
  se probó en un teléfono físico. Las métricas de FPS están limitadas por el emulador.
- **APK:** es una compilación de desarrollo con el rótulo Open Empires; no es release,
  no es AAB y no está firmada para producción.

## Reproducir

```powershell
# Preview de arte en editor (perfil 0/1/2, semilla, jugadores)
powershell -ExecutionPolicy Bypass -File tools\preview-map.ps1 -Seed 42 -Profile 2 -Out map-final

# Instalación limpia + partida real + FPS/PSS en BlueStacks
powershell -ExecutionPolicy Bypass -File tools\test-m05.ps1 `
  -Apk builds\OpenEmpires-M05-20261217-231537.apk -Reinstall -FpsSeconds 20

# Perfil forzado por extra de intención
powershell -ExecutionPolicy Bypass -File tools\test-m05.ps1 -Apk builds\OpenEmpires-M05-20261217-231537.apk -Detail 0

# Semilla fija desde el campo Map Seed del menú
powershell -ExecutionPolicy Bypass -File tools\test-m05.ps1 -Seed 1681273405
```

Nota: `test-m05.ps1` lanza el APK con la actividad principal y realiza los toques con
ADB; el proceso exterior conviene lanzarlo con la salida redirigida a archivo, porque
los hijos de ADB pueden mantener abierta una tubería aunque el script ya haya terminado.
El resultado y las capturas quedan en `logs/captures/<fecha>-m05/`.

Pruebas de editor: `powershell -ExecutionPolicy Bypass -File tools\run-tests.ps1`
(17/17 en EditMode). Registro en `editmode-tests.log`.

## Índice de evidencia

1. `01-real-match-medium.png` — partida real limpia, perfil Medio, semilla -1456412324.
2. `02-real-match-high.png` — perfil Alto, semilla -1857814295.
3. `03-real-match-low.png` — perfil Bajo, semilla 1988785415.
4. `04-real-match-medium-second-seed.png` — perfil Medio, semilla 1681273405.
5. `05-menu-seed.png` — campo Map Seed con 1577828823.
6. `06-villager-selected.png` — aldeano seleccionado, panel de construcción.
7. `07-build-placement.png` — casa en modo de colocación.
8. `08-house-order-issued.png` — obra iniciada; madera 200→150.
9. `09-gather-order.png` — orden de recolección emitida.
10. `10-combat-debug-spawn.png` — combate tras Spawn de depuración.
11. `11-preview-high-base.png` — preview de editor (perfil Alto) de la misma biblioteca.
12. `12-preview-high-water.png` — preview de editor del lago con nueva agua.
13. `comparison-m04-m05.jpg` — laboratorio M04 (Alto) frente a partida real M05 (Medio).
14. `medium-summary.txt`, `medium-clean-install.log`, `medium-logcat.txt`, `build-result.json`, `profile-samples.txt`.
15. `editmode-tests.log`.
16. `pilot-m04-high.png` — captura del piloto usada en la comparación.
