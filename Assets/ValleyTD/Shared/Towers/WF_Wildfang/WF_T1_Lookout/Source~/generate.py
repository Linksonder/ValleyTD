import bpy, math, random, os, sys
from pathlib import Path
SOURCE=Path(__file__).resolve().parent
sys.path.insert(0,str(SOURCE.parents[1]/'Shared/Source~'))
from mathutils import Vector
random.seed(19)
root=str(next(folder for folder in SOURCE.parents if (folder / 'ProjectSettings').is_dir()))
out=str(SOURCE.parent/'Models');os.makedirs(out,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
colors={'Bark':(.20,.085,.025,1),'Wood':(.48,.235,.065,1),'Endgrain':(.68,.39,.12,1),'Cloth':(.55,.075,.035,1),'Bone':(.88,.74,.43,1),'Stone':(.25,.29,.25,1),'Leaf':(.24,.40,.055,1),'Rope':(.72,.47,.13,1),'Metal':(.15,.18,.17,1)}
mats={}
for name,color in colors.items():
 m=bpy.data.materials.new(name);m.diffuse_color=color;m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=color;m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.85;mats[name]=m
parts=[]
def finish(o,name,mat):
 o.name=name;o.data.materials.append(mats[mat]);parts.append(o);return o
def box(name,pos,scale,mat,rot=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=pos);o=bpy.context.object;o.scale=scale;o.rotation_euler[2]=rot;return finish(o,name,mat)
def cone(name,pos,r1,r2,depth,mat,n=8):
 bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r1,radius2=r2,depth=depth,location=pos);return finish(bpy.context.object,name,mat)
def beam(name,a,b,r,mat,n=7):
 a,b=Vector(a),Vector(b);o=cone(name,(a+b)/2,r,r,(b-a).length,mat,n);o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
def ball(name,pos,scale,mat):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=pos);o=bpy.context.object;o.scale=scale;return finish(o,name,mat)
def horn(name,points,r=.09):
 verts=[];faces=[]
 for i,p in enumerate(points):
  direction=Vector(points[min(i+1,len(points)-1)])-Vector(points[max(0,i-1)]);q=direction.to_track_quat('Z','Y');radius=max(.004,r*(1-i/(len(points)-1)))
  for j in range(7):verts.append(Vector(p)+q@Vector((math.cos(j*math.tau/7)*radius,math.sin(j*math.tau/7)*radius,0)))
 for i in range(len(points)-1):
  for j in range(7):a=i*7+j;b=i*7+(j+1)%7;faces.append((a,b,b+7,a+7))
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update();o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);finish(o,name,'Bone')
from flag import create_flag
def cloth(name,verts,faces):
 o=create_flag(name,verts,faces,mats['Cloth']);parts.append(o);return o

# Broad bark trunk and stone footings.
cone('Ancient hollow trunk',(0,0,.51),.43,.33,.92,'Bark',9)
for i in range(7):
 a=i*math.tau/7;ball('Mossy footing',(math.cos(a)*.44,math.sin(a)*.44,.13),(.24,.20,.17),'Stone')
 if i%2==0:ball('Moss',(math.cos(a)*.43,math.sin(a)*.43,.27),(.16,.12,.06),'Leaf')
for i in range(9):
 a=i*math.tau/9;beam('Bark ridge',(math.cos(a)*.37,math.sin(a)*.37,.23),(math.cos(a)*.31,math.sin(a)*.31,.97),.035,'Wood',5)
# Wooden planked observation deck.
cone('Deck rim',(0,0,1.02),.61,.61,.14,'Bark',12)
for i in range(-3,4):
 y=i*.145;length=2*math.sqrt(max(0,.56**2-y*y));box('Deck plank',(0,y,1.105),(length,.133,.07),'Wood')
for i in range(10):
 a=i*math.tau/10
 if -2.3<a- math.tau < -1.0:continue
 x,y=math.cos(a)*.56,math.sin(a)*.56
 cone('Railing post',(x,y,1.30),.045,.037,.43,'Wood',6);cone('Post cap',(x,y,1.52),.061,.055,.045,'Endgrain',6)
 b=(i+1)*math.tau/10;beam('Round railing',(x,y,1.42),(math.cos(b)*.56,math.sin(b)*.56,1.42),.035,'Wood')
for x in [-.28,.28]:
 beam('Ladder rail',(x,-.66,.06),(x,-.48,1.13),.043,'Wood')
for i in range(6):
 z=.19+i*.155;y=-.66+.18*z/1.13;beam('Ladder rung',(-.30,y,z),(.30,y,z),.028,'Endgrain')
# Four canopy supports, rope lashings, peaked red hide roof.
for x in [-.47,.47]:
 for y in [-.39,.39]:
  beam('Canopy upright',(x,y,1.08),(x,y,1.88),.036,'Bark')
  for z in [1.48,1.52,1.75]:cone('Rope lashing',(x,y,z),.049,.049,.019,'Rope',8)
