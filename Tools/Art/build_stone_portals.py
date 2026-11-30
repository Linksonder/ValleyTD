"""Run with Blender --background --python. Builds editable low-poly portal frames."""
import bpy, math, random
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/ValleyTD/Shared/Resources/Portals'
SOURCE = ROOT / 'Assets/ValleyTD/Shared/Portals/Source~'
PREVIEW = ROOT / 'Artifacts/Portals/stone_portals.png'
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
random.seed(14)

def material(name, color, emission=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    node = mat.node_tree.nodes.get('Principled BSDF')
    node.inputs['Base Color'].default_value = (*color, 1)
    node.inputs['Roughness'].default_value = .87
    node.inputs['Emission Color'].default_value = (*color, 1)
    node.inputs['Emission Strength'].default_value = emission
    return mat

stones = [material('Stone_%d' % i, c) for i, c in enumerate([
    (.58,.54,.42), (.67,.62,.49), (.73,.68,.54), (.63,.59,.47), (.79,.73,.59)])]
iron = material('Torch_dark_iron', (.10,.12,.12))
wood = material('Torch_wood', (.25,.13,.065))
fire = material('Flame_amber', (1,.22,.018), 3)
core = material('Flame_gold', (1,.7,.12), 5)
blue = material('Incoming_Rune_Blue', (.045,.43,1), 1.5)
orange = material('Outgoing_Rune_Orange', (1,.29,.025), 1.5)
accent = material('Portal_Accent', (1,1,1), 1.5)

def finish(obj, name, mat, parent, bevel=0):
    obj.name = name
    obj.data.materials.append(mat)
    obj.parent = parent
    if bevel:
        mod = obj.modifiers.new('Small chipped stone edges', 'BEVEL')
        mod.width = bevel; mod.segments = 1
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj

def cube(name, loc, scale, mat, parent, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.object; obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, name, mat, parent, bevel)

def cone(name, loc, r1, r2, depth, mat, parent, sides=7):
    bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=r1, radius2=r2, depth=depth, location=loc)
    return finish(bpy.context.object, name, mat, parent)

def portal(name, accent):
    root = bpy.data.objects.new(name, None); bpy.context.collection.objects.link(root)
    # Each arch stone is a separate, bevelled wedge. Front faces point toward -Y.
    count = 11
    for i in range(count):
        a = math.radians(-25 + i * 230/count + .8)
        b = math.radians(-25 + (i+1) * 230/count - .8)
        vertices=[]
        for y in [-.17,.17]:
            for angle, rx, rz in [(a,.65,.94),(b,.65,.94),(b,.98,1.25),(a,.98,1.25)]:
                vertices.append((math.cos(angle)*rx,y,1.04+math.sin(angle)*rz))
        mesh=bpy.data.meshes.new('Arch stone mesh')
        mesh.from_pydata(vertices, [], [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
        mesh.update();obj=bpy.data.objects.new('Arch stone',mesh);bpy.context.collection.objects.link(obj)
        finish(obj,'Arch_stone_%02d'%i,stones[i%len(stones)],root,.035)
        if i in [1,3,5,7,9]:
            mid=(a+b)/2
            rune=cube('Inset_coloured_rune',(.81*math.cos(mid),-.218,1.04+1.09*math.sin(mid)),(.065,.025,.11),accent,root,.008)
            rune.rotation_euler.y=mid-math.pi/2
    for sign in [-1,1]:
        cube('Arch_foot',(.84*sign,0,.25),(.44,.52,.5),stones[2],root,.06)
        cube('Arch_lower_block',(.88*sign,0,.62),(.36,.43,.38),stones[1],root,.035)
    return root

roots=[portal('StonePortal',accent)]
for root in roots:
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for obj in root.children_recursive: obj.select_set(True)
    bpy.context.view_layer.objects.active=root
    bpy.ops.export_scene.fbx(filepath=str(OUT/(root.name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,add_leaf_bones=False,path_mode='AUTO')

# The editable source contains one neutral portal. Coloured copies are preview-only.
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'StonePortal.blend'))
roots[0].hide_render=True
for obj in roots[0].children_recursive: obj.hide_render=True
roots=[portal('Incoming_preview',blue),portal('Outgoing_preview',orange)]
for root,x in zip(roots,[-2,2]):
    root.location.x=x
    # Preview-only energy fills the opening; runtime supplies the animated version.
    glow=material('Preview_energy_'+root.name,(.025,.12,.32) if x<0 else (.32,.055,.008),.8)
    bpy.ops.mesh.primitive_circle_add(vertices=48,radius=1,fill_type='NGON',location=(x,.04,1.04),rotation=(math.pi/2,0,0))
    obj=bpy.context.object;obj.scale=(.62,.92,1);finish(obj,'PREVIEW_ONLY_energy',glow,None)

scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=32
scene.world.color=(.12,.14,.18)
for name,loc,energy,size in [('Key',(-3,-4,7),1000,5),('Fill',(4,-2,4),650,4),('Rim',(0,3,5),1200,3)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    obj=bpy.context.object;obj.name=name;obj.data.energy=energy;obj.data.shape='DISK';obj.data.size=size
    obj.rotation_euler=(Vector((0,0,1))-obj.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(4,-10,5))
camera=bpy.context.object;camera.rotation_euler=(Vector((0,0,1))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=8.6;scene.camera=camera
scene.render.resolution_x=1400;scene.render.resolution_y=900;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
scene.render.image_settings.file_format='PNG';scene.render.filepath=str(PREVIEW)
bpy.ops.render.render(write_still=True)
print('STONE_PORTALS_BUILD_OK')
