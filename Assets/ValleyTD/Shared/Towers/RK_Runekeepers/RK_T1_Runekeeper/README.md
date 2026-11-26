# RunekeeperTower

Canonical base tower for Runekeepers. `Source~/generate.py` rebuilds the editable Blender file and Models FBX files; Unity ignores Source~.

Run from any directory:

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Source~/generate.py'
```

Add `-- --render` for an optional preview. Existing outputs are overwritten; Git keeps history. Trait helpers live in `../Shared/Source~`. Change geometry through Python so regeneration retains the change. The prefab, materials and model imports keep their Unity GUIDs when moved.
