# Sporeborn starter tower

The playable starter tower is `MushroomTower/SporebornTower.prefab`. Its approved direction is a large purple spotted mushroom above a small timber firing deck, plum banner with ivory mushroom mark, side-mounted spore nozzle, two smaller mushrooms, exposed roots, and a low moss-and-stone foot.

## Art sources

- `MushroomTower/Source~/generate.py` rebuilds the editable `.blend`, the tower FBX, the spore-drop FBX, and `artifacts/SporebornTower-preview.png`.
- `Shared/Source~/mushroom.py` generates stems, caps, gills, and surface-fitted spots. The main cap and satellite mushrooms use the same helper with different proportions.
- The front of the model faces Blender -Y. The model remains editable as named parts in the `.blend` file; the FBX is joined for Unity.

Run Blender 5.3 from the project root:

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/Source~/generate.py' -- --render
```

`SporebornAssets.Build` rebuilds the existing Unity prefab, keeping its asset GUID. The spore FX emitter sits at the nozzle. The prefab remains the Sporeborn starter offered through the shared solo/multiplayer catalogue. Its combat settings remain 12 gold, 10 area damage every 1.6 seconds, range 4, and blast radius 1.1.
