import bpy,sys,numpy as np
from pathlib import Path
D=bpy.data
out=Path(sys.argv[-1]).resolve()/'Textures';out.mkdir(exist_ok=True,parents=True)
s=D.scenes.new('Baking');bpy.context.window.scene=s
s.render.engine='CYCLES';s.cycles.samples=2;s.render.bake.margin=2
bpy.ops.mesh.primitive_plane_add(size=1)
o=bpy.context.object
for key,n,span in [('Track','SPC | Basalt race asphalt',4),('Pit','SPC | Pit lane asphalt',4),('Shoulder','SPC | Weathered basalt shoulder',4),('Gravel','SPC | Volcanic gravel',4),('Carbon','H9 | Satin pre-preg carbon twill',.35),('Tire','H9 | Slick rubber',.4)]:
 m=D.materials[n].copy();o.data.materials.clear();o.data.materials.append(m)
 o.data.transform(__import__('mathutils').Matrix.Scale(span/(max(v.co.x for v in o.data.vertices)*2),4))
 t=m.node_tree;p=next(a for a in t.nodes if a.type=='BSDF_PRINCIPLED');target=next(a for a in t.nodes if a.type=='OUTPUT_MATERIAL').inputs[0]
 tex=t.nodes.new('ShaderNodeTexImage');t.nodes.active=tex
 for suffix,inp in [('Normal',None),('BaseColor','Base Color'),('Metallic','Metallic'),('Roughness','Roughness')]:
  a=p.inputs[inp] if inp else None
  size=512 if not a or a.links else 8
  im=D.images.new(key+suffix,size,size,alpha=False);tex.image=im
  if suffix!='BaseColor':im.colorspace_settings.name='Non-Color'
  if a:
   em=t.nodes.new('ShaderNodeEmission')
   if a.links:t.links.new(a.links[0].from_socket,em.inputs[0])
   else:
    v=a.default_value;em.inputs[0].default_value=(v,v,v,1) if isinstance(v,float) else v
   t.links.new(em.outputs[0],target)
  bpy.ops.object.bake(type='EMIT' if a else 'NORMAL')
  im.filepath_raw=str(out/(key+'_'+suffix+'.png'));im.file_format='PNG';im.save()
  print('MAP',key,suffix,np.array(im.pixels[:]).reshape(-1,4)[:,:3].mean(0),flush=True)
