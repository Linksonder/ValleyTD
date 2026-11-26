"""Reusable Justicar sunlight crystal, hovering halo and altar plinth."""
import bpy, math
from emblem import create_star

def create_halo(name, palette, radius, z, thickness=0.012):
    """Return a horizontal sunlight ring around the Z axis.

 radius, z and tube thickness are in metres. Forty-eight major segments
 keep the silhouette smooth; four tube sides keep the ring inexpensive.
 """
    bpy.ops.mesh.primitive_torus_add(major_radius=radius, minor_radius=thickness, major_segments=48, minor_segments=4, location=(0, 0, z))
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(palette['Sun Crystal'])
    return obj

def create_sun_crystal(name, palette, base=1.14, height=0.79, radius=0.16):
    """Return a parent with the six-sided sunlight crystal.

 base is the lower tip height, height is tip-to-tip and radius controls the
 widest middle section, all in metres. Facets use two shared glow materials.
 """
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    vertices = [(0, 0, base)]
    for fraction, r in [(0.31, radius), (0.65, radius * 1.12)]:
        for i in range(6):
            angle = math.tau * i / 6
            vertices.append((r * math.cos(angle), r * math.sin(angle), base + fraction * height))
    vertices.append((0, 0, base + height))
    faces = []
    for i in range(6):
        next_side = (i + 1) % 6
        faces.extend([(0, 1 + next_side, 1 + i), (1 + i, 1 + next_side, 7 + next_side, 7 + i), (7 + i, 7 + next_side, 13)])
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new('Faceted sunlight crystal', mesh)
    bpy.context.collection.objects.link(obj)
    obj.parent = root
    mesh.materials.append(palette['Sun Crystal'])
    mesh.materials.append(palette['Sun Crystal Highlight'])
    for polygon in mesh.polygons:
        polygon.material_index = 1 if polygon.index % 6 in [0, 1, 4] else 0
    return root

def create_altar(palette, z=1.045, radius=.235):
    """Build the small three-layer socket and glowing lip on the tower deck.

 z is the bottom socket centre in metres; the shared deck is at about 1.025m.
 """
    radius_scale = radius / .235
    for label, part_radius, depth, zz, material in [('Blue altar socket', 0.235, 0.045, z, palette['Royal Blue']), ('Gold altar pedestal', 0.21, 0.045, z + 0.04, palette['Gold']), ('Sunlight altar bowl', 0.18, 0.025, z + 0.075, palette['Sun Crystal'])]:
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=part_radius * radius_scale, depth=depth, location=(0, 0, zz))
        obj = bpy.context.object
        obj.name = label
        obj.data.materials.append(material)
    create_halo('Altar gold lip', palette, .19 * radius_scale, z + .095, .014)

def create_beacon(palette, deck_z=1.025, crystal_height=.79):
    """Assemble the Beacon crown at its actual deck height and return its crystal.

    deck_z is the existing masonry deck height in metres. crystal_height is
    tip-to-tip; orbit/star offsets are derived from that height. This keeps
    the crystal assembly seated when the tower body is made lower or wider.
    """
    create_altar(palette, z=deck_z + .02, radius=.32)
    crystal_base = deck_z + .115
    root = create_sun_crystal('Sunspire crystal assembly', palette,
                              base=crystal_base, height=crystal_height)
    for name, radius, fraction, thickness in [
        ('Lower orbit', .34, .27, .009),
        ('Upper orbit', .40, .81, .012),
        ('Crown orbit', .105, 1.10, .008),
    ]:
        create_halo(name, palette, radius,
                    crystal_base + fraction * crystal_height, thickness)
    create_star('Crown guiding star', palette['Sun Crystal'],
                palette['Sun Crystal Highlight'],
                location=(0, 0, crystal_base + 1.20 * crystal_height), radius=.095)
    for index, (x, y, fraction) in enumerate([
        (-.30, 0, .55), (.31, 0, 1.04), (-.11, .08, 1.21), (.25, -.06, .08),
    ]):
        create_star('Sun mote ' + str(index), palette['Sun Crystal'],
                    palette['Sun Crystal Highlight'],
                    location=(x, y, crystal_base + fraction * crystal_height), radius=.022)
    return root
