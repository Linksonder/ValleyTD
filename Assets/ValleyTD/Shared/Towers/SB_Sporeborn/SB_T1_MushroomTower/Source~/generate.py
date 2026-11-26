"""Editable low-poly mushroom tower; Blender source, Unity FBX and preview."""
import bpy, math, random, sys
from pathlib import Path
from mathutils import Vector
random.seed(84)
SOURCE=Path(__file__).resolve().parent
ROOT=next(folder for folder in SOURCE.parents if (folder / 'ProjectSettings').is_dir())
sys.path.insert(0,str(SOURCE.parents[1]/'Shared/Source~'))
OUT=SOURCE.parent/'Models'; OUT.mkdir(parents=True,exist_ok=True)
PREVIEW=ROOT/'artifacts/SporebornTower-preview.png'; PREVIEW.parent.mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
model=bpy.data.collections.new('SPOREBORN · Mushroom Tower'); bpy.context.scene.collection.children.link(model)
materials={}
def material(name,color,emission=0):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=.72
 if emission:p.inputs['Emission Color'].default_value=(*color,1);p.inputs['Emission Strength'].default_value=emission
 materials[name]=m;return m
material('Cap · Royal Violet',(.45,.11,.50));material('Cap · Plum Shadow',(.25,.045,.30));material('Rim · Orchid',(.65,.24,.66))
material('Spots · Soft Ivory',(.94,.87,.78));material('Stem · Warm Cream',(.95,.86,.78));material('Stem · Golden Highlight',(.95,.81,.63))
material('Gills · Amber Glow',(1,.47,.075),.35);material('Spores · Chartreuse',(.65,.88,.08),.7)
material('Roots · Aubergine',(.25,.13,.23));material('Stone · Warm Slate',(.27,.29,.27));material('Moss · Fern',(.31,.36,.11))
material('Timber · Bark',(.40,.19,.075));material('Timber · Golden Edge',(.66,.36,.14));material('Banner · Plum',(.44,.10,.43));material('Nozzle · Dark Interior',(.17,.10,.12))
def finish(o,name,mat):
 o.name=name
 for c in list(o.users_collection):c.objects.unlink(o)
 model.objects.link(o);o.data.materials.append(materials[mat]);return o
def mesh(name,verts,faces,mat):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update();o=bpy.data.objects.new(name,d);model.objects.link(o);o.data.materials.append(materials[mat]);return o
def pebble(name,pos,scale,mat,sub=1):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=1,location=pos);o=bpy.context.object;o.scale=scale;return finish(o,name,mat)
def tube(name,points,radii,mat,sides=9):
 verts=[];faces=[]
 for i,p in enumerate(points):
  direction=Vector(points[min(i+1,len(points)-1)])-Vector(points[max(i-1,0)]);q=direction.to_track_quat('Z','Y')
  for j in range(sides):verts.append(Vector(p)+q@Vector((math.cos(j*math.tau/sides)*radii[i],math.sin(j*math.tau/sides)*radii[i],0)))
 for i in range(len(points)-1):
  for j in range(sides):a=i*sides+j;b=i*sides+(j+1)%sides;faces.append((a,b,b+sides,a+sides))
 faces.extend([tuple(range(sides-1,-1,-1)),tuple((len(points)-1)*sides+j for j in range(sides))]);return mesh(name,verts,faces,mat)
from mushroom import create_mushroom
def mushroom(name,center,radius,stem_height,spots=12,cap_height=1,peak=0,spot_scale=1,shape_profile=None,straight_stem=False):
 return create_mushroom(name,center,radius,stem_height,spots,mesh=mesh,tube=tube,materials=materials,cap_height=cap_height,peak=peak,spot_scale=spot_scale,shape_profile=shape_profile,straight_stem=straight_stem)

def pole(name,start,end,radius,mat,sides=8):
 return tube(name,[start,end],[radius,radius],mat,sides)

def ring(name,z,radius,thickness,mat):
 verts=[];faces=[]
 for level in [-thickness/2,thickness/2]:
  for rad in [radius-thickness,radius]:
   for j in range(12):
    a=j*math.tau/12;verts.append((rad*math.cos(a),rad*math.sin(a),z+level))
 for j in range(12):
  k=(j+1)%12;faces.extend([(j,k,12+k,12+j),(24+j,36+j,36+k,24+k),
                            (12+j,12+k,36+k,36+j),(j,24+j,24+k,k)])
 return mesh(name,verts,faces,mat)

