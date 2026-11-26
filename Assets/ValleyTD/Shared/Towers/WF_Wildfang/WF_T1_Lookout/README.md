# WildfangTower

Canonical base tower for Wildfang. `Source~/generate.py` rebuilds the editable Blender file and Models FBX files; Unity ignores Source~.

Run from any directory:

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Source~/generate.py'
```

Add `-- --render` for an optional preview. Existing outputs are overwritten; Git keeps history. Trait helpers live in `../Shared/Source~`. Change geometry through Python so regeneration retains the change. The prefab, materials and model imports keep their Unity GUIDs when moved.
