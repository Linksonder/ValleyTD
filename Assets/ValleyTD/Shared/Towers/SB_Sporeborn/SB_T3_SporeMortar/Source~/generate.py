"""Build Sporeborn tower 3: a compact wooden spore mortar.

Run: blender --background --python generate.py -- --render
The .blend and render are for design approval before a Unity prefab is made.
"""
import bpy
import math
import sys
from pathlib import Path
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
ROOT = next(folder for folder in SOURCE.parents if (folder / 'ProjectSettings').is_dir())
PREVIEW = ROOT / 'artifacts' / 'SporebornSporeMortar-preview.png'
PREVIEW.parent.mkdir(exist_ok=True)
MODEL = SOURCE.parent / 'Models' / 'SB_T3_SporeMortar.fbx'
MODEL.parent.mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
model = bpy.data.collections.new('SPOREBORN · Spore Mortar')
bpy.context.scene.collection.children.link(model)

palette = {
    'Timber · Bark': (.42,.215,.095),
    'Timber · Highlight': (.67,.39,.20),
    'Timber · Shadow': (.29,.12,.06),
    'Mortar · Plum': (.43,.105,.42),
    'Mortar · Dark Interior': (.21,.09,.14),
    'Mortar · Bone Rim': (.83,.62,.44),
    'Mushroom · Violet': (.58,.21,.58),
    'Mushroom · Orchid Rim': (.70,.34,.69),
    'Mushroom · Ivory Stem': (.91,.82,.72),
    'Banner · Plum': (.43,.095,.40),
    'Emblem · Bone': (.94,.83,.70),
    'Stone · Slate': (.36,.37,.40),
    'Ground · Muted Moss': (.41,.49,.17),
}
materials={}
for name,color in palette.items():
    material=bpy.data.materials.new(name)
    material.diffuse_color=(*color,1)
    material.use_nodes=True
    material.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*color,1)
    material.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.78
    materials[name]=material

def finish(obj,name,material):
    obj.name=name
    for collection in list(obj.users_collection):collection.objects.unlink(obj)
    model.objects.link(obj)
    obj.data.materials.append(materials[material])
    return obj

def mesh(name,verts,faces,material):
    data=bpy.data.meshes.new(name);data.from_pydata(verts,[],faces);data.update()
    obj=bpy.data.objects.new(name,data);model.objects.link(obj)
    obj.data.materials.append(materials[material]);return obj

def beam(name,start,end,radius,material,sides=8,taper=1):
    """A low-poly support beam or ring peg between two endpoints."""
    a,b=Vector(start),Vector(end);direction=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=sides,radius1=radius,radius2=radius*taper,
                                    depth=direction.length,location=(a+b)/2)
    obj=bpy.context.object
    obj.rotation_euler=direction.to_track_quat('Z','Y').to_euler()
    return finish(obj,name,material)

def organic_tube(name,points,start_radius,end_radius,material,sides=10):
    """Connected rounded mesh for roots and branches, with no segmented joints."""
    controls=[Vector(p) for p in points];samples=[];steps=5
    for segment in range(len(controls)-1):
        a=controls[max(0,segment-1)];b=controls[segment]
        c=controls[segment+1];d=controls[min(len(controls)-1,segment+2)]
        for step in range(steps):
            t=step/steps
            samples.append(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+
                                 (-a+3*b-3*c+d)*t*t*t))
    samples.append(controls[-1]);vertices=[];faces=[]
    for i,point in enumerate(samples):
        direction=samples[min(i+1,len(samples)-1)]-samples[max(0,i-1)]
        rotation=direction.to_track_quat('Z','Y')
        radius=start_radius+(end_radius-start_radius)*i/(len(samples)-1)
        for j in range(sides):
            angle=math.tau*j/sides
            vertices.append(point+rotation@Vector((radius*math.cos(angle),
                                                    radius*math.sin(angle),0)))
    for i in range(len(samples)-1):
        for j in range(sides):
            a=i*sides+j;b=i*sides+(j+1)%sides
            faces.append((a,b,b+sides,a+sides))
    faces.append(tuple(reversed(range(sides))))
    faces.append(tuple((len(samples)-1)*sides+j for j in range(sides)))
    return mesh(name,vertices,faces,material)

def annulus(name,center,outer,inner,depth,material,sides=12,axis=None):
    """A solid open ring. Local Z follows axis when given."""
    c=Vector(center);axis=Vector(axis or (0,0,1)).normalized()
    rotation=axis.to_track_quat('Z','Y')
    verts=[];faces=[]
    for height in (-depth/2,depth/2):
        for radius in (inner,outer):
            for j in range(sides):
                angle=math.tau*j/sides
                local=Vector((radius*math.cos(angle),radius*math.sin(angle),height))
                verts.append(c+rotation@local)
    for j in range(sides):
        k=(j+1)%sides
        faces.extend([(j,k,12+k,12+j),(24+j,36+j,36+k,24+k),
                      (12+j,12+k,36+k,36+j),(j,24+j,24+k,k)])
    return mesh(name,verts,faces,material)

