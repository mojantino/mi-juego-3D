# Valle del Fresno
Referencia 1: claros soleados, senderos de bordes rotos, copas superpuestas, tejados legibles. Referencia 2: terrazas de roca cálida, espuma clara sobre agua verde azulada y contraste de planos. Reservar el prado para la aldea. Juzgar a escala ortográfica de juego.


## Iteraciones desde la cámara RTS
1. evidence/m02/terrain.png mostró una banda uniforme y estiramiento en paredes. Se redujo el peso de hojarasca y se proyectó grava sobre el eje vertical.
2. grove.png mostró pilares estrechos, sotobosque encima de aldeanos y demasiado negro alrededor de las casas. Se ampliaron las bases rocosas, se retiró matorral del claro y se ajustó el recorte de alfa.
3. river.png y atmosphere.png revelaron copas y rocas que ocultaban la caída. Se reservó una franja adicional en ambas márgenes.
4. Se separó la espuma de impacto del término de profundidad. editor.png muestra el resultado con una caída clara entre las dos terrazas. La pantalla de M01 conserva el HUD y otra escala. Estas imágenes comparan dirección visual y no reproducen la misma partida.
5. Pendientes artísticos: romper el ritmo regular de los chorros, mejorar siluetas de roca, dar estructura propia a las coníferas y refinar el follaje en zoom próximo. El edificio y los personajes originales limitan cuánto se puede acercar el resultado a las dos ilustraciones sin rediseñarlos.

## M03 · Revisión desde la cámara

Las imágenes intermedias se encuentran en evidence/m03. La escena usa la misma cámara inicial que M02 y se comprobó también con tamaño ortográfico 6,9 desplazado hacia el salto. En Android se compara cada perfil por separado. La distribución de árboles y hierba varía con la densidad elegida.

| Captura | Observación y cambio siguiente |
|---|---|
| forest.png | Los abetos ya se separan de los caducifolios. Se acortaron las puntas de tronco visibles sobre las copas. |
| strata.png | Los primeros modelos formaban pilares pálidos y estratos regulares. Se ensancharon las bases, se mezclaron repisas y se redujo la repetición del color. |
| current.png | La espuma sigue las orillas y hay ondas al pie. Se aclaró el fondo para evitar manchas negras en la poza. |
| meadow.png | Las briznas dejan libre la zona de paso. El depósito de piedra perdía su silueta y los flancos del salto eran rectos. |
| editor.png y close.png | Se reubicó la piedra de referencia, se variaron los ángulos de las ramas y se encajó la caída entre rocas laterales. |

Las copas usan tarjetas con siluetas de ramillas. A corta distancia aún se aprecia su construcción. El follaje del borde se separa de las unidades con reglas de colocación. La transparencia dinámica queda pendiente de evaluar en una partida con tropas móviles.

## M04 · Ronda de calidad artística

Dirección: RTS medieval fantástico en 3D, semirrealista y estilizado, con escenarios naturales, riqueza visual, profundidad y luz cinematográfica, sin perder legibilidad en móvil. La composición, los edificios, las unidades y la distribución de la vegetación se mantienen; se sustituyó la piel rocosa y se rehízo el lenguaje de follaje, agua y materiales. Evidencia en evidence/m04; la comparación orientativa M03/M04 está en comparison-m03-m04.jpg.

| Captura | Lectura y decisión |
|---|---|
| comparison-m03-m04.jpg y editor.jpg | El acantilado pasa de un montón de bloques redondeados a un frente continuo con lechos y repisas; las copas y coníferas tienen siluetas más orgánicas. La luz cálida lateral y el relleno frío separan planos sin cambiar el encuadre. |
| forest.jpg y zoomin.jpg | Abeto y pino ya no comparten una pila de discos: el abeto es denso y cónico y el pino tiene tronco más despejado y copa irregular. La corteza, las raíces, los arbustos, los juncos y los helechos tienen material propio. En M04.7 CanopyBroadleaf tiene hojas más pequeñas y densas y conserva el LOD0 hasta un umbral de 0,15 en Medio/Alto. A zoom de juego se leen grupos de hojas; en máximo acercamiento aún se ve la construcción en tarjetas, que se acepta como límite del estilo y del coste móvil. |
| rocks.jpg y water.jpg | El frente rocoso combina estratos parciales, grietas verticales, cavidades, musgo en repisas y un mapa normal lineal nuevo. El agua se separa en una caída más vertical con sombreado azulado, espuma rota, ondas al pie y bruma; M04.7 profundizó los canales entre láminas y redujo la espuma plana. La caída sigue siendo muy blanca en el centro y los cierres del acantilado junto al salto conservan planos demasiado rectos: son dos puntos a vigilar en una revisión siguiente. |
| zoomout.jpg | En M04.7 el umbral LOD0 bajó de 0,171 a 0,15 en Medio/Alto, mientras Bajo conserva 0,31. Con el tamaño ortográfico máximo se ve más follaje detallado; el muestreo Android de cámara fija no empeoró de forma apreciable (53,40 FPS en Alto), pero falta medir el caso de zoom máximo en dispositivo. La construcción de tarjetas sigue visible a máximo acercamiento. |
| android-medium.jpg y android-high.jpg de evidence/m04 | Las capturas Android a 1600 × 900 reproducen el resultado del editor, sin texturas ausentes. El APK M04 actual mide 180.129.570 bytes por las tarjetas 1024 y los mapas 512; el coste de rendimiento medido en BlueStacks se mantuvo en cámara fija. |

Prioridades artísticas abiertas: reducir el aspecto de lámina en la caída con más contraste entre espuma y agua profunda; romper los cierres rectos del acantilado en el hueco del salto; hornear oclusión para el frente rocoso (las normales ya tienen mapa); y medir en un teléfono real la densidad de tarjetas con el nuevo umbral LOD a zoom máximo. No se propone añadir especies, edificios ni adornos nuevos: la mejora debe seguir dentro de los elementos existentes.

## M04 R3 · Valle del Fresno

El cruce sigue siendo el espacio más despejado. El bosque se abre a la izquierda y en primer término para que se lean las raíces, la madera caída y los rebrotes. Se agrupan tonos de otoño entre masas de oliva. La orilla intercala zonas de grava vista, juncos y tramos de tierra. El turquesa se oscurece en profundidad. Se reservan los blancos para la caída, las rompientes y las pequeñas flores. Se mantiene la escala de edificios y unidades.

La [serie de capturas](evidence/m04-r3/) muestra el ajuste desde la cámara del piloto. Frente al boceto quedan diferencias en el recorte de las ramas, los planos diagonales de la pared y la transición de la cortina de agua a la espuma.

## M04 R4 · Acantilado

Se dio prioridad a las fracturas verticales y a las cornisas dispares. La segunda revisión rompió las líneas de la piedra y el ajuste final hundió la capa superior para evitar una losa continua. La parte húmeda del cauce deja leer la grava y las plantas crecen en masas a los lados del camino. Persisten algunas aristas demasiado rectas y copas que revelan su construcción en planos al acercarse. [Comparar con R3](evidence/m04-r4/comparar.html).
