# M06 · Por qué la partida de M05 no se parece al piloto

Se compararon [piloto Alto](../m04-r4/level2.png), [partida Alto](../m05/02-real-match-high.png) y [orilla M05](../m05/12-preview-high-water.png) y se siguió el flujo de b00beff y a7fb99b. Las imágenes tienen encuadres distintos. La auditoría atribuye diferencias a rutas de código y escalas. No es una medición aislada de cada efecto.

| Sistema | M04 R4 | M05 en partida | Consecuencia |
|---|---|---|---|
| Terreno | ValleyPilot.TerrainMesh muestrea cada 0,25 unidades sobre 60 × 60. Littoral talla la ribera y Shelf sitúa las cornisas. | ValleyMapOverlay.ReplaceTerrain toma la malla de MapRenderer.CreateTerrainMesh. Tiene 256 divisiones independientemente del mapa, una unidad entre vértices en 1v1 y dos en 4v4. | La malla que se ve conserva la resolución y el relieve del generador original. El material no puede dar silueta vertical a una loma. |
| Mezclas | Vale/Surface usa UV locales, colores de vértice, relieve y contacto por objeto. | Mismo shader con _MapMode, _GroundMask y _Shade. ValleyMapMasks rasteriza casillas, distancias, caminos y costa en 512² para todo el mundo. | Una máscara de coste ligada a casillas y un borde de agua categórico hacen visibles escalones. Los mapas grandes pierden densidad de detalle. |
| Roca | Faults y EdgeZ unen bloques Bed0–5, bancos y desprendimientos según la línea de rotura. | ValleyMapRocks coloca Talus en puntos elegibles Rock/Cliff y agua. Sí carga Ochre, Relief, Lichen, normales y _Quarry. | Si la ladera no ofrece una franja de casillas elegibles, faltan frentes continuos aunque los modelos existan. |
| Agua | River, Rapids, FlowNormals y Vale/Current forman la cinta del río con lip, caída, espuma de contacto y velo. Atmosphere aporta rocío. | El plano de MapRenderer a umbral × escala usa Vale/MapWater y _WaterDepth. Reutiliza ruido de flujo. | Un lago horizontal carece de perfil longitudinal, desnivel y pie de cascada. |
| Vegetación | Grove, Meadow, Sward, Succession y RiverGarden distribuyen claros, ramas, hierba curvada y juncos. | ValleyTreeFactory y las texturas sí se comparten. ValleyMapResourceArt usa nodos económicos y ValleyMapGroundCover su propio muestreo. El radio de pradera de base es 24. | Se ven árboles de recurso dispersos y otra relación entre copa, hierba, claro y cámara. |
| Luz y URP | Sol 42°/41°, intensidad 1,63, ambiente hemisférico, ACES, sombras a 60. | La dirección, color, intensidad y gran parte del volumen se conservan. M05 emplea 70/95 de distancia de sombra, 1/2 cascadas, sombras de árboles solo en Alto, niebla aérea, nubes y niebla de guerra. | El sombreado cambia con el perfil. La escala interna sigue siendo 0,78/1/1 y las sombras 1024/2048/4096. |
| Cámara | Ortográfica a 39°, giro 0°, tamaño 11,4. | RTSCameraController arranca a 30°, giro 45°, tamaño 15 según los valores iniciales. | A la misma resolución, un objeto frontal ocupa aproximadamente el 76 % de su altura anterior. |

## Criterio de integración

La partida necesita GameSimulation, GameSetup, cámara controlable, colliders de selección, recursos agotables y ocultación de enemigos. La cámara y el generador de terreno del piloto se reutilizan sin ejecutar el Start del laboratorio. El HUD, las bases y las unidades reales sustituyen las tarjetas de demostración. Las reglas tácticas se comprueban con órdenes y rutas, independientemente de las capturas.
