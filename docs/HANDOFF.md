# M06 · Valle jugable · 18 de diciembre de 2026

APK de desarrollo `builds/OpenEmpires-M06-20261218-105644.apk`, paquete `com.openempires.game`. Código hasta 34ef4eb. [Pruebas, límites y repetición](evidence/m06/README.md) · [Comparador](evidence/m06/comparar.html) · [Diagnóstico M05](evidence/m06/AUDIT.md).

En Single Player, Fresno 1v1 usa el piloto original y Valle 1v1* usa Map Seed. Mantener el laboratorio ValleyM03 aislado. FresnoTerrain define el relieve, el agua y las restricciones para ambos mapas. FresnoMatch reutiliza el render del piloto. La zona de partida está en la margen oeste. Pendientes de prueba en dispositivo ARM64, equilibrio y victoria completa antes de extender esta composición a otras familias de mapas.

# M05 · Entorno Valley en partidas reales · 17 de diciembre de 2026

Estado actual: integración validada en una partida local real con instalación limpia en BlueStacks. Código en `b00beff`; este documento y la evidencia se añadieron después sin cambiar el APK. El piloto `ValleyM03.unity` sigue siendo el laboratorio y no se tocaron los APK M01–M04.

- APK final: builds/OpenEmpires-M05-20261217-231537.apk, 184 454 168 bytes, com.openempires.game, SHA-256 8F4EA698526132EC1F26F30FC64556040E38564DBE86F8B762E4F87AEBABB531. Unity 6000.5.9f1, 0 errores y 9 avisos, 217,3 s. Etiqueta Open Empires, desarrollo, ARM64/IL2CPP/GLES3, URP Mobile. Firma de desarrollo, certificado SHA-256 856932BD5F8A82E240DC82AAA6CEB51879F27AB360F8C666C1A47BA2DEDD1652. Los M05 intermedios 222155 y 224323 no son entregables (shaders ausentes o integración previa).
- Evidencia: [informe y capturas](evidence/m05/README.md), [comparación M04/M05](evidence/m05/comparison-m04-m05.jpg). EditMode 17/17. El preview del piloto M04 sigue pasando (327 celdas de río y 134 de acantilado).
- Integración: `ValleyMapOverlay` se instala solo en escena de juego, escucha `MapRenderer.MapInitialized` y construye el entorno sin copiar la escena piloto. `ValleyMapMasks` genera suelo, agua, sombra de contacto y senderos desde `MapData`, bases y semilla. `ValleyMapArtCatalog` reúne texturas, mallas Talus, shaders y materiales. `ValleyMapResourceArt` sustituye madera, comida, oro y piedra conservando los nodos y sus colliders. `ValleyMapGroundCover` y `ValleyMapRocks` añaden vegetación y salientes Talus solo sobre tiles no transitables. `ValleyTreeFactory` comparte la generación de árboles con `Canopy.cs`. Los shaders `Vale/Surface` y `Vale/MapWater` están en `Resources/Shaders` para que el APK los incluya.
- Niebla: `FogOfWarRenderer` activa `_FogActive` y asigna la textura a los materiales nuevos; `MapRenderer.TreeMaterials` los expone a `GameSetup`. No se cambian IDs, cantidades, huellas, simulación, personajes ni edificios.
- Rendimiento en BlueStacks 1600 × 900: M01 base 30,330 FPS y PSS 835 827 KB; M05 Medium limpio 30,254 FPS, 599 fotogramas, 0 caídos, PSS 845 443 KB; Low 30,228 FPS; High 30,305 FPS. El emulador entrega ~30,3 FPS también con M01, por lo que estas muestras no demuestran mejora ni regresión de FPS del arte; sirven para confirmar que el caso base no se degrada de forma apreciable. Semillas observadas: -1456412324, 1681273405, 69728872, -21370060, -419401711, 1577828823, 1988785415 (Low) y -1857814295 (High). El campo Map Seed del menú se puede escribir y el valor aparece en `[SyncCheck] MapSeed=`.
- Juego comprobado con el APK final: selección de aldea/aldeano, colocación de una casa con el panel normal (madera 200→150 y barra de obra) y orden de recolección con desplazamiento del aldeano. El combate se provocó con el botón de depuración Spawn del propio juego; se vieron barras de vida y respuesta de la aldea. La IA del oponente construyó un molino según `[Construct]`.
- Límites: no se añadieron ríos ni cascadas generadas; el generador solo produce estanques/lagos de orillas suaves y no hay cauce ni desnivel junto al agua en las semillas probadas. Cambiarlo exige tocar `MapGenerator` y la navegación, fuera del alcance de esta entrega. Tampoco hay asset ScriptableObject de catálogo, prefabs nuevos de vegetación, variantes de hora/clima ni prueba en teléfono ARM64 físico. En algunas vistas alejadas aparece una banda negra inferior de la cámara ortográfica existente. En una ejecución la captura a 5 s del marcador salió en blanco; a los 15 s era correcta y el script ya espera ese margen.
- Reproducir: [README de M05](evidence/m05/README.md). `tools/preview-map.ps1 -Seed 42 -Profile 2 -Out map-final`; `tools/test-m05.ps1 -Apk builds/OpenEmpires-M05-20261217-231537.apk -Reinstall -FpsSeconds 20`; `tools/test-m05.ps1 -Detail 0|2`; `tools/run-tests.ps1`.
- Siguiente tarea exacta para DeepSeek Harness: añadir ríos/cascadas como rasgos de generación deterministas con tiles Water/Cliff reales y validar bases, recursos y rutas en varias semillas; después crear el catálogo como asset de Resources y variantes ambientales, y repetir las muestras en un teléfono ARM64 físico. No tocar ValleyM03 ni los APK M01–M04.

