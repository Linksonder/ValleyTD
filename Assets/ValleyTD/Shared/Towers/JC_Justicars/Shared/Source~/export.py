"""FBX export shared by the Watchtower and Sunspire generators.

Only temporary mesh copies are batched. Source objects remain separate and
editable in the .blend file; materials remain shared in the Unity export.
"""
import bpy
import bmesh
from pathlib import Path

def _copy_material_faces(original, material):
    """Copy one object's world transform and only the faces using material."""
    copy = original.copy()
    copy.data = original.data.copy()
    bpy.context.collection.objects.link(copy)
    copy.parent = None
    copy.matrix_world = original.matrix_world.copy()
    mesh = bmesh.new()
    try:
        mesh.from_mesh(copy.data)
        matching_slots = [index for index, slot in enumerate(original.data.materials) if slot == material]
        unwanted = [face for face in mesh.faces if face.material_index not in matching_slots]
        bmesh.ops.delete(mesh, geom=unwanted, context='FACES')
        mesh.to_mesh(copy.data)
    finally:
        mesh.free()
    if not copy.data.polygons:
        bpy.data.objects.remove(copy, do_unlink=True)
        return None
    copy.data.materials.clear()
    copy.data.materials.append(material)
    for face in copy.data.polygons:
        face.material_index = 0
    return copy

def _join_material_group(copies, name):
    """Join export copies without changing the editable source objects."""
    bpy.ops.object.select_all(action='DESELECT')
    for copy in copies:
        copy.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if len(copies) > 1:
        bpy.ops.object.join()
    combined = bpy.context.object
    combined.name = name
    return combined

def export_batched(palette, path, prefix, separate=(), visible_only=False):
    """Write one FBX mesh per used palette material and return triangle count.

    Call before adding preview meshes. Blender Z-up/-Y-front is exported using
    -Z-forward/Y-up; Unity applies the established 180-degree facing correction.
    path is overwritten. Mesh copies are removed even if writing the FBX fails.
    Camera, light and empty objects are excluded. No source mesh is joined.
    """
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.context.view_layer.update()
    sources = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH' and (not visible_only or not obj.hide_render)]
    batches = []
    try:
        for source in sources:
            if source.name not in separate:
                continue
            copy = source.copy()
            copy.data = source.data.copy()
            bpy.context.collection.objects.link(copy)
            copy.parent = None
            copy.matrix_world = source.matrix_world.copy()
            copy.name = prefix + 'Motion_' + source.name.replace(' ', '_')
            batches.append(copy)
        for material in palette.values():
            # One draw-friendly mesh per material, while original Blender
            # objects remain separate and editable in the saved source file.
            copies = []
            for source in sources:
                if source.name not in separate and material in list(source.data.materials):
                    copy = _copy_material_faces(source, material)
                    if copy is not None:
                        copies.append(copy)
            if copies:
                suffix = material.name.replace('Justicar ', '').replace(' ', '_')
                batches.append(_join_material_group(copies, prefix + '_' + suffix))
        bpy.ops.object.select_all(action='DESELECT')
        for batch in batches:
            batch.select_set(True)
        bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, axis_forward='-Z', axis_up='Y', bake_anim=False, object_types={'MESH'})
        for batch in batches:
            batch.data.calc_loop_triangles()
        return sum((len(batch.data.loop_triangles) for batch in batches))
    finally:
        for batch in batches:
            bpy.data.objects.remove(batch, do_unlink=True)
