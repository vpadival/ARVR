# Stage 22 | Southpoint Weekend

Unity 6000.7.0f1 built a separate Windows x64 player successfully. Unity reported 199,152,185 bytes. The project uses the prior Southpoint Dusk environment. All 138 recorded Horizon20, Horizon21 and XR files matched their pre-build SHA-256 hashes after the settings restore.

## Vehicle conversion

The Blender export was run in memory on the original Stage 16 file without saving it. Tools/Meridian22.py writes the intermediate Meridian.bytes file at its last command-line argument. Assets/Horizon22/Editor/BuildWeekend.cs imports it and generates the scene. Use BuildWeekend.Build for routine builds. Make regenerates the Stage 22 scene from Stage 21 and would replace manual Stage 22 scene edits.

The R7 includes 329,848 triangles and 28 finishes. Four moving wheels, four brake assemblies, steering and body use the original local proportions. Front wheels sit 0.825 m each side at +1.377 m, rear wheels 0.830 m each side at -1.370 m. Tire radii are 0.346 and 0.354 m. The car switches the player chassis to 1,360 kg with two simplified hulls, different suspension, torque, brakes and downforce. Handling and driver eye position are estimates. Engine sound uses the Kestrel loop at lower pitch. The cockpit has a live speed and race readout. The small passenger telemetry graphic is decorative.

## Automated Windows player tests

| Car | Laps | Difficulty | Place | Race time | Player recoveries |
| --- | --- | --- | --- | --- | --- |
| Meridian R7 | 1 | Sport | 2 | 2m 28.66s | 0 |
| Kestrel F09 | 2 | Pro | 2 | 4m 21.70s | 0 |
| Meridian R7 | 3 | Club | 1 | 7m 19.47s | 0 |

The player used injected keyboard events to open Garage and choose the Meridian and a virtual gamepad to open Race Setup. Remaining actions used the menu handlers directly. The automated driver used the vehicle physics at accelerated simulation speed. Tests checked the paused clock, all three finishers, results, repeat race reset and return to menu. Tests bypass personal best writes. These runs do not establish human handling quality, physical device behavior, frame rate or personal best persistence.

Reproduce with -weekend-tour -r7 for the 1440 × 810 Direct3D camera previews, -weekend-test -long -pro -chase for the Kestrel and -weekend-test -three -club -r7 for the Club race. Camera captures omit the desktop driving HUD drawn separately. The final images were reviewed for framing, pause overlay clipping and cockpit lettering.

OpenXR reported XR_ERROR_RUNTIME_UNAVAILABLE. Headset display, stereo performance, ergonomics, tracking, physical controller bindings and physical mouse navigation remain untested. The R7 needs profiling on target VR hardware before selecting mesh reduction levels.
