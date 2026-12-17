# Valle del Fresno · M04 R4 · 17 de diciembre de 2026

[Abrir el comparador R3 y R4](comparar.html) con ambas carpetas de evidencia en disco. Permite cambiar entre tres perfiles Android y cuatro encuadres de Unity. El [laboratorio](lab/index.html) muestra seis pares de capturas a corta distancia y altura RTS.

## Revisión artística

| Pasada | Hallazgo y ajuste posterior | Cinco renders y lectura |
|---|---|---:|
| [Laboratorio inicial](lab/first-cliff.png) | Piedra pálida, cobertura de musgo escasa y volúmenes regulares. Se variaron inclinaciones, oclusión y colonización. | 73 ms |
| [Segundo laboratorio](lab/lab-cliff.png) | Las grietas continuas generaban una cuadrícula. Se atenuaron y se interrumpieron mediante un campo de ruido al volver a hornear el relieve. | 71 ms |
| [Integración inicial](integration.png) | Las rocas de la parte alta formaban una losa horizontal. Se redujeron y se enterraron parcialmente. | 90 ms |
| [Integración final](editor.png) | La ladera aparece entre las cornisas. La [pared](rocks.png) tiene estratos visibles y la [ribera](water.png) deja ver grava. El [bosque](forest.png) conserva el claro del cruce. | 82 ms |

Los tiempos de editor incluyen transferencia a CPU y no miden FPS sostenidos. En cada pasada se comprobaron 327 celdas de río y 134 de pared. No se modificaron las reglas de paso, los edificios ni los personajes. El primer plano todavía muestra algunas uniones verticales rectas y las tarjetas de follaje. El boceto conserva más detalle fino en los extremos de las ramas y en las salpicaduras.

## APK y rendimiento

[Informe de Unity](build-result.json) y [hashes de los siete APK](hashes.txt). Compilación ARM64 de desarrollo con GLES3, 0 errores y 5 avisos. Entre los mensajes aparecen la obsolescencia de GLES en Entities Graphics y la omisión de un tipo auxiliar de EntitySelectionProxy. Persisten los mensajes de AssetPackManager y orientación en logcat. Se comprobó el arranque por Valley ready y captura de los tres niveles.

Instalación limpia con tools/test-valley.ps1 -M04 -Apk builds\OpenEmpires-M04-20261217-211951.apk. Se descartó la muestra inicial de ventana 900 × 458. Se repitió dos veces con -Installed a 1600 × 900 en BlueStacks. Orden Medio, Bajo y Alto. Cada muestra de SurfaceFlinger cubre 20 s de cámara fija. Los FPS se calculan con totalFrames de la capa SurfaceView dividido entre 20. Archivos levelN-stats.txt y levelN.txt en esta carpeta y en repeat.

| Perfil | Fotogramas 1 / 2 | FPS 1 / 2 | Media R4 | R3 | PSS 1 / 2 en KB |
|---|---:|---:|---:|---:|---:|
| Bajo | 1189 / 1189 | 59,45 / 59,45 | 59,45 | 59,90 | 604723 / 602603 |
| Medio | 1058 / 1100 | 52,90 / 55,00 | 53,95 | 58,00 | 621713 / 622313 |
| Alto | 1065 / 1050 | 53,25 / 52,50 | 52,88 | 59,70 | 630200 / 630157 |

Cero droppedFrames en las seis muestras. Hubo tres intervalos de 50 ms en la segunda de Medio. El coste aumentó en Medio y Alto. R3 tenía una sola pasada por perfil y no llevaba esta instrumentación. No se puede aislar el coste de cada recurso a partir de estas mediciones.

| FrameTimingManager, primera pasada | Bloques completos de 240 | CPU de fotograma | Hilo principal | GPU |
|---|---:|---:|---:|---:|
| Bajo | 5 | 16,96 ms | 6,79 ms | 11,06 ms |
| Medio | 4 | 18,91 ms | 8,58 ms | 13,66 ms |
| Alto | 4 | 18,89 ms | 8,32 ms | 13,62 ms |

Medias de los bloques completos de Unity en levelN.txt, descartando el primer bloque parcial. Sus ventanas no están sincronizadas con SurfaceFlinger. La CPU de fotograma incluye esperas y se solapa con la GPU. Son mediciones del emulador. No hay teléfono físico, prueba térmica, batalla ni HUD en estas cifras.

## Movimiento

Una primera prueba de gestos se interrumpió al retirarse la tarea de Android. Se repitió con el piloto en primer plano a 1600 × 900. En Alto se comprobaron [desplazamiento](Pan.png) y [zoom](Pinch.png). Entre [primera](first.png) y [segunda](second.png) captura, con dos segundos de espera, cambiaron 2330/2500 píxeles en la caída, 1215/2500 en el cauce y 222/2500 en el camino. Repetir con tools/measure-valley-motion.ps1 -Folder docs/evidence/m04-r4. El umbral es una suma de diferencias absolutas RGB mayor de 12.

[EditMode](editmode-tests.xml) completado con 17 pruebas aprobadas de 17.
