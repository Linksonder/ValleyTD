"""Generate the Justicar starter from its shared body and trait decorations.

Run using Blender --background --python <this file>. Add -- --render for a PNG.
Importing the generator is safe: scene reset/export only happen inside main().
"""
import sys
from pathlib import Path
import bpy
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
sys.path[:0] = [str(SOURCE), str(SOURCE.parents[1] / 'Shared/Source~')]
from materials import create_palette
from watchtower_body import create_body
from flag import create_flag
from lantern import create_lantern
from trim import create_band
from export import export_batched


def build_tower(palette):
    """Return shared body objects after adding this starter's restrained regalia."""
    # The recovered watchtower shape stays local to this tower; only the
    # heraldry, wall lights and trim are reused by other Justicar generators.
    body = create_body(palette)
    create_flag('Justicar Banner', palette['Royal Blue'], palette['Gold'], palette['Gold Highlight'])
    create_band('Gold crown trim', palette['Gold'], radius=.437, height=.021, z=.9)
    create_lantern('West wall lantern', palette, location=(-.255, -.31, .69), scale=.85)
    create_lantern('East wall lantern', palette, location=(.255, -.31, .69), scale=.85)
    return body


def setup_studio():
    """Set up the preview camera and light after gameplay mesh export."""
    bpy.ops.object.light_add(type='AREA', location=(3, -4, 6))
    bpy.context.object.data.energy = 550
    bpy.context.object.data.size = 4
    bpy.ops.object.camera_add(location=(2.3, -3.2, 2.3))
    camera = bpy.context.object
    camera.rotation_euler = (Vector((0, 0, .65)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = 2
    scene = bpy.context.scene
    scene.camera = camera
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.render.resolution_x = scene.render.resolution_y = 1000
    scene.render.resolution_percentage = 100
    scene.world.color = (.12, .12, .12)
    return scene


def main(render=False):
    """Generate fixed-name outputs; source parts remain editable in the .blend."""
    # Rebuild from an empty scene so repeated runs produce the same source file.
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    palette = create_palette()
    build_tower(palette)
    # This established starter always updates its FBX. The two newer designs
    # require --export, allowing their Blender silhouette to be reviewed first.
    triangles = export_batched(palette, SOURCE.parent / 'Models/JusticarWatchtower.fbx', 'Justicar')
    scene = setup_studio()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / 'JC_T1_Watchtower.blend'))
    if render:
        scene.render.filepath = str(next(folder for folder in SOURCE.parents if (folder / 'ProjectSettings').is_dir()) / 'artifacts/JusticarStyledBlender.png')
        bpy.ops.render.render(write_still=True)
    print(f'JUSTICAR_GENERATED: {triangles} exported triangles')


if __name__ == '__main__':
    main(render='--render' in sys.argv)
