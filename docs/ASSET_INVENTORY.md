# Inventario M02

## M05 · Integración en partidas reales (17 Dic 2026)

- `Assets/Valley/Map/ValleyMapOverlay.cs`: instalación automática, sustitución de terreno,
  agua, recursos, vegetación, rocas y luz; volumen/URP de los perfiles.
- `ValleyMapMasks.cs`: 512² de máscara de suelo (camino, bosque, orilla/roca, adoquín),
  profundidad de agua, sombra de contacto, rutas y anillos de base.
- `ValleyMapArtCatalog.cs`: catálogo en tiempo de ejecución de las tarjetas y texturas
  Valley, mallas Talus (`Resources/Talus/Bed*`), `Vale/Surface`, `Vale/MapWater` y
  materiales de terreno, roca, corteza, hoja, helecho, junco, brizna, hojarasca y mineral.
  Registra 12 materiales para la niebla. No es un asset ScriptableObject.
- `ValleyMapResourceArt.cs`: generación de árboles por nodo y modelos Talus de comida, oro
  y piedra. `ValleyMapGroundCover.cs` y `ValleyMapRocks.cs`: vegetación y salientes en
  lotes. `ValleyTreeFactory.cs`: fábrica de árboles compartida con `M03/Canopy.cs`.
- `Assets/Valley/Resources/Shaders/Vale.shader`: shader del piloto generalizado con modo
  de mapa y niebla de guerra. `ValleyMapWater.shader`: agua de lagos/estanques con
  profundidad, espuma, reflejo y niebla.
- `Assets/Valley/Editor/ValleyMapPreview.cs`: generación/preview de mapas y vistas
  `base`, `base-close`, `wide`, `max`, `forest`, `water`, `cliff`; `tools/preview-map.ps1`.
- `tools/test-m05.ps1`: instalación, partida local, captura y FPS/PSS en BlueStacks.
- Se conservan los prefabs de recursos de `MapRenderer` y todos los nodos existentes;
  no se añadieron prefabs de vegetación. Las texturas fuente y las tarjetas proceden de
  `Resources/Valley` y `Resources/Talus`; no se duplican para M05.
Origen local en Assets/Resources: GroundTiles, TreeSprites, BuildingSprites, ResourceSprites. Villager en Prefabs/Units. Blender 5.3 disponible, sin skills detectadas de Blender o Unity ni integración OhMyGame detectada.


## Biblioteca del piloto
- Assets/Valley/ValleyBatch.cs agrupa tarjetas y ramas cónicas irregulares en mallas. Grove.cs coloca roble, caducifolio cobrizo, abeto y pino mediante cuatro variantes del mismo generador. Hay raíces, troncos caídos, arbustos, helechos, hierba, flores, juncos y bloques con remates musgosos. Spray rasteriza conjuntos de hojas y briznas con transparencia, sin malla por hoja. Son variantes procedurales internas, sin modelos .blend ni prefabs independientes. Los helechos y flores todavía usan la silueta común de hojas.
- Assets/Valley/Surface.shader mezcla Tile_Grass_2, Tile_RockyDirt_1 y Tile_ForestFloor_4. El tinte distingue hierba verde y seca. Los pesos de vértice controlan tierra compactada, bosque, arena, suelo húmedo y barro. Se usan coordenadas verticales en roca, junta procedural en adoquines, normales periódicas de NormalTile y máscara de contacto de Atmosphere.cs. Son acabados de un shader compartido con luz difusa estilizada, sin nueve materiales PBR independientes.
- River.cs y Water.shader usan el cauce y ancho del terreno, profundidad contra el lecho, dos muestras desplazadas, destellos aproximados, caída y espuma. El ensanchamiento forma una poza. Faltan módulos independientes para lagos y afluentes. Air.shader anima en un envío bruma, gotas, polvo, hojas, insectos, mariposas y tres aves con siluetas muy sencillas.
- Originales de OpenEmpires usados como referencias de escala: BuildingSprites/TownCenter, EnglishHouseFeudal, EnglishHouseDarkAge, ResourceSprites/Gold_Deposit_B1, Stone_Deposit1 y cinco instancias de Prefabs/Units/Villager con scripts deshabilitados. Las tarjetas conservan la perspectiva pintada. Ningún árbol decorativo crea un recurso ni participa en una partida.

## M03
- art/m03/Gneiss.blend y Assets/Valley/M03/Gneiss0 a Gneiss5.obj proceden de tools/sculpt-crags.py. Cada modelo tiene 135 vértices antes de la importación y 266 triángulos. Gneiss.cs coloca las repisas en varias alturas y genera un mapa de contacto para la espuma.
- Canopy.cs comparte doce pares de mallas por nivel de detalle. Las tres variantes de roble, caducifolio, abeto y pino reutilizan dos texturas de ramas con mipmaps. Cada árbol tiene un LODGroup. La resolución de sombra y la densidad siguen los perfiles del piloto. La distancia de sombra se ajusta con shadowRange. Los materiales admiten instancing, aunque URP puede priorizar SRP Batcher. No se han contado los lotes de GPU.
- Vale.shader mezcla el suelo y los estratos, con rugosidad aproximada, máscara de musgo, normales de detalle y oclusión de contacto. Meadow.cs agrupa triángulos de hierba, flores, helechos y hojarasca. Las zonas despejadas se controlan al colocar la vegetación y se conserva la cámara fija en azimut. No se aplica transparencia dinámica a los árboles.
- Flow.cs y Current.shader usan un campo de normales periódico, dirección longitudinal del río y dos velocidades en la caída. El perfil bajo omite la segunda lámina y las partículas. El reflejo se aproxima por brillo de las normales. No se calcula una segunda cámara de reflexión.

