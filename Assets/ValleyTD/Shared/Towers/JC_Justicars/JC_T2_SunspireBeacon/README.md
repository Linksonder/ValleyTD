# Sunspire Beacon — Blender shape iteration

The current Blender source is rebuilt from scratch using standard stones. It no longer scales the starter tower. There is no door or staircase: the building is a low circular altar/beacon with a floating crystal.

## Preview first

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T2_SunspireBeacon/Source~/generate.py' -- --render
```

This saves Source~/SunspireBeacon.blend and artifacts/SunspireBeaconBlender.png. **It does not change the Unity FBX or prefab.** After reviewing the Blender shape, explicitly add `--export` to write Models/SunspireBeacon.fbx, then rebuild the Unity prefab with its editor menu.

## Actual reusable parts

Shared/Source~/masonry.py owns the standard stone primitive (0.24m centre-line arc width × 0.13m high × 0.16m deep), 0.01m joints and 0.006m bevel. Stone count changes ring diameter; course count changes tower height. Stones and completed buildings are not stretched.

This tower’s build_masonry() chooses its own foundation, three staggered wall courses, coping and alternate-stone battlements. Mortar/deck backing closes joints; the tower generator owns the building composition. It returns the actual deck height for the crown assembly.

Flag, eight-ray star, lantern, gold trim and palette are shared trait components. sun_beacon.py supplies the crystal/altar/halo pieces actually used here. Import-safe build_tower(), build_masonry(), setup_studio() and main() separate composition from file writes; shared functions document arguments, units and return values.

The starter retains its original local mesh source. It is not a shared building template. Its existing appearance is unchanged.

## Unity status

The fixed-stone Blender form has been approved and explicitly exported. Its prefab now has a Sunspire combat identity and is offered in the shared solo/multiplayer shop. Current prototype behaviour: 12 splash damage every 1.8 seconds, range 4, splash radius 1.2, price 16. These values are available for balancing. No realtime lights or particles are required by the model.

## Approved Unity export

Following approval of the three Justicar designs, the new fixed-stone Blender model is exported and the existing SunspireBeacon.prefab is rebuilt in place. The three-tower display menu arranges it alongside Watchtower and Sanctuary in TowerExpose_Organized. Subsequent shape iterations still default to Blender-only until explicitly exported.
