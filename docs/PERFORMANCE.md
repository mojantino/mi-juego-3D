# Rendimiento

## M05 · Integración en partidas reales (17 Dic 2026)

BlueStacks Desktop 1600 × 900, partida local 1v1, perfil por defecto Medio salvo indicación.
Cada muestra: `dumpsys SurfaceFlinger --timestats -clear -enable`, 20 s, `-dump`, capa
SurfaceView de `com.openempires.game`, y `dumpsys meminfo` inmediatamente después. La
instalación de M05 fue limpia. El APK M01 se midió por separado como referencia.

| Muestra | Semilla | Perfil | FPS medios | Fotogramas | PSS KB |
|---|---:|---|---:|---:|---:|
| M01 (referencia) | -1677133441 | — | 30,330 | 603 | 835 827 |
| M05 | -1456412324 | Medio | 30,254 | 599 | 845 443 |
| M05 | 1988785415 | Bajo (`detail=0`) | 30,228 | — | 941 332 |
| M05 | -1857814295 | Alto (`detail=2`) | 30,305 | — | 905 843 |

El emulador entrega ~30,3 FPS también con M01, por lo que las diferencias entre perfiles
no miden la carga del arte. La muestra limpia M05 usa ~10 MB más de PSS que M01; las
muestras Bajo/Alto se tomaron con otras semillas y estados de partida, por lo que su PSS no
es comparable directamente. No se midió un teléfono ARM64 físico; el coste real de la
proyección triplanar, los LOD y las tarjetas queda pendiente en hardware real. Detalles y
limitaciones en `evidence/m05/README.md`.
BlueStacks 1600x900, M01 1v1 local, captura evidence/m02/M01.png. SurfaceFlinger --timestats de SurfaceView durante el inicio de la partida, 170 frames, media 30.141 FPS. dumpsys meminfo TOTAL PSS 886341 KB. Muestra corta. El piloto sin simulación ni HUD tendrá otra carga.

Editor terrain, five Camera.Render calls plus readback 31 ms, not player FPS.
Grove same editor test 49 ms.
River and grading, same editor test 71 ms.
Contact shade and air 59 ms. These timings include readback and vary between runs.
Clear bank iteration 52 ms, corrected fall 59 ms in editor. See ART_DIRECTION for changes.

## Android M02, 17 de diciembre de 2026

Instalación limpia en BlueStacks Desktop, Android 16, ARM64 traducido, OpenGL ES 3, development. Cámara inicial fija, salida 1600 × 900. Se excluyeron los ensayos en ventana 900 × 458 y la muestra durante el cambio de tamaño. Tras el registro de inicio se esperaron cuatro segundos. Se usó dumpsys SurfaceFlinger --timestats -clear -enable, espera de 20 segundos y -dump seguido de -disable. Se tomó la capa SurfaceView de com.openempires.valley y luego dumpsys meminfo. Capturas y datos en evidence/m02/levelN.png, levelN-stats.txt y levelN.txt.

| Perfil | Fotogramas en unos 20 s | FPS aproximados | Intervalos de presentación | PSS KB |
|---|---:|---:|---|---:|
| 0 Bajo | 1200 | 60 | 1199 de 16 ms, 1 de 33 ms | 589587 |
| 1 Medio | 1202 | 60 | 1202 de 16 ms | 593702 |
| 2 Alto | 1202 | 60 | 1202 de 16 ms | 600575 |

El campo averageFPS del histograma informa 62,445 o 62,500 al agrupar en intervalos enteros de 16 ms. Se comunica el recuento por ventana de tiempo redondeado. Ninguna capa registró droppedFrames. Los tres perfiles superan el objetivo provisional de 30 en estas muestras. No se midió estabilidad térmica, desplazamiento continuo, batalla o teléfono real. El piloto pide 60 FPS y omite interfaz y simulación. La diferencia respecto a M01 no cuantifica una mejora de rendimiento del juego.

Las 5 advertencias del informe de compilación conviven con 0 errores. En el arranque se registra ClassNotFoundException para AssetPackManager, también observada en M01, y un aviso del sensor de orientación del emulador. El proceso continuó en los tres casos. El informe está en evidence/m02/build-result.json.

## M03 · Iteraciones en Unity 6000.5.9f1

Se calentó la cámara, se cronometraron cinco llamadas a Camera.Render a 1600 × 900 y una lectura de píxeles. La segunda vista cercana se capturó fuera del cronómetro. Son muestras únicas sensibles al trabajo del editor y a la sincronización de GPU. No equivalen a FPS de juego ni miden de forma aislada el coste de cada cambio.

| Variante acumulada | Tiempo total en ms |
|---|---:|
| M02 de referencia, comprobación previa | 56 |
| Copas y dos LOD | 67 |
| Primeras rocas | 100 |
| Repisas y agua | 90 |
| Prado y luz | 79 |
| M03 con ajustes finales | 84 |

El editor comprobó la misma malla para colisión y suelo, la celda central transitable, 327 celdas de río y 134 de acantilado bloqueadas para movimiento y construcción. Los modelos decorativos no registran ocupación de recursos. La escena sigue siendo un piloto gráfico.

