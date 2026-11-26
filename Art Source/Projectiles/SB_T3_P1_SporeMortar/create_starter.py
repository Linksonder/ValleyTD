import bpy, math, os
from mathutils import Vector
ROOT=os.path.dirname(os.path.abspath(__file__))
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
scene.frame_start=1;scene.frame_end=72;scene.render.fps=24
scene.unit_settings.system='METRIC'
def collection(name):
    c=bpy.data.collections.new(name);scene.collection.children.link(c);return c
projectile=collection('01 PROJECTILE • edit these meshes')
impact=collection('02 IMPACT • starter shapes')
studio=collection('03 PREVIEW • camera lights ground')
reference=collection('04 REFERENCE • concept image')
def move(o,c):
    for old in list(o.users_collection):old.objects.unlink(o)
    c.objects.link(o)
def material(name,color,emission=0,alpha=1):
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,alpha);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1)
    p.inputs['Roughness'].default_value=.8;p.inputs['Emission Color'].default_value=(*color,1);p.inputs['Emission Strength'].default_value=emission
    if alpha<1:
        out=m.node_tree.nodes.get('Material Output');tr=m.node_tree.nodes.new('ShaderNodeBsdfTransparent');mix=m.node_tree.nodes.new('ShaderNodeMixShader');mix.inputs[0].default_value=alpha
        m.node_tree.links.new(tr.outputs[0],mix.inputs[1]);m.node_tree.links.new(p.outputs[0],mix.inputs[2]);m.node_tree.links.new(mix.outputs[0],out.inputs['Surface'])
        m.surface_render_method='DITHERED'
    return m
lime=material('01 Projectile • lime yellow',(.68,.82,.008),.18)
light=material('02 Projectile • bright facets',(.92,1,.03),.22)
shade=material('03 Projectile • olive facets',(.32,.45,.005),.08)
dust=material('04 Impact • translucent lime',(.58,.69,.008),.08,.26)
groundmat=material('05 Preview • charcoal',(.035,.04,.048))
root=bpy.data.objects.new('PROJECTILE • flight control',None);projectile.objects.link(root);root.empty_display_type='PLAIN_AXES';root.empty_display_size=.4
root['Help']='Move/scale the mesh in Edit Mode to change its shape without changing the flight keys.'
def ico(name,location,radius,mat,c,parent=None,sub=1):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=radius,location=location)
    o=bpy.context.object;o.name=name;move(o,c);o.data.materials.append(mat)
    if parent:o.parent=parent
    return o
core=ico('01 Core • select and Tab to reshape',(0,0,0),.23,lime,projectile,root,2)
for m in (light,shade):core.data.materials.append(m)
for p in core.data.polygons:p.material_index=1 if p.index%9==0 else 2 if p.index%7==0 else 0
ico('02 Side bud',(-.15,.08,.1),.12,lime,projectile,root)
ico('03 Small bud',(.12,.06,-.065),.09,light,projectile,root)
def key(o,f,location=None,scale=None):
    if location is not None:o.location=location;o.keyframe_insert(data_path='location',frame=f)
    if scale is not None:o.scale=(scale,)*3 if isinstance(scale,(float,int)) else scale;o.keyframe_insert(data_path='scale',frame=f)
for f,loc in [(1,(-2.4,0,.6)),(7,(-1.8,0,1.25)),(13,(-1.2,0,1.5)),(19,(-.6,0,1.1)),(25,(0,0,.23))]:key(root,f,loc)
key(root,1,scale=1);key(root,24,scale=1);key(root,25,scale=0)
# Just five editable puffs: a starting point for the user's next modelling pass.
for i in range(5):
    a=i*math.tau/5
    target=Vector((math.cos(a)*.34,math.sin(a)*.34,.15))
    o=ico('Puff %02d • editable placeholder'%(i+1),(0,0,.12),.19+(i%2)*.05,dust,impact,sub=2)
    key(o,1,scale=0);key(o,24,scale=0)
    key(o,29,target,.9)
    key(o,35,target*1.3+Vector((0,0,-.06)),.65)
    key(o,42,target*1.45+Vector((0,0,-.1)),0)
bpy.ops.mesh.primitive_plane_add(size=200);o=bpy.context.object;o.name='Preview ground • not part of asset';move(o,studio);o.data.materials.append(groundmat)
bpy.ops.object.camera_add(location=(-1.2,-6,3));camera=bpy.context.object;move(camera,studio);camera.name='Preview Camera'
camera.rotation_euler=(Vector((-1.05,0,.7))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=4.5;scene.camera=camera
for location,power,size in [((-2,-3,5),500,4),((1,2,3),400,3)]:
    bpy.ops.object.light_add(type='AREA',location=location);o=bpy.context.object;move(o,studio);o.name='Preview softbox';o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
img=bpy.data.images.load(os.path.join(ROOT,'SB_T3_P1_SporeMortar_Reference.png'));img.pack()
ref=bpy.data.objects.new('Reference • packed concept image',None);reference.objects.link(ref);ref.empty_display_type='IMAGE';ref.data=img;ref.empty_display_size=3;ref.location=(3,0,1.5);ref.rotation_euler=(math.pi/2,0,0);ref.hide_render=True
reference.hide_viewport=True
for f,label in [(1,'LAUNCH'),(13,'ARC PEAK'),(25,'IMPACT'),(29,'PUFF • edit next'),(42,'SETTLED'),(72,'LOOP')]:scene.timeline_markers.new(label,frame=f)
readme=bpy.data.texts.new('START HERE • building together')
readme.write('SPORE MORTAR — STARTER, not final art\n\n1. Projectile parts live in collection 01. Select Core and press Tab for Edit Mode. Try S to scale, or G to move selected vertices. Tab returns to Object Mode.\n2. Colours: Material Properties > 01 Projectile lime yellow > Base Color. Other slots colour individual facets.\n3. Space plays a simple 3-second arc and impact preview. Frame 13 is the arc peak. Frame 29 shows the impact placeholders.\n4. Collection 02 contains only five translucent starter puffs, ready for us to improve together. Their scale is animated; reshape their geometry in Edit Mode.\n5. Collection 03 is presentation only. Collection 04 has the packed reference image; toggle its viewport visibility to see it.\n6. No trail and no game integration. This file is your editable starting point.\n\nNEXT STEP TOGETHER: shape the projectile core, then adjust its side buds.\n')
scene.render.engine='CYCLES';scene.cycles.samples=24
scene.render.resolution_x=1000;scene.render.resolution_y=650;scene.render.resolution_percentage=100
scene.world.color=(.04,.04,.04);scene.view_settings.view_transform='AgX'
scene.frame_set(13)
bpy.ops.object.select_all(action='DESELECT');core.select_set(True);bpy.context.view_layer.objects.active=core
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            s=area.spaces.active;s.region_3d.view_perspective='CAMERA';s.overlay.show_overlays=True;s.shading.type='MATERIAL';s.clip_end=300
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT,'SB_T3_P1_SporeMortar_Starter.blend'))
scene.render.filepath=os.path.join(ROOT,'SB_T3_P1_SporeMortar_Starter_preview.png');bpy.ops.render.render(write_still=True)
