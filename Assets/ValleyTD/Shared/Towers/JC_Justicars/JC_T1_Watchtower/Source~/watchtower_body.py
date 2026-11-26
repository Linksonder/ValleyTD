"""Shared original Justicar masonry body, door, stairs and attachment sockets."""
import bpy
from mathutils import Matrix
from watchtower_geometry import MATERIALS, OBJECTS

def _material_key(name):
    """Translate original masonry material names to the shared Justicar palette."""
    if name in ('Steen_1', 'Steen_2'):
        return 'Limestone Shade'
    if name.startswith('Steen_'):
        return 'Limestone'
    if name == 'Lichte randstenen':
        return 'Limestone Edge'
    if name in ('Diepe voegen', 'Schaduw in ramen'):
        return 'Mortar'
    if name.startswith('Eikenhout'):
        return 'Oak'
    return 'Royal Blue' if name == 'Koningsblauw' else 'Iron'


def create_body(palette, scale=0.28):
    """Create the established masonry silhouette and return objects indexed by name.

 palette is the material dictionary from create_palette(). Original mesh coordinates
 are scaled by .28 into game metres by default. The source data is immutable;
 every call creates new editable meshes, materials slots and attachment sockets.
 This function does not reset the scene, save files or add studio objects.
 """
    materials = {name: palette[_material_key(name)] for name in MATERIALS}
    objects = {}
    for item in OBJECTS:
        mesh = None
        if item['type'] == 'MESH':
            mesh = bpy.data.meshes.new(item['name'])
            mesh.from_pydata(item['vertices'], [], item['faces'])
            mesh.update()
            for name in item['materials']:
                mesh.materials.append(materials[name])
            for polygon, index in zip(mesh.polygons, item['indices']):
                polygon.material_index = index
        obj = bpy.data.objects.new(item['name'], mesh)
        bpy.context.collection.objects.link(obj)
        objects[item['name']] = obj
    for item in OBJECTS:
        obj = objects[item['name']]
        if item['parent'] in objects:
            obj.parent = objects[item['parent']]
        obj.matrix_local = Matrix(item['matrix'])
    objects['Wachttoren'].scale *= scale
    bpy.context.view_layer.update()
    return objects
