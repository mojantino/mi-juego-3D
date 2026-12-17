# Piloto M02

## M05 · Integración del entorno Valley en partidas jugables

La integración vive en `Open Empires/Assets/Valley/Map/` y no requiere abrir ni copiar
`ValleyM03.unity`. En ejecución, `ValleyMapOverlay` se registra con
`RuntimeInitializeOnLoadMethod` (se niega a activarse si la escena contiene `ValleyPilot`),
escucha `MapRenderer.MapInitialized` y sustituye el aspecto visual del mapa generado:

- `ValleyMapMasks`: máscaras de suelo, profundidad de agua, sombra de contacto, caminos y
  anillo de aldea derivadas de `MapData`, bases y `MapSeed`.
- `ValleyMapArtCatalog`: carga tarjetas, texturas Talus, mallas, shaders y crea los 12
  materiales; todos se registran para la niebla de guerra.
- `ValleyMapResourceArt`: árboles 3D para madera y grupos Talus para comida, oro y piedra;
  usa `ResourceNode.AttachArtVisual` y conserva los nodos de simulación.
- `ValleyMapGroundCover` y `ValleyMapRocks`: capas de vegetación y salientes en lotes;
  ningún collider nuevo ni escritura de tiles.
- `ValleyMapProfile`: perfiles Bajo/Medio/Alto; Android usa Medio por defecto y acepta el
  extra de actividad `detail=0/1/2`.
- `FogOfWarRenderer`: activa `_FogActive` y asigna `_FogOfWarTex` a los materiales nuevos;
  `MapRenderer.TreeMaterials` los publica para `GameSetup`.

Los shaders del mapa están en `Assets/Valley/Resources/Shaders/Vale.shader` (nombre
`Vale/Surface`) y `ValleyMapWater.shader` (nombre `Vale/MapWater`). Están ahí para que
Unity los empaquete en Android; el primer APK de prueba los perdía porque ninguna escena
los referenciaba. `Canopy.cs` comparte ahora `ValleyTreeFactory.cs` con las partidas
reales; el piloto sigue usando los mismos materiales y la misma escena.

Comandos:

    powershell -ExecutionPolicy Bypass -File tools\preview-map.ps1 -Seed 42 -Profile 2 -Out map-final
    powershell -ExecutionPolicy Bypass -File tools\test-m05.ps1 -Apk builds\OpenEmpires-M05-<marca>.apk -Reinstall -FpsSeconds 20
    powershell -ExecutionPolicy Bypass -File tools\test-m05.ps1 -Detail 0
    powershell -ExecutionPolicy Bypass -File tools\run-tests.ps1

`preview-map.ps1` escribe `logs/map-<tag>-*.png` y `logs/map-<tag>-summary.txt`; el
previsualizador de editor usa el mismo `ValleyMapOverlay.BuildForPreview`. El generador de
mapas y sus tiles no se modificaron: siguen existiendo solo los lagos/estanques existentes,
no ríos ni cascadas generados. Evidencia: `docs/evidence/m05/README.md`.
MapGenerator alimenta MapData. MapRenderer usa SampleHeight por 8 y billboards. GameSimulation y la navegación consultan la cuadrícula. RTSCameraController usa ortográfica entre 5 y 40. Se conserva la malla para compartir alturas y máscara de paso. Mobile_RPAsset admite HDR, SRP Batcher, sombras principales 4096 con dos cascadas y distancia 95.


## Reproducción
Desde la raíz, PowerShell 5.1 con Unity cerrado.

    powershell -ExecutionPolicy Bypass -File tools/preview-valley.ps1
    powershell -ExecutionPolicy Bypass -File tools/build-valley.ps1
    powershell -ExecutionPolicy Bypass -File tools/test-valley.ps1 -Apk "builds\OpenEmpires-M02-<marca>.apk"