# M04 R4 · Cantera y pradera · 17 de diciembre de 2026

Versión actual sobre 7da1aa7. Biblioteca y laboratorio en 3a02f86 e integración en d83bca5. [Comparador](evidence/m04-r4/comparar.html), [laboratorio](evidence/m04-r4/lab/index.html) e [informe](evidence/m04-r4/README.md). Abrir los HTML desde disco. El original de Blender está en art/Talus/Quarry.blend. Las instrucciones para regenerar se encuentran en ASSET_INVENTORY.md.

APK builds/OpenEmpires-M04-20261217-211951.apk, 180149706 bytes, com.mojantino.valle, SHA-256 81BC27E06D96522CCF42B6DDB37A0B37507F16404D0A3A5A0EABCBB8A0ADA8ED. Los seis APK anteriores están intactos. Unity 6000.5.9f1, 0 errores y 5 avisos. EditMode 17/17. Instalación limpia y confirmación visual en BlueStacks. Los mensajes de AssetPackManager y orientación siguen presentes.

ValleyM03.unity sigue siendo el piloto. Las pruebas aisladas de QuarryLab.unity precedieron a la integración. Los módulos de Quarry.cs sustituyen visualmente a CliffFace. Sward.cs agrupa la hierba por sectores. Vale.shader usa tres mapas compartidos y Current.shader reduce la espuma de borde. Se conservaron las mallas antiguas, la simulación, los controles y la composición.

Media de dos pasadas de 20 segundos por perfil a 1600 × 900 con cámara fija. Bajo 59,45 FPS, Medio 53,95 y Alto 52,88. Gestos y animación validados. Siguiente paso recomendado para DeepSeek Harness, aislar en un teléfono ARM64 el coste de las briznas y de la proyección triplanar, comparando con y sin instrumentación. Revisar juntas verticales en zoom cercano antes de llevar la biblioteca a partidas.

# M04 R3 · Naturalización · 17 de diciembre de 2026

Estado actual sobre DeepSeek 06a44b4 (m04-art-pass-r2). Cambios locales d857922, 22996ff y cca6af4. Se conserva ValleyM03.unity y el paquete com.mojantino.valle. Sin cambios de arquitectura, personajes, simulación ni controles. El APK de desarrollo builds/OpenEmpires-M04-20261217-205008.apk ocupa 180150758 bytes y tiene SHA-256 AA3188F8DF0BFDC71065330BFEE805CEC3CFEF6DF715AB6E1C4497F805C1F6EC. Los cinco APK anteriores siguen intactos.

- [Comparador local](evidence/m04-r3/comparar.html) y [evidencias de la revisión](evidence/m04-r3/README.md). Abrir el HTML en navegador desde disco.
- Unity 6000.5.9f1, 0 errores y 5 avisos. EditMode 17/17. Instalación limpia y prueba en BlueStacks a 1600 × 900. Bajo 59,90 FPS, Medio 58,00 y Alto 59,70. Agua animada, desplazamiento y zoom comprobados. Persisten los mensajes de AssetPackManager y orientación.
- Para continuar, revisar las diagonales de la roca en Gneiss.cs y la silueta de las ramas en Canopy.cs con zoom cercano. Comprobar la estabilidad del muestreo durante un recorrido largo en ARM64 físico antes de integrar el piloto en una partida.

## Diario de las pasadas en editor
R3.1 Muestreo: 2048 ASTC 6x6, bilineal, 12 mips. Comparación de referencia y sesgo -0,64 en cámara idéntica. 79 ms en editor. Coníferas demasiado juntas. Siguiente: claros y orillas.
R3.2 Succession.cs y RiverGarden.cs: claros, madera muerta, grupos de setas, juncos, nenúfares, playas y grava sumergida. 70 ms. Se aprecia un tocón sobre el sendero y estiramiento en el frente rocoso. Próxima revisión: materiales y márgenes.
R3.3 y R3.4 · Se retiró el tocón del sendero, se separaron proyecciones en roca y se ajustó el contraste de la espuma tras revisar el primer plano. 68 y 97 ms por cinco renders con lectura. Validación Android documentada arriba.

