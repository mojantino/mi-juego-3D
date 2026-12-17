# Rendimiento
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
