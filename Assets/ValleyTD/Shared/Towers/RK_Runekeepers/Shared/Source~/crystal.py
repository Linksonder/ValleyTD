"""Runekeeper faceted crystal; independent mesh/pivot for animation."""
import bpy,math
def create_crystal(name,material,location=(0,0,1.91)):
 verts=[(0,0,-.36)]+[(math.cos(i*math.tau/6)*.19,math.sin(i*math.tau/6)*.19,0) for i in range(6)]+[(0,0,.42)]
 faces=[]
 for i in range(6):
  j=1+i;k=1+(i+1)%6;faces.extend([(0,k,j),(j,k,7)])
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
 obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);obj.location=location;obj.data.materials.append(material);return obj
