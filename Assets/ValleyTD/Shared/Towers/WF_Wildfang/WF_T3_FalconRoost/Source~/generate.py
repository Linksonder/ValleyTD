"""Generate the Wildfang Falcon Roost Blender model and preview, without an eagle.

Run with Blender 5.3 --background --python. The Unity prefab comes after review.
"""
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
sys.path.insert(0, str(SOURCE.parents[1] / 'Shared' / 'Source~'))
from flag import hanging_pennant
from timber import beam, lashed_beam, ladder
from export import export_by_material

random.seed(31)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)

COLORS = {
    'Wood': (.39, .19, .065, 1), 'WoodLight': (.63, .34, .11, 1),
    'Rope': (.75, .51, .20, 1), 'Gold': (.88, .55, .14, 1),
    'Stone': (.36, .38, .37, 1), 'Moss': (.32, .49, .08, 1),
    'Bone': (.93, .80, .56, 1), 'Red': (.55, .09, .045, 1),
}
M = {}
for name, color in COLORS.items():
    material = bpy.data.materials.new(name)
    material.diffuse_color = color
    material.use_nodes = True
    material.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = color
    material.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .78
    M[name] = material


def box(name, position, size, material, turn=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    obj.rotation_euler[2] = turn
    obj.data.materials.append(M[material])
    return obj


def cone(name, position, bottom, top, depth, material, sides=10):
    bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=bottom, radius2=top,
                                    depth=depth, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(M[material])
    return obj


def curved_horn(name, points, radius=.11):
    """Low-poly tapered ivory horn, independent of any one roost position."""
    vertices, faces = [], []
    for index, point in enumerate(points):
        tangent = Vector(points[min(index + 1, len(points) - 1)]) - Vector(points[max(0, index - 1)])
        orientation = tangent.to_track_quat('Z', 'Y')
        width = radius * max(.02, 1 - index / (len(points) - 1))
        for side in range(7):
            angle = side * math.tau / 7
            vertices.append(Vector(point) + orientation @ Vector((math.cos(angle) * width,
                                                                  math.sin(angle) * width, 0)))
    for index in range(len(points) - 1):
        for side in range(7):
            a = index * 7 + side
            b = index * 7 + (side + 1) % 7
            faces.append((a, b, b + 7, a + 7))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(M['Bone'])
    return obj


def supports():
    """Four splayed timber legs, binding hoops, cross braces, and rock footings."""
    for angle in (math.pi / 4, 3 * math.pi / 4, 5 * math.pi / 4, 7 * math.pi / 4):
        x, y = math.cos(angle), math.sin(angle)
        beam('Splayed support', (x * .69, y * .69, .10),
             (x * .53, y * .53, 1.86), .13, M['Wood'], 8)
        for z in (.22, .89, 1.54):
            r = .69 - z * .087
            cone('Gold support binding', (x * r, y * r, z), .17, .17, .085, 'Gold', 8)
        beam('Diagonal brace', (x * .64, y * .64, .88),
             (-y * .53, x * .53, 1.79), .065, M['WoodLight'], 7)
    cone('Lower circular timber ring', (0, 0, .95), .64, .64, .13, 'WoodLight', 12)
    cone('Upper circular timber ring', (0, 0, 1.76), .72, .72, .13, 'Wood', 12)
    for index in range(7):
        angle = index * math.tau / 7
        x, y = math.cos(angle) * .86, math.sin(angle) * .86
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1, location=(x, y, .13))
        rock = bpy.context.object
        rock.name = 'Footing rock'
        rock.scale = (.29, .26, .22)
        rock.data.materials.append(M['Stone'])
        if index % 2 == 0:
            box('Moss on rock', (x, y, .26), (.19, .16, .055), 'Moss', angle)
    ladder('Roost ladder', -1.03, -.58, .04, 1.94, .53, 8,
           M['Wood'], M['WoodLight'])