cloth('Red hide canopy',[(-.67,-.51,1.76),(.67,-.51,1.76),(-.67,.51,1.76),(.67,.51,1.76),(0,-.51,2.09),(0,.51,2.09)],[(0,4,5,2),(4,1,3,5)])
beam('Canopy ridge',(0,-.59,2.10),(0,.59,2.10),.036,'Wood')
for x in [-1,1]:
 for y in [-1,1]:
  horn('Ivory canopy fang',[(x*.49,y*.4,1.77),(x*.63,y*.43,1.87),(x*.68,y*.44,2.04)],.069)
for i in range(7):
 x=-.59+i*.19;cloth('Scalloped roof trim',[(x-.09,-.515,1.77),(x+.09,-.515,1.77),(x,-.53,1.61)],[(0,1,2)])
# Banner, ivory paw emblem and tooth necklace.
cloth('Wildfang pennant',[(-.22,-.575,1.28),(.22,-.575,1.28),(.20,-.60,.62),(0,-.61,.73),(-.20,-.60,.62)],[(0,1,2,3,4)])
ball('Paw pad',(0,-.615,1.02),(.082,.014,.065),'Bone')
for x,z in [(-.10,1.12),(-.036,1.16),(.037,1.16),(.10,1.12)]:ball('Paw toe',(x,-.616,z),(.029,.014,.038),'Bone')
for x in [-.36,.36]:horn('Deck tusk',[(x,-.51,1.40),(x*1.28,-.54,1.52),(x*1.30,-.53,1.68)],.067)
# Mounted rapid-fire bow aimed towards the front.
beam('Bow pedestal',(.05,-.08,1.12),(.05,-.08,1.39),.055,'Wood')
beam('Crossbow stock',(.05,.15,1.42),(.05,-.42,1.44),.04,'Wood')
beam('Bow left',(-.26,-.18,1.43),(.05,-.30,1.44),.024,'Bone');beam('Bow right',(.05,-.30,1.44),(.36,-.18,1.43),.024,'Bone')
beam('Bow string',(-.26,-.18,1.43),(.36,-.18,1.43),.008,'Rope')
# A narrower upper silhouette, hex-sized proportions, and south-facing banner.
from mathutils import Matrix
bpy.context.view_layer.update()
for obj in list(bpy.context.scene.objects):
 if obj.type!='MESH':continue
 if 'wildfang' in __file__:
  inverse=obj.matrix_world.inverted()
  for vertex in obj.data.vertices:
   world=obj.matrix_world@vertex.co
   if world.z>.90:world.x*=.82;world.y*=.82
   vertex.co=inverse@world
 obj.matrix_world=Matrix.Scale(.62,4)@Matrix.Rotation(math.pi,4,'Z')@obj.matrix_world
# Merge by material for inexpensive rendering.
editable=[o for o in bpy.context.scene.objects if o.type=='MESH']
export_copies=[]
for original in editable:
 if original.name=='FloatingCrystal':continue
 copy=original.copy();copy.data=original.data.copy();bpy.context.collection.objects.link(copy);export_copies.append(copy)
for mat in mats:
 group=[o for o in bpy.context.scene.objects if o not in editable and o.type=='MESH' and o.data.materials and o.data.materials[0].name==mat]
 if not group:continue
 bpy.ops.object.select_all(action='DESELECT')
 for o in group:o.select_set(True)
 bpy.context.view_layer.objects.active=group[0];bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if len(group)>1:bpy.ops.object.join()
 bpy.context.object.name='Wildfang_'+mat
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.context.scene.objects:
 if o.type=='MESH' and (o not in editable or o.name=='FloatingCrystal'):o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'WF_T1_Lookout.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True)
# Studio preview stored alongside the editable source.
for obj in list(bpy.context.scene.objects):
 if obj.type=='MESH' and obj not in editable:bpy.data.objects.remove(obj,do_unlink=True)
world=bpy.context.scene.world;world.color=(.12,.12,.12)
bpy.ops.object.light_add(type='AREA',location=(3,-4,6));bpy.context.object.data.energy=550;bpy.context.object.data.shape='DISK';bpy.context.object.data.size=4
bpy.ops.object.light_add(type='AREA',location=(-3,1,4));bpy.context.object.data.energy=350;bpy.context.object.data.size=3
bpy.ops.object.camera_add(location=(2.3,3.2,2.3));camera=bpy.context.object;camera.rotation_euler=(Vector((0,0,.72))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=1.9;bpy.context.scene.camera=camera
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.render.resolution_x=800;scene.render.resolution_y=800;scene.render.resolution_percentage=100;scene.render.film_transparent=True
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'WF_T1_Lookout.blend'))
scene.render.filepath=os.path.join(root,'artifacts/WildfangTower-preview.png');
if '--render' in sys.argv:bpy.ops.render.render(write_still=True)
print('WILDFANG_BLENDER_OK')



