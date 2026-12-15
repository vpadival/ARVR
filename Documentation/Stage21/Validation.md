# Southpoint Dusk / Stage 21 validation

Unity 6000.7.0f1 built the separate Windows x64 player with URP and the Stage 20 OpenXR build profiles. The final compilation log had no shader or C# errors. The saved Stage 20 and XR asset files matched the hashes recorded before the upgrade. No race scripts, track colliders or vehicle physics parameters were edited.

## Visual pass

The dusk scene adds 1,577 broadleaf trees, 299 palms and 1,251 smaller plants using 13 original Stage 16 prototypes and ten distant variants. The nearest added root is 13.58 m from a centerline sample. Placement uses a temporary collider generated from the visible terrain. Plants have no gameplay colliders. The regional sky cubemap includes clouds and distant mountain silhouettes. The water shader approximates ripples and sunlight. New asphalt grain, hillside shading, plant contact shading and separate paint materials affect this scene only.

Four HDR cubemaps captured at stations 179, 545, 960 and 1250 supply the local reflection probes. Each has six 256-square faces with mipmaps. Samples were checked for nonfinite values. These are static reflections. Moving rivals are not captured in real time. Trees use simplified meshes at 70 m, palms at 122 m. Ground cover is culled beyond 95 m, trees beyond 460 m. The runtime submits instanced plant groups by mesh. The eight fixed camera samples used 11–23 vegetation batches each, excluding shadow and other rendering passes.

## Checks

The DirectX 11 player produced three race views and eight track review views. The comparison page pairs the start, cockpit and chase cameras with Stage 20. Captures are mono render textures before desktop UI compositing. The automated full race used the same driving logic as Stage 20, with both overtakes and all three finish times unchanged to 0.01 s. No recovery was triggered.

No active OpenXR runtime was available. Headset comfort, stereo appearance, actual controller use and sustained frame rate were not validated. Batch mode counters measure submitted geometry, not GPU time or FPS. The imagery retains stylized low-poly foliage, a cropped terrain boundary and some steep terrain cuts. Level-of-detail changes can be visible. The seven earlier mesh colliders still trigger Unity's future compatibility notice about explicit collision pre-baking. The current build completed the driving test successfully.

## Reproduction

The scene depends on the older asset folders and the Stage 20 race components. Play Mode activates the vegetation. BuildCoast.Make regenerates the scene from Stage 20 and overwrites the generated Stage 21 assets. Use BuildCoast.Build to retain manual changes. The Editor folder includes the input buffers. Tools/Flora21.py extracts the plant library from Stage 16 via Blender with the destination Flora.bytes as the last argument. Tools/sunset21.py uses NumPy and SciPy to generate Sky.bytes and Aggregate.bytes in stage21/Editor relative to the working directory. The player flags -desktop -coast-review save track views. Adding -bake-coast also captures the reflection buffers for transfer to Assets/Horizon21/Editor before regeneration. Use -sprint-views for the race captures and -sprint-test for the accelerated driving check.

## Final log excerpts
    S21 vegetation 3127 crowns 1577 palms 299 understory 1251 closest stem 13.57752m
    S21 new finishes 6
    S21 probe Probe179
    S21 probe Probe545
    S21 probe Probe960
    S21 probe Probe1250
    S21 colliders 31
    S21 profile ValveIndexControllerProfile Standalone
    S21 profile MetaQuestTouchPlusControllerProfile Standalone
    S21 profile OculusTouchControllerProfile Standalone
    S21 profile MetaQuestTouchProControllerProfile Standalone
    S21 BUILD Succeeded 189019301
    S21 plants=3127 instancing=True
    S20 grid ready
    S20 capture Grid
    S20 lights out
    S20 capture Launch
    S20 capture Sprint
    S21 frames=649 peak visible=313 peak vegetation triangles submitted=149514
    S21 plants=3127 instancing=True
    S20 grid ready
    S20 lights out
    S20 sector 1 45.51
    S20 sector 2 88.61
    S20 P1 09   YOU 132.36 recoveries=0 maxLateral=2.09
    S20 P2 27   LAGOON 143.11 recoveries=0 maxLateral=4.74
    S20 P3 54   HIBISCUS 165.32 recoveries=0 maxLateral=5.06
    S20 PASS finishers=3 playerP=1 passes=2 sectors=45.51/43.09/43.76
    S20 grid ready
    S20 restart Grid 3
    S21 frames=102116 peak visible=574 peak vegetation triangles submitted=330972
    S21 plants=3127 instancing=True
    S20 grid ready
    S21 row=205 instances=441 triangles=228310 batches=19
    S21 row=340 instances=591 triangles=324684 batches=22
    S21 row=530 instances=379 triangles=251934 batches=23
    S21 row=730 instances=615 triangles=354504 batches=23
    S21 row=900 instances=400 triangles=239786 batches=22
    S21 row=1120 instances=498 triangles=314280 batches=23
    S21 row=1280 instances=424 triangles=265202 batches=22
    S21 row=154 instances=336 triangles=151398 batches=11
    S21 frames=107 peak visible=674 peak vegetation triangles submitted=354504
