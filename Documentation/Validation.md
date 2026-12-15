# Stage 17   /   Southpoint validation

**Asset preparation and editor import passed.** Stage 16 remained the read-only input. The source scenes, rigs, audio timeline and cinematic checkpoints were not saved over.

## Inspect

Open the standalone [Blender file](../Blender_Source/Project%20Horizon%20VR%20%E2%80%93%20Stage%2017.blend) or the Southpoint17 prefab in Assets/Horizon17. The prefab includes a static car at the grid and can be inspected in Prefab Mode without changing SampleScene. The [F09](F09.png), [Garage 08](Garage.png) and [Southpoint](Southpoint.png) images are Blender Cycles previews. They are not headset captures.

## Results

|Check|Observed result|
|---|---|
|Blender 5.2.1 reopen|One preparation scene, 60 objects, 33 mesh datablocks, no animation actions. File images packed.|
|FBX round trip|42 meshes with finite positions, UVs and material slots. Final triangle counts agree across export, Blender reimport and Unity. No zero-area triangles detected in final Blender reimport.|
|Circuit|3,440.08 m loop, zero endpoint gap. No terrain proxy above the road in 6,860 raceway and 1,032 pit vertex probes. Minimum sampled separation 0.401 m and 0.369 m respectively.|
|Unity 6000.7.0f1|Editor batch import returned code 0. Bounds within 2 mm for every asset. Imported normals and UV arrays match vertex counts. Material names checked against the manifest.|
|Unity PhysX surface queries|All 1,372 centerline rows hit the race mesh, including the duplicate closing row. Maximum sampled vertical difference below 0.001 mm. Four wheel rays hit the pavement with 54.4–54.8 mm clearance. This includes the crowned road beneath the 45 mm spawn offset.|
|Prefab reopened by asset database|87 mesh renderers, 31 LOD groups, 7 static mesh colliders, 49 URP materials. Seven WAV clips loaded.|
|Integration|ARVR was open in another Unity session. The batch test used UnityProject, a separate copy of its Assets, Packages and ProjectSettings. The validated Horizon17 folder was also staged under the existing project's Assets. The live editor was not closed or used for the batch test.|

The first import exposed zero-area faces and duplicate proxy triangles. The revised export cleans these. Bounds are computed from vertices referenced by faces because Unity drops loose vertices in the far palm models. Unity reports a 180-degree Y rotation on the raw FBX wrapper. The assembly tool reads mesh data directly and applies the manifest poses, avoiding a second rotation. Use the prefab rather than dropping the raw wrappers into the scene.

## Remaining work outside this stage

- The prefab is an asset inspection assembly. No throttle, steering input, suspension simulation, XR camera, runtime audio controller, interaction or executable build was added. Builds is intentionally empty.
- Terrain edges and minimal vegetation are visible in wide views. Far LOD transitions, barrier and garage collision coverage, lap continuity under driving loads and cockpit visibility still need runtime checks. The seven colliders cover the racing surface, shoulders/runoffs, pit road, apron and tie-ins, ramps, pit wall and terrain. Decorative fencing, curbs, garage shells and props are visual only.
- The terrain collider is simplified. Point probes do not guarantee clearance between samples. The car has no rigidbody or WheelColliders yet. Use the [rig sheet](Vehicle.md) for pivot conventions.
- No headset, GPU timing, stereo rendering, player build or frame-rate test was performed. Unity ran without graphics. Physical material appearance in URP still needs visual review under the target lighting. Blender coat, procedural detail and glass were approximated by URP Lit parameters.
- Detailed data is in [UnityCheck.txt](UnityCheck.txt), [Models.csv](Models.csv), [Roundtrip.json](Roundtrip.json) and the [inventory](Inventory.md).

## Repeat

Tools/Rebuild.ps1 accepts -Source pointing to Stage 16 and -Output pointing to a fresh directory. It calls the Blender scripts in sequence and uses desktop Python 3 for the tables. The scripts depend on the Stage 16 names and metric coordinate conventions. The individual steps were exercised during preparation. The wrapper is provided for reuse. For a fresh Unity import, copy the contents of Exported_Assets into Assets/Horizon17 and Tools/HorizonStage17.cs into Assets/Horizon17/Editor. Create a Documentation folder beside Assets. Run Tools → Horizon → Rebuild Stage 17 inspection prefab. This updates generated surfaces and the prefab. The UnityProject copy has its own project cache and should be opened separately.
