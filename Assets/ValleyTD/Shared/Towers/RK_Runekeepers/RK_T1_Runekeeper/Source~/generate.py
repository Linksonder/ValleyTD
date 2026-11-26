import bpy, math, random, os, sys
from pathlib import Path
SOURCE=Path(__file__).resolve().parent
sys.path.insert(0,str(SOURCE.parents[1]/'Shared/Source~'))
from mathutils import Vector
random.seed(19)
root=str(next(folder for folder in SOURCE.parents if (folder / 'ProjectSettings').is_dir()))
out=str(SOURCE.parent/'Models');os.makedirs(out,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
colors={'Bark':(.20,.085,.025,1),'Wood':(.48,.235,.065,1),'Endgrain':(.68,.39,.12,1),'Cloth':(.045,.16,.54,1),'Bone':(.88,.74,.43,1),'Stone':(.31,.34,.39,1),'Leaf':(.24,.40,.055,1),'Rope':(.72,.47,.13,1),'Crystal':(.06,.60,.95,1)}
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

# Simple rune-carved masonry tower.
for tier in range(4):
 z=.13+tier*.26;radius=.55-tier*.045
 for i in range(8):
  a=(i+(tier%2)*.5)*math.tau/8
  box('Stone block',(math.cos(a)*radius*.71,math.sin(a)*radius*.71,z),(.34,.29,.245),'Stone',a)
cone('Foundation',(0,0,.10),.68,.62,.19,'Stone',8)
cone('Lower gold binding',(0,0,.28),.57,.57,.065,'Rope',8)
cone('Crown band',(0,0,1.08),.59,.59,.14,'Rope',8)
cone('Crown stone',(0,0,1.16),.54,.54,.12,'Stone',8)
cone('Blue summoning basin',(0,0,1.23),.38,.38,.035,'Crystal',12)
for i in range(8):
 a=i*math.tau/8
 box('Crown merlon',(math.cos(a)*.49,math.sin(a)*.49,1.31),(.19,.20,.22),'Stone',a)
 ball('Gold rivet',(math.cos(a)*.59,math.sin(a)*.59,1.08),(.055,.055,.055),'Rope')
# Blue pennant and a raised angular rune.
cloth('Runekeeper banner',[(-.20,-.585,1.10),(.20,-.585,1.10),(.20,-.60,.53),(0,-.60,.65),(-.20,-.60,.53)],[(4,3,2,1,0)])
for a,b in [((-.17,-.61,1.08),(-.17,-.62,.58)),((.17,-.61,1.08),(.17,-.62,.58))]:beam('Gold banner edge',a,b,.014,'Rope',5)
points=[(-.08,-.63,.91),(0,-.63,1.00),(.09,-.63,.91),(0,-.63,.82),(-.035,-.63,.86),(.015,-.63,.91)]
for a,b in zip(points,points[1:]):beam('Rune emblem',a,b,.017,'Bone',5)
# Main crystal is a separate mesh, pivoted at its centre for Unity animation.
from crystal import create_crystal
crystal=create_crystal('FloatingCrystal',mats['Crystal'])
# Small static crystals embedded at the base.
for x,y in [(-.48,-.32),(.48,.20)]:
 obj=crystal.copy();obj.data=crystal.data.copy();bpy.context.collection.objects.link(obj);obj.name='Base crystal';obj.scale=(.45,.45,.6);obj.location=(x,y,.37)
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
# Batch static parts per material, keep the main crystal independent.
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
 bpy.context.object.name='Runekeeper_'+mat
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.context.scene.objects:
 if o.type=='MESH' and (o not in editable or o.name=='FloatingCrystal'):o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'RK_T1_Runekeeper.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True)
for obj in list(bpy.context.scene.objects):
 if obj.type=='MESH' and obj not in editable:bpy.data.objects.remove(obj,do_unlink=True)
world=bpy.context.scene.world;world.color=(.16,.16,.16)
bpy.ops.object.light_add(type='AREA',location=(3,-4,6));bpy.context.object.data.energy=550;bpy.context.object.data.size=4
bpy.ops.object.light_add(type='AREA',location=(-3,1,4));bpy.context.object.data.energy=350;bpy.context.object.data.size=3
bpy.ops.object.camera_add(location=(2.3,3.2,2.3));camera=bpy.context.object;camera.rotation_euler=(Vector((0,0,.76))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=1.9;bpy.context.scene.camera=camera
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.render.resolution_x=800;scene.render.resolution_y=800;scene.render.resolution_percentage=100;scene.render.film_transparent=True
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'RK_T1_Runekeeper.blend'))
scene.render.filepath=os.path.join(root,'artifacts/RunekeeperTower-preview.png');
if '--render' in sys.argv:bpy.ops.render.render(write_still=True)
print('RUNEKEEPER_BLENDER_OK')


