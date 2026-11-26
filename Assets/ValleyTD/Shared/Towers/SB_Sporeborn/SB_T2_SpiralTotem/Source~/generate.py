"""Build the second Sporeborn tower: a rooted spiral totem with mushroom crown.

Run with Blender: blender --background --python generate.py -- --render
The editable .blend and preview are the review targets; Unity setup comes later.
"""
import bpy
import math
import random
import sys
from pathlib import Path
from mathutils import Vector

random.seed(42)
SOURCE = Path(__file__).resolve().parent
ROOT = next(folder for folder in SOURCE.parents if (folder / 'ProjectSettings').is_dir())
PREVIEW = ROOT / 'artifacts' / 'SporebornSpiralTotem-preview.png'
PREVIEW.parent.mkdir(exist_ok=True)
MODEL = SOURCE.parent / 'Models' / 'SB_T2_SpiralTotem.fbx'
MODEL.parent.mkdir(exist_ok=True)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
model = bpy.data.collections.new('SPOREBORN · Spiral Totem')
bpy.context.scene.collection.children.link(model)

COLORS = {
    'Wood · Heartwood': (.42, .21, .095),
    'Wood · Light Edge': (.64, .36, .18),
    'Wood · Deep Cut': (.28, .13, .06),
    'Vine · Olive': (.48, .51, .19),
    'Moss · Muted': (.38, .45, .16),
    'Mushroom · Violet': (.55, .20, .55),
    'Mushroom · Orchid Rim': (.69, .32, .67),
    'Mushroom · Ivory Stem': (.91, .80, .69),
    'Glyph · Bone': (.91, .76, .57),
    'Stone · Slate': (.35, .36, .38),
}
materials = {}
for name, color in COLORS.items():
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (*color, 1)
    bsdf.inputs['Roughness'].default_value = .82
    materials[name] = mat

def finish(obj, name, material):
    """Put a primitive in the editable model collection with one palette material."""
    obj.name = name
    for collection in list(obj.users_collection):
        collection.objects.unlink(obj)
    model.objects.link(obj)
    obj.data.materials.append(materials[material])
    return obj

def mesh(name, vertices, faces, material):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    model.objects.link(obj)
    obj.data.materials.append(materials[material])
    return obj

def beam(name, start, end, radius, material, sides=7, taper=1):
    """Make one low-poly wood, root or vine segment between two points."""
    a, b = Vector(start), Vector(end)
    direction = b - a
    bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=radius,
                                    radius2=radius*taper, depth=direction.length,
                                    location=(a+b)/2)
    obj = bpy.context.object
    obj.rotation_euler = direction.to_track_quat('Z', 'Y').to_euler()
    return finish(obj, name, material)

def organic_tube(name,points,start_radius,end_radius,material,sides=10,steps=4):
    """One continuous, gently curved mesh for antlers, roots and climbing vine."""
    controls=[Vector(point) for point in points]
    samples=[]
    for segment in range(len(controls)-1):
        a=controls[max(0,segment-1)]
        b=controls[segment];c=controls[segment+1]
        d=controls[min(len(controls)-1,segment+2)]
        for step in range(steps):
            t=step/steps
            samples.append(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+
                                 (-a+3*b-3*c+d)*t*t*t))
    samples.append(controls[-1])
    vertices=[];faces=[]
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

def stone(name, center, scale):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1, location=center)
    obj = bpy.context.object
    obj.scale = scale
    return finish(obj, name, 'Stone · Slate')

