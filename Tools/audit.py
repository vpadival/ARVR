import bpy,json,sys,os
from pathlib import Path
D=bpy.data
out=Path(__file__).resolve().parent
def names(xs):return [x.name if x else None for x in xs]
def anim(x):
 a=getattr(x,'animation_data',None)
 return [a.action.name if a.action else None,len(a.drivers),len(a.nla_tracks)] if a else None
def loc(o):return [round(x,5) for x in o.matrix_world.translation]
def geo(o):return [len(o.data.vertices),len(o.data.polygons),sum(p.loop_total-2 for p in o.data.polygons),len(o.data.uv_layers)] if o.type=='MESH' else []
def resource(i):
 return [i.filepath,len(i.packed_file.data) if i.packed_file else 0,os.path.isfile(bpy.path.abspath(i.filepath))]
def nodes(m):return [n.type for n in m.node_tree.nodes] if m.node_tree else []
s=D.scenes['HORIZON_MAIN_TITLES']
bpy.context.window.scene=s
s.frame_set(721)
r=dict(scenes={x.name:[x.frame_start,x.frame_end,x.render.fps,names(x.collection.children),names(x.objects),len(x.timeline_markers),[[t.name,t.type,t.frame_start,t.frame_final_duration] for t in x.sequence_editor.strips] if x.sequence_editor else []] for x in D.scenes},collections={c.name:[names(c.children),names(c.objects)] for c in D.collections},meshes={m.name:[len(m.vertices),len(m.polygons),len(m.loop_triangles),m.users] for m in D.meshes},objects={},materials={m.name:[nodes(m),anim(m),anim(m.node_tree)] for m in D.materials},images={i.name:resource(i)+[list(i.size)] for i in D.images},sounds={i.name:resource(i) for i in D.sounds},groups={g.name:[g.type,[(n.type,getattr(getattr(n,'node_tree',None),'name',None)) for n in g.nodes]] for g in D.node_groups},actions=names(D.actions))
for o in D.objects:
 r['objects'][o.name]=dict(type=o.type,parent=o.parent.name if o.parent else None,data=o.data.name if o.data else None,collections=names(o.users_collection),materials=[m.name for m in o.material_slots],instance=o.instance_collection.name if o.instance_collection else o.instance_type,animation=anim(o),constraints=names(o.constraints),modifiers=[(m.type,getattr(getattr(m,'node_group',None),'name',None)) for m in o.modifiers],location=loc(o),size=list(o.dimensions))
 if o.name.startswith('H9 |') and (o.type=='EMPTY' or 'visor' in o.name.lower()):print(o.name,loc(o),list(o.location))
for o in s.objects:
 if o.name.startswith('SPC') and not o.name.startswith(('SPC10-GARAGE','SPC12','SPC13')) and o.type in ('MESH','FONT','EMPTY'):print(o.name,o.type,len(o.data.vertices) if o.type=='MESH' else '',o.hide_render,','.join(m.name for m in o.material_slots)[:65])
(out/'Inventory.json').write_text(json.dumps(r,ensure_ascii=False,indent=1),encoding='utf8')
