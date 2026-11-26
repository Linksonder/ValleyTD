import bpy, os
root=os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.open_mainfile(filepath=os.path.join(root,'SB_T1_P1_SporeBolt.blend'))
o=next(o for o in bpy.data.objects if o.name.startswith('SporeBolt •'))
bpy.ops.object.select_all(action='DESELECT')
o.select_set(True)
bpy.context.view_layer.objects.active=o
o.animation_data_clear()
o.location=(0,0,0)
o.scale=(1,1,1)
out=os.path.abspath(os.path.join(root,'../../../Assets/ValleyTD/Shared/Resources/Projectiles'))
os.makedirs(out,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'SporeBolt.fbx'),use_selection=True,object_types={'MESH'},bake_anim=False,axis_forward='-Z',axis_up='Y',add_leaf_bones=False)
