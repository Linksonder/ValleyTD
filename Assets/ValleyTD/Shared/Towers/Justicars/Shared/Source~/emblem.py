"""Faceted eight-ray Justicar guiding star; front faces Blender -Y."""
import bpy, math

def create_star(name, material, highlight, location=(0, 0, 0), radius=0.075):
    """Return a faceted eight-ray star mesh, facing Blender -Y.

 radius is the longest ray in metres; location is in world coordinates.
 The two supplied materials alternate on facets to make the relief legible.
 """
    vertices = [(0, -0.008, 0)]
    for i in range(16):
        angle = i * math.tau / 16
        r = radius if i % 4 == 0 else radius * 0.64 if i % 2 == 0 else radius * 0.24
        vertices.append((math.sin(angle) * r, 0, math.cos(angle) * r))
    faces = [(0, i + 1, (i + 1) % 16 + 1) for i in range(16)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.data.materials.append(material)
    obj.data.materials.append(highlight)
    for polygon in mesh.polygons:
        polygon.material_index = polygon.index % 2
    return obj
