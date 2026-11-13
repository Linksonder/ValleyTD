# Wildfang lookout tower

Nature / Wildfang starter tower inspired by the supplied faction reference:
timber trunk, stone and moss footings, plank lookout, ladder, rope lashings,
red hide canopy and paw pennant, ivory fangs and a mounted rapid-fire bow.

- Runtime prefab: `Assets/Resources/Towers/WildfangTower.prefab`
- Model: `Assets/Towers/Wildfang/Models/WildfangTower.fbx`
- Editable Blender source: `Tools/Blender/WildfangTower.blend`
- Generator: `Tools/Blender/create_wildfang_tower.py` (Blender 5.3)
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
