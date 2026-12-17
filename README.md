# Mi juego 3D

Proyecto de estrategia en tiempo real para Android desarrollado en Unity 6.5 con URP a partir de OpenEmpires.

![Valle del Fresno en Android](docs/evidence/m02/level2.png)

## Abrir en Unity

Abre la carpeta **Open Empires** con Unity **6000.5.9f1**. Elige la escena y pulsa Play.

- **Assets/Scenes/SampleScene.unity** contiene el juego con partida local y controles táctiles de M01.
- **Assets/Scenes/Valley.unity** muestra el piloto gráfico de M02. Usa dos dedos para desplazar y acercar la cámara en Android, o el botón central y la rueda del ratón en escritorio.

## Compilar en Windows

Consulta la [guía de Android](docs/BUILD_ANDROID.md) y el [flujo del piloto](docs/GRAPHICS_PIPELINE.md). La clave de desarrollo se genera localmente y queda fuera de Git. En una copia nueva, desde la raíz y con Unity cerrado, ejecuta en PowerShell

    powershell -ExecutionPolicy Bypass -File tools/build-android.ps1 -CreateKeystoreIfMissing -Output builds/M01-local.apk
    powershell -ExecutionPolicy Bypass -File tools/build-valley.ps1

## Historial y créditos

Este repositorio comienza con una instantánea de M01 y M02. Los identificadores anteriores citados en la documentación pertenecen al historial local previo. Consulta las [notas de desarrollo](docs/HANDOFF.md) y las [mediciones en Android](docs/PERFORMANCE.md).

El proyecto conserva la [licencia MIT de Open Empires Contributors](LICENSE) y los [avisos de terceros](THIRD_PARTY_NOTICES.md).
