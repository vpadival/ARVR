# PROJECT HORIZON   /   20
## Southpoint Sprint

Open **Southpoint Sprint.exe** in Builds/Stage20. Keep the DLLs, Data and runtime folders together. The standalone Windows player attempts OpenXR at launch. Add -desktop to skip manual XR startup. Start the headset and its Windows OpenXR runtime before launch for PC VR.

You start third in the black-and-gold Kestrel 09. Lagoon 27 starts ahead on the left and Hibiscus 54 starts on the right. Hold W or the accelerator to start the five-light countdown. The grid hold releases at green. Cross the chequered line, complete one circuit and cross it again. The race clock starts at green, so sector one includes the short launch run. Times are cumulative on track. The results panel shows separate sector durations and finishing order. A clean personal best is saved locally if you finish without recovery.

|Action|Keyboard and mouse|Gamepad|
|---|---|---|
|Start|W or Enter|Right trigger or A|
|Drive / brake|W / S or Space|Right / left trigger|
|Turn|A and D, arrows or M for mouse steering|Left stick|
|Reverse|Hold B|Hold B|
|Change view|C for chase or cockpit, V for seated preview|Y switches normal views|
|Look around|Right mouse drag|Right stick|
|Center in seat preview|F|Release the look stick|
|Seat height and reach|Page Up / Down and equals / minus. Backspace to reset|—|
|Recover|R|X|
|Restart grid|Home at any time, Enter after finishing|A after finishing|
|Pause and resume|Esc|Start|
|Quit when paused|Q|View|

### Headset

Use the right trigger to launch and accelerate, the left to brake and the left thumbstick to steer. Hold both grips with your hands apart and level for relative two-handed steering. Turn both hands like a steering wheel, then release to return to the stick. Right primary recenters the view. Left primary recovers during the race or resets the grid after finishing. Hold right secondary and right trigger to reverse. Release the triggers and grips after tracking loss. Position, sector, elapsed time, gear and speed appear on the physical steering wheel. The full results table and map are desktop overlays.

### Race rules and scope

Recovery returns a car to its last safe track station and holds it for two seconds while the clock runs. It also excludes that attempt from the personal best. Recoveries can be triggered automatically by leaving the course or overturning. This is a local sprint prototype with no network competition or formal corner-cut adjudication. The two opponents use the same four-wheel PhysX model with steering and speed targets based on the surveyed road. They have different preferred lanes, pace and proximity responses. Close racing can still produce contact. Trackside scenery retains the earlier limits on collision coverage.

### Unity

Open UnityProject with Unity 6000.7.0f1. Load Assets/Horizon20/Southpoint Sprint.unity. Keep the earlier asset folders. The new scene references their imported meshes, materials and audio. The Stage 20 scripts are independent adaptations of the earlier vehicle and seated controls. Tools → Horizon → Build Stage 20 PC XR rebuilds the saved sprint scene with the temporary Windows XR profiles. BuildSprint.Make regenerates Stage 20 from the Stage 19 scene and replaces local Stage 20 scene edits. Use the separate Stage 19 player for solo practice.
