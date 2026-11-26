"""Editable Scrapling Boltwatch. Run with Blender in background mode."""
import bpy, math, json, sys
from pathlib import Path
from mathutils import Vector

HERE = Path(__file__).resolve().parent
ROOT = next(p for p in HERE.parents if (p/'ProjectSettings').is_dir())
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
palette = {'Timber':(.19,.085,.038,1), 'Cut wood':(.34,.18,.075,1),
 'Iron':(.12,.115,.12,1), 'Iron edge':(.23,.22,.23,1),
 'Orange':(.95,.19,.008,1), 'Rope':(.78,.47,.12,1),
 'Ivory':(.96,.79,.46,1), 'Bolt':(.43,.45,.46,1), 'Lamp':(1,.58,.04,1)}
mats={}
for name,color in palette.items():
 m=bpy.data.materials.new('Scraplings '+name);m.diffuse_color=color;m.use_nodes=True
 s=m.node_tree.nodes.get('Principled BSDF');s.inputs['Base Color'].default_value=color;s.inputs['Roughness'].default_value=.82
 if name=='Lamp':s.inputs['Emission Color'].default_value=color;s.inputs['Emission Strength'].default_value=2
 mats[name]=m
parts=[]; weapon=[]
def finish(o,name,mat,moving=False):
 o.name=name;o.data.materials.append(mats[mat]);parts.append(o)
 if moving:weapon.append(o)
 return o
def box(name,p,s,mat,angle=0,moving=False,bevel=.018):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.scale=s;o.rotation_euler.z=angle
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bevel:
  mod=o.modifiers.new('Broad low poly edges','BEVEL');mod.width=bevel;mod.segments=1
  bpy.ops.object.modifier_apply(modifier=mod.name)
 return finish(o,name,mat,moving)
def cone(name,p,r,d,mat,r2=None,n=8,moving=False):
 bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=d,location=p)
 return finish(bpy.context.object,name,mat,moving)
def beam(name,a,b,w,mat,moving=False):
 a,b=Vector(a),Vector(b);o=box(name,(a+b)/2,(w,w,(b-a).length),mat,moving=moving,bevel=min(.008,w*.13))
 o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
def rivet(p,axis=(0,-1,0),moving=False):
 o=cone('Hand hammered rivet',p,.032,.023,'Iron edge',n=6,moving=moving)
 o.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler()
def ring(name,p,major,minor,mat,rotation=(0,0,0),moving=False):
 bpy.ops.mesh.primitive_torus_add(major_segments=12,minor_segments=4,location=p,major_radius=major,minor_radius=minor,rotation=rotation)
 return finish(bpy.context.object,name,mat,moving)

# Four stone shoes, deliberately splayed timber legs and cross braces.
for x in [-1,1]:
 for y in [-1,1]:
  cone('Faceted iron foot',(x*.43,y*.43,.10),.19,.20,'Iron',r2=.14,n=4)
  beam('Splayed timber leg',(x*.43,y*.43,.18),(x*.28,y*.28,1.03),.135,'Timber')
  box('Foot repair plate',(x*.415,y*.43,.27),(.16,.15,.18),'Orange' if x==1 and y==-1 else 'Iron edge')
  rivet((x*.415,y*.43-.086,.28))
for y in [-1,1]:
 beam('Lower timber tie',(-.38,y*.38,.43),(.38,y*.38,.43),.09,'Cut wood')
 beam('Diagonal salvage brace',(-.35,y*.36,.48),(.30,y*.29,.92),.065,'Iron')
