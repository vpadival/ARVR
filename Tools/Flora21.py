import bpy,sys,struct,math
from mathutils import Vector
f=open(sys.argv[-1],"wb")
P=struct.Struct('<9f')
for i in range(23):
 far=i>=13
 if far:i-=13
 name=((('Distant crown ' if far else 'Broadleaf ')+f'{i+1:02d}') if i<6 else f'Coconut palm {i-5:02d}' if i<10 else ['Sword fern','Underbrush','Bougainvillea'][i-10])
 o=bpy.data.objects['PH2 source | '+name];m=o.data
 if far:
  o=o.copy();o.data=m.copy();bpy.context.scene.collection.objects.link(o)
  mod=o.modifiers.new("Distance","DECIMATE");mod.ratio=.61 if i<6 else .18
  bpy.context.view_layer.update();m=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
 print(name,len(m.loop_triangles),[round(x,2) for x in o.bound_box[0]],[(a.name,[round(x,3) for x in a.diffuse_color[:3]]) for a in m.materials][:4])
 f.write(struct.pack('<i',len(m.loop_triangles)))
 for t in m.loop_triangles:
  c=m.materials[t.material_index].diffuse_color
  for j in (0,2,1):
   v=m.vertices[t.vertices[j]];p=v.co;n=v.normal if t.use_smooth else t.normal
   f.write(P.pack(p.x,p.z,p.y,n.x,n.z,n.y,*c[:3]))
f.close()



