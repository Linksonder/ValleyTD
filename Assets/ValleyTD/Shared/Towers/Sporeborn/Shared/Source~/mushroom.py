"""Reusable Sporeborn mushroom cap, stem, gills and spots."""
import math,random
import bpy
from mathutils import Vector
profile=[(0,.37),(.18,.36),(.4,.31),(.65,.22),(.84,.12),(1,0),(.985,-.055),(.8,-.17),(.5,-.28),(.15,-.29),(0,-.25)]
def surface(x,y):
 r=math.sqrt(x*x+y*y)
 for i in range(5):
  a,z=profile[i];b,w=profile[i+1]
  if a<=r<=b:return z+(w-z)*(r-a)/(b-a)
 return 0
def create_mushroom(name,center,radius,stem_height,spots=12,*,mesh,tube,materials,cap_height=1,peak=0,spot_scale=1,shape_profile=None,straight_stem=False):
 x,y,z=center;cap_z=z+stem_height;stem_r=radius*.255
 if straight_stem:
  tube(name+' · Straight stem',[(x,y,z+.02),(x,y,cap_z-.03)],[stem_r,stem_r],'Stem · Warm Cream',12)
 else:
  tube(name+' · Curved stem',[(x,y,z),(x+.035,y-.015,z+stem_height*.22),(x-.04,y+.018,z+stem_height*.65),(x,y,cap_z-.03)],[stem_r*1.35,stem_r,stem_r*.84,stem_r*1.18],'Stem · Warm Cream',12)
 cap_profile=shape_profile or profile
 n=32 if radius>.4 else 16;verts=[];faces=[]
 for r,h in cap_profile:
  for j in range(n):
   a=j*math.tau/n;w=1+.035*math.sin(3*a)+.018*math.cos(7*a)
   verts.append((x+radius*(r*math.cos(a)*w+.06*h),y+radius*r*math.sin(a)*w,cap_z+radius*(h*cap_height+peak*(1-r)**2)))
 for k in range(len(cap_profile)-1):
  for j in range(n):faces.append((k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j))
 cap=mesh(name+' · Umbrella cap',verts,[tuple(reversed(f)) for f in faces],'Cap · Royal Violet')
 for m in ['Rim · Orchid','Gills · Amber Glow','Cap · Plum Shadow','Spots · Soft Ivory']:cap.data.materials.append(materials[m])
 for p in cap.data.polygons:
  ring=p.index//n;p.material_index=1 if ring in (4,5) else 2 if ring>=6 else 3 if ring==0 else 0
 for j in range(n):
  a=j*math.tau/n;da=.012
  mesh(name+f' · Gill {j:02}',[(x+radius*r*math.cos(a+d),y+radius*r*math.sin(a+d),cap_z-radius*(.28 if r<.7 else .07)) for r,d in [(.2,-da),(.96,-da),(.96,da),(.2,da)]],[(3,2,1,0)],'Stem · Golden Highlight')
 # Project each spot vertex onto the cap itself, avoiding floating or clipped decals.
 bpy.context.view_layer.update()
 depsgraph=bpy.context.evaluated_depsgraph_get()
 for i in range(spots):
  a=i*2.399963+.2;r=.18+.64*math.sqrt((i+.5)/spots)
  cx,cy=r*math.cos(a),r*math.sin(a);size=random.uniform(.07,.11)*spot_scale
  coords=[(cx,cy)]+[(cx+math.cos(t*math.tau/7)*size,cy+math.sin(t*math.tau/7)*size*.75) for t in range(7)]
  vertices=[]
  for xx,yy in coords:
   px=x+radius*xx;py=y+radius*yy
   hit,location,normal,face,obj,matrix=bpy.context.scene.ray_cast(depsgraph,Vector((px,py,cap_z+radius*3)),Vector((0,0,-1)))
   height=location.z+.015 if hit else cap_z+radius*surface(xx,yy)*cap_height+.015
   vertices.append((px,py,height))
  mesh(name+f' · Ivory spot {i:02}',vertices,[(0,j+1,(j+1)%7+1) for j in range(7)],'Spots · Soft Ivory')
 return cap_z
