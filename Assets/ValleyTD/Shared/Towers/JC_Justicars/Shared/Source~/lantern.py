"""Small low-poly wall lantern. Emissive glass; no lights or particles required."""
import bpy

def create_lantern(name, palette, location=(0, 0, 0), scale=1):
    """Return a parent containing a small wall-mounted emissive lantern.

 Local front faces -Y; rotate the returned parent for side walls.
 location is in metres and scale is uniform. No Light or particle objects
 are created; the amber-glass material supplies the visible glow.
 """
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    root.location = location
    root.scale = (scale,) * 3

    def box(label, position, size, material):
        bpy.ops.mesh.primitive_cube_add(size=1)
        obj = bpy.context.object
        obj.name = label
        obj.parent = root
        obj.location = position
        obj.scale = size
        obj.data.materials.append(material)
        return obj
    gold = palette['Gold']
    iron = palette['Iron']
    box('Wall mounting plate', (0, 0.033, 0.025), (0.055, 0.018, 0.12), iron)
    box('Lantern bracket', (0, 0.008, 0.065), (0.018, 0.085, 0.018), gold)
    box('Warm amber glass', (0, -0.035, 0), (0.062, 0.047, 0.085), palette['Amber Glass'])
    for x in [-0.039, 0.039]:
        for y in [-0.065, -0.005]:
            box('Lantern brass frame', (x, y, 0), (0.009, 0.009, 0.105), gold)
    for z in [-0.054, 0.054]:
        box('Lantern rim', (0, -0.035, z), (0.09, 0.074, 0.014), gold)
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.065, radius2=0.012, depth=0.045)
    cap = bpy.context.object
    cap.name = 'Lantern peaked cap'
    cap.parent = root
    cap.location = (0, -0.035, 0.083)
    cap.rotation_euler.z = 0.785398
    cap.data.materials.append(gold)
    return root