El primer comando abre y comprueba Assets/Scenes/Valley.unity desde Valley/Editor/ValleyPreview.cs y escribe logs/valley.png. La escena guarda referencias a shaders y al prefab. Pulsar Play para poblarla. En escritorio arrastrar con el botón central y usar la rueda. En Android usar dos dedos para desplazar y pellizcar. El segundo comando usa AndroidBuild.cs con OPENEMPIRES_VALLEY=1 y nombre de archivo fechado. El tercero requiere el invitado de BlueStacks iniciado, reinstala solo com.openempires.valley y guarda logs/valley-<marca>/level*. El flujo de compilación normal sigue en BUILD_ANDROID.md.

## Organización
ValleyPilot.cs crea MapData 96 por 96, con origen visual en (48,48), escala 8 y malla central de 60 por 60 a intervalos de 0,25. MeshCollider usa esa geometría. Bank reserva el río y se bloquean las pendientes abruptas y celdas de tronco. La cámara ortográfica usa inclinación 39 grados. El piloto no inicializa GameBootstrapper. Para integrar en partida hay que registrar huellas de rocas y edificios, recursos recolectables, comprobar las rutas y sincronizar las alturas antes de activar la simulación. No copiar los adornos directamente a mapas jugables.

## Perfiles
En Inspector elegir Detail antes de Play. Android toma el extra entero detail de la actividad. El valor predeterminado es 1. Se clona URP en ejecución. La prueba del editor llama Generate directamente, por lo que usa la calidad Mobile del editor sin la clonación de Start.

| Perfil | Sombras | Escala | Vegetación y agua |
|---|---|---|---|
| 0 Bajo | 1024 duras | 78% | 360 intentos de árbol, corriente básica, sin partículas ni volumen activo |
| 1 Medio | 2048 suaves | 100% | 500 intentos, ondas y bruma |
| 2 Alto | 4096 suaves | 100% | 640 intentos, espuma fina y doble emisión |

Cada grupo comparte material y malla. Esto reduce envíos pero limita el descarte por cámara. Para mapas mayores dividir en sectores y medir LOD antes de multiplicar densidad.

### Repetición a pantalla completa
Si Valley ready indica 900x458, abrir el selector de ventana de BlueStacks y escoger Pantalla completa. Repetir test-valley.ps1 con el mismo -Apk y -Installed para conservar ese ajuste. Usar -Levels 1 para repetir solo medio. El modo -Installed presupone que se conserva el APK instalado en la ejecución limpia. Para las capturas Pan.png y Pinch.png se ejecutó en ese orden el script invoke-android-multitouch.ps1 con -Gesture Pan o Pinch, -Serial 127.0.0.1:6610 -PanX -150 -PanY 90 -ZoomDelta 125.

## M03 — Valle del Fresno

Abrir Assets/Scenes/ValleyM03.unity y pulsar Play. Valley.unity conserva M02. M03 usa refined para seleccionar la generación y un par de shaders específicos. La escena guarda referencias a los seis OBJ y comparte el generador de alturas con M02. No hay integración de partidas. Las rocas y la hierba son visuales. Los controles se conservan.

Desde la raíz en Windows PowerShell, con el editor cerrado, ejecutar

    powershell -ExecutionPolicy Bypass -File tools/preview-valley.ps1 -M03
    powershell -ExecutionPolicy Bypass -File tools/build-valley.ps1 -M03
    powershell -ExecutionPolicy Bypass -File tools/test-valley.ps1 -M03 -Apk "builds\OpenEmpires-M03-<marca>.apk"

Las capturas del editor son logs/valley.png y logs/close.png. El paquete independiente com.mojantino.valle se prueba en BlueStacks. Si se abre en ventana, elegir Pantalla completa en el marco del emulador y repetir la última orden con -Installed. La compilación normal y la de M02 no usan la opción -M03.

Para regenerar los modelos desde Blender 5.3, ejecutar en la raíz con el editor cerrado. Esto vuelve a escribir los seis OBJ y el archivo editable. Mantener los nombres y los .meta para conservar las referencias.

    & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup --python-exit-code 1 --python tools/sculpt-crags.py

## M04 — Ronda artística sobre ValleyM03

M04 no crea escena nueva: sigue abriendo Assets/Scenes/ValleyM03.unity con refined activo, los mismos edificios y unidades y el mismo paquete com.mojantino.valle. La diferencia de compilación es solo la etiqueta del producto (Valle del Fresno M04), activada con OPENEMPIRES_M04=1; tools/build-valley.ps1 -M04 activa además OPENEMPIRES_M03=1. M03 sigue compilando con -M03. El APK M04 no inicia GameBootstrapper.

