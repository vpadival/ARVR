import bpy,sys,struct
from mathutils import Vector
from collections import defaultdict
s=bpy.data.scenes['PROJECT HORIZON | Stage 6'];bpy.context.window.scene=s
root=s.objects['MR7 | DRIVE CONTROLS']
root.animation_data_clear();root.constraints.clear()
for k in root.keys():
 if k.startswith(('susp_','body_','travel_m','steer_deg')):root[k]=0.
for o in root.children_recursive:
 for m in o.modifiers:
  if m.type=='BEVEL':m.segments=min(2,m.segments)
  if m.type=='SUBSURF':m.levels=min(1,m.levels)
 if o.type=='CURVE':o.data.bevel_resolution=min(o.data.bevel_resolution,2)
root.matrix_world.identity()
bpy.context.view_layer.update();g=bpy.context.evaluated_depsgraph_get()
inverse=root.evaluated_get(g).matrix_world.inverted()
def xyz(p):return p.x,p.z,-p.y
parts=defaultdict(lambda:defaultdict(list))
pivots={}
pack=struct.Struct('<6f').pack
for o in root.children_recursive:
 if o.type not in ['MESH','CURVE','FONT','SURFACE'] or o.hide_render:continue
 e=o.evaluated_get(g);m=e.to_mesh()
 if not m:continue
 name='Body';pivot=Vector()
 parent=o.parent
 while parent!=root and parent:
  desc=parent.name
  if 'Spin axle' in desc or 'Steering knuckle' in desc or 'Steering wheel rotation' in desc:
   name='Steering' if 'wheel rotation' in desc else ('Wheel' if 'Spin axle' in desc else 'Hub')+desc[:2]
   pivot=(inverse@parent.evaluated_get(g).matrix_world).translation
   break
  parent=parent.parent
 pivots[name]=xyz(pivot)
 mat=inverse@e.matrix_world;nm=mat.to_3x3().inverted_safe().transposed()
 if 'Instrument cluster' in o.name and o.type=='FONT':e.to_mesh_clear();continue
 flip=o.type=='FONT' and 'sidewall' not in o.name
 if flip:
  print('Glyph',o.name,o.data.body[:40],xyz(mat.translation))
  from mathutils import Matrix
  mat=mat@Matrix.Scale(-1,4,(1,0,0))
  nm=mat.to_3x3().inverted_safe().transposed()
 normals=m.corner_normals
 for t in m.loop_triangles:
  if t.area<1e-11:continue
  surface=e.material_slots[t.material_index].material

  data=parts[name][surface]
  for j in ((0,1,2) if flip else (0,2,1)):
   p=mat@m.vertices[t.vertices[j]].co-pivot;n=(nm@normals[t.loops[j]].vector).normalized()
   data.append(pack(*xyz(p),*xyz(n)))
 e.to_mesh_clear()
with open(sys.argv[-1],'wb') as f:
 def num(i):f.write(struct.pack('<i',i))
 def string(t):
  b=t.encode();num(len(b));f.write(b)
 num(len(parts))
 for key,d in parts.items():
  print(key,pivots[key],sum(len(x) for x in d.values())//3)
  string(key);f.write(struct.pack('<3f',*pivots[key]));num(len(d))
  for a,v in d.items():
   string(a.name)
   p=next(n for n in a.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
   f.write(struct.pack('<6f',*a.diffuse_color[:3],*[p.inputs[i].default_value for i in ['Metallic','Roughness','Emission Strength']]))
   num(len(v));f.write(b''.join(v))