# M04 — Ronda de calidad artística del Valle del Fresno · 17 de diciembre de 2026

Estado validado en BlueStacks a pantalla completa 1600 × 900. Código del jugador d5905dd, sobre el piloto M03 ee73db0. La escena sigue siendo ValleyM03.unity y el paquete com.mojantino.valle; no se tocó la simulación, los mapas jugables ni la partida principal. Se conservan los APK M01, M02, M03 y la primera compilación M04 (172519). La composición, los edificios, las unidades y la distribución de árboles se mantienen; la pared rocosa se reconstruyó como un frente continuo en la misma franja y ahora lleva microsuperficie normal.

- APK builds/OpenEmpires-M04-20261217-175729.apk, etiqueta Valle del Fresno M04, paquete com.mojantino.valle, 180129570 bytes (171,8 MiB), SHA-256 D0468FFB9F4F8F9CE09D7FBF711E092D5002FD0EA3CD5569F24885E1566E45FC. Instalación limpia, observación mediante logcat y capturas y repetición a pantalla completa con -Installed. Compilación con 0 errores y 4 avisos. Pruebas EditMode 17/17. Se conserva la excepción de arranque AssetPackManager ya documentada en M02/M03. El APK anterior M04-20261217-172519.apk sigue en builds/.
- M04 es una iteración artística sobre el piloto M03. No añade funciones, escenarios, personajes, edificios ni sistemas nuevos; no inicia GameBootstrapper y no traslada los adornos al mapa de partida. El APK creció de 148,9 MB a 180,1 MB por las nuevas tarjetas y mapas de 1024/512 px.
- Muestreo fijo de 20 s en BlueStacks, 1600 × 900, cuatro segundos de calentamiento y un proceso nuevo por perfil. Se descartaron las pasadas en ventana 900 × 458. Conteo de la capa SurfaceView / 20 s: Bajo 1202 fotogramas (60,10 FPS; 1202 intervalos de 16 ms), Medio 1162 (58,10 FPS; 1123 de 16 ms y 39 de 33 ms) y Alto 1068 (53,40 FPS; 935 de 16 ms y 133 de 33 ms). Cero fotogramas perdidos y ningún intervalo de 50 ms en esta muestra. PSS 580867 / 583533 / 592142 KB. La primera compilación M04 había medido 1201/1167/1081 (60,05/58,35/54,05); las cifras actuales son casi idénticas y siguen por encima de M03 (59,85/48,90/46,90), sin ser una comparativa A/B controlada. Detalles y convención de cálculo en PERFORMANCE.md.
- Movimiento y gestos comprobados en Alto con tools/check-valley-motion.ps1. Entre first.png y second.png, con dos segundos de espera y la cámara quieta, cambiaron 1872 de 2500 píxeles de un recorte de 50 × 50 en la caída (centro 1090,200), 1601 en el cauce (1070,535) y 65 junto a los aldeanos (775,466), con umbral de suma de diferencias absolutas RGB > 12. Pan y Pinch se enviaron después; el movimiento del agua y los dos gestos funcionan en el APK M04.
- Follaje y coníferas: cinco tarjetas de 1024 px renderizadas sin conexión con tools/render-foliage.py (frondoso, abeto, pino, helecho y junco). Canopy.cs reconstruyó las copas con tarjetas colocadas en volumen, bases y ramas visibles, dos LOD y doce variantes; abetos y pinos ya tienen silueta y estructura propias. En M04.7 la tarjeta frondosa se rehízo con hojas más pequeñas y densas, y el LOD0 se mantiene hasta más lejos en Medio/Alto (umbral 0,15; Bajo sigue en 0,31). El tronco usa una corteza dedicada y mantiene las raíces. Arbustos, juncos y helechos dejan de usar la silueta procedural antigua.
- Rocas, estratos y musgo: tools/sculpt-crags.py genera seis Gneiss nuevos (192–262 triángulos) con lechos parciales. Gneiss.cs dibuja además un frente de acantilado continuo mediante CliffFace, con estratos, repisas, grietas verticales y cierres laterales; las rocas que antes formaban el montón se ocultan consumiendo su secuencia aleatoria para no mover árboles ni arbustos. Vale.shader usa texturas de musgo y detalle de roca, juntas y fracturas, oclusión de cavidades y musgo natural en repisas y fisuras; el suelo también recibe manchas de musgo en bosque y orillas. M04.7 añade RockNormal (mapa lineal de 512 px generado con make-valley-textures.py e importado sin sRGB por ValleyTextureImport.cs) y lo combina con las normales de detalle para dar microsuperficie a rocas y frente rocoso.
- Agua y cascada: River.cs hace que el agua se separe en una caída más vertical; Current.shader añade sombras azuladas entre láminas, espuma rota, vetas, ondas al pie y una pluma de bruma más ancha en Atmosphere.cs. M04.7 profundiza los canales azulados y reduce la espuma plana para que la caída tenga más contraste; el cauce conserva profundidad, transparencia, espuma de orilla y contacto con las rocas.
- Suelo, pradera y luz: el sendero usa un empedrado irregular con juntas y musgo; la hierba se organiza en matas más altas con espigas y flores amarillas/violetas junto a las blancas/naranjas existentes. La luz de tarde es más cálida y lateral, con relleno frío, sombras más marcadas, tonemapping ACES, split toning, viñeta y un poco más de contraste y saturación en Medio/Alto. Bajo mantiene el posproceso desactivado.
- Herramientas: ValleyPreview.cs añade vistas forest, rocks, water, zoomout y zoomin. tools/build-valley.ps1 y tools/test-valley.ps1 aceptan -M04; tools/preview-valley.ps1 lo acepta como alias del piloto M03. La compilación M04 sigue usando OPENEMPIRES_M03=1 y activa OPENEMPIRES_M04=1 solo para la etiqueta del producto. ValleyTextureImport.cs fija la importación lineal de RockNormal. Evidencias, antes/después y estadísticas en docs/evidence/m04; comparación visual en comparison-m03-m04.jpg.

