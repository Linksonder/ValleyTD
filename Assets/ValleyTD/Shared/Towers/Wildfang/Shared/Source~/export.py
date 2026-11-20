"""Export a light Unity FBX while keeping every piece editable in the .blend file."""
import bpy


def export_by_material(path, originals=None, origin=None):
    if originals is None:
        originals = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
    copies = []
    for original in originals:
        copy = original.copy()
        copy.data = original.data.copy()
        bpy.context.collection.objects.link(copy)
        if origin is not None:
            copy.location -= origin
        copies.append(copy)
    groups = {}
    for obj in copies:
        if obj.data.materials:
            groups.setdefault(obj.data.materials[0].name, []).append(obj)
    joined = []
    for material, group in groups.items():
        bpy.ops.object.select_all(action='DESELECT')
        for obj in group:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = group[0]
        if len(group) > 1:
            bpy.ops.object.join()
        group[0].name = material
        joined.append(group[0])
    bpy.ops.object.select_all(action='DESELECT')
    for obj in joined:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True,
                             axis_forward='-Z', axis_up='Y', bake_anim=False,
                             object_types={'MESH'}, use_mesh_modifiers=True)
    for obj in list(bpy.context.selected_objects):
        bpy.data.objects.remove(obj, do_unlink=True)
