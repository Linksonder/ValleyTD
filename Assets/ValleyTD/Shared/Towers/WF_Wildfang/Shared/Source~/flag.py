"""Trait-specific cloth shapes. No scene reset or export side effects."""
import bpy

def create_flag(name,verts,faces,material):
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
 obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);obj.data.materials.append(material);return obj


def hanging_pennant(name, width, top_z, bottom_z, y, cloth, emblem, center_x=0):
 """Create a red swallowtail banner and a simple ivory paw emblem."""
 import math
 from mathutils import Vector
 top=top_z; bottom=bottom_z; x=center_x; half=width/2
 banner=create_flag(name,[(x-half,y,top),(x+half,y,top),
                          (x+half*.88,y,bottom),(x,y,bottom+.12),
                          (x-half*.88,y,bottom)],[(0,1,2,3,4)],cloth)
 def pad(label,cx,cz,sx,sz):
  verts=[];faces=[]
  for depth in (0,.018):
   for i in range(10):
    a=i*math.tau/10;verts.append((cx+math.cos(a)*sx,y-.008-depth,cz+math.sin(a)*sz))
  faces.append(tuple(range(9,-1,-1)))
  faces.append(tuple(range(10,20)))
  for i in range(10):faces.append((i,(i+1)%10,(i+1)%10+10,i+10))
  return create_flag(label,verts,faces,emblem)
 middle=(top+bottom)/2+.01
 pieces=[banner,pad(name+' paw',x,middle,width*.17,width*.13)]
 for dx,dz in [(-.25,.13),(-.09,.20),(.09,.20),(.25,.13)]:
  pieces.append(pad(name+' toe',x+width*dx,middle+width*dz,width*.058,width*.07))
 return pieces