## Registro de iteraciones

M04.1 Tarjetas de follaje y corteza; copas y coníferas reconstruidas; arbustos, juncos y helechos con textura. Primeras pasadas de editor entre 72 y 84 ms.
M04.2 Gneiss de lechos parciales y frente de acantilado continuo. Se conserva la secuencia aleatoria del resto de la escena.
M04.3 Shader de roca con fracturas, cavidades y musgo; shader de suelo con musgo, empedrado irregular y más variación. 71–91 ms en el editor según la pasada.
M04.4 Cascada más vertical, sombreado de láminas, espuma y bruma. El perfil Bajo mantiene una sola lámina y sin partículas.
M04.5 Iluminación de tarde, relleno frío, ACES, split toning y viñeta; más variedad en la pradera.
M04.6 APK M04 validado en BlueStacks a 1600 × 900; 1201/1167/1081 fotogramas por 20 s, movimiento y gestos comprobados. Pendiente: teléfono ARM64 físico, recorridos largos, temperatura y reducción del tamaño del APK sin perder calidad.
M04.7 Tarjeta frondosa más fina y densa; LOD0 a umbral 0,15 en Medio/Alto; RockNormal e importador lineal; más contraste en la caída. Nuevo APK M04 de 180129570 bytes, 0 errores y 4 avisos, 17/17 pruebas, 1202/1162/1068 fotogramas por 20 s y movimiento/gestos comprobados. La pasada de editor final fue de 71 ms.

Para Codex: las siguientes tareas razonables son medir en un teléfono ARM64 real durante un recorrido de dos minutos con zoom, revisar consumo térmico y perfilar el coste de las sombras y de las tarjetas. Para reducir el APK, probar importación comprimida/512 px en los mapas de musgo, roca y empedrado, manteniendo las tarjetas de copa a 1024. El acantilado sigue siendo una pared estilizada de arenisca sin oclusión ambiental horneada; si se desea un salto de realismo, hornear AO o añadir variantes de fractura en Blender. La construcción de tarjetas de copa aún se aprecia a máximo acercamiento. El LOD lejano se mejoró en M04.7 (umbral 0,15), pero el muestreo Android de M04.7 es de cámara fija: falta medir en dispositivo el caso de zoom máximo, que ahora usa más LOD0 en Medio/Alto.

# M03 — Valle del Fresno · 17 de diciembre de 2026

Estado validado en BlueStacks. Último código del jugador ee73db0 sobre 5599a26, etiqueta local m03-before-refinement. Los commits de M03 permanecen locales. El proyecto conserva Valley.unity, los APK M01/M02 y los sistemas de simulación. El piloto gráfico no inicia una partida.

