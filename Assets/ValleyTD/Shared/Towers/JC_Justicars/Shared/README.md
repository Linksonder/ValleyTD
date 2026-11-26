# Justicar shared parts

Only components actually used by the Watchtower or Sunspire Beacon live here. No global kit, generic tower schema or speculative inheritance system.

| Python module in Source~ | Purpose | Used by |
| --- | --- | --- |
| masonry.py | Fixed-size stone primitive and stone courses | New Sunspire body; future masonry reuses these dimensions |
| materials.py | Named stone/blue/gold/amber palette | Both towers |
| flag.py | Banner with gold hem and fasteners | Both towers |
| emblem.py | Eight-ray guiding star | Both banners; Sunspire crown/motes |
| lantern.py | Emissive wall lantern | Both towers |
| trim.py | Thin faceted crown band | Both towers |
| export.py | Temporary-copy FBX batching | Both generators |
| sun_beacon.py | Sunspire crystal, altar and rings | Sunspire only |

Functions use Blender metres with Z-up. Decoration fronts face -Y. Helpers create objects or materials without resetting/saving the scene; the explicit generator main() owns those operations. Source objects stay editable and are never merged for export. Only temporary copies are batched per material. Preview lights/cameras are created after the FBX export.

The starter’s legacy watchtower_body.py and watchtower_geometry.py are local to Watchtower/Source~. They are not a shared complete-tower template. Shared masonry creates individual standard stones; complete building composition belongs in the tower generator. Change composition in each tower's build_tower(); adjust a shared component only when the change should affect its users on regeneration. Rebuild the corresponding Unity prefab afterwards.

User clarification: reuse stone-generation code, consistent dimensions, flags and similar components. Do not stretch/reuse a whole tower to create another design. The new Sunspire generator previews in Blender by default; FBX export requires --export after design review.

Sanctuary of Grace adds the straight version of the same standard stone primitive. Only two needed helpers were added: pointed_arch.py (entrance and window) and roof.py (blue tiled gable). Sanctuary composes its own building from those parts.
