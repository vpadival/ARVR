import bpy,sys
from pathlib import Path
from mathutils import Vector
p=Path(sys.argv[-1]);s=bpy.context.scene;cam=s.camera
print(s.name,len(s.objects),len(bpy.data.meshes),len(bpy.data.actions),[(o.name,o.dimensions[:]) for o in s.objects if o.name.startswith('VR17_')][:15],flush=True)
assert all(i.packed_file for i in bpy.data.images if i.source=='FILE')
s.cycles.samples=10;s.cycles.use_denoising=True;s.cycles.max_bounces=3;s.render.resolution_percentage=85
s.view_settings.exposure=.55
for name,pos,tar,lens in [('F09',None,None,40),('Garage',(-53,-31,10.8),(-66,-55,8.6),47),('Southpoint',(310,-1520,1950),(270,190,28),39)]:
 if pos:
  cam.location=pos;cam.rotation_euler=(Vector(tar)-Vector(pos)).to_track_quat('-Z','Y').to_euler();cam.data.lens=lens
 s.render.filepath=str(p/(name+'.png'));bpy.ops.render.render(write_still=True)