def block(name,center,scale,material):
    bpy.ops.mesh.primitive_cube_add(size=1,location=center)
    obj=bpy.context.object;obj.scale=scale
    return finish(obj,name,material)

def pebble(name,center,scale,material='Stone · Slate'):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=center)
    obj=bpy.context.object;obj.scale=scale
    return finish(obj,name,material)

def mushroom(name,center,radius,height):
    """Simple faction mushroom silhouette in three sizes, with ivory stem."""
    x,y,z=center
    beam(name+' · Ivory stem',(x,y,z),(x,y,z+height),radius*.23,
         'Mushroom · Ivory Stem',10)
    profile=[(0,.54),(.22,.51),(.48,.40),(.75,.23),(1,0),(.98,-.06),(.72,-.11),(.20,-.13)]
    sides=16;vertices=[];faces=[];top=z+height
    for r,h in profile:
        for j in range(sides):
            angle=math.tau*j/sides
            vertices.append((x+radius*r*math.cos(angle),
                             y+radius*r*math.sin(angle),top+radius*h))
    for i in range(len(profile)-1):
        for j in range(sides):
            a=i*sides+j;b=i*sides+(j+1)%sides
            faces.append((a,b,b+sides,a+sides))
    cap=mesh(name+' · Violet cap',vertices,faces,'Mushroom · Violet')
    cap.data.materials.append(materials['Mushroom · Orchid Rim'])
    for face in cap.data.polygons:
        if face.index//sides==4:face.material_index=1

def hollow_barrel(name,rear,front,rear_radius,front_radius,wall,material):
    """Open tapered barrel with a visible inner wall, rather than a capped cone."""
    rear,front=Vector(rear),Vector(front)
    direction=(front-rear).normalized()
    rotation=direction.to_track_quat('Z','Y')
    sides=12;vertices=[];faces=[]
    for center,radius in ((rear,rear_radius),(front,front_radius)):
        for inner_radius in (radius,radius-wall):
            for j in range(sides):
                angle=math.tau*j/sides
                vertices.append(center+rotation@Vector((inner_radius*math.cos(angle),
                                                        inner_radius*math.sin(angle),0)))
    for j in range(sides):
        k=(j+1)%sides
        faces.extend(((j,k,24+k,24+j),       # outer purple wall
                      (12+j,36+j,36+k,12+k), # inside of the hollow barrel
                      (24+j,24+k,36+k,36+j)))
    return mesh(name,vertices,faces,material)

def foundation():
    bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=.68,radius2=.62,
                                    depth=.09,location=(0,0,.045))
    finish(bpy.context.object,'Low moss ground','Ground · Muted Moss')
    for i,angle in enumerate((.3,1.3,2.15,3.2,4.15,5.15)):
        pebble(f'Foundation rock {i+1}',(.59*math.cos(angle),.51*math.sin(angle),.11),
               (.17,.14,.15))
    # A single flared stump grows through the ground instead of standing on legs.
    levels=[(-.11,.43,.40),(.12,.40,.37),(.35,.34,.32),
            (.67,.31,.29),(.95,.35,.32)]
    sides=12;vertices=[];faces=[]
    for z,rx,ry in levels:
        for j in range(sides):
            angle=math.tau*j/sides
            wobble=1+.035*math.sin(3*angle+z*2)
            vertices.append((rx*math.cos(angle)*wobble,
                             .03+ry*math.sin(angle)*wobble,z))
    for i in range(len(levels)-1):
        for j in range(sides):
            a=i*sides+j;b=i*sides+(j+1)%sides
            faces.append((a,b,b+sides,a+sides))
    mesh('Rooted living stump',vertices,faces,'Timber · Bark')
    # Roots spread across the soil and descend into it near the stones.
    for index,angle in enumerate((.3,1.65,3.05,4.25,5.35)):
        x,y=math.cos(angle),math.sin(angle)
        organic_tube(f'Growing root {index+1}',
            [(x*.22,y*.19,.38),(x*.36,y*.32,.22),
             (x*.49,y*.43,.10),(x*.53,y*.47,-.12)],
            .13,.045,'Timber · Bark',11)
    # One small side shoot makes the stump read as living wood.
    organic_tube('Side branch',[(.24,.18,.61),(.41,.28,.70),
                               (.54,.32,.84),(.59,.33,.97)],
                 .10,.035,'Timber · Bark',9)
    organic_tube('Side branch twig',[(.46,.30,.77),(.60,.39,.78),
                                    (.69,.40,.84)],
                 .05,.018,'Timber · Bark',8)