for x in [-1,1]:beam('Side timber tie',(x*.37,-.36,.53),(x*.37,.36,.53),.09,'Timber')
for z in [.39,.44,.49]:ring('Leg rope lashing',(-.385,-.385,z),.086,.014,'Rope')
# Open octagonal basket, with a visible plank floor and patchwork armour.
for i in range(7):box('Deck plank',((i-3)*.125,0,1.04),(.117,.76,.09),'Cut wood' if i%2 else 'Timber')
for i in range(8):
 a=i*math.tau/8; x,y=math.sin(a)*.405,math.cos(a)*.405
 box('Basket timber stave',(x,y,1.20),(.335,.075,.29),'Timber',-a)
 box('Armoured rim',(x*1.04,y*1.04,1.365),(.355,.10,.095),'Iron edge',-a)
 if i%2==0:
  box('Salvaged patch plate',(x*1.11,y*1.11,1.22),(.24,.045,.23),'Iron',-a)
  rivet((x*1.18,y*1.18,1.27),(math.sin(a),math.cos(a),0))
# Rear safety hoop, leaving the operator space empty.
beam('Rear hoop left',(-.32,.23,1.36),(-.32,.23,1.89),.075,'Iron')
beam('Rear hoop left shoulder',(-.32,.23,1.89),(-.21,.23,2.01),.075,'Iron')
beam('Rear hoop crown',(-.21,.23,2.01),(.21,.23,2.01),.075,'Iron')
beam('Rear hoop right shoulder',(.21,.23,2.01),(.32,.23,1.89),.075,'Iron')
beam('Rear hoop right',(.32,.23,1.89),(.32,.23,1.36),.075,'Iron')
box('Orange hoop patch',(0,.185,2.01),(.21,.06,.12),'Orange');rivet((0,.145,2.01))
# Front orange plate with an actual open-centre gear emblem.
box('Orange faction panel',(0,-.475,1.205),(.34,.055,.31),'Orange',bevel=.025)
ring('Ivory gear ring',(0,-.51,1.205),.078,.023,'Ivory',(math.pi/2,0,0))
for i in range(8):
 a=i*math.tau/8;o=box('Gear tooth',(math.sin(a)*.10,-.512,1.205+math.cos(a)*.10),(.038,.025,.045),'Ivory',bevel=0);o.rotation_euler.y=a
for x in [-.135,.135]:rivet((x,-.513,1.32));rivet((x,-.513,1.09))
# Side winding wheel and lantern on a crooked hook.
ring('Exposed side cog',(-.477,0,1.16),.13,.031,'Cut wood',(0,math.pi/2,0))
for i in range(8):
 a=i*math.tau/8;o=box('Side cog tooth',(-.477,math.sin(a)*.157,1.16+math.cos(a)*.157),(.065,.07,.07),'Cut wood',bevel=0);o.rotation_euler.x=-a
beam('Winder handle',(-.52,0,1.16),(-.52,-.13,1.07),.04,'Iron edge')
beam('Lantern bracket',(.34,.07,1.19),(.64,.07,1.19),.055,'Timber')
ring('Lantern hanger',(.64,.07,1.11),.044,.012,'Iron',(math.pi/2,0,0))
cone('Lantern roof',(.64,.07,1.015),.115,.075,'Iron',r2=.055,n=4)
box('Amber lamp panes',(.64,.07,.89),(.12,.12,.18),'Lamp',bevel=0)
box('Lantern base',(.64,.07,.78),(.18,.18,.045),'Iron')
for x in [-1,1]:
 for y in [-1,1]:box('Lantern frame',(.64+x*.069,.07+y*.069,.89),(.02,.02,.20),'Iron',bevel=0)
# Independent rotating ballista; forward is Blender -Y / Unity +Z.
cone('Ballista pedestal',(0,-.10,1.43),.115,.30,'Iron')
box('Ballista carriage',(0,-.17,1.56),(.26,.32,.12),'Cut wood',moving=True)
box('Ballista stock',(0,-.29,1.64),(.105,.69,.10),'Timber',moving=True)
box('Bolt guide',(0,-.29,1.70),(.035,.69,.026),'Iron edge',moving=True,bevel=0)
for side in [-1,1]:
 beam('Crossbow inner limb',(0,-.42,1.64),(side*.25,-.48,1.64),.065,'Cut wood',True)
 beam('Crossbow bent tip',(side*.25,-.48,1.64),(side*.37,-.37,1.64),.055,'Timber',True)
 box('Orange bow repair',(side*.23,-.47,1.65),(.10,.10,.075),'Orange',moving=True)
 beam('Taut bowstring',(side*.37,-.37,1.65),(0,-.04,1.65),.009,'Rope',True)
 rivet((side*.23,-.47,1.70),(0,0,1),True)