def timber_platform():
 """Short tripod and lashed circular deck under the crown."""
 bpy.ops.mesh.primitive_cone_add(vertices=9,radius1=.28,radius2=.26,depth=.56,location=(0,0,.42))
 finish(bpy.context.object,'Solid timber core','Timber · Bark')
 ring('Timber deck',.72,.43,.11,'Timber · Bark')
 ring('Golden deck binding',.78,.45,.045,'Timber · Golden Edge')
 for j in range(7):
  y=(j-3)*.105
  length=2*math.sqrt(max(.02,.38**2-y*y))
  bpy.ops.mesh.primitive_cube_add(size=1,location=(0,y,.73))
  o=bpy.context.object;o.scale=(length,.095,.055);finish(o,'Deck plank','Timber · Golden Edge')
 for a in [.3,2.4,4.5]:
  x,y=math.cos(a),math.sin(a)
  pole('Splayed timber leg',(x*.47,y*.47,.10),(x*.32,y*.32,.72),.073,'Timber · Bark')
  pole('Leg gold lashing',(x*.40,y*.40,.25),(x*.39,y*.39,.29),.084,'Timber · Golden Edge')

def front_banner():
 """Swallowtail plum cloth with a simple ivory mushroom mark."""
 y=-.455;top=.70;bottom=.22
 mesh('Plum swallowtail banner',[(-.16,y,top),(.16,y,top),(.16,y,bottom),(0,y,bottom+.10),(-.16,y,bottom)],[(0,1,2,3,4)],'Banner · Plum')
 pole('Banner wooden rod',(-.20,y,top),(.20,y,top),.024,'Timber · Golden Edge')
 # Cap and stem form a legible flat icon, separate from the cloth material.
 mesh('Ivory mushroom insignia',[(-.11,y-.015,.43),(-.10,y-.015,.47),(-.07,y-.015,.51),(-.03,y-.015,.54),(.03,y-.015,.54),(.07,y-.015,.51),(.10,y-.015,.47),(.11,y-.015,.43)],[(0,1,2,3,4,5,6,7)],'Spots · Soft Ivory')
 mesh('Ivory insignia stem',[(-.03,y-.02,.44),(.03,y-.02,.44),(.03,y-.02,.32),(-.03,y-.02,.32)],[(0,1,2,3)],'Spots · Soft Ivory')

def spore_nozzle():
 """Short side-mounted cannon, open toward the camera-facing front."""
 start=Vector((.18,-.06,1.02));end=Vector((.85,-.22,1.04))
 direction=end-start;forward=direction.normalized();middle=start+direction*.60
 gun_parts=[
  pole('Timber spore launcher',start,middle,.115,'Timber · Bark',10),
  pole('Ivory tapered nozzle',middle,end,.102,'Stem · Warm Cream',10),
  pole('Ivory muzzle rim',end-forward*.025,end+forward*.025,.133,'Stem · Warm Cream',10),
  pole('Dark open muzzle',end+forward*.034,end+forward*.038,.079,'Nozzle · Dark Interior',10),
  pole('Launcher gold collar',middle-forward*.04,middle+forward*.04,.133,'Timber · Golden Edge',10),
 ]
 return start,end,gun_parts
# Low foundation fits a single tower hex, without baking terrain into the model.
pebble('Mossy root mound',(0,0,.065),(.57,.52,.095),'Moss · Fern',2)
for i in range(9):
 a=i*math.tau/9;pebble('Foundation stone',(math.cos(a)*.49,math.sin(a)*.43,.09),(.12,.10,.12),'Stone · Warm Slate')
pointed_cap=[(0,.78),(.18,.72),(.40,.56),(.65,.36),(.84,.17),(1,0),(.985,-.08),(.8,-.18),(.5,-.24),(.15,-.25),(0,-.23)]
cap_z=mushroom('Crown',(0,.035,.72),.66,.65,9,spot_scale=1.28,shape_profile=pointed_cap,straight_stem=True)
timber_platform()
front_banner()
nozzle_start,nozzle_end,gun_parts=spore_nozzle()
# Two small satellites echo the crown and make the low silhouette asymmetric.
mushroom('Left satellite',(-.47,-.13,.10),.20,.27,0,cap_height=1.30)
mushroom('Right satellite',(.44,.20,.09),.13,.22,0,cap_height=1.30)
pivot=bpy.data.objects.new('GunPivot',None);model.objects.link(pivot);pivot.location=nozzle_start;pivot.empty_display_size=.12
pivot['purpose']='Rotate this empty around local Z to aim the entire gun.'
bpy.context.view_layer.update()
for part in gun_parts:
 part.parent=pivot;part.matrix_parent_inverse=pivot.matrix_world.inverted()
emitter=bpy.data.objects.new('SporeEmitter',None);model.objects.link(emitter);emitter.location=nozzle_end;emitter.empty_display_size=.08
emitter.parent=pivot;emitter.matrix_parent_inverse=pivot.matrix_world.inverted()
emitter['purpose']='Socket for future outward drifting spore particles; front is -Y in Blender.'
# Apply local scales, preserve named editable parts and clean origin at ground center.
for o in list(model.objects):
 if o.type=='MESH':
  bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
