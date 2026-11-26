import bpy, os
root=os.path.dirname(os.path.abspath(__file__))
for filename in ['SB_T1_P1_SporeBolt.blend','SB_T1_P1_SporeBolt_Preview.blend']:
    bpy.ops.wm.open_mainfile(filepath=os.path.join(root,filename))
    for o in bpy.data.objects:
        cloud=o.name.startswith('Burst cloud')
        spark=o.name.startswith('Burst spark')
        spike=o.name.startswith('Impact spike')
        if not (cloud or spark or spike):
            continue
        if cloud:
            for v in o.data.vertices:
                v.co *= .65
        elif spark:
            for v in o.data.vertices:
                v.co *= .65
        else:
            for v in o.data.vertices:
                v.co *= .6
        action=o.animation_data.action
        for layer in action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for curve in bag.fcurves:
                        for point in curve.keyframe_points:
                            old=point.co.x
                            if old>=24:
                                new=24+(old-24)*(.36 if cloud else .45)
                                delta=new-old
                                point.co.x=new
                                point.handle_left.x+=delta
                                point.handle_right.x+=delta
                            if curve.data_path=='location':
                                factor=.58 if curve.array_index<2 else .7
                                point.co.y*=factor
                                point.handle_left.y*=factor
                                point.handle_right.y*=factor
                        curve.update()
        if spark and int(o.name.rsplit(' ',1)[-1])%2:
            o.hide_render=True
            o.hide_viewport=True
    for m in bpy.context.scene.timeline_markers:
        if m.name=='SPORE BURST': m.frame=29
        if m.name=='DISSIPATED': m.frame=40
    text=bpy.data.texts.get('READ ME • SporeBolt')
    if text:
        text.write('\nRefined burst: ~42% narrower spread, smaller cloud puffs, half the sparks. Cloud gone by frame 40 (~0.67 seconds after impact).\n')
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,filename))
    if filename=='SB_T1_P1_SporeBolt_Preview.blend':
        bpy.context.scene.frame_set(29)
        bpy.context.scene.render.filepath=os.path.join(root,'SB_T1_P1_SporeBolt_impact.png')
        bpy.ops.render.render(write_still=True)