def deck_and_banner():
    # A plain bark collar reads as the cut edge of a hollow stump, not a castle.
    annulus('Rounded stump rim',(0,0,.94),.43,.32,.12,'Timber · Highlight',12)
    annulus('Dark inner bark',(0,0,.955),.34,.29,.07,'Timber · Shadow',12)
    # The front is -Y. A swallowtail flag hangs from the cut edge.
    y=-.415
    mesh('Plum swallowtail banner',[(-.17,y,.88),(.17,y,.88),(.17,y,.23),
         (0,y,.34),(-.17,y,.23)],[(0,1,2,3,4)],'Banner · Plum')
    beam('Banner top rod',(-.20,y,.89),(.20,y,.89),.025,'Timber · Bark')
    # A flat ivory mushroom mark stays readable at tower scale.
    mesh('Banner mushroom cap',[(-.105,y-.012,.61),(-.08,y-.012,.66),
         (-.03,y-.012,.69),(.04,y-.012,.69),(.09,y-.012,.64),
         (.11,y-.012,.60)],[(0,1,2,3,4,5)],'Emblem · Bone')
    mesh('Banner mushroom stem',[(-.025,y-.018,.61),(.028,y-.018,.61),
         (.028,y-.018,.46),(-.025,y-.018,.46)],[(0,1,2,3)],'Emblem · Bone')

def mortar():
    """A hollow-looking purple barrel that tilts toward the front-right."""
    rear=Vector((-.12,.09,.91))
    front=Vector((.28,-.22,1.40))
    direction=(front-rear).normalized()
    moving=[]
    moving.append(hollow_barrel('Hollow purple mortar barrel',rear,front,
                                .21,.28,.065,'Mortar · Plum'))
    # The rear remains visually seated inside the timber ring.
    moving.append(beam('Mortar saddle',(-.13,.10,.88),(.12,-.05,1.03),.15,
                       'Timber · Bark',8))
    moving.append(annulus('Wide bone muzzle',front,.33,.215,.13,
                          'Mortar · Bone Rim',12,direction))
    # Dark back of the chamber is recessed below the open rim.
    moving.append(annulus('Recessed dark bore',rear+direction*.035,.14,.01,.012,
                          'Mortar · Dark Interior',12,direction))
    return moving,front,direction

foundation()
deck_and_banner()
mortar_parts,muzzle,muzzle_direction=mortar()
mushroom('Left ground mushroom',(-.50,-.38,.18),.24,.34)
mushroom('Right ground mushroom',(.53,.18,.17),.17,.31)
before={obj.name for obj in model.objects}
mushroom('Rear deck mushroom',(-.36,.18,.95),.18,.25)
corner_mushroom=[obj for obj in model.objects if obj.name not in before]
# The barrel pivots from inside the hollow wooden drum. The corner mushroom
# belongs to that rotating assembly; the ring and hanging banner stay fixed.
pivot=bpy.data.objects.new('MortarPivot',None)
model.objects.link(pivot);pivot.location=(0,0,.94);pivot.empty_display_size=.13
pivot['purpose']='Rotate around local Z to aim the barrel and corner mushroom together.'
bpy.context.view_layer.update()
for part in mortar_parts+corner_mushroom:
    part.parent=pivot
    part.matrix_parent_inverse=pivot.matrix_world.inverted()
emitter=bpy.data.objects.new('SporeEmitter',None)
model.objects.link(emitter);emitter.location=muzzle+muzzle_direction*.08
emitter.empty_display_size=.06
emitter.parent=pivot;emitter.matrix_parent_inverse=pivot.matrix_world.inverted()
emitter['purpose']='Socket for later spore particles; no particle mesh is baked into this tower.'

# Keep the barrel, corner mushroom and muzzle socket under one pivot in Unity.
bpy.ops.object.select_all(action='DESELECT')
for part in model.objects:part.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(MODEL),use_selection=True,
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,
    object_types={'MESH','EMPTY'},use_mesh_modifiers=True)
bpy.ops.object.select_all(action='DESELECT')

# Review studio only; no green spores are modeled into the tower.
studio=bpy.data.collections.new('PREVIEW STUDIO · not part of tower')
bpy.context.scene.collection.children.link(studio)
def studio_object(obj):
    for collection in list(obj.users_collection):collection.objects.unlink(obj)
    studio.objects.link(obj);return obj
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.04))
floor=studio_object(bpy.context.object)
floor_mat=bpy.data.materials.new('Studio · Charcoal')
floor_mat.diffuse_color=(.043,.044,.052,1);floor_mat.use_nodes=True
floor_mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.043,.044,.052,1)
floor.data.materials.append(floor_mat)
for position,energy,size,color in [((3,-4,5),360,4,(1,.86,.72)),
                                   ((-3,-1,3),170,3,(.72,.74,1)),
                                   ((1,3,4),260,3,(.87,.60,1))]:
    bpy.ops.object.light_add(type='AREA',location=position)
    light=studio_object(bpy.context.object)
    light.data.energy=energy;light.data.shape='DISK';light.data.size=size
    light.data.color=color
    light.rotation_euler=(Vector((0,0,.95))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(2.6,-4.7,2.35))
camera=studio_object(bpy.context.object)
camera.rotation_euler=(Vector((0,0,.92))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.type='ORTHO';camera.data.ortho_scale=2.6
scene=bpy.context.scene;scene.camera=camera
scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=True
scene.render.resolution_x=1000;scene.render.resolution_y=1000
scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'SB_T3_SporeMortar.blend'))
if '--render' in sys.argv:
    scene.render.filepath=str(PREVIEW);bpy.ops.render.render(write_still=True)
print('SPORE_MORTAR_OK',len(model.objects),'editable model parts')