Desde la raíz, con Unity cerrado:

    powershell -ExecutionPolicy Bypass -File tools/preview-valley.ps1 -M04
    powershell -ExecutionPolicy Bypass -File tools/build-valley.ps1 -M04
    powershell -ExecutionPolicy Bypass -File tools/test-valley.ps1 -M04 -Apk "builds\OpenEmpires-M04-<marca>.apk"
    powershell -ExecutionPolicy Bypass -File tools/check-valley-motion.ps1

ValleyPreview.Render escribe valley.png (encuadre RTS), close.png, forest.png, rocks.png, water.png, zoomout.png (tamaño ortográfico 13) y zoomin.png (tamaño 5). Las cinco vistas extra se añadieron en M04 para revisar follaje, rocas, caída y LOD. El preview no abre simulación.

test-valley.ps1 usa el mismo paquete que M03; -M04 es un alias cómodo. Para repetir muestras sin reinstalar, usar -Installed. Antes de muestrear, el invitado debe estar en pantalla completa: si el log dice "Valley ready ... 900x458", abrir el selector de ventana de BlueStacks (barra del título de la app), elegir Pantalla completa, volver a lanzar con -Installed y confirmar 1600x900. Una instalación limpia puede volver a abrir la app en ventana, así que hay que repetir ese paso si aparece 900x458. La muestra completa de M04.7 está en logs/valley-20261217-181105 y su resumen en evidence/m04.

### Texturas y modelos de M04

Los PNG de tarjetas se generan sin conexión y se copian a Assets/Valley/Resources/Valley con sus .meta. Los nombres son parte del contrato de Resources.Load y no deben cambiarse sin actualizar Grove.cs, Canopy.cs y Meadow.cs.

    & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup --python-exit-code 1 --python tools/render-foliage.py
    <python-con-numpy-y-Pillow> tools/make-valley-textures.py

render-foliage.py escribe art/m04/foliage (CanopyBroadleaf, CanopyFir, CanopyPine, FernFrond, SedgeSpray). make-valley-textures.py escribe art/m04/textures (Bark, Moss, RockDetail, RockNormal y Cobble, más vistas previas JPG). RockNormal se importa lineal mediante Assets/Editor/ValleyTextureImport.cs; no debe tratarse como textura de color. El generador de cragas es el de M03 y ahora guarda el .blend en art/m04/crags; los seis OBJ de Assets/Valley/M03 se regeneran con la orden de la sección anterior.

- Canopy.cs: doce variantes por especie y dos LOD; las tarjetas se colocan en corona y a lo largo de ramas, no como discos apilados. El abeto y el pino usan curvas de brazos distintas. La corteza usa _Kind=6 y una textura de placas; las raíces se mantienen. M04.7 rehízo CanopyBroadleaf con hojas más pequeñas/densas y mantiene el LOD0 hasta un tamaño relativo de 0,15 en Medio/Alto (0,31 en Bajo).
- Gneiss.cs: CliffFace() construye en tiempo de ejecución una malla de frente de acantilado con lechos parciales, grietas y cierres laterales; los seis Gneiss OBJ siguen siendo las rocas de talud, orilla y cima. Durante la sustitución se consumen las mismas secuencias aleatorias de las rocas ocultas para no alterar la colocación de árboles y arbustos.
- Vale.shader: _Kind=0 suelo (musgo, bosque, empedrado, banco y roca de talud), 1 troncos caídos/hojarasca, 2 follaje/helechos con alpha clip 0.43, 3 rótulos de edificios con alpha 0.76, 4 roca, 5 hierba y 6 corteza. Las texturas globales nuevas son _Moss, _RockDetail, _RockNormal y _Cobble; _ValleyAmbientSky y _ValleyAmbientGround se fijan por Shader.SetGlobalColor. _RockNormal se combina con las micro-normales de _NormalTile en las dos orientaciones de la roca.
- Current.shader y River.cs: caída más vertical, dos láminas en Medio/Alto, espuma rota, vetas, ondas al pie y bruma adicional en Atmosphere.cs; el perfil Bajo conserva una sola lámina y no crea partículas.
- Meadow.cs, Grove.cs y la pradera usan tarjetas de helecho/junco, matas altas con espigas, flores violetas/amarillas y el empedrado irregular. ValleyPilot.cs añade la luz cálida lateral, relleno frío y el posproceso ACES/split toning/viñeta en Medio y Alto. El perfil Bajo no activa posproceso.

