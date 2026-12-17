import bpy
from mathutils import Vector
from math import radians

# Replaces earlier goblin collections without deleting unrelated scene objects.
if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT')
collection_name = 'Scraplings Goblin - Blocky'
generated_collections = [
    c for c in bpy.data.collections
    if c.name == collection_name or (
        c.name.startswith(collection_name + '.') and c.name[len(collection_name) + 1:].isdigit())
]
for old_collection in generated_collections:
    for obj in list(old_collection.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.collections.remove(old_collection)
collection = bpy.data.collections.new(collection_name)
bpy.context.scene.collection.children.link(collection)
def move_to_collection(obj):
    for c in list(obj.users_collection): c.objects.unlink(obj)
    collection.objects.link(obj)

def mat(name, color):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    return m
skin = mat('Goblin green', (.55,.72,.08))
ear = mat('Inner ear', (.42,.24,.10))
dark = mat('Leather', (.13,.075,.035))
cloth = mat('Rust orange', (.75,.15,.035))
metal = mat('Scrap iron', (.24,.27,.29))
eye = mat('Amber eyes', (1,.65,.08))
tooth = mat('Ivory', (.85,.79,.57))
goggle = mat('Goggle rims', (.20,.15,.12))
goggle_lens = mat('Goggle lenses', (.55,.40,.25))
parts = []
def finish(obj,name,material,bone):
    obj.name = name
    move_to_collection(obj)
    obj.data.materials.append(material)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    parts.append((obj,bone))
    return obj

def ico(name,loc,scale,material,bone,sub=1):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=1,location=loc)
    obj=bpy.context.object; obj.scale=scale
    return finish(obj,name,material,bone)

def box(name,loc,scale,material,bone):
    bpy.ops.mesh.primitive_cube_add(size=2,location=loc)
    obj=bpy.context.object; obj.scale=scale
    return finish(obj,name,material,bone)

def ring(name,loc,major_radius,minor_radius,material,bone):
    bpy.ops.mesh.primitive_torus_add(
        major_segments=10,minor_segments=6,
        major_radius=major_radius,minor_radius=minor_radius,location=loc)
    obj=bpy.context.object; obj.scale.z=1.1
    obj.rotation_euler.x=radians(60)
    return finish(obj,name,material,bone)

def segment(name,a,b,r1,r2,material,bone,vertices=5):
    a,b=Vector(a),Vector(b); d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=vertices,radius1=r1,radius2=r2,depth=d.length,location=(a+b)/2)
    obj=bpy.context.object; obj.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    return finish(obj,name,material,bone)

# Front is negative Y. Feet on Z=0. Arms in T-pose.
box('Pelvis',(0,0,.68),(.24,.16,.13),dark,'hips')
box('Torso',(0,0,1.02),(.25,.16,.23),cloth,'spine')
box('Belt',(0,0,.77),(.25,.17,.045),dark,'hips')
box('Belt buckle',(0,-.18,.77),(.06,.025,.05),goggle_lens,'hips')
box('Neck',(0,0,1.32),(.10,.10,.10),skin,'head')
ico('Head',(0,0,1.65),(.40,.31,.35),skin,'head')
ico('Jaw',(0,-.055,1.42),(.31,.25,.13),skin,'head')
segment('Nose',(0,-.28,1.61),(0,-.39,1.61),.10,.015,skin,'head',3)
box('Goggle strap',(0,.015,1.88),(.34,.035,.045),dark,'head')
for s,side in [(1,'L'),(-1,'R')]:
    ring('Goggle rim.'+side,(s*.16,-.22,1.88),.095,.035,goggle,'head')
    ring('Goggle lip.'+side,(s*.16,-.245,1.88),.078,.018,goggle_lens,'head')
    lens=ico('Goggle lens.'+side,(s*.16,-.22,1.88),(.075,.022,.075),goggle_lens,'head')
    lens.rotation_euler.x=radians(60)
bridge=box('Goggle bridge',(0,-.23,1.88),(.05,.035,.025),goggle,'head')
bridge.rotation_euler.x=radians(60)
ico('Bandana knot',(0,.16,1.86),(.13,.11,.11),cloth,'head')
segment('Bandana tail.L',(0,.18,1.86),(.23,.46,1.77),.105,.01,cloth,'head',3)
segment('Bandana tail.R',(0,.18,1.86),(-.20,.44,1.81),.09,.01,cloth,'head',3)
box('Backpack',(0,.24,1.02),(.20,.12,.22),dark,'spine')
box('Pack flap',(0,.365,1.12),(.18,.025,.08),ear,'spine')
for s,side in [(1,'L'),(-1,'R')]:
    segment('Ear.'+side,(s*.31,.07,1.65),(s*.76,.30,1.84),.14,0,skin,'head',4)
    segment('Inner ear.'+side,(s*.37,.04,1.67),(s*.66,.23,1.79),.065,0,ear,'head',3)
    segment('Brow.'+side,(s*.025,-.30,1.79),(s*.24,-.19,1.88),.025,.035,skin,'head',4)
    ico('Eye.'+side,(s*.16,-.33,1.72),(.065,.025,.038),eye,'head')
    segment('Tusk.'+side,(s*.17,-.28,1.43),(s*.17,-.29,1.55),.035,0,tooth,'head',4)
    ico('Upper arm.'+side,(s*.47,0,1.22),(.17,.10,.10),skin,'upper_arm.'+side)
    ico('Forearm.'+side,(s*.85,0,1.22),(.17,.09,.09),skin,'forearm.'+side)
    ico('Hand.'+side,(s*1.12,-.015,1.22),(.10,.105,.10),skin,'hand.'+side)
    box('Thigh.'+side,(s*.18,0,.525),(.105,.11,.13),dark,'thigh.'+side)
    ico('Shin.'+side,(s*.20,0,.245),(.09,.09,.12),dark,'shin.'+side)
    box('Boot.'+side,(s*.21,-.07,.085),(.11,.16,.075),dark,'foot.'+side)

