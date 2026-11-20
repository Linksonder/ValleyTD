import bpy, os
root=os.path.dirname(os.path.abspath(__file__))
for filename in ['SporeBolt.blend', 'SporeBolt-Preview.blend']:
    bpy.ops.wm.open_mainfile(filepath=os.path.join(root, filename))
    trail=[o for o in bpy.data.objects if o.name.startswith('Flight mote')]
    for o in trail:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root, filename))
    print(filename, ': removed', len(trail), 'flight motes')
    if filename=='SporeBolt-Preview.blend':
        bpy.context.scene.frame_set(14)
        bpy.context.scene.render.filepath=os.path.join(root, 'SporeBolt-flight.png')
        bpy.ops.render.render(write_still=True)
