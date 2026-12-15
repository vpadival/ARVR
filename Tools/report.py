import json,csv,collections,wave,hashlib
from pathlib import Path
p=Path.cwd();d=p/'Documentation';ex=p/'Exported_Assets'
r=json.loads((p/'Inventory.json').read_text(encoding='utf8'));m=json.loads((ex/'Horizon.json').read_text());rt=json.loads((d/'Roundtrip.json').read_text())
def save(name,t): (d/name).write_text(t,encoding='utf8')
def v(a):return ', '.join(f'{x:.4f}' for x in a)
def table(name,rows):
 with (d/name).open('w',encoding='utf-8-sig',newline='') as f:csv.writer(f).writerows(rows)
table('Objects.csv',[['Object','Type','Parent','Collections','Data','Base vertices','Base triangles','Material slots','Location XYZ','Size XYZ','Instance','Modifiers','Animation']]+[[k,a['type'],a['parent'],' / '.join(a['collections']),a['data'],r['meshes'].get(a['data'],['','',''])[0],r['meshes'].get(a['data'],['','',''])[2],len(a['materials']),v(a['location']),v(a['size']),a['instance'],a['modifiers'],a['animation']] for k,a in r['objects'].items()])
text=f"""# Project Horizon   /   Stage 17 asset inventory

Stage 16 was read in Blender 5.2.1. The source file SHA-256 at audit time was `{hashlib.sha256(Path(m['source']).read_bytes()).hexdigest()}`.

|Scene|Objects|Frames|FPS|Markers|
|---|---:|---:|---:|---:|
"""
for n,a in r['scenes'].items():text+=f"|{n.replace('|','/')}|{len(a[4])}|{a[0]}–{a[1]}|{a[2]}|{a[5]}|\n"
text+=f"""
## Source scope

{len(r['objects']):,} object records, {len(r['collections'])} collections, {len(r['meshes'])} distinct mesh datablocks, {sum(x[2] for x in r['meshes'].values()):,} base triangles counting each mesh once, {len(r['materials'])} materials and {len(r['actions'])} actions. Shared objects appear in several scenes. Evaluated modifiers, text, curves and instance repetitions add geometry beyond this base count.

[Objects.csv](Objects.csv) lists parentage, transforms, bounds, modifier groups, action, driver count and NLA track count. [Inventory.json](Inventory.json) records scene memberships, collection trees, meshes (vertices, polygons, triangles, users), material node types, object constraints, Geometry Nodes references, image and sound dependencies, actions and sequencer timings. World positions use Blender XYZ at the audit snapshot, with main titles evaluated on frame 721. The sole file-backed image is a packed grain plate. Viewer Node and Render Result are runtime buffers. The nine original sounds are packed.

The F09 source has separate suspension carriers, steering knuckles and spin controls, a sprung chassis, steering grip controls and a helmet pivot. The linked rival liveries, studio and test duplicates, camera timelines, grade, grain and sequencer are excluded. The 940,641-vertex facility terrain and island vegetation graphs would be expensive to realize in full. Only the graded local terrain and nearby selected palm instances are retained. The vehicle and grandstands remain the main geometry costs. Long trackside batches limit frustum culling. Profile stereo draw calls before increasing scenery density.

## Southpoint

The main surface has 1,372 survey rows including the closing row. Centerline length is {m['track']['length']:.2f} m, width 15 m, elevation {m['track']['minZ']:.2f}–{m['track']['maxZ']:.2f} m and maximum edge-to-edge crossfall {m['track']['maxCrossSlope']:.2%}. Pit pavement is 8 m wide. Geometry was translated without flattening the camber or modifying longitudinal grade.

## Runtime preparation

{len(m['assets'])} FBXs, {len(m['materials'])} material definitions and {len(m['placements'])} placements. The near vehicle totals {sum(a['triangles'] for a in m['assets'] if a['category']=='Vehicle'):,} triangles. Assets and original object mappings are in [Horizon.json](../Exported_Assets/Horizon.json). Positions are in metres. World parts use identity transforms. Library models use the placements array. Far proxies substitute for their listed near model.

Cycles baked six repeating surface sets and one terrain atlas. Main maps use 512-square tiles and a 2048 × 1024 terrain layout. Uniform channels use 8-square constants. Base color uses sRGB. Normals, roughness and metal are data. URP uses base and tangent normals with scalar metal and smoothness. Retain roughness files for optional channel packing. No separate AO texture was required for the tile samples. No unique lightmap UVs or baked scene occlusion. Box projected UVs can show seams, particularly at carbon edges. The procedural noise tiles are not guaranteed seamless. Flat finishes use shared material constants.

## Original audio extracted

|Clip|Seconds|Format|
|---|---:|---|
"""
for path in m['audio']:
 with wave.open(str(ex/path)) as w:text+=f"|{path[6:]}|{w.getnframes()/w.getframerate():.2f}|{w.getframerate()} Hz · {w.getsampwidth()*8} bit · {w.getnchannels()} channels|\n"
