"""Build the second Scraplings tower: a low-slung, oversized scrap cannon."""
from pathlib import Path
import sys
SOURCE=Path(__file__).resolve().parent
sys.path.insert(0,str(SOURCE.parents[1]/'Shared/Source~'))
from art import *

foundation()
# Squat fixed carriage, chunky riveted trunnions and orange repair caps.
for side in [-1,1]:
 box('Heavy carriage cheek',(side*.31,-.02,.66),(.14,.44,.43),'Iron')
 box('Timber cheek upright',(side*.37,.22,.67),(.15,.16,.59),'Timber')
 box('Orange upright cap',(side*.37,.22,.99),(.19,.20,.07),'Orange')
 for z in [.54,.72]:rivet((side*.39,-.255,z))
 axle=cone('Hex trunnion',(side*.40,-.04,.78),.105,.075,'Iron edge',n=8);axle.rotation_euler.y=math.pi/2
 rivet((side*.45,-.04,.78),(side,0,0))
gear_panel((.23,-.455,.38),.31)
o=box('Slanted orange loading ramp',(-.23,-.48,.30),(.18,.47,.07),'Orange');o.rotation_euler.x=.75
# Hollow barrel: ten-sided outer shell, thick muzzle, visible dark inner bore.
axis=Vector((0,-1,.32)).normalized();origin=Vector((0,.10,.83));length=.97
verts=[];faces=[];n=10
for radius,along in [(.205,-.24),(.275,length),(.195,length),(.15,.30)]:
 for i in range(n):
  angle=math.tau*i/n;p=Vector((math.cos(angle)*radius,math.sin(angle)*radius,along))
  p=axis.to_track_quat('Z','Y')@p+origin;verts.append(p)
for ring_index in range(3):
 for i in range(n):a=ring_index*n+i;b=ring_index*n+(i+1)%n;faces.append((a,b,b+n,a+n))
faces.append(tuple(range(3*n,4*n)))
mesh=bpy.data.meshes.new('Hollow ten sided barrel');mesh.from_pydata(verts,[],faces);mesh.update()
barrel=bpy.data.objects.new('Oversized hollow cannon',mesh);bpy.context.collection.objects.link(barrel);finish(barrel,'Oversized hollow cannon','Iron',True)
# Recalculate the authored shell outward, including the recessed bore cap.
bpy.context.view_layer.objects.active=barrel;barrel.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');barrel.select_set(False)
for distance,radius,mat in [(.05,.222,'Orange'),(.65,.275,'Orange'),(.95,.29,'Iron edge')]:
 center=origin+axis*distance;o=ring('Barrel reinforcing band',center,radius,.036,mat,moving=True);o.rotation_euler=axis.to_track_quat('Z','Y').to_euler()
box('Barrel top salvage strip',(0,-.18,1.12),(.115,.59,.045),'Orange',moving=True)
cone('Yaw turntable',(0,.05,.49),.26,.12,'Iron edge',n=10,moving=True)
for x in [-.10,.10]:
 cone('Stored cannonball',(x,.30,.51),.08,.14,'Iron',r2=.035,n=8)
box('Empty gunner step',(-.23,.19,.52),(.24,.25,.08),'Cut wood')
beam('Gunner control lever',(-.25,.18,.59),(-.25,.12,.82),.025,'Iron edge')
cone('Lever knob',(-.25,.12,.84),.043,.06,'Cut wood',n=6)
lantern((-.46,.20,.76))
export(SOURCE.parent,'ScraplingBoomcannon','Scrapling Boomcannon')