def mushroom(name, center, radius, stem_height):
    """Reuse the faction's pointed cap silhouette, sized for this totem."""
    x, y, z = center
    beam(name+' · Ivory stem', (x,y,z), (x,y,z+stem_height), radius*.20,
         'Mushroom · Ivory Stem', 10)
    top = z + stem_height
    profile = [(0,.54),(.22,.50),(.48,.40),(.73,.25),(1,0),(.98,-.06),(.7,-.12),(.25,-.14)]
    sides = 16
    vertices = []
    for r, h in profile:
        for j in range(sides):
            angle = math.tau*j/sides
            vertices.append((x+radius*r*math.cos(angle),
                             y+radius*r*math.sin(angle), top+radius*h))
    faces = []
    for i in range(len(profile)-1):
        for j in range(sides):
            a=i*sides+j; b=i*sides+(j+1)%sides
            faces.append((a,b,b+sides,a+sides))
    cap = mesh(name+' · Violet cap', vertices, faces, 'Mushroom · Violet')
    cap.data.materials.append(materials['Mushroom · Orchid Rim'])
    for poly in cap.data.polygons:
        if poly.index//sides == 4:
            poly.material_index = 1

def main_trunk():
    """A broad upright trunk with a separate, rotating stag-antler crown."""
    levels = [(-.10,.32,.31),(.13,.30,.29),(.42,.28,.28),
              (.88,.255,.24),(1.35,.23,.21),(1.73,.205,.19)]
    vertices=[];faces=[];sides=10
    for z,rx,ry in levels:
        for j in range(sides):
            angle=math.tau*j/sides
            vertices.append((rx*math.cos(angle),ry*math.sin(angle)+.05,z))
    for i in range(len(levels)-1):
        for j in range(sides):
            a=i*sides+j;b=i*sides+(j+1)%sides
            faces.append((a,b,b+sides,a+sides))
    faces.append(tuple((len(levels)-1)*sides+j for j in range(sides)))
    mesh('Upright carved trunk',vertices,faces,'Wood · Heartwood')
    antler_parts=[beam('Top cut rim',(0,.05,1.73),(0,.05,1.78),
                       .25,'Wood · Light Edge',12)]
    # The curved outer beams and two upward tines on each side read as antlers.
    for side in (-1,1):
        label='Left' if side<0 else 'Right'
        points=[(side*.17,.06,1.68),(side*.36,.05,1.83),
                (side*.59,.04,2.02),(side*.72,.04,2.25),
                (side*.70,.04,2.46),(side*.58,.04,2.64)]
        antler_parts.append(organic_tube(f'{label} sweeping antler',points,
                                         .145,.055,'Wood · Heartwood',10,5))
        antler_parts.append(organic_tube(f'{label} lower tine',
            [(side*.37,.05,1.84),(side*.55,-.02,1.89),
             (side*.66,-.04,2.04),(side*.66,-.05,2.18)],
            .082,.025,'Wood · Heartwood',9,4))
        antler_parts.append(organic_tube(f'{label} upper tine',
            [(side*.63,.04,2.11),(side*.83,.02,2.22),
             (side*.92,.02,2.37)],
            .067,.022,'Wood · Heartwood',9,4))
        # Small faceted knots blend the tine joins into the main antler.
        for knot_index,center in enumerate(((side*.37,.05,1.84),
                                            (side*.63,.04,2.11),
                                            (side*.70,.04,2.46))):
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,
                                                   location=center)
            knot=bpy.context.object;knot.scale=(.09,.075,.095)
            antler_parts.append(finish(knot,f'{label} antler knot {knot_index+1}',
                                       'Wood · Heartwood'))
    return antler_parts

def roots_and_vine():
    """More rounded roots and a continuous olive vine wrapping the wood."""
    for index, angle in enumerate((.0,1.25,2.5,3.7,5.0)):
        dx,dy=math.cos(angle),math.sin(angle)
        joints=[(dx*.14,dy*.14+.05,.63),(dx*.26,dy*.23+.05,.48),
                (dx*.37,dy*.34+.05,.28),(dx*.55,dy*.47+.05,-.045)]
        organic_tube(f'Rounded exposed root {index+1}',joints,.13,.065,
                     'Wood · Heartwood',10,5)
    # Two foreground roots emerge from the trunk, cross the soil and taper away.
    for side in (-1,1):
        organic_tube(f'Front growing root {"left" if side<0 else "right"}',
            [(side*.14,-.17,.38),(side*.22,-.25,.27),
             (side*.32,-.33,.17),(side*.39,-.38,-.15)],
            .12,.045,'Wood · Heartwood',12,6)
    vine=[(-.32,-.13,.46),(-.21,-.30,.69),(.04,-.32,.87),
          (.30,-.23,1.10),(.31,.05,1.36),(.17,.23,1.61)]
    organic_tube('Continuous climbing vine',vine,.105,.07,
                 'Vine · Olive',12,5)

