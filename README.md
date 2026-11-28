# Misterio en el campus

Juego del TFG "Generación procedural de casos deducibles para un videojuego de misterio", de César Montero Pérez.

Durante las vacaciones de Navidad se va la luz en el campus a las 23:00 y, cuando vuelve, falta un libro de la biblioteca. Hay que averiguar dónde estaba y qué hacía cada sospechoso a esa hora. Cada caso se genera solo y se comprueba que tenga una única solución a la que se llega pensando, sin adivinar.

Esta es la versión alpha de la PEC3. Los gráficos son provisionales.


## Jugar

Baja el ZIP de la [release pec3](https://github.com/cesarxmontero/MisterioCampus/releases/tag/pec3), descomprímelo y abre `MisterioCampus.exe`.

- A y D o las flechas para andar
- E para hablar, mirar y cruzar puertas
- Tab para abrir la libreta, donde se tacha en la hoja y se rellena el informe
- Para repetir un caso, escribe su semilla en la pantalla de inicio


## Abrir el proyecto

Está hecho con Unity 6.3 (6000.3.7f1). En Unity Hub, Add > Add project from disk y elige la carpeta. La escena es `Assets/Scenes/Demo.unity`.

El núcleo lógico (modelo del caso, solucionadores y generador) está en `Assets/Scripts/Core` y no depende de Unity.


## Pruebas y experimentos

- Las 107 pruebas se lanzan desde Window > General > Test Runner, pestaña EditMode, Run All.
- El menú Misterio > Experimentos genera 1.000 casos de cada nivel y guarda los CSV en `Experimentos`. Después `analisis.py` (con pandas y matplotlib) saca las correlaciones y la gráfica.