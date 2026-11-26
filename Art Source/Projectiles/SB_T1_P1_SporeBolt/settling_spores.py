import bpy, os, random, math
from mathutils import Vector
root=os.path.dirname(os.path.abspath(__file__))
random.seed(21)
def key(o,f,loc,scale):
    o.location=loc
    o.scale=(scale,)*3
    o.keyframe_insert(data_path='location',frame=f)
    o.keyframe_insert(data_path='scale',frame=f)
for filename in ['SB_T1_P1_SporeBolt.blend','SB_T1_P1_SporeBolt_Preview.blend']:
    bpy.ops.wm.open_mainfile(filepath=os.path.join(root,filename))
    random.seed(21)
    m=bpy.data.materials.get('Burst • translucent drifting spores')
    if not m: m=bpy.data.materials.new('Burst • translucent drifting spores')
    m.use_nodes=True
    m.diffuse_color=(.72,.035,.34,.24)
    nodes=m.node_tree.nodes
    nodes.clear()
    out=nodes.new('ShaderNodeOutputMaterial')
    transparent=nodes.new('ShaderNodeBsdfTransparent')
    p=nodes.new('ShaderNodeBsdfPrincipled')
    p.inputs['Base Color'].default_value=(.72,.035,.34,1)
    p.inputs['Roughness'].default_value=.9
    mix=nodes.new('ShaderNodeMixShader')
    m.node_tree.links.new(transparent.outputs[0],mix.inputs[1])
    m.node_tree.links.new(p.outputs[0],mix.inputs[2])
    m.node_tree.links.new(mix.outputs[0],out.inputs['Surface'])
    for frame,opacity in [(1,0),(23,0),(25,.32),(29,.26),(34,.13),(40,0)]:
        mix.inputs[0].default_value=opacity
        mix.inputs[0].keyframe_insert(data_path='default_value',frame=frame)
    if hasattr(m,'surface_render_method'): m.surface_render_method='DITHERED'
    for o in list(bpy.data.objects):
        cloud=o.name.startswith('Burst cloud')
        spark=o.name.startswith('Burst spark')
        if not(cloud or spark): continue
        o.animation_data_clear()
        o.hide_viewport=False
        o.hide_render=False
        i=int(o.name.rsplit(' ',1)[-1])
        angle=i*math.tau/(12 if cloud else 14)+random.uniform(-.2,.2)
        radius=random.uniform(.23,.53) if cloud else random.uniform(.35,.7)
        direction=Vector((math.cos(angle),math.sin(angle),0))
        side=Vector((-math.sin(angle),math.cos(angle),0))
        height=random.uniform(.13,.3) if cloud else random.uniform(.2,.42)
        if cloud:
            o.data.materials.clear()
            o.data.materials.append(m)
            # Fewer overlapping puffs; each reads as a soft spore pocket.
            if i%3==0:
                o.hide_viewport=True
                o.hide_render=True
        key(o,1,(0,0,.15),0)
        key(o,24,(0,0,.15),0)
        key(o,27,direction*radius*.7+Vector((0,0,height)),.65 if cloud else .8)
        key(o,31,direction*radius+side*.035+Vector((0,0,height*.7)),.85 if cloud else .65)
        key(o,36,direction*(radius+.07)+side*.09+Vector((0,0,.07)),.6 if cloud else .45)
        key(o,40,direction*(radius+.1)+side*.12+Vector((0,0,.025)),0)
        o['motion']='Radial scatter, sideways drift, then settle to ground; no rising plume.'
    text=bpy.data.texts.get('READ ME • SporeBolt')
    if text: text.write('\nSettling spore revision: translucent puffs (peak opacity 32%), radial scatter and downward drift. Gone at frame 40.\n')
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,filename))
    if filename=='SB_T1_P1_SporeBolt_Preview.blend':
        for frame,label in [(29,'impact'),(36,'settling')]:
            bpy.context.scene.frame_set(frame)
            bpy.context.scene.render.filepath=os.path.join(root,'SporeBolt-'+label+'.png')
            bpy.ops.render.render(write_still=True)