- Abrir Open Empires/Assets/Scenes/ValleyM03.unity y pulsar Play. Cámara ortográfica, botón central y rueda o dos dedos. En el Inspector, Detail selecciona el perfil y shadowRange la distancia de sombras.
- APK builds/OpenEmpires-M03-20261217-161755.apk, com.mojantino.valle, 148853892 bytes, SHA-256 B13CF92A8B4B5CCFA29082394A75DBF30F269A5FF2FD73CDBC8992F3A3A44863. Instalación limpia y observación mediante logcat y capturas. 0 errores y 5 avisos de compilación. Se conserva la excepción de inicio AssetPackManager, sin bloqueo observado. Pruebas EditMode 17/17.
- Muestras de 20 segundos en BlueStacks a 1600 × 900. Bajo 59,85 FPS, medio 48,90 y alto 46,90. Un intervalo de 50 ms en medio y otro en alto. Queda por comprobar estabilidad en un teléfono. Pan y Pinch comprobados en alto, también el movimiento del agua con cámara fija.
- En la raíz ejecutar powershell -ExecutionPolicy Bypass -File tools/build-valley.ps1 -M03. Ver GRAPHICS_PIPELINE.md para Blender, capturas y validación. Comprobar el movimiento con tools/check-valley-motion.ps1. Abrir evidence/m03/comparar.html en un navegador local para alternar los tres perfiles. Datos en PERFORMANCE.md y modelos en ASSET_INVENTORY.md.
- Cambios en Assets/Valley/M03, Grove.cs, River.cs, ValleyBatch.cs, ValleyPilot.cs, Editor/ValleyPreview.cs, Assets/Editor/AndroidBuild.cs y tools. Las variantes de árboles y las rocas admiten instancing. Falta medir los lotes efectivos de URP. No se añadió ocultación dinámica. Las unidades y los edificios son los originales.
- Próxima tarea para DeepSeek: perfilar el APK en un teléfono ARM64 en modo medio durante un recorrido de dos minutos con zoom. Registrar tiempo de CPU, GPU y lotes. Comparar una variante con menos tarjetas en el LOD lejano y otra con sombras más cortas, conservando el mismo encuadre. Revisar también el musgo en los salientes y el cruce de tarjetas a zoom máximo. No trasladar aún los adornos al mapa de partida.

## Registro de iteraciones

M03.1 Canopy.cs y Vale.shader. Doce variantes, dos LOD, instancing habilitado. Primer render 67 ms para cinco vistas y lectura. Corregir ápices que atraviesan la copa, estratos y cascada.
M03.2 Blender 5.3 con tools/sculpt-crags.py produjo art/m03/Gneiss.blend y seis OBJ de 266 triángulos. Gneiss.cs y Vale.shader. Vista de estratos 100 ms. Bajar el contraste repetitivo y corregir roca flotante en el salto.
M03.3 Flow.cs, River.cs, Current.shader y cambios de escarpe. Dos láminas, máscara de contacto con rocas y ondas de impacto. 90 ms en editor, río demasiado oscuro. Siguiente: aclarar remansos, acercar detalle al suelo y revisar iluminación.
M03.4 Meadow.cs, ValleyBatch.cs, iluminación y perfiles. Vista con hierba 79 ms. El acercamiento muestra el depósito de piedra parcialmente oculto. Siguiente paso: despejarlo y romper contorno de caída. Compilar con tools/build-valley.ps1 -M03.
M03.5 Editor verificado. Piedra desplazada y repisas laterales en el salto. 84 ms, 327 celdas de río y 134 de acantilado comprobadas. Siguiente paso: instalar y observar los tres perfiles del APK com.mojantino.valle.
M03.6 Validación terminada en BlueStacks. Ver resultados arriba.

# M02 — Valle del Fresno | 17 de diciembre de 2026

Piloto gráfico instalado y observado en BlueStacks. La integración con partidas y la revisión artística final siguen pendientes. Base recuperable badbcb0, etiqueta m02-before-valley. Último código de jugador validado 7956290. Las mejoras posteriores de verificación del editor y ADB no cambian el jugador.

- Abrir Open Empires/Assets/Scenes/Valley.unity y pulsar Play. La generación es determinista. No hay menú ni simulación en este APK. La escena ordinaria y los controles de la partida no cambian.
- builds/OpenEmpires-M02-20261217-154214.apk, paquete com.openempires.valley, 148816636 bytes. SHA-256 3AD7A7B290B2BF1D90E88F5282EA583674AD1AFF98C715080192E2369777FCEE. Se comprobó el hash original del APK M01. Unity 6000.5.9f1 informó 0 errores y 5 avisos de compilación.
- Instalación limpia con ADB. En evidence/m02 están M01.png, las iteraciones, las capturas level0 a level2, los registros de arranque y SurfaceFlinger y las pruebas Pan y Pinch. Las tres muestras de unos 20 s rondaron 60 FPS. Ver PERFORMANCE.md para resolución, limitaciones y excepción de Play Core. EditMode 17/17. El render de comprobación verifica 327 celdas de río y 134 de acantilado, centro transitable y MeshCollider compartido.
- Historial de trabajo: a5f8e74 auditoría, f2bbd96 relieve, c0935fc vegetación, 5bbf0fb río y materiales, 89cc485 atmósfera y perfiles, 7956290 composición y APK. Las rutas y comandos están en GRAPHICS_PIPELINE.md y ASSET_INVENTORY.md. La comparación visual está en ART_DIRECTION.md.
- Siguiente tarea exacta para DeepSeek: en Assets/Valley/Water.shader variar la anchura y el ritmo de la espuma de la caída. Comparar desde la cámara inicial y el zoom de Pinch.png con tools/preview-valley.ps1 y una nueva compilación fechada. Después refinar roca, copas y respuesta especular, separar afluentes y lagos y validar en ARM64 físico antes de trasladar a partida. En esa integración habrá que registrar huellas y recursos en MapData y comprobar rutas, sin alterar los mapas actuales.

