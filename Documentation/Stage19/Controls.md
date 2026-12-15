# PROJECT HORIZON     /     19
## Seated cockpit • Southpoint

Launch **Project Horizon XR.exe** in Builds/Stage19. Keep its Data folder, DLLs and runtime files together. The existing desktop build in Builds/Stage18 still works independently.

For PC VR, connect the headset, start its Windows OpenXR runtime and make sure the headset is ready before launch. Sit facing forward when tracking starts. Press the primary button on the right controller or F to align the seat. The player checks for a running XR display at startup. Without one, driving stays on the desktop. With the headset disconnected, restart after reconnecting. The optional -desktop argument skips manual XR startup.

### Without a headset

| Action | Control |
|---|---|
| Stage 19 seat preview / return to chase | V |
| Seated look | Hold right mouse and drag or use gamepad right stick |
| Center view | F |
| Raise or lower eye point | Page Up / Page Down |
| Move forward or back | Equals / minus on the number row |
| Restore seat offsets | Backspace |
| Accelerate / brake | W / S or gamepad right / left trigger |
| Steer | A and D or left stick. M enables mouse steering |
| Reverse | Hold B or gamepad east |
| Recover / grid restart | R / Home |
| Stage 18 camera toggle outside seat preview | C |
| Pause, then exit | Esc, then Q |

Height adjusts from −5.5 to +9 cm. Fore and aft reach adjusts by 9 cm each way. Seat adjustments persist. Look and recenter controls preserve the saved offsets. The desktop lap clock uses the starting grid as its gate, tracks net forward progress through 1,371 stations and rejects large jumps or departures from the survey corridor. This is a practice timer, not competitive cut detection. Use Home for a new attempt from the grid.

### Headset controls

| Action | Control |
|---|---|
| Drive / brake | Right / left trigger |
| Steer | Left thumbstick |
| Two-handed steering | Hold controllers apart at a comfortable width and squeeze both grips while level. Turn both hands like a wheel. Release to return to the stick |
| Center head pose | Right primary button or F |
| Recover to nearest track point | Left primary button |
| Reverse | Hold right secondary button and apply right trigger |

The angle of the line between grips determines steering, with 75 degrees from the starting angle giving full lock. This is relative steering without rendered hands, force feedback or a physical wheel peripheral. Both controllers must track for XR driving. Keyboard and gamepad commands still work with a tracked headset. On loss of tracking during controller driving, release the triggers and grips before resuming. The wheel shows an estimated gear and speed in km/h. Desktop overlays are separate from that physical display.

### Project

Open the UnityProject subdirectory with Unity 6000.7.0f1. The new scene is Assets/Horizon19/Southpoint XR.unity. Stage 19 reuses the Stage 18 physics scripts, engine loop and Kestrel assets. Keep Horizon17 and Horizon18 in Assets. Use Tools → Horizon → Build Stage 19 PC XR for the Windows build with temporary Touch, Touch Pro, Touch Plus and Valve Index profiles. The project defaults are restored after building. The executable is the intended XR test target. Editor Play Mode uses the project's own XR settings and may need those controller profiles enabled separately. BuildSeat.Make regenerates the scene from Stage 18 and replaces local edits to the Stage 19 scene.

### Scope

No physical OpenXR runtime was available during validation. Simulated device events cannot verify actual stereo rendering, comfort, physical controller mappings, frame timing or input latency. There is no Quest standalone APK. The environment remains the circuit prototype and its existing limits on trackside collision and terrain extent apply.