beam('Loaded quarrel',(0,.005,1.735),(0,-.73,1.735),.022,'Cut wood',True)
o=cone('Quarrel broadhead',(0,-.755,1.735),.049,.14,'Bolt',r2=0,n=4,moving=True);o.rotation_euler.x=math.pi/2
for x in [-.055,.055]:
 for y in [.015,.06,.105]:ring('Winding rope spool',(x,y,1.65),.05,.014,'Rope',(math.pi/2,0,0),True)

# Store editable source and plain geometry for reproducible native Unity meshes.
bpy.context.view_layer.update()
runtime=[]
for o in parts:
 o.data.calc_loop_triangles();verts=[];normals=[];indices=[]
 for tri in o.data.loop_triangles:
  normal=(o.matrix_world.to_3x3().inverted().transposed()@tri.normal).normalized()
  for vi in tri.vertices:
   v=o.matrix_world@o.data.vertices[vi].co
   # Convert to Unity coordinates directly, with flat per-triangle normals.
   verts.extend([v.x,v.z,-v.y]);normals.extend([normal.x,normal.z,-normal.y]);indices.append(len(indices))
 runtime.append(dict(name=o.name,material=o.data.materials[0].name,weapon=o in weapon,vertices=verts,normals=normals,triangles=indices))
models=HERE.parent/'Models';models.mkdir(exist_ok=True)
(models/'SL_T1_Boltwatch.geometry.json').write_text(json.dumps(dict(materials=[dict(name=m.name,color=list(m.diffuse_color),emission=2 if k=='Lamp' else 0) for k,m in mats.items()],parts=runtime)))
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'SL_T1_Boltwatch.blend'))
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(models/'SL_T1_Boltwatch.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
# Studio render is a review artifact, never part of the exported mesh.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=48
scene.world.color=(.18,.18,.18)
bpy.ops.mesh.primitive_plane_add(size=200);floor=bpy.context.object;floor.name='Studio floor'
floor.location.z=-.015;m=bpy.data.materials.new('Studio backdrop');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.105,.078,.13,1);floor.data.materials.append(m)
for loc,power,size in [((3,-4,6),500,4),((-3,-1,3),350,3),((1,4,5),650,3)]:
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(3,-4,2.9));cam=bpy.context.object;cam.rotation_euler=(Vector((.04,0,1.03))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=2.7;scene.camera=cam
scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX';scene.render.filepath=str(ROOT/'Temp/Scraplings/Boltwatch-preview.png');bpy.ops.render.render(write_still=True)
floor.hide_render=True;scene.render.film_transparent=True;scene.render.resolution_x=384;scene.render.resolution_y=384
icons=ROOT/'Assets/ValleyTD/Shared/Resources/UI/Towers';scene.render.filepath=str(icons/'SL_T1_Boltwatch_Icon.png');bpy.ops.render.render(write_still=True)
for o in parts:o.hide_render=not o.name.startswith(('Ivory gear ring','Gear tooth','Orange faction panel'))
cam.location=(0,-3,1.205);cam.rotation_euler=(Vector((0,0,1.205))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=.43
scene.render.resolution_x=256;scene.render.resolution_y=256;trait=icons.parent/'Scraplings';trait.mkdir(exist_ok=True)
scene.render.filepath=str(trait/'SL_Shared_Gear.png');bpy.ops.render.render(write_still=True)
print('SCRAPLINGS_ART_OK',len(parts),'editable pieces',sum(len(p['triangles'])//3 for p in runtime),'triangles')