---

# HANDOFF — Mission 01 (Android)

Last updated: 2026-12-17 (Europe/Madrid)

## Status: M01 COMPLETE (validated on BlueStacks)

- Repository audited; Unity project is `Open Empires/`.
- The required editor is **Unity 6000.5.9f1** (project version). Only 6000.4.1f1 existed
  initially; 6000.5.9f1 standalone + Android Build Support were installed, plus the missing
  SDK / NDK r27c / OpenJDK 17.0.18+8 in a user-writable folder.
- All existing scripts compile unchanged. One compile error in the new touch code
  (`MouseState` button bitfield) and one runtime input bug (fast taps missed by polling) were
  fixed.
- Minimal touch bridge implemented; desktop/WebGL paths untouched.
- **Deliverable APK**: `builds/OpenEmpires-M01.apk`,
  **148,913,545 bytes**, SHA-256
  `FEB82793A8A431AE3829A14F6DE6A904EC83572967AC3193C7122AD21672DD4D`.
  Development build, signed (v2, dev keystore), ARM64/IL2CPP, landscape, OpenGLES3, URP
  Mobile_RPAsset, min/target SDK 26/36.
- **BlueStacks validation (final APK)**: installed on BlueStacks Desktop 16 (Android 16,
  1600x900, arm64-v8a supported translation); menu opened; Single Player -> 1v1 started a
  local match with no relay server. Logcat markers:
  `[SyncCheck] Map=Albion Lowlands Players=2` and `[SyncCheck] Tick0 Checksum=0159C7A1`.
  Fast tap, box select, long-press move order, two-finger pan and pinch zoom were exercised
  on the final APK. See `docs/evidence/m01/README.md` and the images there.
- **Unity EditMode tests**: 17/17 passed (`logs/tests-EditMode.xml`, copy in
  `docs/evidence/m01/editmode-tests.xml`).
- No claim is made for online multiplayer, physical ARM64 devices, release builds, or
  minimap touch-drag — see Limitations.

## Environment (verified)

See `AGENTS.md` for the full table and `docs/BUILD_ANDROID.md` for the recipe.

- Unity: `C:\Program Files\Unity 6000.5.9f1\Editor\Unity.exe` (standalone; NOT registered in
  Unity Hub). The pre-existing 6000.4.1f1 editor was not used for this project.
- Android Build Support: `...\Editor\Data\PlaybackEngines\AndroidPlayer`
- Android SDK/NDK/JDK (user profile, no admin needed):
  `C:\Users\Betto\AppData\Local\OpenEmpires\AndroidTools\{SDK,NDK,OpenJDK}`
  - SDK platforms 34/36/37.0, build-tools 36.0.0, platform-tools 36.0.0, cmake 3.22.1,
    cmdline-tools 16.0, licenses copied from the Android Studio SDK.
  - NDK r27c (27.2.12479018); OpenJDK 17.0.18+8.
- Build script exports `ANDROID_SDK_ROOT`, `ANDROID_NDK_ROOT`/`ANDROID_NDK_HOME`,
  `JAVA_HOME`; `AndroidBuild.cs` persists the matching EditorPrefs keys
  (`AndroidSdkRoot`, `AndroidNdkRootR27C`, `Jdk17.0.18+8Path`).
- BlueStacks: `C:\Program Files\BlueStacks_polar\HD-Player.exe` (Desktop 16.0.3.1018,
  Android 16/API 36, 1600x900, density 240, ABI `x86_64,x86,arm64-v8a`), instance
  `Baklava64_u1`, ADB `127.0.0.1:6610`.
- Windows 10 Pro 19041: Unity 6000.5.9f1 prints "requires Windows 10 21H1 (build 19043)";
  the editor still works. Treat as a host warning.

### Important BlueStacks gotchas (for future agents)

