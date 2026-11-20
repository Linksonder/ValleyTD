# Tower art workspace

Four current base towers:

| Trait | Tower directory | Canonical prefab |
| --- | --- | --- |
| Justicars | Justicars/Watchtower | JusticarWatchtower.prefab |
| Wildfang | Wildfang/Lookout | WildfangTower.prefab |
| Runekeepers | Runekeepers/Runekeeper | RunekeeperTower.prefab |
| Sporeborn | Sporeborn/MushroomTower | SporebornTower.prefab |

Each directory contains README.md, Source~/generate.py, a clean editable .blend, Models and the gameplay prefab/definition. Unity ignores Source~; Blender exports FBX explicitly. Regeneration overwrites fixed output names; Git stores versions. Optional preview renders use `-- --render` where documented.

Trait-specific helpers belong in <Trait>/Shared/Source~: Justicar flag/crest, Wildfang cloth shapes, Runekeeper banner/crystal, Sporeborn mushrooms. No global shared art library is required yet. Helpers create components; tower generators assemble them and own file export. Changing a helper takes effect on the next tower regeneration.

Blender source parts remain individually editable; batching happens only on temporary FBX export copies. The Justicar uses recovered exact geometry data because no original procedural generator existed. Its styled canonical prefab now uses the regenerated combined FBX. Original modular FBX/Unity dependencies remain as historical inputs. See its README for rebuilding the prefab and shared Justicar parts.

Canonical prefabs are referenced by the existing resource catalogue through GUIDs. Runtime loads use TowerProgressionAsset.LoadPrefab; prefab placement no longer requires a Resources folder beside every model. Legacy folders preserve old builder inputs; they are not extra gameplay towers. Other historical roster assets are not part of this four-tower migration.

Open Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose_Organized.unity for four 6×5 grids and one tower per trait. The original TowerExpose scene is preserved. The editor menu Tools > Tower Defense > Art > Create Organized Tower Expose Copy can recreate the display setup. Existing edits in the original scene are copied when it is loaded.

## Three Justicar display prefabs

Watchtower/JusticarWatchtower.prefab, SunspireBeacon/SunspireBeacon.prefab and SanctuaryOfGrace/SanctuaryOfGrace.prefab are the three approved display models. The Art menu command Rebuild and Display Three Justicar Towers places them on a free existing grid row and frames the Game camera relative to that grid. Tower Viewer can frame each separately. The two new designs are art prototypes; the shop remains four base towers.
