"""Author the angular world crystal using the existing Blender export workflow."""
from pathlib import Path
import math
import random
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[7]
OUT = Path(__file__).resolve().parent
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)

materials = []
for name, color in [('Amethyst', (.31, .035, .64)), ('Violet', (.48, .07, .83)),
                    ('Lilac facet', (.69, .25, .95)), ('Deep fracture', (.13, .012, .29))]:
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = .58
    shader.inputs['Emission Color'].default_value = (*color, 1)
    shader.inputs['Emission Strength'].default_value = .12
    materials.append(mat)

def crystal(name, location, scale, tilt, seed):
    rng = random.Random(seed)
    sides = 7
    # Uneven cross sections and offset tips create chipped, rocky facets.
    verts = [(.15, -.08, -1.65)]
    for z, radius, twist in [(-.80, .54, .08), (.10, .88, 0), (.83, .67, .14)]:
        for i in range(sides):
            angle = i * math.tau / sides + twist
            r = radius * rng.uniform(.82, 1.15)
            verts.append((math.cos(angle)*r, math.sin(angle)*r, z+rng.uniform(-.13, .13)))
    verts.append((-.23, .10, 1.95))
    faces = []
    for i in range(sides):
        j = (i+1) % sides
        faces.append((0, 1+j, 1+i))
        for ring in range(2):
            a, b = 1+ring*sides+i, 1+ring*sides+j
            c, d = b+sides, a+sides
            if (i+ring) % 3 == 0:
                faces.extend([(a, b, d), (b, c, d)])
            else:
                faces.append((a, b, c, d))
        faces.append((1+2*sides+i, 1+2*sides+j, len(verts)-1))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.scale = (scale, scale, scale)
    obj.rotation_euler = tuple(math.radians(v) for v in tilt)
    for mat in materials:
        mesh.materials.append(mat)
    for face in mesh.polygons:
        face.use_smooth = False
        face.material_index = rng.choices([0, 1, 2, 3], [5, 4, 2, 1])[0]
    return obj

crystal('WorldCrystal', (0, 0, 0), 1, (5, -8, 0), 17)
crystal('Satellite_Tall', (-1.35, .05, .95), .29, (-12, -20, -18), 29)
crystal('Satellite_Outer', (1.46, .22, .10), .23, (15, 22, 24), 43)
crystal('Satellite_Low', (-.92, -.48, -1.15), .18, (8, -28, 12), 61)

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 32
scene.render.resolution_x = 900
scene.render.resolution_y = 900
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.world.color = (.055, .045, .08)
scene.view_settings.view_transform = 'AgX'
bpy.ops.object.camera_add(location=(4, -10, 4))
camera = bpy.context.object
camera.rotation_euler = (Vector((0, 0, .1))-camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 5.7
scene.camera = camera
for location, power, size in [((1, -4, 6), 650, 4), ((-4, -2, 1), 300, 3), ((2, 3, 4), 850, 3)]:
    bpy.ops.object.light_add(type='AREA', location=location)
    lamp = bpy.context.object
    lamp.data.energy = power
    lamp.data.shape = 'DISK'
    lamp.data.size = size
    lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'WorldCrystal.blend'))
scene.render.filepath = str(ROOT/'Temp/WorldCrystal.png')
bpy.ops.render.render(write_still=True)