- **Launch with the shortcut args** `HD-Player.exe --guest --present=embed --chrome=windows`.
  `HD-Player.exe --instance Baklava64` opens only the shell (animated gradient wallpaper,
  no Android guest, no ADB, unresponsive settings).
- ADB is configured **per instance** in
  `%LOCALAPPDATA%\BlueStacks_polar\instances\Baklava64_u1.conf`:
  `bst.instance.Baklava64_u1.enable_adb_access="1"` and `adb_port="6610"`. Edit with
  BlueStacks closed, then launch. Global `bst.enable_adb_remote_access` stays `0`.
- Use Android SDK `adb.exe` (protocol 41). BlueStacks' bundled `HD-Adb.exe` is protocol 36
  and its auto-started server conflicts with the SDK adb server; the scripts avoid using it.
- A booted guest shows the real Android launcher (Play Store, O.A.D., dock). The animated
  color wallpaper with no launcher/status bar means the guest did not start.
- Unity is slow to show the first gameplay frame (~7-20 s after the 1v1 tap while the map is
  generated). The menu can still be on screen during that time. Poll logcat for
  `[SyncCheck] Tick0 Checksum=`; do not judge startup from an immediate screenshot.
- `adb shell input tap` (down+up inside one frame) is occasionally missed by uGUI. The test
  script uses 80 ms held taps by default (`input swipe x y x y 80`) and polls for the match
  marker. The in-game bridge also handles fast taps (see below).

## What changed

### Runtime (Android only at runtime)

- `Assets/Scripts/Core/MobileTouchInput.cs` — virtual Mouse bridge created only on
  `Application.isMobilePlatform`:
  - tap = left click; one-finger drag = box select/placement drag
  - 0.5 s long press = right click (move/gather/attack/cancel placement)
  - two-finger drag = camera pan; pinch = zoom
  - UI touches ignored (uGUI handles them natively)
  - fast taps that fall between two Update calls are caught by an InputAction on
    `<Touchscreen>/primaryTouch/press` and synthesized as left click+release
  - fading Spanish gesture hint for the first 30 s of a match
- `Assets/Scripts/Core/VirtualCursor.cs` — added `SetPositionImmediate`.
- `Assets/Scripts/Units/UnitSelectionManager.cs` — added `SyncPointerPosition` and
  `CancelCurrentSelectGesture`.
- `Assets/Scripts/Camera/RTSCameraController.cs` — added `PanByScreenDelta` and
  `AddZoomInput`; mobile disables edge scroll.

### Build/tooling

- `Assets/Editor/AndroidBuild.cs` — menu/CLI build, settings enforcement, external tool
  configuration, `logs/build-result.json` (reports the Android quality-0 pipeline, i.e.
  `Mobile_RPAsset`).
- `tools/build-android.ps1`, `tools/setup-android-tools.ps1`, `tools/run-tests.ps1`,
  `tools/collect-logs.ps1`, `tools/test-bluestacks.ps1`,
  `tools/invoke-android-multitouch.ps1`, `tools/_common.ps1`,
  dev keystore under `tools/keystore/`.
- Android config enforced: bundle `com.openempires.game`, ARM64, IL2CPP, landscape,
  OpenGLES3, APK, development build, version 0.1.0/code 1, dev-keystore signing.
  Unity 6.5 raised min SDK from 25 to 26 automatically during the first settings save.
- URP remains active: Android default quality 0 "Mobile" uses `Mobile_RPAsset` (URP 17.5.0);
  no graphics assets were redesigned.
- Windows PowerShell 5.1 pitfall fixed: the scripts now keep `$ErrorActionPreference =
  'Continue'` and check exit codes/produced files explicitly, because native stderr (adb,
  keytool, curl, tar) otherwise becomes error records. Unity is launched with
  `Start-Process -Wait` (it is a GUI-subsystem exe; `&` does not wait).
- `tools/test-bluestacks.ps1` now: auto-connects BlueStacks per-instance ADB ports, starts
  the guest correctly, accepts `-Taps "x,y;x,y"`, holds taps for `-TapDurationMs` (80 ms by
  default), polls up to `-GameStartTimeoutSeconds` for the local-match marker, and saves
  `menu.png`, `after-taps.png`, `match.png` plus logcat/screenshots.
- `tools/invoke-android-multitouch.ps1` sends a two-finger Pan/Pinch through raw
  `/dev/input/event4` protocol-B events (auto-detects device and coordinate range). Test-only;
  production devices usually need root.

### Docs / evidence

- `AGENTS.md`, `docs/BUILD_ANDROID.md`, `docs/ARCHITECTURE.md`, `docs/ROADMAP.md`, this file.
- `docs/evidence/m01/` — APK hash/signing/manifest outputs, build result, NUnit XML, logcat
  excerpt, 10 verification screenshots and a README with the exact commands/results.
