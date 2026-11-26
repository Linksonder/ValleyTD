import bpy, math, random, os
from mathutils import Vector
random.seed(12)
ROOT = os.path.dirname(os.path.abspath(__file__))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 32
scene.render.resolution_x = 1000
scene.render.resolution_y = 700
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.world.color = (0.035, 0.035, 0.035)
scene.frame_start = 1
scene.frame_end = 72
scene.render.fps = 24
scene.view_settings.view_transform = 'AgX'

def mat(name, color, emission=0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (*color, 1)
    p.inputs['Roughness'].default_value = .78
    p.inputs['Emission Color'].default_value = (*color, 1)
    p.inputs['Emission Strength'].default_value = emission
    return m
pink = mat('Spore • luminous raspberry', (.8,.025,.38), .65)
light = mat('Spore • lit facets', (1,.13,.58), .85)
dark = mat('Spore • deep facets', (.36,.008,.18), .3)
smoke = mat('Burst • magenta spores', (.47,.018,.25), .12)
flash = mat('Impact • hot pink', (1,.12,.55), 2)
floor = mat('Stage • charcoal', (.023,.028,.04))

def ico(name, location, radius, material, sub=1):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=radius, location=location)
    o = bpy.context.object
    o.name = name
    o.data.materials.append(material)
    return o

def key(o, f, loc=None, scale=None):
    if loc is not None:
        o.location = loc
        o.keyframe_insert(data_path='location', frame=f)
    if scale is not None:
        o.scale = (scale,)*3 if isinstance(scale,(int,float)) else scale
        o.keyframe_insert(data_path='scale', frame=f)

projectile = ico('SporeBolt • 80 triangles', (-3,0,1), .19, pink, 2)
projectile.data.materials.append(light)
projectile.data.materials.append(dark)
for p in projectile.data.polygons:
    p.material_index = random.choices([0,1,2],[6,3,1])[0]
key(projectile,1,(-3,0,1),1)
key(projectile,23,(-.12,0,.3),1)
key(projectile,24,(0,0,.25),0)
projectile['purpose'] = 'Simple faceted projectile; local mesh radius 0.19m. Impact preview at frame 24.'
for i in range(7):
    o = ico('Flight mote %02d'%i, (0,0,0), .025 + i*.002, light)
    delay = (i+1)*.12
    key(o,1,(-3-delay,random.uniform(-.07,.07),1),.1)
    key(o,21,(-.35-delay,random.uniform(-.07,.07),.35+delay*.2),1)
    key(o,25,scale=0)

for i in range(12):
    a = i*math.tau/12
    r = random.uniform(.15,.7)
    target = Vector((math.cos(a)*r, math.sin(a)*r, random.uniform(.2,.65)))
    o = ico('Burst cloud %02d'%i,(0,0,.12),random.uniform(.22,.38),smoke if i%3 else pink,2)
    key(o,1,scale=0)
    key(o,24,scale=0)
    key(o,32,target,.9)
    key(o,42,target+Vector((0,0,.18)),1.25)
    key(o,57,target*1.35+Vector((0,0,.35)),.6)
    key(o,68,target*1.5+Vector((0,0,.5)),0)
for i in range(14):
    a=random.uniform(0,math.tau)
    d=random.uniform(.5,1.1)
    o=ico('Burst spark %02d'%i,(0,0,.12),random.uniform(.025,.055),light)
    key(o,1,scale=0)
    key(o,24,scale=0)
    key(o,28,scale=1)
    key(o,38,(math.cos(a)*d,math.sin(a)*d,random.uniform(.5,1.35)),1)
    key(o,55,(math.cos(a)*d*1.3,math.sin(a)*d*1.3,.1),0)
for i in range(9):
    a=i*math.tau/9
    bpy.ops.mesh.primitive_cone_add(vertices=5,radius1=.12,radius2=0,depth=.7,location=(0,0,.15))
    o=bpy.context.object
    o.name='Impact spike %02d'%i
    o.data.materials.append(flash)
    o.rotation_euler=Vector((math.cos(a),math.sin(a),.6)).to_track_quat('Z','Y').to_euler()
    key(o,1,scale=0)
    key(o,23,scale=0)
    key(o,26,(math.cos(a)*.22,math.sin(a)*.22,.23),1)
    key(o,32,scale=0)

bpy.ops.mesh.primitive_plane_add(size=200)
stage=bpy.context.object
stage.name='PREVIEW ONLY • ground'
stage.data.materials.append(floor)
bpy.ops.object.camera_add(location=(3,-6,3))
camera=bpy.context.object
camera.name='PREVIEW ONLY • camera'
camera.rotation_euler=(Vector((-.7,0,.5))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.type='ORTHO'
camera.data.ortho_scale=5
scene.camera=camera
for location,power,size in [((0,-3,5),700,5),((1,3,3),900,3)]:
    bpy.ops.object.light_add(type='AREA',location=location)
    o=bpy.context.object
    o.name='PREVIEW ONLY • softbox'
    o.data.energy=power
    o.data.shape='DISK'
    o.data.size=size
    o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
for f,label in [(1,'FLIGHT'),(24,'HIT'),(26,'FLASH'),(38,'SPORE BURST'),(68,'DISSIPATED')]:
    scene.timeline_markers.new(label,frame=f)
text=bpy.data.texts.new('READ ME • SporeBolt')
text.write('SporeBolt | Blender source only\n24 fps, frames 1–72. Flight 1–23, impact 24, cloud 32–57, gone by 68.\nProjectile is an 80-triangle flat-shaded icosphere. Pink spore burst follows concept reference.\nAnimation demonstrates a hit; collision and game integration come later.\nPREVIEW ONLY objects are presentation helpers. No external textures or add-ons.\n')
scene.frame_set(14)
bpy.ops.object.select_all(action='DESELECT')
projectile.select_set(True)
bpy.context.view_layer.objects.active=projectile
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_distance=5
            area.spaces.active.region_3d.view_location=Vector((-.7,0,.5))
            area.spaces.active.shading.type='MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT,'SB_T1_P1_SporeBolt.blend'))
for frame,name in [(14,'SB_T1_P1_SporeBolt_flight.png'),(38,'SB_T1_P1_SporeBolt_impact.png')]:
    scene.frame_set(frame)
    scene.render.filepath=os.path.join(ROOT,name)
    bpy.ops.render.render(write_still=True)
print('COMPLETE: SporeBolt.blend, flight and impact previews')
