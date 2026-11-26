"""Build the editable Fang Ballista Blender source and its review render.

Run: blender --background --python Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T2_FangBallista/Source~/generate.py
The Unity model and prefab are deliberately left for the approval step.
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


def export_runtime_models():
    """Keep the stock and limbs separate from the fixed deck and the fired bolt."""
    meshes = [piece for piece in bpy.context.scene.objects if piece.type == 'MESH']
    moving = ('Ballista pivot', 'Main stock', 'Curved bow limb', 'Ballista fang')
    replaced = ('Loaded bolt', 'Bolt metal point', 'Bolt feather', 'Bow string')
    bow = [piece for piece in meshes if piece.name.startswith(moving)]
    base = [piece for piece in meshes if not piece.name.startswith(moving + replaced)]
    if not base or not bow:
        raise RuntimeError('Open the editable FangBallista.blend before exporting the runtime models.')
    models = SOURCE.parent / 'Models'
    models.mkdir(exist_ok=True)
    export_by_material(models / 'WF_T2_FangBallista_Base.fbx', base)
    export_by_material(models / 'WF_T2_FangBallista_Bow.fbx', bow, Vector((0, .08, 1.90)) * .62)


if '--export-runtime' in sys.argv:
    export_runtime_models()
    sys.exit(0)


random.seed(12)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)

PALETTE = {
    'Stone': (.43, .42, .39, 1), 'StoneLight': (.66, .63, .56, 1),
    'StoneDark': (.30, .30, .29, 1), 'Wood': (.42, .20, .075, 1),
    'WoodLight': (.66, .36, .12, 1), 'Endgrain': (.76, .47, .20, 1),
    'Rope': (.77, .55, .24, 1), 'RedCloth': (.55, .095, .045, 1),
    'Bone': (.94, .79, .53, 1), 'Metal': (.25, .27, .26, 1),
}
M = {}
for name, color in PALETTE.items():
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    shader = mat.node_tree.nodes['Principled BSDF']
    shader.inputs['Base Color'].default_value = color
    shader.inputs['Roughness'].default_value = .78
    M[name] = mat


def cube(name, location, scale, material, rotation=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.rotation_euler[2] = rotation
    obj.data.materials.append(M[material])
    return obj


def cylinder(name, location, radius, depth, material, vertices=12, top=None):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius,
                                    radius2=radius if top is None else top,
                                    depth=depth, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(M[material])
    return obj


def horn(name, points, radius=.11):
    """Tapered low-poly ivory curve; reused around the upper ballista deck."""
    vertices, faces = [], []
    for index, point in enumerate(points):
        tangent = Vector(points[min(index + 1, len(points) - 1)]) - Vector(points[max(0, index - 1)])
        orientation = tangent.to_track_quat('Z', 'Y')
        ring_radius = radius * max(.025, 1 - index / (len(points) - 1))
        for side in range(7):
            angle = side * math.tau / 7
            vertices.append(Vector(point) + orientation @ Vector((math.cos(angle) * ring_radius,
                                                                  math.sin(angle) * ring_radius, 0)))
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


def stone_base():
    """Low stone footing and timber wall; the deck is reached by a ladder."""
    cylinder('Low stone foundation', (0, 0, .18), .98, .33, 'StoneDark', 12, .89)
    for row, (height, radius, count) in enumerate(((.43, .84, 12), (.78, .76, 12), (1.11, .69, 12))):
        for index in range(count):
            middle = (index + (row % 2) * .5) * math.tau / count
            span = math.tau / count * .96
            angles = (middle - span / 2, middle + span / 2)
            verts = [(r * math.cos(a), r * math.sin(a), z)
                     for z in (height - .155, height + .155)
                     for r in (radius - .22, radius + .015)
                     for a in angles]
            faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1),
                     (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
            mesh = bpy.data.meshes.new('Stone wedge')
            mesh.from_pydata(verts, [], faces)
            mesh.update()
            is_stone = row == 0
            obj = bpy.data.objects.new('Stone block' if is_stone else 'Timber wall plank', mesh)
            bpy.context.collection.objects.link(obj)
            obj.data.materials.append(M[('StoneLight' if index % 5 == 0 else 'Stone')
                                         if is_stone else ('WoodLight' if index % 4 == 0 else 'Wood')])
    cylinder('Timber upper lip', (0, 0, 1.34), .78, .14, 'WoodLight', 12)
    # Vertical posts and horizontal rings tie the timber shell together.
    for index in range(10):
        angle = (index + .5) * math.tau / 10
        x, y = math.cos(angle) * .78, math.sin(angle) * .78
        beam('Heavy wall post', (x, y, .53), (x * .87, y * .87, 1.34),
             .057, M['WoodLight'], 7)
    cylinder('Lower timber binding', (0, 0, .63), .81, .055, 'WoodLight', 12)
    cylinder('Upper timber binding', (0, 0, 1.27), .71, .055, 'WoodLight', 12)
    ladder('Front access', -1.16, -.73, .10, 1.51, .47, 7, M['Wood'], M['Endgrain'])


def timber_deck():
    """Timber fighting platform with open front, horns, lashings and banner."""
    cylinder('Deck understructure', (0, 0, 1.42), .78, .12, 'Wood', 12)
    for row in range(-4, 5):
        y = row * .155
        length = 2 * math.sqrt(max(.01, .72 ** 2 - y ** 2))
        cube('Deck plank', (0, y, 1.51), (length, .145, .07), 'WoodLight')
    for index in range(9):
        angle = index * math.tau / 9
        x, y = .72 * math.cos(angle), .72 * math.sin(angle)
        if y < -.48 and abs(x) < .5:
            continue
        cylinder('Railing upright', (x, y, 1.71), .065, .42, 'Wood', 7)
        cylinder('Post cap', (x, y, 1.94), .083, .055, 'Endgrain', 7)
    for side in (-1, 1):
        lashed_beam('Front guard timber', (side * .30, -.67, 1.80),
                    (side * .76, -.25, 1.80), .057, M['Wood'], M['Rope'])
        horn('Outer ivory fang', [(side * .73, -.23, 1.78),
                                   (side * .88, -.28, 1.86),
                                   (side * .95, -.30, 2.11)], .12)
    beam('Front banner rail', (.27, -.79, 1.54), (.69, -.79, 1.54), .045, M['WoodLight'])
    hanging_pennant('Wildfang paw banner', .37, 1.52, .85, -.805,
                     M['RedCloth'], M['Bone'], center_x=.48)


def ballista():
    """Large horizontal crossbow with a clear forward bolt and paired wooden limbs."""
    cylinder('Ballista turntable', (0, .08, 1.64), .25, .20, 'Wood', 10)
    cylinder('Ballista pivot', (0, .08, 1.78), .16, .12, 'Endgrain', 10)
    lashed_beam('Main stock', (0, .40, 1.90), (0, -.66, 1.90), .09, M['Wood'], M['Rope'])
    for side in (-1, 1):
        lashed_beam('Curved bow limb inner', (side * .08, -.22, 1.91),
                    (side * .44, -.12, 1.94), .073, M['WoodLight'], M['Rope'])
        lashed_beam('Curved bow limb outer', (side * .44, -.12, 1.94),
                    (side * .79, .05, 2.00), .06, M['Wood'], M['Rope'])
        horn('Ballista fang', [(side * .77, .04, 1.99),
                              (side * .87, .00, 2.04),
                              (side * .91, -.08, 2.17)], .075)
        beam('Bow string', (side * .79, .05, 2.00), (0, -.36, 1.93), .012, M['Rope'], 6)
    beam('Loaded bolt', (0, .19, 2.00), (0, -.87, 2.00), .035, M['Bone'], 7)
    cylinder('Bolt metal point', (0, -.94, 2.00), .075, .19, 'Metal', 6, .005).rotation_euler[0] = math.pi / 2
    for side in (-1, 1):
        cube('Bolt feather', (side * .055, .15, 2.02), (.07, .20, .025), 'RedCloth', side * .28)


stone_base()
timber_deck()
ballista()

# Match the Scout Perch's in-game height while keeping this design broader.
for piece in bpy.context.scene.objects:
    if piece.type == 'MESH':
        piece.location *= .62
        piece.scale *= .62

# Save the editable geometry; lights and camera belong to the file for easy review.
world = bpy.context.scene.world
world.color = (.15, .15, .15)
bpy.ops.object.light_add(type='AREA', location=(3, -4, 6))
bpy.context.object.data.energy = 650
bpy.context.object.data.size = 4
bpy.ops.object.light_add(type='AREA', location=(-3, 2, 4))
bpy.context.object.data.energy = 350
bpy.context.object.data.size = 3
bpy.ops.object.camera_add(location=(1.86, -2.48, 1.86))
camera = bpy.context.object
camera.rotation_euler = (Vector((0, 0, .65)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 2.23
bpy.context.scene.camera = camera
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 48
scene.render.resolution_x = 900
scene.render.resolution_y = 900
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / 'WF_T2_FangBallista.blend'))
scene.render.filepath = str(SOURCE / 'WF_T2_FangBallista_preview.png')
bpy.ops.render.render(write_still=True)
models = SOURCE.parent / 'Models'
models.mkdir(exist_ok=True)
export_by_material(models / 'WF_T2_FangBallista.fbx')
export_runtime_models()
print('FANG_BALLISTA_OK')
