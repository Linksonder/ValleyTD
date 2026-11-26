# Scraplings

All three Scraplings towers are implemented. Each adds Scraplings affinity and uses matching Scraplings shards for upgrades.

| Tower | Affinity | Gold | Attack | Damage | Interval | Range |
| --- | ---: | ---: | --- | ---: | ---: | ---: |
| Boltwatch | 0 | 10 | Single target bolt | 24 | 1.2 s | 4.5 |
| Boomcannon | 10 | 16 | Splash, radius 1.3 | 32 | 2.3 s | 4.6 |
| Sawspitter | 20 | 18 | Piercing saw, fixed lane | 30 | 1.05 s | 4.8 |

The five-card shop rotates four of the five starter traits and reserves the last slot for advanced towers and terrain/shard offers. All towers are standalone builds.

## Art

Each tower folder contains an editable Blender source under `Source~`, an FBX and authored geometry under `Models`, native Unity `Meshes` and `Materials`, a prefab, and a `TowerDefinition.asset`. The sources retain separate editable pieces. No goblins are present yet; each prefab has an empty `Goblin Occupant Socket` separate from its muzzle.

| Folder | Editable pieces | Native mesh batches | Triangles |
| --- | ---: | ---: | ---: |
| T1_Boltwatch | 118 | 14 | 4538 |
| T2_Boomcannon | 61 | 10 | 2104 |
| T3_Sawspitter | 57 | 16 | 1968 |

Each tower has an independent yaw pivot. The Sawspitter additionally has a `Saw Rotor` that spins around its own centre, with the chassis stationary. Its blue lamp distinguishes it from the warm lamps on the first two towers.

The catalogue references each prefab by GUID using logical resource keys `Towers/Scraplings/Boltwatch`, `Towers/Scraplings/Boomcannon`, and `Towers/Scraplings/Sawspitter`. The native meshes avoid FBX scale or import-axis dependencies.

## Projectile Lab

`Assets/ValleyTD/Playtests/ProjectileLab/Scenes/ProjectileLab.unity` contains all three linked prefabs under `Towers/Scraplings`. Select the lab controller, set Preview From to Tower, and choose a Scraplings entry in Scene Tower. Its projectile preset appears in the existing lab inspector; use Fire volley or Loop Preview as usual.

Independent editable presets and launcher prefabs live in `Assets/ValleyTD/Playtests/ProjectileLab/Draft Presets/Scraplings`. These are assigned as scene-only overrides. The default gameplay prefabs do not reference these experimental presets. The saw uses a script-free blade visual and a Visual Spin speed control that works in both editor preview and Play Mode. Gameplay ArrowTower firing is disabled on all three lab instances, so lab controls own the shots.

Boomcannon's lab launcher and direct scene override now use the original `08 Stylized Explosion` draft preset. To use an effect in Tower Tester or a match, assign **Projectile Prefab** or **Projectile Preset** on the actual gameplay tower prefab. The direct preset wins when both are populated. Tower Tester respects that resolved preset for visuals while retaining tower damage/attack stats. The Boomcannon gameplay assignment is left to the user; the shared `Scrapling Boomcannon` launcher is ready to assign if desired.

The Wave Tester defaults to `Scraplings V2 - Mixed Trio` and includes individual Boltwatch, Boomcannon and Sawspitter comparison scenarios on the current V2 map.

## Rebuild

For each tower, run Blender in background mode with `--python` pointing to its `Source~/generate.py`, then run the adjacent `package_unity.py` with Python 3. Blender's bundled interpreter works. The second and third generators share `Shared/Source~/art.py` and `package.py`, with per-tower settings in `Source~/tower.json`.

Packaging overwrites generated meshes, materials, prefab and definition while retaining their GUIDs. Rebuild only when those generated assets should be replaced. Source pieces remain separate and editable. Tower portraits are exported to the existing Resources UI folder.

## Validation

`Tools/Validation/compile_progression.py`, `run_progression_checks.py`, and `run_scraplings_checks.py` cover compilation, affinity locks, purchases, shard upgrades, shop rolls, delayed cannon splash and swept saw piercing. An isolated headless Unity project checked all 40 mesh batches, their 8610 triangles, normals/winding, references, sockets, independent saw rotation and lab instance overrides. Gameplay component schemas were inert in the isolated asset check; TowerIdleMotion and ProjectilePreset used their real code.

The user's active Unity project was not refreshed or controlled. Live lighting, placement scale, camera framing and projectile appearance still need the user's visual check in Unity.