- `.gitignore` now ignores `*.utmp/` (the NDK/Gradle temp folder created by the Android build).

## Verified record

| Check | Command | Result |
|---|---|---|
| Build | `tools\build-android.ps1` | exit 0, 0 errors, 75 warnings, 143.1 s (incremental); first clean build 1051 s |
| Signature | `apksigner verify --verbose --print-certs` | Verifies, v2 scheme, dev cert SHA-256 `856932bd…d1652` |
| Manifest | `aapt2 dump badging/xmltree` | `com.openempires.game`, v0.1.0/code1, arm64-v8a only, min26/target36, landscape, launchable `UnityPlayerGameActivity` |
| Tests | `tools\run-tests.ps1` | 17/17 passed |
| Install/launch | `tools\test-bluestacks.ps1` | install Success, PID alive, main menu rendered |
| Local match | held taps Single Player + 1v1, logcat poll | PASS; `[SyncCheck]` Tick0 checksum `0159C7A1`; no relay server |
| Touch: tap/box/long-press | adb input + screenshots | Town Center and villager selected; 6 villagers box-selected; long-press issued move order |
| Touch: pan/pinch | `tools\invoke-android-multitouch.ps1` | camera panned and zoomed; selection preserved |
| Runtime errors | logcat scan of the match | 0 red errors in the in-game debug overlay; only `E Unity` line is a non-fatal Play Core `AssetPackManager` ClassNotFoundException |

Notes:
- The final APK's local match was started by the automated test. Earlier auto-start
  attempts failed **in the harness**, not in the APK: it checked for the marker only 5 s
  after the 1v1 tap while BlueStacks needed longer to generate the map, and fast
  `input tap` was occasionally missed by uGUI. Both were fixed in the test script (80 ms
  held taps + logcat polling). In the first failed harness attempt the logcat still showed
  `StartAIFilledGame` and `GameSetup.InitializeGame` right after the 1v1 click, confirming
  the app had started loading the match.
- `tools/setup-android-tools.ps1` was executed in **idempotent verification mode** after
  the environment was in place (all checks OK). The clean-machine downloads/installers that
  this environment used were performed manually before the script existed, so the script's
  fresh-machine download branch has not been re-run end-to-end in M01. The tool versions
  and URLs are the verified ones; test that branch next time it is used on a new machine.
- The Unity `PerformanceTesting` package removes `Assets/Resources/PerformanceTestRunInfo.json`
  and `PerformanceTestRunSettings.json` during player builds/tests. Those are upstream
  generated artifacts; they were restored after the last Unity run and are not part of the
  M01 changes. If they disappear again after a build, run
  `git checkout -- "Open Empires/Assets/Resources/PerformanceTestRun*.json*"`. This is not a
  game regression.
- The first Unity import auto-upgraded serialization of a few project assets/settings
  (URP assets, TMP fallback font, ProjectSettings schema); no content/visual redesign. The
  `ProjectSettings.asset` keystore path is the absolute dev path on this machine; the build
  script sets it dynamically, so other machines only need the dev keystore file.
- Licensing handshake errors at Unity startup (`Failed to handshake to channel
  "LicenseClient-Betto"`) are transient; licensing initializes and the build completes.

## Limitations / not validated

- Only BlueStacks Desktop 16 (x86_64 host with arm64-v8a translation), not a physical ARM64
  device.
- Only local single-player validated. Online multiplayer/relay server, analytics endpoints,
  settings-menu edge cases, native text input (player name/chat), and minimap mouse-drag
  interactions were not validated. Touches that start over the minimap are deliberately left
  to uGUI and are not converted to the virtual mouse.
- No camera rotation gesture; advanced commands (attack-move, patrol, garrison, etc.) still
  require existing UI buttons or a keyboard. Long press replaces right-click.
- ARM64 only. No release build, performance profiling, AAB, or Play Store signing.
- APK is ~142 MB; art/assets were not redesigned or optimized.
- 75 build warnings and the Windows 10 21H1 host warning remain; none blocked the build.
- A full clean rebuild should be re-verified after any toolchain/package changes (use
  `tools\build-android.ps1`; the current verified APK hash is recorded above).

## Next steps (M02 suggestions)

1. Test on a physical ARM64 device and verify touch latency, thermal/performance, and
   backgrounding behavior.
2. Add an optional command-mode toggle / on-screen attack-move/patrol/garrison buttons for
   faster ordering (keep long-press).
3. Verify minimap touch behavior and add camera rotation if wanted.
4. Native keyboard support for name/chat fields; touch-friendly UI sizes if needed.
5. Triage the 75 build warnings, profile memory/FPS, test Vulkan vs GLES3.
6. Online multiplayer on Android (only if desired) and release signing/CI.