def nest():
    """Wide circular platform, woven twig nest, three eggs, and claw-shaped horns."""
    cone('Broad timber deck', (0, 0, 1.96), .93, .88, .18, 'Wood', 16)
    cone('Deck golden rim', (0, 0, 2.04), .95, .95, .055, 'Gold', 16)
    for index in range(16):
        angle = index * math.tau / 16
        x, y = math.cos(angle) * .89, math.sin(angle) * .89
        box('Rim timber segment', (x, y, 2.10), (.29, .12, .12), 'WoodLight', angle + math.pi / 2)
        if index % 2 == 0:
            box('Golden rim clasp', (x, y, 2.13), (.13, .14, .18), 'Gold', angle + math.pi / 2)
    # Irregular crossed twigs make the nest read as woven rather than as a solid bowl.
    cone('Nest dark hollow', (0, 0, 2.16), .63, .61, .10, 'Wood', 14)
    for index in range(36):
        angle = index * math.tau / 36
        radius = random.uniform(.45, .70)
        x, y = math.cos(angle) * radius, math.sin(angle) * radius
        crossing = angle + random.uniform(.35, .95)
        end = (x + math.cos(crossing) * .38, y + math.sin(crossing) * .38,
               2.23 + random.uniform(-.045, .06))
        beam('Woven nest twig', (x, y, 2.22), end,
             random.uniform(.025, .043), M['WoodLight' if index % 4 == 0 else 'Wood'], 5)
    for x, y, size in ((-.16, -.03, .16), (.12, -.13, .15), (.06, .16, .14)):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=1,
                                             location=(x, y, 2.31))
        egg = bpy.context.object
        egg.name = 'Ivory egg'
        egg.scale = (size * .78, size * .78, size * 1.22)
        egg.data.materials.append(M['Bone'])
    for angle in (.52, 2.10, 3.75, 5.35):
        x, y = math.cos(angle), math.sin(angle)
        curved_horn('Large rim fang', [(x * .82, y * .82, 2.12),
                                      (x * 1.04, y * 1.04, 2.31),
                                      (x * 1.10, y * 1.10, 2.61)], .12)
        lashed_beam('Horn mounting', (x * .74, y * .74, 2.08),
                    (x * .90, y * .90, 2.19), .07, M['Wood'], M['Rope'])


def banner_and_feathers():
    """Wildfang paw banner, red-and-ivory feathers, and rope ties."""
    beam('Banner pole', (.30, -.74, 1.43), (.77, -.74, 1.43), .043, M['WoodLight'])
    hanging_pennant('Roost paw banner', .42, 1.42, .62, -.755,
                     M['Red'], M['Bone'], center_x=.53)
    for side in (-1, 1):
        x = side * .79
        cone('Feather knot', (x, -.33, 1.96), .10, .10, .09, 'Gold', 9)
        for material, offset in (('Red', -.055), ('Bone', .055)):
            box('Hanging feather', (x + offset, -.36, 1.72),
                (.085, .025, .42), material, side * .14)


supports()
nest()
banner_and_feathers()

# Keep the roost taller than the scout, but sized for the same hex footprint.
for piece in bpy.context.scene.objects:
    if piece.type == 'MESH':
        piece.location *= .68
        piece.scale *= .68

# Review lighting and camera remain in the editable .blend file.
bpy.context.scene.world.color = (.12, .12, .12)
bpy.ops.object.light_add(type='AREA', location=(3, -4, 6))
bpy.context.object.data.energy = 650
bpy.context.object.data.size = 4
bpy.ops.object.light_add(type='AREA', location=(-3, 2, 4))
bpy.context.object.data.energy = 350
bpy.context.object.data.size = 3
bpy.ops.object.camera_add(location=(2.04, -2.72, 2.04))
camera = bpy.context.object
camera.rotation_euler = (Vector((0, 0, .884)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 2.41
bpy.context.scene.camera = camera
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 48
scene.render.resolution_x = 900
scene.render.resolution_y = 900
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / 'WF_T3_FalconRoost.blend'))
scene.render.filepath = str(SOURCE / 'WF_T3_FalconRoost_preview.png')
bpy.ops.render.render(write_still=True)
models = SOURCE.parent / 'Models'
models.mkdir(exist_ok=True)
export_by_material(models / 'WF_T3_FalconRoost.fbx')
print('FALCON_ROOST_OK')
