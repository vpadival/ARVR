import bpy,sys,re,json,math,numpy as np
from mathutils import Vector,Matrix
from pathlib import Path
from collections import defaultdict
D=bpy.data;C=bpy.context;O=D.objects
base=Path(sys.argv[-1]).resolve();out=base/'Exported_Assets'
for name in ['Models','Audio','Textures']:(out/name).mkdir(parents=True,exist_ok=True)
for name in ['Blender_Source','Documentation','Tools','UnityProject','Builds']:(base/name).mkdir(exist_ok=True)
s=D.scenes['HORIZON_MAIN_TITLES'];C.window.scene=s;s.frame_set(721)
I=Matrix.Identity(4);T=Matrix.Translation
def xyz(v):return [float(v[i]) for i in (0,2,1)]
def pose(M):
 return dict(position=xyz(M.translation),forward=xyz(M.col[1].xyz.normalized()),up=xyz(M.col[2].xyz.normalized()),scale=xyz(M.to_scale()))
def msg(*v):print('VR17',*v,flush=True)
road=O['SPC | 15 m racing surface']
V=np.array([v.co[:] for v in road.data.vertices]).reshape(-1,5,3)
line=V[:,2];height=line[:,2]
root=O['H9 | 01 / KESTREL F09 • vehicle root']
grid=root.matrix_world.translation.copy()
i=np.argmin(np.linalg.norm(line[:,:2]-grid.xy,axis=1))
f=Vector(line[i+1]-line[i-1]).normalized();right=Vector(V[i,0]-V[i,-1]).normalized();up=right.cross(f).normalized()
assert up.z>0
origin=Vector(line[i]);spawn=Matrix((f.cross(up),f,up)).transposed().to_4x4()
spawn.translation=up*.045
manifest=dict(source=bpy.data.filepath,originBlender=list(origin),axes='Unity (X,Z,Y) after subtracting Blender origin, metre units, +Z forward',spawn=pose(spawn),garage08=pose(T(-origin)@O['SPC10 | Garage bay 08 linked shell'].matrix_world),track=dict(length=float(np.linalg.norm(np.diff(line,axis=0),axis=1).sum()),width=float(np.linalg.norm(V[0,0]-V[0,-1])),minZ=float(height.min()),maxZ=float(height.max()),closure=float(np.linalg.norm(line[0]-line[-1])),maxCrossSlope=float(abs(V[:,0,2]-V[:,-1,2]).max()/15)),assets=[],placements=[],materials=[],audio=[],wheels=[])
msg(manifest)
for snd in D.sounds:
 if any(x in snd.name for x in ['Powertrain','Garage','Ignition','Coast','Wind']):
  file='Audio/'+snd.name.split('| ')[1]+'.wav'
  raw=snd.packed_file.data;assert raw[:4]==b'RIFF'
  (out/file).write_bytes(raw);manifest['audio'].append(file)
car=[o for o in s.objects if any(c.name.startswith('F09 | 09') for c in o.users_collection)]
for o in car:
 o.animation_data_clear()
 if o.type=='EMPTY':
  o.rotation_mode='XYZ';o.rotation_euler=(0,0,0)
  if o==root or 'Sprung chassis' in o.name:o.location=(0,0,0)
  if 'Suspension travel' in o.name:o.location.z=.361 if 'F' in o.name else .371
 for m in o.modifiers:
  if m.type=='BEVEL':m.segments=min(m.segments,2)