## M04 · Ronda artística

- Art/m04/foliage contiene cinco tarjetas RGBA de 1024 px renderizadas con Blender 5.3 y tools/render-foliage.py: CanopyBroadleaf, CanopyFir, CanopyPine, FernFrond y SedgeSpray. Las fuentes editables no se guardan como escenas Blender; el script es la fuente reproducible. Están copiadas con el mismo nombre en Assets/Valley/Resources/Valley y se cargan por Resources.Load.
- Art/m04/textures contiene Bark, Moss, RockDetail, RockNormal y Cobble a 512 px, además de vistas previas JPG. Las genera tools/make-valley-textures.py con numpy y Pillow: corteza por fisuras, musgo por capas de ruido, detalle de roca con grietas y cavidades, normal de roca con pendientes (RG) y empedrado Voronoi con juntas de musgo. Las cinco están en Resources/Valley. RockDetail y Cobble usan el canal alfa como máscara de cavidad/altura. RockNormal se importa lineal mediante Assets/Editor/ValleyTextureImport.cs; es el único mapa normal del piloto.
- Art/m04/crags/Gneiss.blend y los seis OBJ de Assets/Valley/M03/Gneiss se regeneran con tools/sculpt-crags.py. Cada crag tiene ahora 192–262 triángulos y lechos parciales: 288/290/310/266/210/338 vértices y 242/240/262/232/192/260 triángulos. Los OBJ se escalan y colocan desde Gneiss.cs; el frente principal del acantilado no es un OBJ: lo construye CliffFace() en tiempo de ejecución con lechos, repisas, grietas y cierres laterales.
- Canopy.cs conserva doce variantes (tres por especie) y dos LOD por LODGroup, pero cambia el follaje: la tarjeta de rama se coloca en corona, el abeto y el pino tienen estructura propia y la corteza usa una textura de placas (_Kind=6). En M04.7 CanopyBroadleaf se rehízo con hojas más pequeñas y densas, y el LOD0 se mantiene hasta un tamaño relativo de 0,15 en Medio/Alto (0,31 en Bajo). Grove.cs usa la tarjeta frondosa para arbustos y SedgeSpray para juncos; Meadow.cs usa FernFrond para helechos y conserva las briznas, flores, espigas y hojarasca como geometría de bajo coste.
- Vale.shader añade _Moss, _RockDetail, _RockNormal y _Cobble y el relleno de dos colores _ValleyAmbientSky/_ValleyAmbientGround. El suelo mezcla musgo de bosque/orilla y empedrado irregular; la roca usa lechos y fracturas procedurales, cavidades, micro-normal, la normal de detalle y musgo; la hierba y el follaje comparten el viento por vértice. Current.shader añade sombreado de láminas, espuma rota y ondas al pie. River.cs y Atmosphere.cs ajustan la caída y la bruma.
- El coste de memoria del piloto sube: el APK M04 actual mide 180129570 bytes, unos 32 MB más que M03, por las texturas nuevas. No hay mipmaps en streaming ni compresión específica por perfil; la importación usa los ajustes por defecto de Unity salvo RockNormal, que es lineal. El inventario de rendimiento y la comparación visual están en PERFORMANCE.md y ART_DIRECTION.md.

## M04 R3 · Recursos del piloto

En Assets/Valley/M03, Succession.cs genera árboles secos y parcialmente vivos, raíces, ramas, troncos, tocones, setas, hojarasca, rebrotes y fragmentos del camino. RiverGarden.cs agrupa depósitos de ribera y vegetación acuática. Canopy.cs modela las coníferas y Gneiss.cs añade detalle en las repisas. Las mallas se agrupan por función y reutilizan materiales del valle y texturas como Bark y CanopyBroadleaf. Se conserva el sistema de detalle de árboles. No se ha añadido una descarga, licencia externa ni dependencia de Blender.

## M04 R4 · Cantera

- Original editable [Quarry.blend](../art/Talus/Quarry.blend) creado con Blender 5.3.1. Doce mallas base con bisel, subdivisión simple y desplazamiento de erosión no aplicados. Bed0 a Bed5 son paredes y cornisas, Bed6 a Bed11 son fragmentos. La escala de instancia da los tamaños finales.
- Exportación en Assets/Valley/Resources/Talus. Sufijo _0 con bisel, _1 simplificado. Entre 176 y 608 triángulos en el primer nivel, 68 a 230 en el segundo. [Recuento por módulo](evidence/m04-r4/mesh-counts.txt).
- Regenerar desde la raíz con Blender en segundo plano y los argumentos -b --factory-startup --python-exit-code 1 --python tools/talus.py. El generador sobrescribe el .blend, las mallas y los tres mapas. Guardar cambios manuales en otra copia antes de regenerar. Las mallas de juego proceden del generador, no de ediciones manuales del .blend.
- Se preservan las mallas Gneiss, el generador CliffFace y los mapas anteriores. No se han importado recursos externos.