Las texturas de tarjeta están a 1024 px y las de detalle a 512 px; todas están bajo Resources/Valley. El APK M04 actual mide 180129570 bytes, unos 32 MB más que M03, y la compilación anterior M04 (172519) se conserva. La consecuencia práctica es que cualquier reducción de tamaño debe hacerse ajustando importación o resolución de esos mapas, no borrando archivos sin actualizar los materiales. Ver PERFORMANCE.md para las medias y las limitaciones de la muestra.

## M04 R3 · Diagnóstico de definición

La captura frontal del centro urbano ocupa unos 261 píxeles de ancho a 1600 × 900. El original de 3000 se importa a 2048 en ASTC 6×6 con doce niveles, bilineal y anisotropía 1. Véase [inspección de Unity](evidence/m04-r3/editor-check.txt). A esa reducción se pierde detalle fino al seleccionar mipmaps. El ajuste local del muestreo recupera tejas y entramados incluso manteniendo compresión y tamaño. La iluminación también cambió entre capturas, así que la comparación no aísla la contribución de ASTC. Las tarjetas miran a cámara y apenas se beneficiarían de aumentar la anisotropía.

Bajo conserva la escala interna de 0,78 y los otros perfiles 1. MSAA 1× y sin FXAA ni TAA. MSAA actuaría sobre bordes geométricos y un filtro de pantalla podría suavizar la teja. Se ensayó un sesgo de −0,64 y se dejó −0,52 en Vale.shader para moderar el parpadeo al alejar la cámara. Se conservan mipmaps y originales. La pared separa el muestreo de caras y repisas, conserva su normal y oscurece recovecos. El contacto utiliza manchas locales en lugar de una pasada SSAO. Current.shader combina profundidad, normales y máscara de obstáculos con canales de caída sombreados. Los reflejos son aproximados.

## M04 R4 · Materiales y revisión

Ejecutar tools/preview-valley.ps1 -Lab para generar QuarryLab.unity y doce encuadres con la cámara del piloto, o -M04 para el valle integrado. La escena de laboratorio se guarda como copia al renderizar y se construye al iniciar el modo de juego. El laboratorio mantiene la topografía y omite edificios y aldeanos. La escena del APK sigue siendo ValleyM03.unity.

QuarryImport aplica ASTC 6×6 y mipmaps a tres texturas periódicas de 1024². Ochre lleva albedo sRGB y AO local en alfa. Relief usa RG para la pendiente de normal, B para rugosidad y A para retención de humedad. Lichen contiene distribución, grano, variación y relieve. Los dos últimos mapas se leen en lineal. Se horneó un campo de altura periódico por procedimiento, sin transferir normales por rayos desde cada malla esculpida. Vale.shader usa proyección triplanar para el mineral y una aproximación de brillo dieléctrico en URP. No equivale al BRDF completo de Lit. La humedad combina cercanía al cauce, cota y orientación de la cara. La sombra direccional modula la iluminación y la orientación sirve de aproximación al abrigo para el musgo.

El terreno mezcla los mapas existentes de tierra, césped, hojarasca y adoquines con el nuevo grano, humedad, grava y arena. Se combinan por máscaras de vértice, relieve y ruido. Las doce mallas por sectores de Sward comparten material opaco, sin sombras proyectadas por brizna. Se aplica el viento del valle en los extremos. Los helechos se forman con pares de foliolos. Los árboles mantienen LODGroup. La piedra comparte material con instancing habilitado y selecciona LOD según tamaño y perfil. Las instancias pequeñas evitan el bisel y se mantiene el sombreado de contacto en el suelo.
