"""Blender-first Sanctuary of Grace, the third Justicar tower.

Import is safe. Run -- --render for a preview; FBX output requires --export.
Units are metres, Z-up, with the decorated front facing Blender -Y.
"""
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
sys.path.insert(0, str(SOURCE.parents[1]/'Shared/Source~'))
from materials import create_palette
from masonry import create_straight_stone, create_stone, create_stone_course, ring_radius, STONE_HEIGHT, JOINT
from pointed_arch import create_pointed_arch
from roof import create_gabled_roof
from flag import create_flag
from lantern import create_lantern
from emblem import create_star
from export import export_batched


def box(name, position, size, material):
    """Create a local non-masonry detail; wall stones use the shared brick API."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    return obj


def stone(name, palette, position, index, angle=0):
    """Place a standard stone, cycling the established limestone shades."""
    colors = ('Limestone','Limestone','Limestone Edge','Limestone Shade')
    return create_straight_stone(name, palette[colors[index%4]], position, angle)


def beam(name, start, end, width, depth, material):
    """Make a straight trim/tracery segment between two points in metres."""
    start, end = Vector(start), Vector(end)
    obj = box(name,(start+end)/2,(width,depth,(end-start).length),material)
    obj.rotation_euler=(end-start).to_track_quat('Z','Y').to_euler()
    return obj


def build_foundation(palette):
    """Build the reference's rounded lower keep and two projecting side piers."""
    create_stone_course('Round foundation',palette,16,.065)
    count=14
    radius=ring_radius(count)
    for course in range(4):
        offset=math.pi/count if course%2 else 0
        for index in range(count):
            angle=index*math.tau/count+offset
            # Leave room at the front for the entrance, not a full square wall.
            distance=abs((angle+math.pi/2+math.pi)%math.tau-math.pi)
            if distance<.44:
                continue
            color=('Limestone','Limestone','Limestone Edge','Limestone Shade')[index%4]
            create_stone('Round keep block',palette[color],radius,angle,.205+course*.14)
    create_stone_course('Curved coping',palette,16,.765)
    # Front crenels belong to the projecting piers; keep the door canopy clear.
    for index in (0,2,4,6,8):
        create_stone('Rear curved battlement',palette['Limestone Edge'],
                     ring_radius(16),index*math.tau/16,.905)
    bpy.ops.mesh.primitive_cylinder_add(vertices=56,radius=.61,depth=.56,location=(0,0,.42))
    bpy.context.object.name='Keep mortar backing'
    bpy.context.object.data.materials.append(palette['Mortar'])
    bpy.ops.mesh.primitive_cylinder_add(vertices=48,radius=.61,depth=.04,location=(0,0,.81))
    bpy.context.object.name='Keep stone deck'
    bpy.context.object.data.materials.append(palette['Limestone'])
    box('Entrance masonry backing',(0,-.60,.48),(.56,.06,.68),palette['Limestone'])
    for side in (-1,1):
        x=side*.62
        for course in range(4):
            z=.205+course*.14
            for y in (-.49,-.17):
                stone('Pier front/back',palette,(x,y,z),course)
            for xx in (x-.16,x+.16):
                stone('Pier side',palette,(xx,-.33,z),course,math.pi/2)
        for y in (-.49,-.17):
            stone('Pier coping',palette,(x,y,.765),0)
            stone('Pier crenel',palette,(x,y,.905),0)
        box('Pier top slab',(x,-.33,.812),(.44,.48,.035),palette['Limestone'])
        # Pilaster feet give the flanking wings their own silhouette.
        for y in (-.49,-.17):
            stone('Pier footing',palette,(x,y,.065),0)
    create_pointed_arch('Pointed oak entrance',palette,(0,-.706,.14),.40,.53,palette['Oak'])
    for x in (-.105,0,.105):
        box('Door plank seam',(x,-.722,.34),(.006,.006,.34),palette['Oak'])
    for x in (-.045,.045):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8,ring_count=4,radius=.012,location=(x,-.733,.42))
        bpy.context.object.name='Gold double-door handle'
        bpy.context.object.data.materials.append(palette['Gold'])
    for step in range(3):
        top=.13-step*.035
        box('Entrance step',(0,-.83-step*.095,top/2),(.48,.24,top),palette['Limestone Edge'])
    # The reference has a small blue canopy above the entrance.
    create_gabled_roof('Entrance blue canopy',palette,center_y=-.55,eave_z=.84,
                       ridge_z=.98,half_width=.25,columns=2,rows=2)