def ground_details():
    bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=.57,radius2=.51,
                                    depth=.09,location=(0,0,.045))
    finish(bpy.context.object,'Subtle moss ground','Moss · Muted')
    for i, angle in enumerate((.25,1.25,2.35,3.50,4.55,5.55)):
        stone(f'Foundation rock {i+1}',(.54*math.cos(angle),.46*math.sin(angle),.11),
              (.12+random.random()*.06,.11,.12+random.random()*.06))

ground_details()
antler_parts=main_trunk()
roots_and_vine()
before={obj.name for obj in model.objects}
mushroom('Crown mushroom',(0,.05,1.78),.31,.24)
antler_parts.extend(obj for obj in model.objects if obj.name not in before)
# Spin the entire antler crown and its mushroom while the trunk stays fixed.
pivot=bpy.data.objects.new('AntlerPivot',None)
model.objects.link(pivot);pivot.location=(0,.05,1.72);pivot.empty_display_size=.13
pivot['purpose']='Rotate local Z to turn the stag antlers and crown mushroom.'
bpy.context.view_layer.update()
for part in antler_parts:
    part.parent=pivot
    part.matrix_parent_inverse=pivot.matrix_world.inverted()
# Side mushrooms grow from short timber nubs, never float beside the trunk.
beam('Left companion support',(-.22,-.13,.74),(-.46,-.20,.69),.11,
     'Wood · Heartwood',7,.8)
beam('Right companion support',(.22,-.11,1.03),(.44,-.12,.98),.10,
     'Wood · Heartwood',7,.8)
mushroom('Left companion',(-.46,-.20,.69),.19,.23)
mushroom('Right companion',(.44,-.12,.98),.17,.21)

# Export the antler pivot and its children as an FBX hierarchy for Unity.
bpy.ops.object.select_all(action='DESELECT')
for part in model.objects:part.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(MODEL),use_selection=True,
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,
    object_types={'MESH','EMPTY'},use_mesh_modifiers=True)
bpy.ops.object.select_all(action='DESELECT')

# The studio is kept out of the model collection and is only for visual review.
studio=bpy.data.collections.new('PREVIEW STUDIO · not exported')
bpy.context.scene.collection.children.link(studio)
def studio_object(obj):
    for collection in list(obj.users_collection):
        collection.objects.unlink(obj)
    studio.objects.link(obj)
    return obj
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.04))
floor=studio_object(bpy.context.object)
floor_mat=bpy.data.materials.new('Studio · Charcoal')
floor_mat.diffuse_color=(.045,.045,.055,1)
floor_mat.use_nodes=True
floor_mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.045,.045,.055,1)
floor.data.materials.append(floor_mat)
for position,energy,size,color in [((3,-4,5),380,4,(1,.85,.69)),
                                   ((-3,-1,3),180,3,(.75,.75,1)),
                                   ((1,3,4),260,3,(.86,.6,1))]:
    bpy.ops.object.light_add(type='AREA',location=position)
    light=studio_object(bpy.context.object)
    light.data.energy=energy;light.data.shape='DISK';light.data.size=size
    light.data.color=color
    light.rotation_euler=(Vector((0,0,1.1))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(3.0,-5.4,2.8))
camera=studio_object(bpy.context.object)
camera.rotation_euler=(Vector((0,0,1.3))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.type='ORTHO';camera.data.ortho_scale=3.5
scene=bpy.context.scene;scene.camera=camera
scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=True
scene.render.resolution_x=1000;scene.render.resolution_y=1000
scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'SB_T2_SpiralTotem.blend'))
if '--render' in sys.argv:
    scene.render.filepath=str(PREVIEW)
    bpy.ops.render.render(write_still=True)
print('SPIRAL_TOTEM_OK',len(model.objects),'editable model parts')
