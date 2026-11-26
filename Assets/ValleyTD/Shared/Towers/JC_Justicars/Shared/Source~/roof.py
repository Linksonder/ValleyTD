"""The blue tiled gable roof needed by the Sanctuary chapel."""
import math
import bpy


def _box(name, position, size, material, tilt=0):
    """Create one bevelled roof tile or ridge cap; dimensions are metres."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.rotation_euler.y = tilt
    obj.data.materials.append(material)
    modifier = obj.modifiers.new('Tile edge', 'BEVEL')
    modifier.width = .003
    modifier.segments = 1
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    return obj


def create_gabled_roof(name, palette, center_y=.2, eave_z=1.52, ridge_z=1.94, half_width=.46, columns=6, rows=4):
    """Return a parent with two blue slopes, regular tiles and a gold ridge.

    Tiles stay .18 × .145m; row/column counts control the actual roof size.
    The chapel and its small entrance canopy use this same function. Only the roof is shared; the tower generator owns the building.
    """
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    depth = columns*.153+.025
    rise = ridge_z-eave_z
    pitch = math.atan2(rise, half_width)
    length = math.hypot(half_width, rise)
    for side in (-1, 1):
        backing = _box(name+' blue roof backing',
                       (side*half_width/2,center_y,(eave_z+ridge_z)/2),
                       (length+.035,depth,.022),palette['Royal Blue'],side*pitch)
        backing.parent = root
        for row in range(rows):
            distance = .075+row*(length-.15)/max(1,rows-1)
            for column in range(columns):
                position = (side*(half_width-distance*math.cos(pitch)),
                            center_y+(column-(columns-1)/2)*.153,
                            eave_z+distance*math.sin(pitch)+.017+row*.003)
                tile = _box(f'{name} tile {side} {row} {column}', position,
                            (.18,.145,.035), palette['Royal Blue'], side*pitch)
                tile.parent = root
    ridge = _box(name+' gold ridge', (0,center_y,ridge_z+.037),
                 (.04,depth+.025,.035), palette['Gold'])
    ridge.parent = root
    return root
