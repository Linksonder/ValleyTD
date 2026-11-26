# Fang Ballista — Blender review

Second Wildfang tower, based on the supplied reference: a low stone footing, mostly timber body and fighting deck, front ladder, paired ivory fangs, red paw banner, and oversized horizontal ballista. The front faces Blender's negative Y direction.

The generator applies a final 0.62 scale so the tower is about 1.35 units tall, close to the Scout Perch, but broader.

- `Source~/generate.py` creates the editable `FangBallista.blend`, preview PNG, and `Models/FangBallista.fbx`.
- `../Shared/Source~/timber.py` contains reusable round beams, rope-lashed beams, and a leaning ladder.
- `../Shared/Source~/flag.py` contains the reusable Wildfang swallowtail banner and paw emblem.
- Footing and ballista geometry remain specific to this tower.

Regenerate with Blender 5.3:

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T2_FangBallista/Source~/generate.py'
```

The approved model is connected to `FangBallista.prefab` and `TowerDefinition.asset` by **Tools > Tower Defense > Art > Connect Wildfang Towers to Game**. Blender regeneration updates the FBX while preserving the Unity GUIDs.
