# Wildfang lookout tower

Nature / Wildfang starter tower inspired by the supplied faction reference:
timber trunk, stone and moss footings, plank lookout, ladder, rope lashings,
red hide canopy and paw pennant, ivory fangs and a mounted rapid-fire bow.

- Runtime prefab: `Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/WF_T1_Lookout.prefab`
- Model: `Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Models/WF_T1_Lookout.fbx`
- Editable Blender source: `Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Source~/WF_T1_Lookout.blend`
- Generator: `Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Source~/generate.py` (Blender 5.3)
- Blender preview: `artifacts/WildfangTower-preview.png`

Run Blender in background with the generator to regenerate the FBX and source file.
Use **Tools > Tower Defense > Create Wildfang Tower Asset** to recreate the wrapper
prefab after changing the model. Materials are shared, use GPU instancing, and remain
editable in Unity. The model is merged by material, without textures or animation.

Stats: 10 damage, 2.5 shots/second, range 4, price 10 gold. The existing arrow tower
remains the Paladin starter. Stats are configured on ArrowTower for direct solo play
and in the shared core TowerStats catalog for authoritative matches. No faction
synergy bonuses are implemented yet.

Following the scale review, the model is 62% of its original size, with a narrower
upper platform and canopy. Its banner faces south towards the gameplay camera.
The original Paladin and both faction towers are placed side by side in
`Tools/Blender/TowerScaleComparison.blend`.

The multiplayer protocol is revision 6; snapshots include tower kinds, scaled orc stats and active laser targets.
Existing older executables must be rebuilt before connecting to this version.

## Organized art workspace

Use the tower README for the current generation workflow. Trait-specific reusable Python helpers are in Shared/Source~. The canonical gameplay prefab is beside the tower source; Legacy contains preserved builder inputs only. The old direct prototype-builder menu recreates its legacy wrapper; it does not replace the canonical gameplay prefab.
