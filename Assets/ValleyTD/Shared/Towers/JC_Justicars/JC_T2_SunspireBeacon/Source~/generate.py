"""Generate the editable Sunspire Beacon; Unity FBX export is explicit.

Run with Blender --background --python <this file>. Add -- --render for the
optional PNG, or -- --export to export the reviewed model. Importing this module creates no objects and writes no files.
Blender coordinates are metres, Z-up, with the decorated front facing -Y.
"""
import sys
from pathlib import Path
import bpy
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
sys.path.insert(0, str(SOURCE.parents[1] / 'Shared/Source~'))
from materials import create_palette
from masonry import create_stone_course, ring_radius, STONE_HEIGHT, STONE_DEPTH, JOINT
from flag import create_flag
from lantern import create_lantern
from trim import create_band
from export import export_batched

from sun_beacon import create_beacon

MOTION_MESHES = ('Faceted sunlight crystal', 'Lower orbit', 'Upper orbit', 'Crown orbit')


def export_beacon(palette):
    names = {obj.name for obj in bpy.context.scene.objects if obj.type == 'MESH'}
    missing = set(MOTION_MESHES) - names
    if missing:
        raise RuntimeError('Missing Sunspire animation meshes: ' + ', '.join(sorted(missing)))
    return export_batched(palette, SOURCE.parent / 'Models/SunspireBeacon.fbx', 'Sunspire',
                          separate=MOTION_MESHES)


def build_masonry(palette):
    """Build a squat circular beacon from normal-size stone courses.

    This is a new design, not a scaled starter. Sixteen stones form the wider
    foot/coping; fourteen form the wall. Three wall courses keep it low. The
    door and stairs are deliberately absent: this is a beacon/altar, not a fort.
    Return the actual top deck height so the crystal assembly can sit on it.
    """
    # Course centres use the shared stone height and joint gap. Increasing the
    # stone count widens the ring without stretching any individual block.
    create_stone_course('Foundation block', palette, 16, STONE_HEIGHT / 2)
    for course in range(3):
        z = STONE_HEIGHT / 2 + (course + 1) * (STONE_HEIGHT + JOINT)
        create_stone_course(f'Wall course {course + 1}', palette, 14, z,
                            stagger=course % 2 == 1)
    coping_z = STONE_HEIGHT / 2 + 4 * (STONE_HEIGHT + JOINT)
    create_stone_course('Coping block', palette, 16, coping_z)
    create_stone_course('Battlement block', palette, 16,
                        coping_z + STONE_HEIGHT + JOINT, every=2)
    # Dark backing only shows through the joints; no stretched visible stones.
    bpy.ops.mesh.primitive_cylinder_add(vertices=56, radius=ring_radius(14) + .05,
                                       depth=.42, location=(0, 0, .35))
    mortar = bpy.context.object
    mortar.name = 'Mortar behind wall joints'
    mortar.data.materials.append(palette['Mortar'])
    # Return the measured top surface to keep the altar attached if courses
    # are added or removed later.
    deck_z = coping_z + STONE_HEIGHT / 2 + .003
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=ring_radius(16) - .035,
                                       depth=.035, location=(0, 0, deck_z - .018))
    deck = bpy.context.object
    deck.name = 'Stone altar deck'
    deck.data.materials.append(palette['Limestone'])
    # Match trim facets to the sixteen-stone coping; a twelve-sided band clips it.
    for name, material, height, z in [
        ('Blue coping ribbon', palette['Royal Blue'], .028, .572),
        ('Gold coping edge', palette['Gold'], .012, .554),
    ]:
        band = create_band(name, material, radius=ring_radius(16) + STONE_DEPTH / 2 + .006,
                           height=height, z=z, sides=16)
        band.rotation_euler.z = 3.141592653589793 / 16
    return deck_z


def build_tower(palette):
    """Assemble the new masonry, existing trait decorations and crystal crown."""
    deck_z = build_masonry(palette)
    wall_front = -(ring_radius(14) + STONE_DEPTH / 2 + .012)
    create_flag('Sunspire banner', palette['Royal Blue'], palette['Gold'],
                palette['Gold Highlight'], location=(0, wall_front, .39),
                width=.30, height=.32)
    # Same lantern model as the starter, placed on this tower's own wall surface.
    for name, position, angle in [
        ('West lantern', (-.38, -.51, .40), 0),
        ('East lantern', (.38, -.51, .40), 0),
        ('Side lantern', (.64, .02, .40), 1.570796),
    ]:
        lantern = create_lantern(name, palette, location=position, scale=.85)
        lantern.rotation_euler.z = angle
    # The crystal and rings are static meshes here; loop motion belongs in Unity.
    create_beacon(palette, deck_z=deck_z, crystal_height=.70)
    return deck_z


def setup_studio():
    """Add preview-only lighting/camera after export; return configured scene."""
    for position, energy, size in [((3, -4, 6), 500, 4), ((-3, -1, 4), 230, 3)]:
        bpy.ops.object.light_add(type='AREA', location=position)
        light = bpy.context.object
        light.data.energy = energy
        light.data.size = size
    bpy.ops.object.camera_add(location=(2.8, -4.2, 2.8))
    camera = bpy.context.object
    camera.rotation_euler = (Vector((0, 0, .88)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = 2.35
    scene = bpy.context.scene
    scene.camera = camera
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.render.resolution_x = scene.render.resolution_y = 1000
    scene.render.resolution_percentage = 100
    scene.world.color = (.12, .12, .12)
    return scene


def main(render=False, export_fbx=False):
    """Build/save the Blender design; export FBX only when explicitly requested.

    Shape iteration is Blender-first. --export is a separate, intentional step
    after review, so running a preview cannot silently reimport a Unity model.
    """
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    palette = create_palette()
    build_tower(palette)
    triangles = None
    if export_fbx:
        triangles = export_beacon(palette)
    scene = setup_studio()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / 'JC_T2_SunspireBeacon.blend'))
    if render:
        scene.render.filepath = str(next(folder for folder in SOURCE.parents if (folder / 'ProjectSettings').is_dir()) / 'artifacts/SunspireBeaconBlender.png')
        bpy.ops.render.render(write_still=True)
    print('SUNSPIRE_BLENDER_READY; Unity FBX unchanged' if triangles is None else f'SUNSPIRE_EXPORTED: {triangles} triangles')


if __name__ == '__main__':
    if '--export-current' in sys.argv:
        palette = {material.name: material for material in bpy.data.materials
                   if material.name.startswith('Justicar ')}
        print(f'SUNSPIRE_EXPORTED: {export_beacon(palette)} triangles')
    else:
        main(render='--render' in sys.argv, export_fbx='--export' in sys.argv)
