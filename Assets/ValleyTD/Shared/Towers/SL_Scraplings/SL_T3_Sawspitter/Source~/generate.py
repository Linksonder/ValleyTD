"""Build the third Scraplings tower: a motor-driven spinning saw launcher."""
from pathlib import Path
import sys
SOURCE=Path(__file__).resolve().parent
sys.path.insert(0,str(SOURCE.parents[1]/'Shared/Source~'))
from art import *

foundation()
box('Engine plinth',(0,.02,.48),(.66,.59,.17),'Iron')
box('Timber motor housing',(0,.12,.79),(.54,.43,.57),'Timber',moving=True)
box('Iron motor lid',(0,.12,1.10),(.59,.48,.10),'Iron edge',moving=True)
box('Orange lid repair',(0,.12,1.17),(.24,.22,.045),'Orange',moving=True)
rivet((0,.12,1.205),(0,0,1),True)
for side in [-1,1]:
 box('Housing vertical brace',(side*.255,.09,.78),(.065,.47,.51),'Cut wood',moving=True)
 for z in [.62,.92]:rivet((side*.25,-.16,z),moving=True)
# Feed slot and a low forward chute establish its projectile direction.
box('Saw feed rail',(.17,-.29,.77),(.26,.65,.10),'Iron',moving=True)
for x in [.03,.31]:box('Orange feed rail',(x,-.30,.84),(.045,.64,.055),'Orange',moving=True)
gear_panel((.12,-.455,.44),.33)
lantern((-.36,-.10,.96),blue=True)
# Rotor plane is XZ with its axle along Blender Y / Unity Z.
center=Vector((.21,-.185,1.10));radius=.36;count=12;thickness=.047
vertices=[]
for y in [-thickness/2,thickness/2]:
 for i in range(count*4):
  angle=math.tau*i/(count*4);r=radius if i%4 in [0,1] else radius+.075
  vertices.append(tuple(center+Vector((math.sin(angle)*r,y,math.cos(angle)*r))))
faces=[];n=count*4
faces.extend([tuple(reversed(range(n))),tuple(range(n,2*n))])
for i in range(n):faces.append((i,(i+1)%n,(i+1)%n+n,i+n))
mesh=bpy.data.meshes.new('Twelve broad saw teeth');mesh.from_pydata(vertices,[],faces);mesh.update()
saw=bpy.data.objects.new('Spinning saw blade',mesh);bpy.context.collection.objects.link(saw);finish(saw,'Spinning saw blade','Bolt',True);saw['spin']=True
bpy.context.view_layer.objects.active=saw;saw.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');saw.select_set(False)
o=ring('Saw recessed hub',center+Vector((0,-.04,0)),.135,.042,'Iron',(math.pi/2,0,0),True);o['spin']=True
o=cone('Orange drive hub',center+Vector((0,-.09,0)),.095,.06,'Orange',n=8,moving=True);o.rotation_euler.x=math.pi/2;o['spin']=True
o=cone('Axle bolt',center+Vector((0,-.135,0)),.041,.035,'Iron edge',n=6,moving=True);o.rotation_euler.x=math.pi/2;o['spin']=True
for side in [-1,1]:
 box('Motor vent',(side*.12,.354,.84),(.065,.025,.24),'Iron',moving=True)
beam('Rear exhaust stack',(-.20,.26,1.12),(-.20,.26,1.34),.075,'Iron',True)
cone('Exhaust cap',(-.20,.26,1.36),.075,.04,'Iron edge',n=6,moving=True)
export(SOURCE.parent,'ScraplingSawspitter','Scrapling Sawspitter')
