# Valle del Fresno · M04 R3

[Abrir el comparador local](comparar.html) en un navegador con las dos carpetas de evidencia contiguas. A la izquierda está M04 R2 de DeepSeek y a la derecha R3. La referencia Android R2 está en JPEG y R3 en PNG. Las diferencias de compresión, fase del agua y movimiento de los aldeanos limitan la comparación píxel a píxel.

## Iteraciones en Unity 6000.5.9f1

| Revisión | Observación desde la cámara del piloto | Cinco renders y lectura |
|---|---|---|
| [Muestreo original](reference.png) y [ajuste](sampling.png) | Se distinguen más tejas. Las copas se tapan entre sí. | 79 ms |
| [Bosque y ribera](habitats.png) | Hay claros y depósitos de grava. Un tocón invade el camino y la roca estira su textura. | 70 ms |
| [Materiales](materials.png) | Sendero despejado y proyección corregida. La [caída](water-before.png) resulta blanca en exceso. | 68 ms |
| [Resultado](editor.png) | Se distinguen sombras azules en la [cascada](water.png). Revisiones del [bosque](forest.png) y la [roca](rocks.png). | 97 ms |

Son tiempos puntuales del editor, con transferencia a CPU. No equivalen a FPS sostenidos. El control de la última pasada cubrió 327 celdas del río y 134 del acantilado. La cámara pertenece a ValleyM03.unity. No se inició una partida.

## Android · M04 R3 · 17 de diciembre de 2026

APK de desarrollo OpenEmpires-M04-20261217-205008.apk de 180150758 bytes. [Hashes de los seis APK](hashes.txt) y [resultado de compilación](build-result.json). Los cinco anteriores coinciden con la comprobación previa. Instalación limpia del piloto com.mojantino.valle en BlueStacks, GLES3, Android 16. Tras descartar la ventana inicial de 900 × 458, se repitió test-valley.ps1 -M04 -Apk builds\OpenEmpires-M04-20261217-205008.apk -Installed a 1600 × 900.

| Perfil | Fotogramas de la capa en 20 s | FPS R3 | FPS R2 | PSS R3 en KB | Intervalos de 33 ms |
|---|---:|---:|---:|---:|---:|
| Bajo | 1198 | 59,90 | 60,10 | 589551 | 4 |
| Medio | 1160 | 58,00 | 58,10 | 595489 | 42 |
| Alto | 1194 | 59,70 | 53,40 | 600646 | 8 |

Se divide totalFrames de SurfaceView entre los 20 segundos de cada muestra. El campo averageFPS de SurfaceFlinger usa intervalos redondeados. No hubo fotogramas perdidos ni intervalos de 50 ms o superiores en estas muestras. Una ejecución por nivel en orden Medio, Bajo y Alto. La memoria PSS subió entre 8504 y 11956 KB sobre R2. La variación entre pasadas impide atribuir la mejora de Alto a una optimización concreta.

Con Alto activo, check-valley-motion.ps1 capturó first.png y second.png separados por una espera de dos segundos. Para reproducir el análisis se ejecuta tools/measure-valley-motion.ps1 -Folder docs/evidence/m04-r3. En cuadrados de 50 × 50, la diferencia absoluta acumulada de RGB superó 12 en 1979 píxeles de la caída, 1322 del cauce y 121 junto a los personajes. Esto comprueba actividad, sin medir el realismo. Se verificaron visualmente el desplazamiento y el acercamiento en Pan.png y Pinch.png. Después del zoom, zoom-stats.txt registró 1208 fotogramas y cero perdidos en una ventana de 21 s según sus marcas enteras.

El informe de Unity cuenta cinco avisos y cero errores. Entre los mensajes aparecen la obsolescencia de OpenGL ES para Entities Graphics y la omisión de un tipo auxiliar de EntitySelectionProxy en IL2CPP. No se identificó de forma concluyente qué aviso explica la diferencia de uno frente a R2. Los registros levelN.txt incluyen la excepción previa de AssetPackManager y el aviso del sensor de orientación. El piloto llegó a Valley ready en los tres perfiles. Sin prueba térmica, teléfono físico ni batalla.
Pruebas [EditMode](editmode-tests.xml) completadas con 17 de 17 aprobadas.
