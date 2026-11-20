"""Small faceted gold trim bands; no full gold armour on the starter tower."""
import bpy, math

def create_band(name, material, radius, height, z, sides=12):
    """Return an open-sided faceted trim band around the Z axis.

 All dimensions are metres. This thin decorative band deliberately has no
 interior/caps: surrounding masonry closes it, avoiding hidden geometry.
 """
    vertices = []
    faces = []
    for zz in [z - height / 2, z + height / 2]:
        for i in range(sides):
            a = math.tau * i / sides
            vertices.append((math.cos(a) * radius, math.sin(a) * radius, zz))
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, j + sides, i + sides))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)
    return obj
