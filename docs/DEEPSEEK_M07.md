# M07 · Casas y soldados en el Valle del Fresno

## Encargo para DeepSeek

Trabaja como artista técnico de Blender y Unity URP para Android. El objetivo es que casas y soldados se integren visualmente en el valle y se reconozcan al zoom normal de una partida. Empieza por auditar lo que existe y presentar una comparación de una casa y un soldado en Fresno 1v1. Propongo la casa de primera edad y el lancero como primera pareja de prueba. Confirma el resultado visual con Betto antes de extenderlo al resto del catálogo.

Esta es una propuesta para la siguiente misión. La autorización de M05 cubría solo el entorno. Cuando Betto te encargue M07, limita el cambio a las vistas que autorice. Conserva simulación, civilizaciones, estadísticas, costes, huellas, alcance, navegación y controles.

Lee [AGENTS.md](../AGENTS.md), [HANDOFF](HANDOFF.md) y [compilación Android](BUILD_ANDROID.md) antes de editar. Trabaja únicamente en el repositorio de Betto `mojantino/mi-juego-3D`. Abre la carpeta `Open Empires/` en Unity **6000.5.9f1**. Registra el commit de partida y conserva los cambios locales ajenos. El APK de referencia local es `builds/OpenEmpires-M06-20261218-105644.apk`. Los APK se excluyen de Git.

## Qué cambió y dónde se comprueba

| Etapa | Trabajo heredado |
|---|---|
| M01 y M02 | Partidas locales en Android, controles táctiles y primer laboratorio gráfico aislado. |
| M03 y M04 | Rocas de Blender, bosques, estratos, musgo, senderos, orillas, rápidos y cascada. R3 y R4 refinaron corrientes, materiales y distribución. Revisa [inventario](ASSET_INVENTORY.md), [dirección artística](ART_DIRECTION.md) y [R4](evidence/m04-r4/README.md). |
| M05 · b00beff y a7fb99b | Integración del catálogo en mapas generados. Cambiaron la malla, la costa, la composición y el encuadre. [Auditoría de las diferencias](evidence/m06/AUDIT.md). Los mapas anteriores siguen disponibles. |
| M06 · 4ec29a6 y be1b938 | Fresno 1v1 reutiliza el constructor del piloto en una partida contra la IA. Se verificaron selección, casa terminada y depósito de oro en Android. |
| M06 · e757cc5 | Valle 1v1* usa Map Seed para variar cauce, cornisa, caminos, loma y vegetación. Comparte las reglas de terreno del fijo. |
| M06 · 34ef4eb y d821690 | Corrección del índice de color de unidades neutrales, detección de excepciones, validación final y [evidencias](evidence/m06/README.md). |

**Referencia de aceptación** · Single Player → Fresno 1v1 → perfil Alto, 1600 × 900. Usa el [comparador local](evidence/m06/comparar.html) y repite la toma con la misma civilización, edad, posición, luz y zoom. El laboratorio ValleyM03 conserva edificios y figuras de muestra. La partida real tiene selección, niebla, recursos agotables y vistas operativas.

![Fresno 1v1 en BlueStacks](evidence/m06/match.png)

## Puntos de integración

Rutas relativas a `Open Empires/Assets/`.

- **Entorno** · `Scripts/Map/FresnoTerrain.cs` define relieve y restricciones. `Valley/Map/FresnoMatch.cs` y ValleyMapOverlay construyen el paisaje. La partida se desarrolla en la margen oeste, con bases a 44 casillas. La meseta, el río, la caída y la margen opuesta quedan fuera de la zona jugable. Mantén cámara ortográfica a 39°, giro 0° y tamaño 11,4 para comparar. Conserva materiales, sombras, shaders y perfil URP. No arranques GameBootstrapper dentro del piloto.
- **Casa** · En `Scripts/Core/GameSetup.cs` busca `case BuildingType.House`, `HouseAge1SpriteName`, `CreateBuildingSpritePrefab`, `CreateHousePrefab` y `SetAgeSpriteNames`. La vista actual carga imágenes de `Resources/BuildingSprites/`, con dos variantes estables en edad 1 y cambios en edades 2 y 3. La huella es 2 × 2. Revisa `Scripts/Buildings/BuildingView.cs` para andamios, actualización de edad y visibilidad. Cambiar solo el método de respaldo puede dejar el sprite activo. Si ensayas una malla 3D, evita que se superponga al sprite al terminar la obra o subir de edad.
- **Lancero** · `Scenes/SampleScene.unity` referencia `Prefabs/Units/Spearman.prefab` mediante `spearmanPrefab` en GameSetup, tipo 1. Conserva raíz, escala funcional, collider y SelectionRing. Comprueba los hijos Helmet, Body (2) y Speartip antes de reemplazar geometría. Revisa `Scripts/Units/UnitView.cs`, `UnitAttackVisualAnimator.cs` y `UnitSelectionManager.cs`. Verifica qué transformaciones anima el código antes de cambiar nombres o jerarquías. Evita aplicar el desplazamiento del ataque dos veces. El movimiento real lo dirige la simulación.
- **Regresiones** · Mantén compatibilidad con los recursos originales mediante una opción reversible y acotada al valle durante la prueba. No sobrescribas prefabs compartidos ni modifiques el resto de mapas accidentalmente. Conserva archivos fuente, materiales, referencias y .meta. Documenta procedencia y licencia de cualquier incorporación.

