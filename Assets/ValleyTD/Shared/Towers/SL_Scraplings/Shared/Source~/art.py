"""Shared low-poly Scraplings art helpers. Run with Blender in background mode."""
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

def gear_panel(p=(0,-.44,.44),size=.30,tilt=0):
 box('Orange faction panel',p,(size,.055,size),'Orange')
 x,y,z=p
 ring('Ivory gear ring',(x,y-.036,z),size*.23,size*.065,'Ivory',(math.pi/2,0,0))
 for i in range(8):
  a=i*math.tau/8;o=box('Gear tooth',(x+math.sin(a)*size*.31,y-.04,z+math.cos(a)*size*.31),(size*.12,.023,size*.14),'Ivory',bevel=0);o.rotation_euler.y=a
 for dx in [-1,1]:rivet((x+dx*size*.4,y-.04,z+size*.4))

def foundation():
 box('Low timber chassis',(0,0,.21),(.88,.80,.22),'Timber')
 for x in [-1,1]:
  for y in [-1,1]:
   cone('Faceted stone footing',(x*.39,y*.32,.12),.205,.24,'Iron',r2=.145,n=4)
   box('Oak corner',(x*.30,y*.25,.32),(.19,.19,.28),'Cut wood')
 for i in range(5):box('Chassis deck plank',((i-2)*.155,0,.38),(.145,.76,.10),'Cut wood' if i%2 else 'Timber')

def lantern(p,blue=False):
 x,y,z=p
 beam('Lamp bracket',(x-.18,y,z+.12),(x,y,z+.12),.045,'Timber')
 ring('Lamp hanging loop',(x,y,z+.07),.032,.009,'Iron',(math.pi/2,0,0))
 cone('Lamp cap',(x,y,z),.095,.055,'Iron',r2=.05,n=4)
 if blue and 'Blue glow' not in mats:
  m=bpy.data.materials.new('Scraplings Blue glow');m.diffuse_color=(.02,.6,1,1);m.use_nodes=True
  s=m.node_tree.nodes['Principled BSDF'];s.inputs['Base Color'].default_value=m.diffuse_color;s.inputs['Emission Color'].default_value=m.diffuse_color;s.inputs['Emission Strength'].default_value=2;mats['Blue glow']=m
 box('Glowing lamp panes',(x,y,z-.10),(.11,.11,.15),'Blue glow' if blue else 'Lamp',bevel=0)
 box('Lamp base',(x,y,z-.19),(.15,.15,.045),'Iron')
 for a in [-1,1]:
  for b in [-1,1]:box('Lamp frame',(x+a*.061,y+b*.061,z-.10),(.017,.017,.17),'Iron',bevel=0)

def export(home,slug,title):
 home=Path(home);models=home/'Models';models.mkdir(exist_ok=True)
 bpy.context.view_layer.update();runtime=[]
 for o in parts:
  o.data.calc_loop_triangles();verts=[];normals=[]
  for tri in o.data.loop_triangles:
   points=[o.matrix_world@o.data.vertices[v].co for v in tri.vertices]
   cross=(points[1]-points[0]).cross(points[2]-points[0])
   if cross.length_squared<1e-16:continue
   normal=(o.matrix_world.to_3x3().inverted().transposed()@tri.normal).normalized()
   for v in points:verts.extend([v.x,v.z,-v.y]);normals.extend([normal.x,normal.z,-normal.y])
  runtime.append(dict(name=o.name,material=o.data.materials[0].name,weapon=o in weapon,spin=bool(o.get('spin',False)),vertices=verts,normals=normals))
 materials=[]
 for name,m in mats.items():
  shader=m.node_tree.nodes['Principled BSDF'];strength=shader.inputs['Emission Strength'].default_value
  materials.append(dict(name=m.name,color=list(m.diffuse_color),emission=strength,emissionColor=list(shader.inputs['Emission Color'].default_value)))
 (models/(slug+'.geometry.json')).write_text(json.dumps(dict(materials=materials,parts=runtime)))
 bpy.ops.wm.save_as_mainfile(filepath=str(home/'Source~'/(slug+'.blend')))
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(models/(slug+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
 scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.world.color=(.18,.18,.18)
 bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.015));floor=bpy.context.object
 m=bpy.data.materials.new('Studio violet');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.105,.078,.13,1);floor.data.materials.append(m)
 for loc,power,size in [((3,-4,6),500,4),((-3,-1,3),350,3),((1,4,5),650,3)]:
  bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,.75))-o.location).to_track_quat('-Z','Y').to_euler()
 bpy.ops.object.camera_add(location=(3,-4,2.7));cam=bpy.context.object;cam.rotation_euler=(Vector((0,-.06,.78))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=2.25;scene.camera=cam
 scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX'
 out=ROOT/'artifacts/Scraplings';out.mkdir(parents=True,exist_ok=True);scene.render.filepath=str(out/(slug+'-preview.png'));bpy.ops.render.render(write_still=True)
 floor.hide_render=True;scene.render.film_transparent=True;scene.render.resolution_x=384;scene.render.resolution_y=384
 scene.render.filepath=str(ROOT/'Assets/ValleyTD/Shared/Resources/UI/Towers'/(slug+'.png'));bpy.ops.render.render(write_still=True)
 print('SCRAPLINGS_ART_OK',title,len(parts),'editable pieces',sum(len(p['vertices'])//9 for p in runtime),'triangles')

