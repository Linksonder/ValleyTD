# Falcon Roost — Blender review

Third Wildfang tower: a tall timber roost with a broad nest, three eggs, horned rim, ladder, red and ivory feathers, and Wildfang paw banner. The eagle is intentionally omitted for a later pass.

The generator applies a final 0.68 scale, bringing the roost to about 1.78 units tall while keeping it distinct from the Scout Perch.

`Source~/generate.py` produces the editable `.blend`, a preview PNG, and `Models/FalconRoost.fbx`. It reuses `../Shared/Source~/timber.py` for beams, lashings, and ladder, and `../Shared/Source~/flag.py` for the banner. Nest and platform geometry are tower-specific.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T3_FalconRoost/Source~/generate.py'
```

The approved model is connected to `FalconRoost.prefab` and `TowerDefinition.asset` by **Tools > Tower Defense > Art > Connect Wildfang Towers to Game**. Blender regeneration updates the FBX while preserving the Unity GUIDs.