### BlueStacks · M03

Paquete com.mojantino.valle de desarrollo, instalación limpia, Android 16, ARM64 traducido y GLES 3. Se excluyó una prueba inicial en ventana 900 × 458. Se usó el mismo método que M02, con cámara fija, 4 segundos de calentamiento y 20 segundos de SurfaceFlinger por perfil. La salida fue de 1600 × 900. Bajo usa una escala interna del 78 %. Cada media se calcula con totalFrames de la capa SurfaceView dividido por 20. El histograma de Android redondea los intervalos a milisegundos.

| Perfil | Fotogramas | FPS medios | 16 / 33 / 50 ms | PSS KB |
|---|---:|---:|---:|---:|
| Bajo | 1197 | 59,85 | 1192 / 5 / 0 | 577958 |
| Medio | 978 | 48,90 | 756 / 221 / 1 | 584209 |
| Alto | 938 | 46,90 | 676 / 261 / 1 | 593796 |

M02 rondó 60 FPS en los tres perfiles. En M03, medio y alto presentan un coste adicional y un intervalo de 50 ms cada uno. Las medias superan 30 FPS, pero estas muestras no demuestran un mínimo estable ni permiten predecir la carga de una partida en un teléfono. Antes de ampliar el mapa, medir con Unity Profiler el coste de las sombras y las llamadas de dibujo de cada LOD, además del tiempo de GPU durante el desplazamiento.

Compilación con 0 errores y 5 avisos. Se repiten la excepción de arranque AssetPackManager y el aviso de orientación del emulador de M02. Los tres procesos alcanzan Valley ready y renderizan. Evidencias en evidence/m03/levelN.png, levelN.txt, levelN-stats.txt y build-result.json. Comparación local en evidence/m03/comparar.html.

Para comprobar el movimiento, ejecutar tools/check-valley-motion.ps1 con M03 en primer plano. Se guardaron first.png y second.png con la cámara fija en alto y dos segundos de espera entre capturas. De 2500 píxeles por recorte de 50 × 50, cambiaron 1405 en la caída (centro 1090,200), 1430 en el cauce (1070,535) y 122 junto a los aldeanos (775,466), con suma de diferencias absolutas RGB superior a 12. Pan.png y Pinch.png documentan los dos gestos posteriores.

## M04 · Editor y BlueStacks a pantalla completa

La pasada de editor con ValleyPreview.Render (cinco Camera.Render más lectura a 1600 × 900) dio 71 ms en la comprobación final de M04.7; durante la ronda se observaron 71–91 ms. Son muestras únicas del editor, no FPS de juego. El render valida 327 celdas de río, 134 de acantilado, el centro transitable y la malla de colisión compartida.

### BlueStacks · M04

Paquete com.mojantino.valle, etiqueta Valle del Fresno M04, build de desarrollo, Android 16, ARM64 traducido, GLES 3. Se descartaron las pasadas en ventana 900 × 458; las cifras que siguen corresponden al APK M04-20261217-175729 a 1600 × 900 con la app en Pantalla completa, cuatro segundos de calentamiento y 20 s de SurfaceFlinger por perfil. Se conserva la convención M03: fotogramas de la capa SurfaceView divididos por 20 s. El campo averageFPS de SurfaceFlinger fue 62,500 / 60,348 / 55,197, respectivamente; se indican aparte para no mezclar definiciones.

| Perfil | Fotogramas en 20 s | FPS medios | 16 / 33 / 50 ms | Perdidos | PSS KB |
|---|---:|---:|---:|---:|---:|
| Bajo | 1202 | 60,10 | 1202 / 0 / 0 | 0 | 580867 |
| Medio | 1162 | 58,10 | 1123 / 39 / 0 | 0 | 583533 |
| Alto | 1068 | 53,40 | 935 / 133 / 0 | 0 | 592142 |

La primera compilación M04 (172519) había medido 1201/1167/1081 fotogramas (60,05/58,35/54,05) y PSS 578999/584125/591736 KB. La segunda (175729), con RockNormal, tarjeta frondosa más fina y umbral LOD0 0,15 en Medio/Alto, queda casi igual en la cámara fija; las diferencias están dentro de la variación de una muestra de 20 s. Frente a M03, Bajo sigue en ~60 y Medio/Alto se mantienen por encima de los 48,90 y 46,90 registrados entonces. No es un A/B controlado: cambian el APK, la sesión del emulador y la carga del host, y el APK creció de 148,9 MB a 180,1 MB. La sustitución de las rocas grandes por el frente continuo y la reducción de mallas de roca son la explicación más probable; confirmarlo exige perfilar lotes y sombras. No se observaron intervalos de 50 ms ni fotogramas perdidos, pero siguen siendo tomas fijas de 20 s.

Compilación con 0 errores y 4 avisos; build-result.json y los levelN-stats.txt están en evidence/m04. El arranque sigue mostrando la excepción AssetPackManager ya conocida. La validación de M04 no cubre teléfono ARM64 físico, uso prolongado, temperatura, batalla ni HUD. Tampoco hay una muestra separada a zoom máximo en Android: el umbral LOD0 cambió en M04.7 y las cifras de la tabla son de cámara fija a zoom inicial.