text+="""
These stems include timeline envelopes and may contain silence. Trim and crossfade before looping. The engine recordings are cinematic passes without calibrated RPM layers. The title score and impacts are excluded. No alternate F1 soundtrack has been imported.
"""
save('Inventory.md',text)
text=f"""# Kestrel F09   /   rig sheet

Local Unity coordinates use +X right, +Y up, +Z forward. Blender +Y maps to Unity +Z. Local origin is on the nominal ground plane. Wheelbase 3.55 m. Front track 1.678 m and rear track 1.620 m. The spin center follows the axle, independent of the projecting wheel nut.

|Wheel|Center XYZ in metres|Radius|Nominal tire width|Overall including hub|
|---|---|---:|---:|---:|
"""
for w in m['wheels']:text+=f"|{w['name']}|{v(w['center'])}|{w['radius']:.3f}|{w['width']:.3f}|{w['overallWidth']:.4f}|\n"
text+=f"""
Use independent visual transforms for wheel poses. Spin on local X and steer the fronts about Y. The separate upright and caliper follow suspension and steering only. Steering rotates around local Z at ({v(m['steeringPivot'])}). The dashboard is its child. The cockpit trim and driver are separate. The seated driver is a static visual mesh. Hide or split the head before using the estimated eye point ({v(m['eyeEstimate'])}) derived from the helmet and visor. Confirm visibility and IPD with real hardware. Suspension links are static at rest.

The Blender survey origin is ({v(m['originBlender'])}). The Unity spawn is ({v(m['spawn']['position'])}), forward ({v(m['spawn']['forward'])}), up ({v(m['spawn']['up'])}). A 45 mm clearance allows gravity settling. Garage 08 is at ({v(m['garage08']['position'])}). Apply these transforms only once. Stage 17 contains no driving code or active vehicle physics.

## Meridian R7 retained in Stage 16

The original spin axle centers below are world XYZ in the source snapshot. Dimensions are tire mesh bounds, in metres.
"""
for tag in ('FL','FR','RL','RR'):
 a=r['objects'][f'MR7 | {tag} | Molded tire carcass and sidewall beads'];text+=f"\n- {tag}  ({v(r['objects'][a['parent']]['location'])}) · {v(a['size'])}"
save('Vehicle.md',text)
table('Models.csv',[['FBX','Role','Export triangles','Reimport triangles','Materials','Collision','LOD source','Zero-area triangles']]+[[a['path'],a['category'],a['triangles'],rt[a['name']]['triangles'],rt[a['name']]['slots'],a['collision'],a['lod'],rt[a['name']]['degenerate']] for a in m['assets']])
print(text[:650]);print([a['name'] for a in m['assets'] if a['triangles']!=rt[a['name']]['triangles']])
