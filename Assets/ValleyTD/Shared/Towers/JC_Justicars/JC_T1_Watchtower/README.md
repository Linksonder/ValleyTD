# Justicar Watchtower — styled starter

The original silhouette, height and footprint are retained. Styling follows the Justicar reference at starter strength: warm limestone, royal-blue cloth, a gold-edged banner with an eight-ray guiding star, one thin gold crown band and two small warm wall lanterns. No large crystal, crossbow, chapel, extra turrets or magical halo is added.

## Regenerate

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --python 'Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/Source~/generate.py'
```

Add `-- --render` for artifacts/JusticarStyledBlender.png. The generator reconstructs the exact old body from its local watchtower_geometry.py via watchtower_body.create_body(), composes the trait helpers, writes Models/JusticarWatchtower.fbx and saves Source~/JusticarWatchtower.blend. Source meshes remain editable; export copies are batched per material. Fixed output names are overwritten; Git stores history.

After the FBX import, use **Tools > Tower Defense > Art > Rebuild Styled Justicar Watchtower**. This applies the shared URP palette and updates the canonical JusticarWatchtower.prefab in place, retaining its GUID, identity, scale and collider. Existing scene placements are kept. The prefab now uses the generated combined model; historical module assets remain for reference and other legacy forms.

## Reusable trait parts

Under ../Shared/Source~:

- materials.py: create_palette — warm stone, royal blue, gold and amber.
- emblem.py: create_star — eight-ray relief emblem, configurable radius/materials.
- flag.py: create_flag — blue banner, gold hem, fasteners and star; configurable size/location.
- lantern.py: create_lantern — wall mount, gold frame, amber glass and peaked cap; configurable location/scale.
- trim.py: create_band — small faceted trim rings.

These helpers create geometry only; the tower script owns scene reset, assembly and export. Lamps use emissive material; the gameplay prefab adds no real-time lights or particle systems. This is a visual starter pass, not a claim of measured frame-rate optimization.

## Inspect in the Game camera

Open **Tools > Tower Defense > Tower Viewer**. Select any placed tower and use **Frame selected tower** (or **Ctrl+Alt+F**). The panel also offers Front, Three-quarter, Back and direct buttons for the four base traits. Framing works in Edit Mode and Play Mode, and rebases scroll zoom to avoid a jump after framing. Camera movement only: no tower/grid repositioning.

The generator now uses import-safe build_tower(), setup_studio() and main() methods, and shares its decoration helpers and FBX export with Sunspire Beacon. See ../Shared/README.md for the actual component API.
