# Runekeeper crystal tower

Simple stone starter tower with gold bands, a blue south-facing rune pennant and
a faceted blue crystal. The crystal rotates at 30 degrees/second and bobs 0.06
world units over a 3.5-second cycle, independently of combat and network ticks.

- Prefab: `Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/RK_T1_Runekeeper.prefab`
- FBX: `Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Models/RK_T1_Runekeeper.fbx`
- Blender source: `Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Source~/RK_T1_Runekeeper.blend`
- Generator: `Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Source~/generate.py`
- Scale comparison: `Tools/Blender/TowerScaleComparison.blend`
- Comparison generator: `Tools/Blender/compare_tower_scale.py`

Use **Tools > Tower Defense > Create Runekeeper Tower Asset** after changing the
model. Preserve the separate `FloatingCrystal` mesh and its centred pivot. The
FloatingCrystal component animates in tower-up space, so FBX axis conversion does
not turn the vertical bob into sideways motion. It restores its rest pose when
pooled and remains active on read-only multiplayer proxies; attack logic does not.

Laser stats: 2 damage per 0.25 seconds (8 DPS), range 4, price 10 gold. The beam
stays on one living target until it dies or leaves range. It follows the floating
crystal and interpolated target every rendered frame, independently of damage ticks.
The host sends active beam targets rather than repeated projectile events. Clients
draw the beam without applying damage; direct solo play uses RunekeeperLaserTower.
Fractional tick time is retained so a 0.1-second simulation does not round every
0.25-second damage interval up to 0.3 seconds. No faction synergies yet.

The new models are approximately 1.4 units high, compared with the original
Paladin's 1.2 units. Wildfang was reduced to 62% of its first size, its upper
structure narrowed, and its pennant rotated towards the south-facing game camera.
The comparison scene includes geometry exported from the actual Paladin prefab.

## Organized art workspace

Use the tower README for the current generation workflow. Trait-specific reusable Python helpers are in Shared/Source~. The canonical gameplay prefab is beside the tower source; Legacy contains preserved builder inputs only. The old direct prototype-builder menu recreates its legacy wrapper; it does not replace the canonical gameplay prefab.
