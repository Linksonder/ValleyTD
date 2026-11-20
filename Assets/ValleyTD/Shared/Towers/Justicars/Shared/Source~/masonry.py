"""Fixed-size Justicar stones, not reusable complete tower bodies.

All dimensions are Blender metres. A tower changes its stone count and course
count to change shape; stones are never stretched with the finished building.
"""
import math
import bpy

STONE_WIDTH = .24
STONE_HEIGHT = .13
STONE_DEPTH = .16
JOINT = .01
BEVEL = .006


def ring_radius(stone_count):
    """Return centre-line radius that fits standard stones plus standard joints."""
    return stone_count * (STONE_WIDTH + JOINT) / math.tau


def create_stone(name, material, radius, angle, z):
    """Create one standard curved ashlar block and return its mesh object.

    Width is centre-line arc length, height/depth remain the shared constants.
    radius changes only curvature to fit a ring, not the block's standard size.
    angle is radians around Z; z is the block centre in metres. A small applied
    bevel catches light and survives the material-batched FBX export.
    """
    half_arc = STONE_WIDTH / (2 * radius)
    vertices = []
    for height in (z - STONE_HEIGHT / 2, z + STONE_HEIGHT / 2):
        for r in (radius - STONE_DEPTH / 2, radius + STONE_DEPTH / 2):
            for side in (-1, 1):
                a = angle + side * half_arc
                vertices.append((r * math.cos(a), r * math.sin(a), height))
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1),
             (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(material)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bevel = obj.modifiers.new('Standard stone edge', 'BEVEL')
    bevel.width = BEVEL
    bevel.segments = 1
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    obj['stone_width_m'] = STONE_WIDTH
    obj['stone_height_m'] = STONE_HEIGHT
    obj['stone_depth_m'] = STONE_DEPTH
    obj.select_set(False)
    return obj


def create_stone_course(name, palette, stone_count, z, stagger=False, every=1):
    """Return a course of standard stones, optionally staggered or castellated.

    stone_count determines the circle radius; z is the centre of this course.
    stagger offsets by half a stone. every=2 leaves alternating gaps for the
    battlements while keeping the remaining stones at their normal dimensions.
    """
    radius = ring_radius(stone_count)
    offset = math.pi / stone_count if stagger else 0
    colors = ('Limestone', 'Limestone Edge', 'Limestone', 'Limestone Shade')
    result = []
    for index in range(0, stone_count, every):
        material = palette[colors[index % len(colors)]]
        result.append(create_stone(f'{name} {index:02}', material, radius,
                                   index * math.tau / stone_count + offset, z))
    return result


def create_straight_stone(name, material, location, angle=0):
    """Create a straight standard block for rectangular walls and piers.

    Uses the same .24m width, .13m height, .16m depth and bevel as curved
    masonry. angle is its Z rotation in radians. Dimensions are baked into
    the mesh; the resulting object's scale is one on every axis.
    """
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = (STONE_WIDTH, STONE_DEPTH, STONE_HEIGHT)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.rotation_euler.z = angle
    obj.data.materials.append(material)
    bevel = obj.modifiers.new('Standard stone edge', 'BEVEL')
    bevel.width = BEVEL
    bevel.segments = 1
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    obj['stone_width_m'] = STONE_WIDTH
    obj['stone_height_m'] = STONE_HEIGHT
    obj['stone_depth_m'] = STONE_DEPTH
    return obj
