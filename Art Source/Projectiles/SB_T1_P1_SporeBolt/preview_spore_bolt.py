import bpy, os
from mathutils import Vector
root = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.open_mainfile(filepath=os.path.join(root, 'SB_T1_P1_SporeBolt.blend'))
scene = bpy.context.scene
scene.frame_set(1)
scene.render.fps = 24
scene.sync_mode = 'FRAME_DROP'
# Side-on view makes the direction of travel and the impact easy to read.
camera = scene.camera
camera.location = (-1.2, -7, 2.9)
camera.rotation_euler = (Vector((-1.2, 0, .6))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.ortho_scale = 4.8
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            space.region_3d.view_perspective = 'CAMERA'
            space.region_3d.view_camera_zoom = 0
            space.overlay.show_overlays = False
            space.shading.type = 'MATERIAL'
            space.shading.use_scene_world = False
            space.shading.use_scene_lights = False
            space.shading.studiolight_rotate_z = .4
            space.show_gizmo = False
# Linear travel keeps the shot moving at a constant speed.
o=bpy.data.objects.get('SporeBolt • 80 triangles')
if o and o.animation_data and o.animation_data.action:
    action=o.animation_data.action
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    if curve.data_path == 'location':
                        for point in curve.keyframe_points:
                            point.interpolation = 'LINEAR'
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root, 'SB_T1_P1_SporeBolt_Preview.blend'))
if not bpy.app.background:
    def play():
        for window in bpy.context.window_manager.windows:
            for area in window.screen.areas:
                if area.type == 'VIEW_3D':
                    with bpy.context.temp_override(window=window, area=area):
                        bpy.ops.screen.animation_play()
                    return None
        return 1.0
    bpy.app.timers.register(play, first_interval=2)
