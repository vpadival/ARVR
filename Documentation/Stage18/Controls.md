# PROJECT HORIZON    /    18
## Southpoint    ·    Desktop free practice

Run **Project Horizon.exe** in Builds/Stage18 on Windows x64. Keep the executable, DLLs and Data folder together. Start in chase view on the downhill grid. Hold the accelerator to release the parking hold. Brake well before the first corner. Use recovery if the car leaves the track.

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Accelerate | W or up arrow | Right trigger |
| Brake and hold at rest | S, space or down arrow | Left trigger or south (A) |
| Steer | A/D or left/right arrows | Left stick |
| Reverse | Hold B | Hold east (B) |
| Look around | Hold right mouse and drag | Right stick |
| Toggle mouse steering | M, then move horizontally from screen center | — |
| Chase / cockpit | C | North (Y) |
| Recover at nearest station | R | West (X) |
| Return to grid | Home | — |
| Pause / resume | Escape | Start |
| Quit from pause | Q | Select / View |

The gold marker shows the car on the circuit outline. The bottom-right panel shows road speed, a speed-based gear estimate, rev indicator and camera mode. The engine loop comes from the original Kestrel 09 stem and changes pitch with simulated revs. The gear indication and audio are approximations. The power model applies torque directly to the driven wheels.

## Unity editing

Use Unity Hub to open the **UnityProject** subdirectory with editor 6000.7.0f1. Open Assets/Horizon18/Southpoint.unity and press Play. The original SampleScene and Horizon17 prefab remain separate. The desktop player is built from Southpoint alone. XR initialization is disabled during the desktop build and the editor project setting is restored afterward.

The 815 kg chassis uses four compound body shapes and four WheelColliders at the measured centers, with 0.361 m front and 0.371 m rear radii. Physics steps at 100 Hz. Steering lock falls with speed. Wheel poses follow PhysX and the brake calipers stay upright. The steering display moves with the wheel. Recovery uses the original centerline and road collider. No Blender path drives the player.

## Scope

This is a single-car test circuit. No headset controls, traffic, AI opponents, timed race or island streaming. The moving wheel assemblies use static wishbone geometry. Trackside props, garage interiors and most fencing are decorative. Drive on the raceway. The local terrain has visible boundaries. There is no damage simulation. Steering and grip values are prototype tuning, not measured Kestrel telemetry.

## Rebuild and diagnostics

The Unity editor method SouthpointBuild.Build builds the saved scene for Windows. SouthpointBuild.Make regenerates the Stage 18 scene from the Stage 17 prefab before building and will replace local scene edits. Only use Make on a backed-up copy. The optional player flag -horizon-test runs the automatic handling and lap check and exits. Normal launch always uses player input.
