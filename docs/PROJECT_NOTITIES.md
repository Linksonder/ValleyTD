# Tower defense — huidige stand

We bouwen eerst een low-poly landschap in Unity 6 met URP. De proefopstelling staat in `Assets/ValleyTD/Shared/Map/Lighting.unity`. De visuele referenties staan in `Concept Images`.

## Wat er staat

- `Assets/HexTile.cs` genereert een vlakke hexagon met instelbare `Height`, rechte rotswanden en een golvend groen randje (`Grass Edge Depth`). Met `Grid Position` plaats je tegels op het raster. Oneven kolommen schuiven een halve rij op.
- `Assets/ValleyTD/Shared/Map/Prefabs/HexTile.prefab` is de basistegel. Het `Decorations`-child beweegt automatisch mee met de hoogte van het oppervlak. Het gedeelde `HexGrass`-materiaal projecteert kleurvlekken over het raster.
- De bomen, rotsen, bloemen en graspolletjes komen uit het Simple Nature Pack. De gedeelde packmaterialen zijn omgezet naar URP.
- Selecteer `Decorations` op een tegel in de scène. **Randomize** kiest een nieuwe seed. **Generate from Seed** bouwt dezelfde indeling opnieuw op zolang de prefabkeuzes en handmatige decoratie gelijk blijven.
- De generator probeert een kleine of grote boom te plaatsen met extra afstand tot de rand. Er zijn maximaal drie rotsen, plus bloemgroepjes en graspolletjes als er plek is. De generator controleert overlap en vervangt alleen zijn eigen groep `Generated Decorations`.
- Op `Map` randomizet **Randomize All Decorations** alle onderliggende tegels met een decoratiecomponent. Eén keer Undo zet de hele kaart terug.

## Volgende sessie

De eerste indelingen werken, maar de look voelt nog niet helemaal goed. Vergelijk een paar seeds naast elkaar en verfijn eerst de verhouding tussen boomgrootte, hoeveelheid kleine decoratie en open grasruimte.
