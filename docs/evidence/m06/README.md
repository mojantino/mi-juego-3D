# M06 · El piloto como partida local

[Comparador interactivo](comparar.html) · [Auditoría técnica](AUDIT.md) · [Menú](modes.png) · [Partida fija](match.png) · [Variante](generated.png)

En **Single Player**, elegir **Fresno 1v1** para el terreno original o **Valle 1v1*** para generar una variante con Map Seed. El botón 1v1 habitual sigue disponible. El asterisco identifica la opción con semilla. Ambos mapas nuevos usan la simulación habitual contra una IA, sin servidor.

## Del piloto a la simulación

FresnoTerrain.Pilot define la forma del río, altura, orilla, camino y escarpe. El generador escribe alturas y tipos de casilla en MapData. El render usa las mismas funciones continuas y conserva la cuadrícula de 0,25 del encuadre original. La malla exterior se prolonga en pasos de 0,75 fuera de ese núcleo. El cauce incluye margen para la orilla animada. El agua, la caída, los desniveles fuertes y el borde del precipicio quedan fuera de rutas terrestres y cimientos.

El mapa de 144 × 144 incluye fondo escénico. Se juega al oeste del río, debajo del farallón. Las bases se separan 44 casillas hacia el sur para evitar que el centro urbano rival cubra la zona de trabajo. No hay paso a la orilla opuesta ni acceso a la meseta. Las visuales de Unity [inicial](fresno-base.png), [rocas](fresno-cliff.png) y [sur](fresno-south.png) corresponden a la primera integración sin interfaz ni vistas de unidades.

ValleyMapOverlay llama al constructor del piloto sin ejecutar su bucle de demostración. Se mantienen Vale/Surface, Current, atmósfera, Talus, materiales, vegetación y cámara ortográfica a 39° con tamaño 11,4. Las tarjetas de edificios de muestra ceden su lugar a edificios operativos, unidades, niebla de guerra y recursos agotables. Los minerales y el HUD destacan más en la partida. Se conservan el catálogo y los recursos de M05. [Regresión del laboratorio](pilot-regression.png) con 327 casillas de río y 134 de acantilado comprobadas. La composición coincide visualmente con [R4](../m04-r4/editor.png), aunque los PNG difieren.

## Validación por etapas

1. **Mapa fijo** en 4ec29a6. Instalación limpia del APK 103747. [Selección](pick6.png), [orden](select6.png), [colocación](place6.png), [casa terminada](house6.png) con límite de población de 10 a 20 y madera de 200 a 150. [Extracción](gather6.png) y [entrega de oro](income6.png) de 100 a 110. [Primera captura](first-fixed.png) y [registro](first-launch.txt).
2. **Generador opcional** en e757cc5, después de verificar el fijo. Varían curvas del río, anchura, repisa, loma, camino y distribución vegetal. Conserva el esquema de bases y la cascada. [EditMode](tests-final.xml) pasó 23/23, incluidas 32 semillas para conectividad inicial y restricciones, órdenes de marcha, construcción, entrega y daño por ataque. No equivalen a 32 partidas completas.
3. **Panel de selección** en 34ef4eb. La segunda compilación 104813 reveló [una excepción](neutral-before.txt) al consultar el color de propietario con índice negativo. Se añadió el límite inferior y el rótulo Neutral. El script comprueba ahora las excepciones de ejecución, además del nombre del mapa y el tick inicial. Se registra por separado la ausencia de AssetPackManager de Google Play al arrancar el APK de instalación directa.

## Android

OpenEmpires-M06-20261218-105644.apk · com.openempires.game · Unity 6000.5.9f1 · OpenGLES3 · Mobile_RPAsset. [Informe](build-result.json).

184.453.931 bytes, 0 errores y 75 avisos. [Hashes de los APK conservados](hashes.txt). SHA-256 `DE58773EB4601419E3B8771AE3E1F6FD6A3A54BF1F5AA6106EF3EC47289BEEFF`.

| Partida | Nodos | Frames en 20 s | FPS | Descartados | PSS en KB |
|---|---:|---:|---:|---:|---:|
| [Fijo inicial 103747](summary.txt) | 95 | 558 | 27,9 | 0 | 1.014.732 |
| [Fijo final](fixed-summary.txt) | 95 | [570](fixed-frames.txt) | 28,5 | 0 | 1.040.683 |
| [Semilla −2107295742](seed-summary.txt) | 98 | [564](seed-frames.txt) | 28,2 | 0 | 992.319 |

Instalación limpia de 105644 y repetición de la semilla del fallo. [Registro generado](seed-unity.txt) y [registro fijo](fixed-unity.txt) con dos jugadores, una IA, 27 materiales de superficie y cero fallos al reemplazar los nodos. No se repitió la excepción del panel. Falta captura del rótulo Neutral. El aviso de carga de AssetPackManager permanece y se excluye explícitamente del contador runtimeErrors.

BlueStacks a 1600 × 900 en Alto, cámara de inicio. FPS efectivos calculados como totalFrames de la capa del juego entre 20 segundos. Los resúmenes guardan además el promedio de SurfaceFlinger, que tiene una ventana efectiva distinta. M05 rondaba los 30 FPS en este emulador. Las escenas son distintas y las muestras cortas. Falta medir en ARM64 físico, comprobar equilibrio y observar una partida hasta la victoria. El combate se comprobó en simulación. La ampliación a los demás mapas y al multijugador queda pendiente.

## Repetición desde la raíz en PowerShell

```powershell
$apk = 'builds\OpenEmpires-M06-20261218-105644.apk'
# Reinstall elimina los datos locales de com.openempires.game en el emulador.
powershell.exe -ExecutionPolicy Bypass -File tools/test-m05.ps1 -Apk $apk -Reinstall -Fullscreen -ValleySeed -Detail 2 -GameStartTimeoutSeconds 62 -Seed -2107295742
powershell.exe -ExecutionPolicy Bypass -File tools/test-m05.ps1 -Apk $apk -Installed -Fullscreen -Fresno -Detail 2 -GameStartTimeoutSeconds 62
powershell.exe -ExecutionPolicy Bypass -File tools/run-tests.ps1
powershell.exe -ExecutionPolicy Bypass -File tools/preview-valley.ps1 -M04
```
