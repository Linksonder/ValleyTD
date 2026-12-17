"""Author the first Justicar unit; export through export_model_for_unity.py."""
from pathlib import Path
import math
import bpy
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/ValleyTD/Shared/Monsters/JusticarSoldier'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def material(name,color,metal=0):
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=.65
    return m
steel=material('Soldier warm silver',(.53,.48,.45),.35)
gold=material('Soldier gold',(.9,.48,.065),.3)
blue=material('Soldier navy',(.025,.065,.19))
dark=material('Soldier visor',(.013,.012,.014))
leather=material('Soldier leather',(.12,.065,.04))
groups={}
def box(name,loc,size,mat,group='Body',bevel=.025):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('Faceted edges','BEVEL');mod.width=bevel;mod.segments=1
        o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=mod.name)
        bpy.ops.object.modifier_apply(modifier='Weighted normals')
    o.data.materials.append(mat);groups.setdefault(group,[]).append(o);return o
def prism(name,points,front,depth,mat,group='Body'):
    # X/Z outline, facing Blender -Y (Unity forward).
    verts=[(x,front,z) for x,z in points]+[(x,front+depth,z) for x,z in points];n=len(points)
    faces=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.data.materials.append(mat)
    groups.setdefault(group,[]).append(o);return o
def star(cx,z,scale,y,group='Body'):
    pts=[]
    for i in range(8):
        a=i*math.pi/4;r=scale if i%2==0 else scale*.28
        pts.append((cx+math.sin(a)*r,z+math.cos(a)*r))
    prism('Justicar four point star',pts,y,.025,gold,group)
if __name__=='__main__':
    box('Torso', (0,0,1.08),(.57,.34,.54),blue,bevel=.07)
    box('Back plate',(0,.17,1.12),(.42,.06,.37),steel)
    box('Belt',(0,-.015,.82),(.61,.39,.10),leather)
    box('Buckle',(0,-.23,.82),(.17,.05,.13),gold)
    box('Buckle inset',(0,-.265,.82),(.09,.02,.055),dark,bevel=.005)
    star(0,1.13,.14,-.207)
    prism('Tabard gold',[(-.18,.81),(.18,.81),(.16,.44),(0,.37),(-.16,.44)],-.24,.035,gold)
    prism('Tabard navy',[(-.135,.79),(.135,.79),(.12,.48),(0,.425),(-.12,.48)],-.265,.02,blue)
    box('Helmet',(0,0,1.58),(.48,.40,.45),steel,bevel=.085)
    box('Dark face slit',(0,-.207,1.60),(.35,.035,.092),dark,bevel=.006)
    box('Helmet brow',(0,-.235,1.68),(.44,.07,.07),gold)
    box('Nasal guard',(0,-.235,1.53),(.055,.045,.30),steel,'Body',.008)
    box('Gold crest',(0,0,1.85),(.085,.35,.17),gold,bevel=.025)
    for side in [-1,1]:
        group='LeftLeg' if side<0 else 'RightLeg';x=side*.19
        box('Thigh',(x,0,.60),(.23,.27,.32),leather,group,.04)
        box('Greave',(x,-.035,.34),(.25,.30,.31),steel,group,.05)
        box('Boot',(x,-.09,.12),(.29,.40,.21),leather,group,.04)
        box('Knee plate',(x,-.18,.48),(.26,.08,.15),steel,group,.025)
        group='ShieldArm' if side<0 else 'SwordArm';x=side*.40
        box('Upper arm',(x,0,1.08),(.20,.25,.33),leather,group,.04)
        box('Pauldron rim',(x,0,1.33),(.33,.37,.11),gold,group,.04)
        box('Pauldron',(x,0,1.40),(.29,.32,.20),steel,group,.06)
        box('Bracer',(x,-.015,.86),(.23,.29,.26),steel,group,.04)
        box('Glove',(x,-.03,.69),(.18,.23,.17),leather,group,.025)
    # Tall heraldic shield and inset, held on the left.
    prism('Shield gold',[(-.77,1.24),(-.42,1.35),(-.10,1.18),(-.14,.65),(-.40,.38),(-.72,.64)],-.42,.10,gold,'ShieldArm')
    prism('Shield navy',[(-.705,1.20),(-.42,1.28),(-.17,1.14),(-.20,.69),(-.405,.47),(-.66,.68)],-.449,.035,blue,'ShieldArm')
    star(-.425,.94,.18,-.483,'ShieldArm')
    box('Sword grip',(.43,-.05,.60),(.075,.085,.24),leather,'SwordArm',.008)
    box('Sword guard',(.43,-.05,.49),(.29,.11,.07),gold,'SwordArm',.018)
    prism('Sword blade',[(.35,.46),(.51,.46),(.48,.10),(.43,.025),(.38,.10)],-.095,.065,steel,'SwordArm')
    pivots={'Body':(0,0,0),'LeftLeg':(-.19,0,.75),'RightLeg':(.19,0,.75),'ShieldArm':(-.4,0,1.3),'SwordArm':(.4,0,1.3)}
    for name,objects in groups.items():
        bpy.ops.object.select_all(action='DESELECT')
        for o in objects:o.select_set(True)
        bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
        bpy.context.scene.cursor.location=pivots[name];bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    scene=bpy.context.scene
    scene.render.engine='CYCLES';scene.cycles.samples=24
    scene.render.resolution_x=512;scene.render.resolution_y=512;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.render.film_transparent=True
    scene.world.color=(.35,.35,.35)
    bpy.ops.object.camera_add(location=(2.7,-5,2.7));camera=bpy.context.object
    camera.rotation_euler=(Vector((0,0,.96))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=2.3;scene.camera=camera
    for loc,power,size in [((1,-3,5),550,4),((-3,-1,2),350,3),((1,3,4),650,3)]:
        bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size
        o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
    scene.view_settings.view_transform='AgX'
    source=OUT/'Source~';source.mkdir(exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(source/'JusticarSoldier.blend'))
    scene.render.filepath=str(ROOT/'Assets/ValleyTD/Shared/Resources/UI/Monsters/justicar_soldier.png');bpy.ops.render.render(write_still=True)
