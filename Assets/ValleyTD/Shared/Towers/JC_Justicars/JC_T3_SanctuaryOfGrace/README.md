# Sanctuary of Grace — third Justicar tower

Blender design inspired by the third tower in the supplied lineup: a low stone bastion supporting a chapel, royal-blue tiled gable roof, warm pointed window and guiding star. Includes a pointed oak entrance, two banners and two wall lanterns. This is its own building composition, not a stretched Watchtower or Sunspire.

## Generate and preview

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T3_SanctuaryOfGrace/Source~/generate.py' -- --render
```

Outputs: Source~/SanctuaryOfGrace.blend and artifacts/SanctuaryOfGraceBlender.png. No Unity FBX is written by default. Add `--export` only after the Blender design has been reviewed. The approved design now also has a Unity prefab and a separate shared-shop gameplay definition.

## Composition and real reuse

- masonry.create_straight_stone(): straight version of the same 0.24 × 0.13 × 0.16m standard stone, using the same bevel and joints as Sunspire.
- Existing shared palette, banner, eight-ray emblem and wall lantern.
- pointed_arch.create_pointed_arch(): shaped framing and inset, used for both the oak entrance and amber chapel window.
- roof.create_gabled_roof(): actual blue tiles, roof backing and gold ridge needed by this chapel. No speculative full-building framework.
- Existing material-batched FBX exporter remains optional.

build_foundation(), build_upper_chapel() and build_tower() own the design. setup_studio() is preview-only; main() owns destructive reset/save and optional export. Importing the module creates no objects or files. Units are Blender metres, Z-up, front facing -Y. Ordinary stones stay fixed-size; arches are explicitly shaped framing stones.

## Reference-match revision

The first design was too rectangular and deep. It has been replaced with a rounded lower keep, two projecting piers and a much shallower upper chapel. The reference-specific blue entrance canopy, supported blue side awnings, stepped battlements, golden glazing outline and branched pointed-window tracery are included. Door straps/extra lamps were removed in favour of the reference’s double-door handles and wrap-around banners. Standard stone sizes remain unchanged. The roof has fewer columns of the same fixed-size tiles, not a scaled copy of a longer roof.

This revision was reviewed in Blender before its Unity model and prefab were exported.

## Unity prefab

The approved revised design is exported to Models/SanctuaryOfGrace.fbx. The Unity prefab is SanctuaryOfGrace.prefab beside this README. **Tools > Tower Defense > Art > Rebuild and Display Three Justicar Towers** rebuilds the three approved prefabs and places them in a row in TowerExpose_Organized. Shared URP materials are reused. The Sanctuary is now a playable Justicar support tower in the shared solo/multiplayer shop: it blesses a nearby attacker for +12 damage on its next attack every 2.5 seconds, within range 4, at price 18.