def build_upper_chapel(palette):
    """Build a shallow, narrow shrine instead of the previous long church nave."""
    for course in range(4):
        z=.88+course*.14
        for side in (-1,1):
            for index,y in enumerate((-.10,.15)):
                stone('Chapel side wall',palette,(side*.245,y,z),index+course,math.pi/2)
            stone('Chapel front jamb',palette,(side*.245,-.22,z),course)
        for index,x in enumerate((-.125,.125)):
            stone('Chapel rear wall',palette,(x,.28,z),index+course)
    vertices=[(-.325,-.30,1.36),(.325,-.30,1.36),(0,-.30,1.82),
              (-.325,.36,1.36),(.325,.36,1.36),(0,.36,1.82)]
    mesh=bpy.data.meshes.new('Compact chapel gable')
    mesh.from_pydata(vertices,[],[(0,1,2),(5,4,3),(0,3,4,1),(1,4,5,2),(2,5,3,0)])
    mesh.update()
    gable=bpy.data.objects.new('Compact chapel gable',mesh)
    bpy.context.collection.objects.link(gable)
    mesh.materials.append(palette['Limestone'])
    width,height,base=.31,.65,.88
    front=-.312
    create_pointed_arch('Sanctuary amber window',palette,(0,front,base),width,height,palette['Amber Glass'])
    # Gold glazing borders and branched tracery follow the pointed window.
    profile=[(-width/2,0),(width/2,0),(width/2,height*.58),
             (width*.34,height*.83),(0,height),(-width*.34,height*.83),(-width/2,height*.58)]
    for index,(x,z) in enumerate(profile):
        xx,zz=profile[(index+1)%len(profile)]
        beam('Window gold lining',(x,front-.055,base+z),(xx,front-.055,base+zz),.012,.014,palette['Gold'])
    beam('Window centre mullion',(0,front-.06,base+.02),(0,front-.06,base+.40),.015,.016,palette['Gold'])
    for side in (-1,1):
        beam('Branched window tracery',(0,front-.06,base+.40),
             (side*.105,front-.06,base+.54),.015,.016,palette['Gold'])
    beam('Window low crossbar',(-.14,front-.06,base+.23),(.14,front-.06,base+.23),.012,.016,palette['Gold'])
    create_gabled_roof('Compact blue chapel roof',palette,center_y=.04,
                       eave_z=1.42,ridge_z=1.84,half_width=.38,columns=4,rows=4)
    for side in (-1,1):
        beam('Stone gable edging',(side*.34,-.30,1.41),(0,-.30,1.84),.047,.055,palette['Limestone Edge'])
    create_star('Roof guiding star',palette['Gold'],palette['Gold Highlight'],location=(0,-.315,1.975),radius=.10)
    box('Star finial mount',(0,-.315,1.875),(.035,.035,.07),palette['Gold'])
    # Blue side awnings are supported by small stone lean-to wings.
    for side in (-1,1):
        vertices=[]
        for y in (-.09,.29):
            vertices.extend([(side*.27,y,.90),(side*.53,y,.90),
                             (side*.53,y,.97),(side*.27,y,1.15)])
        mesh=bpy.data.meshes.new('Side wing support')
        mesh.from_pydata(vertices,[],[(0,1,2,3),(7,6,5,4),(0,4,5,1),
                                     (1,5,6,2),(2,6,7,3),(3,7,4,0)])
        mesh.update()
        support=bpy.data.objects.new('Stone side wing support',mesh)
        bpy.context.collection.objects.link(support)
        mesh.materials.append(palette['Limestone'])
        for row in range(2):
            for column in range(2):
                tile=box('Blue side awning tile',(side*(.30+row*.13),-.01+column*.15,1.15-row*.09),
                         (.18,.145,.035),palette['Royal Blue'])
                tile.rotation_euler.y=side*.60


def build_tower(palette):
    """Assemble the round keep, shallow shrine, projecting piers and banners."""
    # The keep and chapel are this design's own geometry. Shared helpers only
    # provide consistent stone dimensions and small decorative components.
    build_foundation(palette)
    build_upper_chapel(palette)
    for side in (-1,1):
        create_flag('Pier front banner',palette['Royal Blue'],palette['Gold'],
                    palette['Gold Highlight'],location=(side*.62,-.588,.47),width=.22,height=.36)
    # A third banner on the visible flank matches the wrap-around heraldry.
    flag=create_flag('Right flank banner',palette['Royal Blue'],palette['Gold'],
                     palette['Gold Highlight'],location=(.865,-.30,.47),width=.20,height=.34)
    flag.rotation_euler.z=math.pi/2


def setup_studio():
    """Add preview-only lights and camera after optional FBX export."""
    for position,energy in [((3,-4,6),550),((-3,-1,4),280)]:
        bpy.ops.object.light_add(type='AREA',location=position)
        bpy.context.object.data.energy=energy
        bpy.context.object.data.size=4
    bpy.ops.object.camera_add(location=(2.5,-5.5,2.8))
    camera=bpy.context.object
    camera.rotation_euler=(Vector((0,0,1.00))-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO';camera.data.ortho_scale=2.6
    scene=bpy.context.scene;scene.camera=camera
    scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
    scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
    scene.world.color=(.12,.12,.12)
    return scene


def main(render=False,export_fbx=False):
    """Save the Blender design; only write a Unity model with explicit --export."""
    # Export before adding the preview studio so camera and lights stay out of
    # the FBX; save the .blend afterwards for direct visual editing.
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    palette=create_palette();build_tower(palette)
    if export_fbx:
        export_batched(palette,SOURCE.parent/'Models/SanctuaryOfGrace.fbx','Sanctuary')
    scene=setup_studio();bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'JC_T3_SanctuaryOfGrace.blend'))
    if render:
        scene.render.filepath=str(next(folder for folder in SOURCE.parents if (folder / 'ProjectSettings').is_dir())/'artifacts/SanctuaryOfGraceBlender.png')
        bpy.ops.render.render(write_still=True)
    print('SANCTUARY_BLENDER_READY; Unity export '+('written' if export_fbx else 'not requested'))


if __name__=='__main__':
    main(render='--render' in sys.argv,export_fbx='--export' in sys.argv)
