# Project Horizon VR

![Southpoint time trial](Documentation/Stage23/Ghost.png)

Race the Kestrel F09 or Meridian R7 against two rivals at Southpoint Circuit. Choose one to three laps, a difficulty and a starting camera.

Select **Time Trial** for a solo standing start. Complete a clean run to save a reference for the selected car. On later attempts, follow the cyan ghost and compare three sector times. A negative gap means you are ahead. Turn Ghost off to keep only the timing comparison. Using recovery invalidates that attempt.

## Open Stage 23

1. Install Git LFS and run `git lfs install` before cloning. In an existing clone, run `git lfs pull`.
2. In Unity Hub, add **UnityProject** inside the checkout. The repository root also contains the earlier Stage 17 project.
3. Open with Unity 6000.7.0f1 and let Unity restore packages and import assets.
4. Open [Southpoint Trial](UnityProject/Assets/Horizon23/Southpoint%20Trial.unity) and press Play.

Use the arrow keys and Enter to navigate. Drive with WASD, change camera with C and pause with Esc. Desktop play works without a headset. PC VR requires a compatible OpenXR runtime and still needs hardware testing.

For a Windows build, install Windows Build Support and use **Tools > Horizon > Build Stage 23 PC XR**. The output goes to `Builds/Stage23` outside the UnityProject folder.

[Stage 23 guide and tests](Documentation/Stage23/Validation.md) · [Driving controls](Documentation/Stage22/Controls.md) · [Stage 22 scene](UnityProject/Assets/Horizon22/Southpoint%20Weekend.unity)

## Source files

- **UnityProject** contains the racing scenes, scripts, models, audio, XR configuration and package manifests.
- **Blender_Source** and **Exported_Assets** contain the VR preparation file and exported resources.
- **Tools** contains asset preparation scripts. Some scripts reference original cinematic sources outside this checkout.
- **Documentation** contains stage reports and previews.

Unity regenerates its caches and solution files locally. Compiled players are excluded.