C.view_layer.update();g=C.evaluated_depsgraph_get()
msg('root',root.matrix_world,'car',len(car))
assert root.matrix_world.translation.length<.01
vr=D.scenes.new('Southpoint | VR preparation');vr.unit_settings.system='METRIC'
groups=defaultdict(list);offsets={};copies=[];lookup={};srcs=defaultdict(list)
keys=dict(zip(['SPC | Basalt race asphalt','SPC | Pit lane asphalt','SPC | Weathered basalt shoulder','SPC | Volcanic gravel','H9 | Satin pre-preg carbon twill','H9 | Slick rubber','PH | Land / volcanics and sand'],['Track','Pit','Shoulder','Gravel','Carbon','Tire','Terrain']))
def mat(m):
 if m in lookup:return lookup[m]
 name='H17_'+str(len(lookup)).zfill(3)+'_'+re.sub('[^a-zA-Z0-9]+','_',m.name)[-42:]
 a=D.materials.new(name);lookup[m]=a
 p=next((x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) if m.node_tree else None
 col=list(m.diffuse_color[:3]);metal=m.metallic;rough=m.roughness
 if p:
  if not p.inputs['Base Color'].links:col=list(p.inputs['Base Color'].default_value[:3])
  metal=p.inputs['Metallic'].default_value;rough=p.inputs['Roughness'].default_value
 a.diffuse_color=(*col,1);a.metallic=metal;a.roughness=rough;a.use_nodes=True
 q=a.node_tree.nodes.get('Principled BSDF')
 for n,v in [('Base Color',(*col,1)),('Metallic',metal),('Roughness',rough)]:q.inputs[n].default_value=v
 manifest['materials'].append(dict(name=name,source=m.name,color=col,metallic=metal,roughness=rough,texture=keys.get(m.name,'')))
 return a
def add(k,o,M):
 e=o.evaluated_get(g);me=D.meshes.new_from_object(e,depsgraph=g)
 if not me or not me.polygons:return
 me.transform(M)
 if M.determinant()<0:me.flip_normals()
 for j,v in enumerate(list(me.materials)):
  if v:me.materials[j]=mat(e.material_slots[j].material or v)
 if not me.materials:me.materials.append(mat(D.materials['H9 | Duct shadows and chassis fittings']))
 ob=D.objects.new('part',me);vr.collection.objects.link(ob);groups[k].append(ob);srcs[k].append(o.name)
def chain(o):
 while o:
  yield o;o=o.parent
for o in car:
 if o.type=='EMPTY' or o.hide_render:continue
 k='Chassis';off=Vector();anc=list(chain(o));n=o.name.lower()
 for a in anc:
  if 'Wheel rotation' in a.name or 'Steering knuckle' in a.name:
   k=('Wheel_' if 'rotation' in a.name else 'Upright_')+a.name.split(' | ')[1][:2];off=a.matrix_world.translation.copy();break
  if 'Helmeted driver' in a.name or 'helmet pivot' in a.name or 'Hand follows' in a.name:k='Driver';break
  if 'steering wheel control' in a.name:
   k='Dashboard' if 'display' in n or 'readout' in n else 'Steering';off=a.matrix_world.translation.copy();break
 if k=='Chassis' and any(t in n for t in ['halo','coaming','seat','cockpit edge','steering linkage']):k='Cockpit'
 offsets[k]=off
 add(k,o,T(-off)@o.matrix_world)
msg('vehicle',[(k,len(v),list(offsets[k])) for k,v in groups.items()])
for c,k in [('CIRCUIT','Circuit'),('PIT_GARAGE','PitLane'),('TRACK_DETAILS','Trackside'),('SPC10 | Pit garage terraces','GarageFront'),('SPC10 | Paddock and hospitality terraces','Paddock'),('SPC10 | Southpoint grandstands','Spectator'),('SPC10 | Circuit operations and safety','Fence')]:
 for o in D.collections[c].objects:
  if o.hide_render:continue
  M=T(-origin)@o.matrix_world
  if o.instance_collection:
   lib=o.instance_collection;key='Kit_'+re.sub('[^A-Za-z0-9]','',lib.name.split('|')[-1])
   if key not in groups:
    for a in lib.all_objects:
     if a.type in {'MESH','FONT','CURVE'} and not a.hide_render:add(key,a,T(-lib.instance_offset)@a.matrix_world)
   copies.append((key,M,o.name))
  elif o.type in {'MESH','FONT'}:
   key='Raceway' if o==road else 'PitRoad' if 'tapered' in o.name else 'PitWall' if 'Pit wall' in o.name else 'Ramps' if 'entry ramps' in o.name else k
   add(key,o,M)
for inst in g.object_instances:
 if not inst.is_instance or not inst.parent or not inst.parent.name.startswith(('SPC10 | Tree','SPC10 | Palm')) or 'Distant' in inst.parent.name:continue
 M=inst.matrix_world.copy();x,y,z=M.translation
 if x<line[:,0].min()-165 or x>line[:,0].max()+165 or y<line[:,1].min()-165 or y>line[:,1].max()+165:continue
 if np.min((line[::8,0]-x)**2+(line[::8,1]-y)**2)>160**2:continue
 obj=inst.object.original;key='Plant_'+obj.name.split('| ')[-1].replace(' ','')
 if key not in groups:add(key,obj,I)
 copies.append((key,T(-origin)@M,key))
msg('instances',len(copies))
land=O['SPC10 | Title terrain with facility grading'];me=land.evaluated_get(g).data
v=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get('co',v);v=v.reshape(-1,3)
nx=int(np.where(v[:,1]!=v[0,1])[0][0]);idx=np.arange(len(v)).reshape(-1,nx)
idx=idx[(v[::nx,1]>line[:,1].min()-215)&(v[::nx,1]<line[:,1].max()+215)][:,(v[:nx,0]>line[:,0].min()-215)&(v[:nx,0]<line[:,0].max()+215)]
h,w=idx.shape;ids=idx.flatten();coords=v[ids];a=np.arange(h*w).reshape(h,w)[:-1,:-1].flatten()
mesh=D.meshes.new('Graded local terrain');mesh.from_pydata(coords.tolist(),[],np.stack([a,a+1,a+1+w,a+w],axis=1).tolist());mesh.update()
msg('terrain',h,w,[(a.name,a.domain) for a in me.color_attributes])
for attr in me.color_attributes:
 if attr.domain=='POINT':
  colors=np.empty(len(attr.data)*4,np.float32);attr.data.foreach_get('color',colors)
  mesh.color_attributes.new(name=attr.name,type='FLOAT_COLOR',domain='POINT').data.foreach_set('color',colors.reshape(-1,4)[ids].flatten())
mesh.materials.append(mat(me.materials[0]));mesh.transform(T(-origin))
ob=D.objects.new('TerrainLocal',mesh);vr.collection.objects.link(ob);groups['Terrain']=[ob];srcs['Terrain']=[land.name]
C.window.scene=vr
def select(ls):
 bpy.ops.object.select_all(action='DESELECT')
 for a in ls:a.select_set(True)
 C.view_layer.objects.active=ls[0]
def uvmap(m,key):
 while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
 uv=m.uv_layers.new(name='UVMap',do_init=False)
 pts=np.empty(len(m.vertices)*3,np.float32);m.vertices.foreach_get('co',pts);pts=pts.reshape(-1,3)
 ii=np.empty(len(m.loops),np.int32);m.loops.foreach_get('vertex_index',ii)
 if key=='Terrain':uvs=((pts[:,:2]-pts[:,:2].min(0))/np.ptp(pts[:,:2],axis=0))[ii]
 else:
  ns=np.empty(len(m.polygons)*3,np.float32);m.polygons.foreach_get('normal',ns)
  count=np.empty(len(m.polygons),np.int32);m.polygons.foreach_get('loop_total',count)
  axis=np.repeat(abs(ns.reshape(-1,3)).argmax(1),count)
  uvs=pts[ii][:,:2].copy()
  uvs[axis==0,0]=pts[ii[axis==0],1];uvs[axis!=2,1]=pts[ii[axis!=2],2]
  mi=np.empty(len(count),np.int32);m.polygons.foreach_get('material_index',mi)
  sizes=np.array([.35 if 'twill' in x.name else .4 if 'Slick' in x.name else 4 for x in m.materials])
  uvs/=np.repeat(sizes[mi],count)[:,None]
 uv.data.foreach_set('uv',uvs.astype(np.float32).ravel())
def export(k,o,category,collider='',lod=''):
 select([o]);m=o.data
 if k=='Chassis' or k.startswith('Kit_Linkedpitgaragebay') or k.endswith('_Far'):
  import bmesh
  bm=bmesh.new();bm.from_mesh(m);bmesh.ops.triangulate(bm,faces=list(bm.faces))
  remove=[];seen=set()
  for face in bm.faces:
   signature=frozenset(v.index for v in face.verts)
   if face.calc_area()<1e-11 or signature in seen:remove.append(face)
   seen.add(signature)
  bmesh.ops.delete(bm,geom=remove,context='FACES')
  bm.to_mesh(m);bm.free();m.update()
 path='Models/'+k+'.fbx'
 bpy.ops.export_scene.fbx(filepath=str(out/path),use_selection=True,axis_forward='Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,add_leaf_bones=False,use_triangles=True,use_custom_props=False)
 manifest['assets'].append(dict(name=k,path=path,category=category,position=xyz(offsets.get(k,Vector())),materials=[x.name for x in m.materials],boundsMin=xyz(o.bound_box[0]),boundsMax=xyz(o.bound_box[6]),triangles=len(m.loop_triangles),collision=collider,lod=lod,sources=srcs[k]))
msg('joining',len(groups))
C.view_layer.update()
finished={}
for k,ls in groups.items():
 select(ls)
 if len(ls)>1:bpy.ops.object.join()
 o=ls[0];m=o.data;o.name='VR17_'+k;m.name=o.name
 bpy.ops.object.material_slot_remove_unused()
 uvmap(m,k)
 if k.startswith('Wheel_'):
  box=np.array(o.bound_box);size=np.ptp(box,axis=0);msg(k,size,box.mean(0))
  manifest['wheels'].append(dict(name=k,center=xyz(offsets[k]),radius=float(size[2]/2),width=float(size[0]),spin='X',steer='Y'))
 cat='Vehicle' if k in offsets else 'Library' if k.startswith(('Plant_','Kit_')) else 'World'
 col='StaticMesh' if k in ['Raceway','Circuit','PitRoad','PitLane','Ramps','PitWall'] else ''
 export(k,o,cat,col)
 finished[k]=o
 if k.startswith(('Plant_','Kit_')) and len(m.polygons)>100 or k=='Terrain':
  lo=o.copy();lo.data=m.copy();vr.collection.objects.link(lo);select([lo])
  mod=lo.modifiers.new('Distance','DECIMATE');mod.ratio=.28 if k!='Terrain' else .45
  bpy.ops.object.modifier_apply(modifier=mod.name)
  suffix='_Collision' if k=='Terrain' else '_Far'
  export(k+suffix,lo,'Proxy','StaticMesh' if k=='Terrain' else '',k)
  D.objects.remove(lo,do_unlink=True)
msg('exported')
manifest['surfaceSamples']=[f for x in line for f in xyz(Vector(x)-origin)]
manifest['eyeEstimate']=[0,.902,-.38]
manifest['steeringPivot']=xyz(offsets['Steering'])
manifest['physics']='Use wheel colliders on a separate rigidbody root, compound chassis boxes, static nonconvex track. Uprights steer but do not spin. Dashboard tracks steering.'
for a in manifest['wheels']:
 a['overallWidth']=a['width'];a['width']=.275 if '_F' in a['name'] else .345
for k,M,n in copies:manifest['placements'].append(dict(asset=k,label=n,**pose(M)))
for key,o in finished.items():
 if key.startswith(('Kit_','Plant_')):vr.collection.objects.unlink(o)
for k,M,n in copies:
 ob=finished[k].copy();ob.name=n+' VR';ob.matrix_world=M;vr.collection.objects.link(ob)
rig=D.objects.new('F09 | Physics origin',None);vr.collection.objects.link(rig);rig.matrix_world=spawn
for k,off in offsets.items():
 a=finished[k];a.parent=rig;a.location=off
finished['Dashboard'].parent=finished['Steering'];finished['Dashboard'].location=(0,0,0)
eye=D.objects.new('Eye estimate | verify in headset',None);vr.collection.objects.link(eye);eye.parent=rig;eye.location=(0,-.38,.902);eye.empty_display_size=.035
(out/'Horizon.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
# Bake evaluated land in source coordinates so the height masks remain correct.
ob=finished['Terrain'];select([ob]);m=ob.data;ob.location=origin
simple=m.materials[0];a=me.materials[0].copy();m.materials[0]=a
t=a.node_tree;p=next(x for x in t.nodes if x.type=='BSDF_PRINCIPLED');target=next(x for x in t.nodes if x.type=='OUTPUT_MATERIAL').inputs[0]
tex=t.nodes.new('ShaderNodeTexImage');t.nodes.active=tex
vr.render.engine='CYCLES';vr.cycles.samples=2;vr.render.bake.margin=4
for suffix,inp in [('Normal',None),('BaseColor','Base Color'),('Roughness','Roughness')]:
 im=D.images.new('Terrain'+suffix,2048,1024,alpha=False);tex.image=im
 if suffix!='BaseColor':im.colorspace_settings.name='Non-Color'
 if inp:
  em=t.nodes.new('ShaderNodeEmission');t.links.new(p.inputs[inp].links[0].from_socket,em.inputs[0]);t.links.new(em.outputs[0],target)
 bpy.ops.object.bake(type='EMIT' if inp else 'NORMAL')
 im.filepath_raw=str(out/'Textures'/('Terrain_'+suffix+'.png'));im.file_format='PNG';im.save()
 msg(suffix,im.pixels[:3])
m.materials[0]=simple;ob.location=(0,0,0)
for old,new in lookup.items():
 key=keys.get(old.name)
 if not key:continue
 t=new.node_tree;p=t.nodes.get('Principled BSDF')
 for suffix,inp in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness')]:
  tex=t.nodes.new('ShaderNodeTexImage');im=D.images.load(str(out/'Textures'/(key+'_'+suffix+'.png')))
  if suffix!='BaseColor':im.colorspace_settings.name='Non-Color'
  im.pack();tex.image=im;output=tex.outputs[0];tex.location=(-700,350-350*['BaseColor','Normal','Roughness'].index(suffix))
  if inp=='Normal':
   n=t.nodes.new('ShaderNodeNormalMap');t.links.new(output,n.inputs['Color']);output=n.outputs[0];n.location=(-350,0)
  t.links.new(output,p.inputs[inp])
for key in ['Vehicle','Circuit','Facilities','Landscape']:
 c=D.collections.new('VR17 | '+key);vr.collection.children.link(c)
 for o in list(vr.collection.objects):
  if key=='Vehicle' and (o==rig or o.parent) or key=='Circuit' and o.name.startswith(('VR17_Race','VR17_Circuit','VR17_Track','VR17_Pit','VR17_Fence')) or key=='Landscape' and (o==ob or o.name.startswith('Plant_')) or key=='Facilities' and o!=ob and not o.name.startswith('Plant_'):
   c.objects.link(o);vr.collection.objects.unlink(o)
vr.world=D.worlds.new('Daylight');vr.world.color=(.42,.54,.72);vr.cycles.samples=16
bpy.ops.object.light_add(type='SUN',rotation=(.6,-.45,-.55));C.object.data.energy=3.3;C.object.data.angle=.12
bpy.ops.object.camera_add();cam=C.object;vr.camera=cam;cam.data.clip_end=5000;cam.data.clip_start=.025
def view(pos,target,lens):
 cam.location=pos;cam.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler();cam.data.lens=lens;C.view_layer.update()
view(spawn@Vector((-3.65,5.95,1.22)),spawn@Vector((0,.1,.44)),56)
vr.render.resolution_x=1440;vr.render.resolution_y=810;vr.render.resolution_percentage=100
select([rig])
D.libraries.write(str(base/'extract.blend'),{vr},fake_user=True,compress=True)
msg('SAVED',len(vr.objects))
