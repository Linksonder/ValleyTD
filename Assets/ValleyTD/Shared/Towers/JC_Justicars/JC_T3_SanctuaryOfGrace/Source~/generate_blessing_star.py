"""Build a closed 3D blessing marker using the existing Justicar star silhouette.
Run Blender in background with --python pointing at this script.
"""
from pathlib import Path
import sys
import bpy

SOURCE = Path(__file__).resolve().parent
ROOT = next(p for p in SOURCE.parents if (p / 'ProjectSettings').is_dir())
sys.path.insert(0, str(SOURCE.parent.parent / 'Shared/Source~'))
from emblem import create_star

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
gold = bpy.data.materials.new('Blessing Gold')
gold.diffuse_color = (1, .57, .08, 1)
highlight = bpy.data.materials.new('Blessing Gold Highlight')
highlight.diffuse_color = (1, .88, .32, 1)
star = create_star('Justicar Blessing Star', gold, highlight, radius=.5)
# Preserve the established eight-ray silhouette, with faceted relief on both sides.
vertices = [(v.co.x, -.065 if i == 0 else 0, v.co.z) for i, v in enumerate(star.data.vertices)]
vertices.append((0, .065, 0))
faces = [tuple(p.vertices) for p in star.data.polygons]
faces += [(17, (i+1)%16+1, i+1) for i in range(16)]
mesh = bpy.data.meshes.new('Closed eight-ray blessing star')
mesh.from_pydata(vertices, [], faces)
mesh.materials.append(gold)
mesh.materials.append(highlight)
for p in mesh.polygons:
    p.material_index = p.index % 2
star.data = mesh
bpy.context.view_layer.objects.active = star
star.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode='OBJECT')
output = ROOT / 'Assets/ValleyTD/Shared/Resources/Effects/BlessingStar.fbx'
output.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(output), use_selection=True, object_types={'MESH'},
                        axis_forward='-Z', axis_up='Y', bake_anim=False, add_leaf_bones=False)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / 'JC_T3_SanctuaryOfGrace_BlessingStar.blend'))
assert len(mesh.vertices) == 18 and len(mesh.polygons) == 32
print('BLESSING_STAR_OK: closed eight-ray mesh, 18 vertices, 32 triangles')
