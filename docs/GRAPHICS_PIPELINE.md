# Piloto M02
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
