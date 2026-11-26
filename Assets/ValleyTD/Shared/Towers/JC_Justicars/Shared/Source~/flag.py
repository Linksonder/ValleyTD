"""Royal-blue Justicar banner with gold hem, fasteners and an eight-ray star."""
import bpy
from emblem import create_star

def create_flag(name, blue, gold, highlight=None, location=(0, -0.405, 0.76), width=0.25, height=0.36):
    """Create and return a banner parent, with cloth, hem, star and fasteners.

 Sizes and location are in Blender metres; the decorated front faces -Y.
 Materials are supplied by the caller. No export or file writes occur.
 """
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    root.location = location

    def panel(label, material, w, h, depth):
        vertices = [(-w / 2, depth, h / 2), (w / 2, depth, h / 2), (w / 2, depth, -h / 2), (0, depth, -h * 0.32), (-w / 2, depth, -h / 2)]
        mesh = bpy.data.meshes.new(label)
        mesh.from_pydata(vertices, [], [(0, 1, 3), (1, 2, 3), (0, 3, 4)])
        mesh.update()
        obj = bpy.data.objects.new(label, mesh)
        bpy.context.collection.objects.link(obj)
        obj.parent = root
        obj.data.materials.append(material)
    panel('Banner gold hem', gold, width, height, 0)
    panel('Royal blue cloth', blue, width - 0.024, height - 0.027, -0.003)
    star = create_star('Eight-ray guiding star', gold, highlight or gold, location=(0, -0.007, 0.015), radius=width * 0.29)
    star.parent = root
    for x in [-width * 0.36, width * 0.36]:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=4, radius=0.009)
        rivet = bpy.context.object
        rivet.name = 'Banner gold fastener'
        rivet.parent = root
        rivet.location = (x, -0.008, height * 0.43)
        rivet.data.materials.append(gold)
    return root
