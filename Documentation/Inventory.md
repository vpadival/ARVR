# Project Horizon   /   Stage 17 asset inventory

Stage 16 was read in Blender 5.2.1. The source file SHA-256 at audit time was `295ba4f794faabf2a36c9d66b61ff1ab11e0eca132a055526749c721e7236f8c`.

|Scene|Objects|Frames|FPS|Markers|
|---|---:|---:|---:|---:|
|HORIZON_CREDIT_GRAPHICS|11|1–1440|24|0|
|HORIZON_FORMULA_RIG_TEST|420|1–240|24|0|
|HORIZON_FORMULA_STUDIO|263|1–1|24|0|
|HORIZON_MAIN_TITLES|1322|1–1440|24|19|
|HORIZON_RACE_REVIEW|1285|721–1344|24|3|
|MERIDIAN R7 / Studio and rig test|285|1–96|24|4|
|PROJECT HORIZON / Stage 6|436|1–720|24|5|
|Scene|439|1–250|24|0|

## Source scope

2,616 object records, 120 collections, 565 distinct mesh datablocks, 4,323,518 base triangles counting each mesh once, 160 materials and 139 actions. Shared objects appear in several scenes. Evaluated modifiers, text, curves and instance repetitions add geometry beyond this base count.

[Objects.csv](Objects.csv) lists parentage, transforms, bounds, modifier groups, action, driver count and NLA track count. [Inventory.json](Inventory.json) records scene memberships, collection trees, meshes (vertices, polygons, triangles, users), material node types, object constraints, Geometry Nodes references, image and sound dependencies, actions and sequencer timings. World positions use Blender XYZ at the audit snapshot, with main titles evaluated on frame 721. The sole file-backed image is a packed grain plate. Viewer Node and Render Result are runtime buffers. The nine original sounds are packed.

The F09 source has separate suspension carriers, steering knuckles and spin controls, a sprung chassis, steering grip controls and a helmet pivot. The linked rival liveries, studio and test duplicates, camera timelines, grade, grain and sequencer are excluded. The 940,641-vertex facility terrain and island vegetation graphs would be expensive to realize in full. Only the graded local terrain and nearby selected palm instances are retained. The vehicle and grandstands remain the main geometry costs. Long trackside batches limit frustum culling. Profile stereo draw calls before increasing scenery density.

## Southpoint

The main surface has 1,372 survey rows including the closing row. Centerline length is 3440.08 m, width 15 m, elevation 72.35–200.08 m and maximum edge-to-edge crossfall 5.00%. Pit pavement is 8 m wide. Geometry was translated without flattening the camber or modifying longitudinal grade.

## Runtime preparation

42 FBXs, 49 material definitions and 31 placements. The near vehicle totals 118,186 triangles. Assets and original object mappings are in [Horizon.json](../Exported_Assets/Horizon.json). Positions are in metres. World parts use identity transforms. Library models use the placements array. Far proxies substitute for their listed near model.

Cycles baked six repeating surface sets and one terrain atlas. Main maps use 512-square tiles and a 2048 × 1024 terrain layout. Uniform channels use 8-square constants. Base color uses sRGB. Normals, roughness and metal are data. URP uses base and tangent normals with scalar metal and smoothness. Retain roughness files for optional channel packing. No separate AO texture was required for the tile samples. No unique lightmap UVs or baked scene occlusion. Box projected UVs can show seams, particularly at carbon edges. The procedural noise tiles are not guaranteed seamless. Flat finishes use shared material constants.

## Original audio extracted

|Clip|Seconds|Format|
|---|---:|---|
|Coast and Track Atmosphere.wav|56.00|48000 Hz · 24 bit · 2 channels|
|Garage Room.wav|15.42|48000 Hz · 24 bit · 2 channels|
|Mechanical Foley and Ignition.wav|15.17|48000 Hz · 24 bit · 2 channels|
|Powertrain Kestrel 09.wav|27.00|48000 Hz · 24 bit · 2 channels|
|Powertrain Kestrel 27.wav|27.00|48000 Hz · 24 bit · 2 channels|
|Powertrain Kestrel 54.wav|27.00|48000 Hz · 24 bit · 2 channels|
|Wind and Tire Scrub.wav|26.00|48000 Hz · 24 bit · 2 channels|

These stems include timeline envelopes and may contain silence. Trim and crossfade before looping. The engine recordings are cinematic passes without calibrated RPM layers. The title score and impacts are excluded. No alternate F1 soundtrack has been imported.
