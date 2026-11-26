import bpy,os,math
from mathutils import Vector
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'../..'))
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
items=[('Paladin',-1.4,'artifacts/PaladinReference.obj'),('Wildfang',0,'Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Models/WF_T1_Lookout.fbx'),('Runekeeper',1.4,'Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Models/RK_T1_Runekeeper.fbx')]
for label,x,path in items:
 before=set(bpy.context.scene.objects)
 if path.endswith('.obj'):bpy.ops.wm.obj_import(filepath=os.path.join(root,path),forward_axis='NEGATIVE_Z',up_axis='Y')
 else:bpy.ops.import_scene.fbx(filepath=os.path.join(root,path))
 imported=set(bpy.context.scene.objects)-before
 for o in imported:
  if o.parent not in imported:o.location.x+=x
 bpy.ops.object.text_add(location=(x,.85,-.12),rotation=(math.pi/2,0,math.pi));o=bpy.context.object;o.data.body=label;o.data.align_x='CENTER';o.data.size=.14;o.data.extrude=.002
bpy.ops.object.light_add(type='AREA',location=(2,3,6));bpy.context.object.data.energy=650;bpy.context.object.data.size=5
bpy.ops.object.light_add(type='AREA',location=(-3,-2,3));bpy.context.object.data.energy=300;bpy.context.object.data.size=4
bpy.ops.object.camera_add(location=(0,7,3.5));camera=bpy.context.object;camera.rotation_euler=(Vector((0,0,.65))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=4.7
scene=bpy.context.scene;scene.camera=camera;scene.world.color=(.12,.12,.12);scene.render.engine='CYCLES';scene.cycles.samples=32;scene.render.resolution_x=1200;scene.render.resolution_y=650;scene.render.resolution_percentage=100;scene.render.film_transparent=True;bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,'Tools/Blender/TowerScaleComparison.blend'));scene.render.filepath=os.path.join(root,'artifacts/TowerScaleComparison.png');bpy.ops.render.render(write_still=True)
print('TOWER_SCALE_COMPARISON_OK')

