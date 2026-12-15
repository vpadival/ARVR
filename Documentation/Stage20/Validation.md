# Stage 20   /   Southpoint Sprint validation

Windows x64 player, Unity 6000.7.0f1. The final build and three diagnostic runs exited successfully. The original player car remains black and gold. The rivals are copies of the exported Kestrel geometry with distinct shared body materials, independent rigidbodies, suspension and wheel colliders. Their steering and target speeds depend on track curvature, lane and nearby vehicles.

## Race test

The -sprint-test run used automated throttle, brake and steering on all three cars with 100 Hz physics and accelerated simulation time. The player car overtook both rivals. All three finished without recovery. Grid reset returned the player to position 3. The initial timing implementation overcounted passes while cars shared the same track sample. Interpolating the position along the centerline resolved that on the repeat run.

|Position|Car|Elapsed|Max lateral distance from centerline|
|---|---|---:|---:|
|1|09 Kestrel, automated player|2:12.36|2.09 m|
|2|27 Lagoon|2:23.11|4.74 m|
|3|54 Hibiscus|2:45.32|5.06 m|

The player sector durations were 45.51, 43.09 and 43.76 seconds. The start run to the chequered line is included in sector one. The timing gate is estimated from the original survey and painted line. The race uses all 1,371 unique survey stations. Race positions are updated from fractional progress, with crossing time interpolated within a physics step. These results are an automated functional check, not human lap times.

## Controls and camera checks

The -sprint-controls run sent virtual keyboard input through Unity. The car remained stationary under throttle during the countdown, launched at green, entered the recovery hold on R and reset the grid on Home. The test checked that the two-second hold activated, not its full duration. The -sprint-views run captured Grid.png, Launch.png and Sprint.png from the built DirectX 11 player before the desktop GUI was composited. All three were inspected. The results overlay and persistence across launches were not manually verified. Automated races do not write a personal best.

This is a single-player prototype. Full-contact edge cases, long sessions, controller hardware and stereo frame performance remain untested. No active Windows OpenXR runtime was found. The XR camera and input paths were carried forward from Stage 19. No physical headset validation was performed. Stage 20 is an independent scene with its own executable and depends on earlier shared assets.

## Selected final test records
    S20 profile ValveIndexControllerProfile Standalone
    S20 profile MetaQuestTouchPlusControllerProfile Standalone
    S20 profile OculusTouchControllerProfile Standalone
    S20 profile MetaQuestTouchProControllerProfile Standalone
    S20 BUILD Succeeded 147344993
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
    S20 grid ready
    S20 lights out
    S20 recovery 0 station=159 time=1.90
    S20 grid ready
    S20 controls gridHold=True drive=True recovery=True reset=True
    S20 grid ready
    S20 capture Grid
    S20 lights out
    S20 capture Launch
    S20 capture Sprint