## Orden de trabajo y aceptación

1. Captura el estado inicial con casa y lancero reales en pantalla. Inventaría los modelos, sprites y materiales disponibles, incluidos los edificios de muestra del piloto. Determina qué se puede reutilizar. Mide geometría, materiales, llamadas de dibujo y memoria antes de adoptar una técnica nueva.
2. Prueba una casa. Prioriza tejado de teja cálida, vigas de madera, muros claros y contacto con el suelo. Revisa previsualización, cimientos, construcción, selección, casa terminada, daño, destrucción, cambio de edad y ocultación. Comprueba que dos casas vecinas y el paso de las unidades funcionen.
3. Prueba un lancero. Prioriza silueta de lanza y casco, color de equipo legible y pies apoyados en la pendiente. Comprueba reposo, marcha, giro, ataque, muerte, selección individual y en grupo, barra de salud y niebla. Repite con ambos equipos y un grupo numeroso. Comprueba también un aldeano recolectando y una unidad neutral.
4. Compara fijo y generado, incluida la semilla `-2107295742`. Verifica un mapa convencional para descartar cambios involuntarios. Evita simplificar materiales, shaders o modelos sin medidas que demuestren la necesidad. Distingue calidad artística, legibilidad y coste en las conclusiones.
5. Entrega capturas antes/después, fuentes editables, APK nuevo con nombre único y SHA-256, resultados y límites. Haz commits pequeños y actualiza HANDOFF, ROADMAP e inventario. No publiques en GitHub sin petición de Betto.

## Repetición local

Desde la raíz, en PowerShell y con el entorno Android de Betto preparado. El parámetro Reinstall borra los datos locales de com.openempires.game en BlueStacks. Usa una instancia de pruebas preparada para ello.

```powershell
powershell.exe -ExecutionPolicy Bypass -File tools/run-tests.ps1
$apk = "builds\OpenEmpires-M07-$(Get-Date -Format yyyyMMdd-HHmmss).apk"
powershell.exe -ExecutionPolicy Bypass -File tools/build-android.ps1 -Output $apk
if ($LASTEXITCODE -ne 0 -or !(Test-Path $apk)) { throw "Revisar el informe de compilación" }
Get-FileHash $apk -Algorithm SHA256
powershell.exe -ExecutionPolicy Bypass -File tools/test-m05.ps1 -Apk $apk -Reinstall -Fullscreen -Fresno -Detail 2 -GameStartTimeoutSeconds 62
powershell.exe -ExecutionPolicy Bypass -File tools/test-m05.ps1 -Apk $apk -Installed -Fullscreen -ValleySeed -Seed -2107295742 -Detail 2 -GameStartTimeoutSeconds 62
```

Los scripts abren partidas y recogen muestras. La construcción y el combate necesitan comprobaciones adicionales, con capturas y logcat. M06 obtuvo 23/23 pruebas EditMode, incluidas 32 semillas. En Alto con BlueStacks se midieron 28,5 FPS en el fijo y 28,2 en el generado, contando fotogramas durante 20 s. PSS de 1.040.683 y 992.319 KB, respectivamente. Compara con una escena de carga equivalente. El aviso AssetPackManager sigue registrado. Quedaron pendientes el teléfono ARM64, una partida hasta la victoria y la captura del rótulo Neutral. El ataque se verificó en simulación.