# Rigid bone parenting preserves the low-poly segmented style.
arm=bpy.data.armatures.new('Goblin skeleton')
rig=bpy.data.objects.new('Goblin Rig',arm); collection.objects.link(rig)
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active=rig
rig.show_in_front=True; arm.display_type='OCTAHEDRAL'
bpy.ops.object.mode_set(mode='EDIT')
def bone(name,head,tail,parent=None):
    b=arm.edit_bones.new(name); b.head=head; b.tail=tail
    if parent: b.parent=arm.edit_bones[parent]
    return b
bone('hips',(0,0,.55),(0,0,.78))
bone('spine',(0,0,.78),(0,0,1.30),'hips')
bone('head',(0,0,1.30),(0,0,1.95),'spine')
for s,side in [(1,'L'),(-1,'R')]:
    bone('upper_arm.'+side,(s*.28,0,1.22),(s*.66,0,1.22),'spine')
    bone('forearm.'+side,(s*.66,0,1.22),(s*1.04,0,1.22),'upper_arm.'+side)
    bone('hand.'+side,(s*1.04,0,1.22),(s*1.23,0,1.22),'forearm.'+side)
    bone('thigh.'+side,(s*.17,0,.68),(s*.19,0,.37),'hips')
    bone('shin.'+side,(s*.19,0,.37),(s*.21,0,.12),'thigh.'+side)
    bone('foot.'+side,(s*.21,0,.12),(s*.21,-.20,.10),'shin.'+side)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.update()
for obj,b in parts:
    world=obj.matrix_world.copy()
    obj.parent=rig; obj.parent_type='BONE'; obj.parent_bone=b
    bpy.context.view_layer.update(); obj.matrix_world=world
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active=rig
# Show material colors and frame the generated goblin.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active; space.shading.color_type='MATERIAL'
            space.region_3d.view_location=(0,0,1.05); space.region_3d.view_distance=4.5
print('Goblin ready. Select Goblin Rig and use Pose Mode to animate.')

def aim_bone(name,direction,frame):
    pose_bone=rig.pose.bones[name]
    pose_bone.rotation_mode='QUATERNION'
    pose_bone.rotation_quaternion.identity()
    bpy.context.view_layer.update()

    direction=Vector(direction).normalized()
    local_direction=(pose_bone.matrix.to_3x3().inverted() @ direction).normalized()
    pose_bone.rotation_quaternion=Vector((0,1,0)).rotation_difference(local_direction)
    pose_bone.keyframe_insert(data_path='rotation_quaternion',frame=frame)
    bpy.context.view_layer.update()

def new_animation(name):
    rig.animation_data_create()
    action=bpy.data.actions.new(name)
    rig.animation_data.action=action

    for pose_bone in rig.pose.bones:
        pose_bone.matrix_basis.identity()

    bpy.context.view_layer.update()
    return action

def idle():
    action=new_animation('Idle')

    for frame,sway in [(1,0),(30,.04),(60,0)]:
        for side,sign in [('L',1),('R',-1)]:
            aim_bone(f'upper_arm.{side}',(sign*.20,-.05,-1),frame)
            aim_bone(f'forearm.{side}',(sign*.10,-.15,-1),frame)

        aim_bone('head',(sway,0,1),frame)

    action.use_fake_user=True
    return action

def hold_turret():
    action=new_animation('Hold Turret')

    for frame,sway in [(1,0),(30,.03),(60,0)]:
        for side,sign in [('L',1),('R',-1)]:
            aim_bone(f'upper_arm.{side}',(sign*.25,-.8,-.35),frame)
            aim_bone(f'forearm.{side}',(-sign*.15,-1,.2+sway),frame)

        aim_bone('head',(0,-.08,1),frame)

    action.use_fake_user=True
    return action

idle_action=idle()
hold_action=hold_turret()
rig.animation_data.action=hold_action

bpy.context.scene.render.fps=30
bpy.context.scene.frame_start=1
bpy.context.scene.frame_end=60
bpy.context.scene.frame_set(1)

if bpy.context.window and bpy.context.screen and not bpy.context.screen.is_animation_playing:
    bpy.ops.screen.animation_play()