### Movimiento y gestos · M04

Con Alto en primer plano y a 1600 × 900 se ejecutó tools/check-valley-motion.ps1. Entre first.png y second.png, con dos segundos de espera y la cámara fija, cambiaron 1872 de 2500 píxeles en la caída (centro 1090,200), 1601 en el cauce (1070,535) y 65 junto a los aldeanos (775,466), con el mismo umbral RGB > 12. La caída y el cauce muestran más cambio que en M03; el recorte de aldeanos queda por debajo del de la primera pasada M04 (115), compatible con cambios de partículas y sombras. Después se enviaron Pan y Pinch con tools/invoke-android-multitouch.ps1 y el script confirmó el foco de com.mojantino.valle. Las capturas de movimiento, Pan y Pinch están en evidence/m04.

Para reducir el APK sin sacrificar follaje, el siguiente experimento debería separar importación de las tarjetas de copa (1024) de los mapas de musgo, roca, RockNormal y empedrado (512 con compresión) y medir el efecto en tamaño y en las mismas tres muestras. No se hizo en esta ronda para no mezclar cambios visuales con optimización de empaquetado. El siguiente muestreo de rendimiento debería cubrir además el zoom máximo en Medio y Alto con el nuevo umbral LOD0.

## Android · M04 R3 · 17 de diciembre de 2026

APK de desarrollo OpenEmpires-M04-20261217-205008.apk de 180150758 bytes. [Hashes de los seis APK](evidence/m04-r3/hashes.txt) y [resultado de compilación](evidence/m04-r3/build-result.json). Los cinco anteriores coinciden con la comprobación previa. Instalación limpia del piloto com.mojantino.valle en BlueStacks, GLES3, Android 16. Tras descartar la ventana inicial de 900 × 458, se repitió test-valley.ps1 -M04 -Apk builds\OpenEmpires-M04-20261217-205008.apk -Installed a 1600 × 900.

| Perfil | Fotogramas de la capa en 20 s | FPS R3 | FPS R2 | PSS R3 en KB | Intervalos de 33 ms |
|---|---:|---:|---:|---:|---:|
| Bajo | 1198 | 59,90 | 60,10 | 589551 | 4 |
| Medio | 1160 | 58,00 | 58,10 | 595489 | 42 |
| Alto | 1194 | 59,70 | 53,40 | 600646 | 8 |

Se divide totalFrames de SurfaceView entre los 20 segundos de cada muestra. El campo averageFPS de SurfaceFlinger usa intervalos redondeados. No hubo fotogramas perdidos ni intervalos de 50 ms o superiores en estas muestras. Una ejecución por nivel en orden Medio, Bajo y Alto. La memoria PSS subió entre 8504 y 11956 KB sobre R2. La variación entre pasadas impide atribuir la mejora de Alto a una optimización concreta.

Con Alto activo, check-valley-motion.ps1 capturó first.png y second.png separados por una espera de dos segundos. Para reproducir el análisis se ejecuta tools/measure-valley-motion.ps1 -Folder docs/evidence/m04-r3. En cuadrados de 50 × 50, la diferencia absoluta acumulada de RGB superó 12 en 1979 píxeles de la caída, 1322 del cauce y 121 junto a los personajes. Esto comprueba actividad, sin medir el realismo. Se verificaron visualmente el desplazamiento y el acercamiento en Pan.png y Pinch.png. Después del zoom, zoom-stats.txt registró 1208 fotogramas y cero perdidos en una ventana de 21 s según sus marcas enteras.

El informe de Unity cuenta cinco avisos y cero errores. Entre los mensajes aparecen la obsolescencia de OpenGL ES para Entities Graphics y la omisión de un tipo auxiliar de EntitySelectionProxy en IL2CPP. No se identificó de forma concluyente qué aviso explica la diferencia de uno frente a R2. Los registros levelN.txt incluyen la excepción previa de AssetPackManager y el aviso del sensor de orientación. El piloto llegó a Valley ready en los tres perfiles. Sin prueba térmica, teléfono físico ni batalla.

## M04 R4 · Cantera

[Seis muestras de SurfaceFlinger y detalle CPU/GPU](evidence/m04-r4/README.md). Media a 1600 × 900 de 59,45 / 53,95 / 52,88 FPS. R3 registró 59,90 / 58,00 / 59,70. La memoria PSS aumentó aproximadamente 14 / 27 / 30 mil KB. Cero droppedFrames, tres intervalos de 50 ms en la segunda muestra de Medio. ValleyTiming.cs recoge tiempos en desarrollo Android y AndroidBuild restaura la preferencia del editor.

## M06 · Alto en BlueStacks a 1600 × 900

APK 105644. En 20 s al inicio de cada partida, Fresno 1v1 registró 570 fotogramas (28,5 FPS) y PSS de 1.040.683 KB. Valle por semilla registró 564 (28,2 FPS) y 992.319 KB. Cero descartados en ambas muestras. M05 rondaba los 30 FPS con otra composición. [Método y registros](evidence/m06/README.md).
