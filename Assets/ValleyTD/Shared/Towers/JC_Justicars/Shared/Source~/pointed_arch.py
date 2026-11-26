"""Pointed door/window panels, used twice on Sanctuary of Grace.

This creates the shaped framing stones, not an entire chapel. Coordinates
are metres, Z-up; the panel faces -Y. Standard wall bricks remain unchanged.
"""
import bpy


def _profile(width, height):
    """Return seven points for the straight jambs and faceted pointed arch."""
    return [(-width/2, 0), (width/2, 0), (width/2, height*.58),
            (width*.34, height*.83), (0, height),
            (-width*.34, height*.83), (-width/2, height*.58)]


def create_pointed_arch(name, palette, location, width, height, fill_material):
    """Return a parent containing inset fill and seven shaped frame segments.

    width/height describe the opening; .065m framing is added outside it.
    fill_material is supplied by the caller (oak door or emissive glass).
    This function creates no lights, scene reset or file output.
    """
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    root.location = location
    inside = _profile(width, height)
    outside = _profile(width+.13, height+.09)
    mesh = bpy.data.meshes.new(name+' inset')
    mesh.from_pydata([(x, -.008, z) for x,z in inside], [], [tuple(range(7))])
    mesh.update()
    panel = bpy.data.objects.new(name+' inset', mesh)
    bpy.context.collection.objects.link(panel)
    panel.parent = root
    mesh.materials.append(fill_material)
    for index in range(7):
        other = (index+1)%7
        vertices = []
        for depth in (-.048, .045):
            for x,z in (inside[index], inside[other], outside[other], outside[index]):
                vertices.append((x, depth, z))
        faces = [(0,1,2,3),(4,7,6,5),(0,4,5,1),
                 (1,5,6,2),(2,6,7,3),(3,7,4,0)]
        mesh = bpy.data.meshes.new(name+f' frame {index}')
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        obj = bpy.data.objects.new(name+f' shaped stone {index}', mesh)
        bpy.context.collection.objects.link(obj)
        obj.parent = root
        mesh.materials.append(palette['Limestone Edge'])
        bpy.context.view_layer.objects.active = obj
        modifier = obj.modifiers.new('Cut stone edge', 'BEVEL')
        modifier.width = .005
        modifier.segments = 1
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    return root
