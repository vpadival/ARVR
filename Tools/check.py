import bpy,json,sys,numpy as np
from pathlib import Path
from mathutils.bvhtree import BVHTree
from mathutils import Vector
p=Path(sys.argv[-1]);out=p/'Exported_Assets'
s=bpy.context.scene;D=bpy.data
assert len(D.scenes)==1 and not D.actions and len(D.images)>=21
assert all(i.packed_file for i in D.images if i.source=='FILE')
data=json.loads((out/'Horizon.json').read_text())
report={}
for a in data['assets']:
 bpy.ops.object.select_all(action='DESELECT')
 bpy.ops.wm.fbx_import(filepath=str(out/a['path']),use_custom_normals=True)
 o=bpy.context.selected_objects[0];me=o.data;key=a['name']
 vs=np.array([(o.matrix_world@v.co)[:] for v in me.vertices])
 used=vs[np.unique([x.vertex_index for x in me.loops])]
 low,high=used.min(0)[[0,2,1]],used.max(0)[[0,2,1]]
 if max(abs(low-a['boundsMin']).max(),abs(high-a['boundsMax']).max())>.002:
  print('UNUSED',key,len(vs)-len(used),low,high)
  a['boundsMin']=low.tolist();a['boundsMax']=high.tolist()
 assert np.isfinite(vs).all() and me.uv_layers and me.materials
 report[key]=dict(triangles=len(me.loop_triangles),size=np.ptp(vs,axis=0).tolist(),min=vs.min(0).tolist(),max=vs.max(0).tolist(),slots=len(me.materials),degenerate=sum(t.area<1e-12 for t in me.loop_triangles))
 if key=='Terrain_Collision':tree=BVHTree.FromPolygons(vs.tolist(),[list(f.vertices) for f in me.polygons])
 if key in ('Raceway','PitRoad'):print(key,vs[0],me.polygons[0].normal)
for k in ['Raceway','PitRoad']:
 hits=[]
 for v in D.objects['VR17_'+k].data.vertices:
  pt=v.co
  loc=tree.ray_cast(Vector((pt.x,pt.y,pt.z+100)),(0,0,-1))[0]
  if loc:hits.append(loc.z-pt.z)
 print(k,len(hits),max(hits),sum(h>0 for h in hits))
(p/'Documentation'/'Roundtrip.json').write_text(json.dumps(report,indent=1))


(out/'Horizon.json').write_text(json.dumps(data,indent=2),encoding='utf8')