# Export the stationary tower and rotating gun as separate meshes under a pivot.
# Editable source parts remain separate inside the .blend file.
bpy.ops.object.select_all(action='DESELECT')
def joined_export_mesh(parts,name,origin):
 copies=[]
 for source in parts:
  copy=source.copy();copy.data=source.data.copy();copy.parent=None
  copy.matrix_world=source.matrix_world.copy()
  bpy.context.scene.collection.objects.link(copy);copies.append(copy)
 bpy.ops.object.select_all(action='DESELECT')
 for copy in copies:copy.select_set(True)
 bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join()
 result=bpy.context.object;result.name=name
 bpy.context.scene.cursor.location=origin;bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
 return result
gun_names={part.name for part in gun_parts}
base_mesh=joined_export_mesh([o for o in model.objects if o.type=='MESH' and o.name not in gun_names],'SporebornTower_Mesh',(0,0,0))
gun_mesh=joined_export_mesh(gun_parts,'Gun_Mesh',nozzle_start)
export_pivot=bpy.data.objects.new('GunPivot',None);bpy.context.scene.collection.objects.link(export_pivot);export_pivot.location=nozzle_start
bpy.context.view_layer.update()
gun_mesh.parent=export_pivot;gun_mesh.matrix_parent_inverse=export_pivot.matrix_world.inverted()
export_emitter=emitter.copy();bpy.context.scene.collection.objects.link(export_emitter);export_emitter.name='SporeEmitter'
export_emitter.parent=export_pivot;export_emitter.matrix_parent_inverse=export_pivot.matrix_world.inverted()
bpy.ops.object.select_all(action='DESELECT')
for part in (base_mesh,gun_mesh,export_pivot,export_emitter):part.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'SB_T1_MushroomTower.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,object_types={'MESH','EMPTY'},use_mesh_modifiers=True)
for part in (base_mesh,gun_mesh,export_pivot,export_emitter):bpy.data.objects.remove(part,do_unlink=True)
# Separate teardrop spore mesh for the future mesh-particle projectile.
spores=bpy.data.collections.new('SPORES · Teardrop prototype');bpy.context.scene.collection.children.link(spores)
verts=[];faces=[];drop_profile=[(-.09,0),(-.075,.045),(-.035,.072),(.015,.065),(.075,.037),(.15,0)]
for z,r in drop_profile:
 for j in range(12):a=j*math.tau/12;verts.append((r*math.cos(a),r*math.sin(a),z))
for i in range(len(drop_profile)-1):
 for j in range(12):faces.append((i*12+j,i*12+(j+1)%12,(i+1)*12+(j+1)%12,(i+1)*12+j))
drop=mesh('SporeDrop · pointed tail and round head',verts,faces,'Spores · Chartreuse');model.objects.unlink(drop);spores.objects.link(drop)
bpy.ops.object.select_all(action='DESELECT');drop.select_set(True);bpy.context.view_layer.objects.active=drop
bpy.ops.export_scene.fbx(filepath=str(OUT/'SB_T1_P1_SporeBolt.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,object_types={'MESH'})
spores.hide_render=True  # FX source remains editable, but no green slime in the tower preview.
studio=bpy.data.collections.new('PREVIEW STUDIO · not exported');bpy.context.scene.collection.children.link(studio)
def studio_object(o):
 for c in list(o.users_collection):c.objects.unlink(o)
 studio.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.055));floor=bpy.context.object;floor.name='Studio floor';studio_object(floor)
floor_mat=material('Studio · Deep Moss',(.035,.055,.045));floor.data.materials.append(floor_mat)
for pos,energy,size,color in [((3,-4,5),350,4,(1,.85,.66)),((-3,-1,3),120,3,(.65,.69,1)),((1,3,4),260,3,(.85,.55,1))]:
 bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.data.color=color;o.rotation_euler=(Vector((0,0,.8))-o.location).to_track_quat('-Z','Y').to_euler();studio_object(o)
bpy.ops.object.camera_add(location=(2.5,-4.5,2.0));camera=bpy.context.object;studio_object(camera);camera.rotation_euler=(Vector((0,0,.91))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=2.55
scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=True
scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.world.color=(.16,.16,.16);scene.view_settings.view_transform='AgX'
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA'
bpy.context.preferences.filepaths.save_version=0
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'SB_T1_MushroomTower.blend'))
scene.render.filepath=str(PREVIEW);
if '--render' in sys.argv:bpy.ops.render.render(write_still=True)
tris=sum(len(p.vertices)-2 for o in model.objects if o.type=='MESH' for p in o.data.polygons)
print(f'SPOREBORN_OK {tris} triangles, {len(model.objects)} editable parts; source + FBX + preview saved')
