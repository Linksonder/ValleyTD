"""Small Wildfang timber pieces. Geometry helpers only; no scene or file side effects."""
import math
from mathutils import Vector


def beam(name, start, end, radius, material, sides=8):
    """Make a round wooden pole between two points."""
    import bpy
    a, b = Vector(start), Vector(end)
    direction = b - a
    bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=radius,
                                    radius2=radius, depth=direction.length,
                                    location=(a + b) / 2)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = direction.to_track_quat('Z', 'Y').to_euler()
    obj.data.materials.append(material)
    return obj


def lashed_beam(name, start, end, radius, wood, rope, wraps=(.12, .88)):
    """A pole with two small rope bands; useful for rails and ballista arms."""
    pole = beam(name, start, end, radius, wood)
    a, b = Vector(start), Vector(end)
    for fraction in wraps:
        center = a.lerp(b, fraction)
        direction = (b - a).normalized()
        beam(name + ' rope', center - direction * .025,
             center + direction * .025, radius * 1.18, rope, 10)
    return pole


def ladder(name, foot_y, top_y, foot_z, top_z, width, rungs, wood, rung_material):
    """Leaning two-rail ladder facing the negative Y side of a tower."""
    for side in (-1, 1):
        beam(name + ' rail', (side * width / 2, foot_y, foot_z),
             (side * width / 2, top_y, top_z), .055, wood, 7)
    for index in range(rungs):
        fraction = (index + .5) / rungs
        y = foot_y + (top_y - foot_y) * fraction
        z = foot_z + (top_z - foot_z) * fraction
        beam(name + ' rung', (-width / 2 - .025, y, z),
             (width / 2 + .025, y, z), .042, rung_material, 6)
