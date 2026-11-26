# SporebornTower

Canonical base tower for Sporeborn. `Source~/generate.py` rebuilds the editable Blender file and Models FBX files; Unity ignores Source~.

Run from any directory:

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/Source~/generate.py'
```

Add `-- --render` to update the preview PNG. Existing outputs are overwritten; Git keeps history. Trait helpers live in `../Shared/Source~`. Change geometry through Python so regeneration retains the change. The existing prefab GUID and shop definition are preserved when the Unity builder runs.
