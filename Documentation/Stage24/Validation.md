# Stage 24 | Southpoint Weather

In UnityProject, open Assets/Horizon24/Southpoint Weather.unity. Choose Race Setup in the main menu. Use the arrow keys, gamepad or mouse to select conditions. Choose Done, then Start Race or Time Trial. To build a Windows player use Tools > Horizon > Build Stage 24 PC XR.

![Weather controls](Setup.png)

## Choosing conditions

Clear keeps the track dry. Rain starts with a saturated track. Changing starts dry, builds rain from 12 to 29 seconds, and clears the sky between 62 and 81 seconds. The asphalt wets from 15 to 44 seconds and dries from 74 to 137 seconds. This sequence runs once per event on the race clock. Pause freezes the sequence. Restart resets it.

Morning, noon and dusk are fixed time presets. The selection changes the sun direction, sky, ambient lighting, fog and ocean highlights. Dusk retains the original sky. Changing weather drives cloud cover independently of the hour.

## Driving

The desktop HUD reports the time preset, current surface conditions and wetness percentage. At full wetness each WheelCollider uses 81% of its original longitudinal stiffness and 76% of its lateral stiffness. These are prototype tuning values. The AI lowers its target speed and takes more care approaching bends. The same surface model applies across the circuit, including off-track ground.

Each car, forecast and time preset has its own trial record. The ghost appears after a clean finish. Old Stage 23 times remain available in Stage 23. Race and trial settings stay in memory for the current session.

![Wet cockpit](Cockpit.png)

## Scope

Rain uses a camera-centered volume of 3,200 streaks and a synthesized looping sound. The wet material changes reflectivity and color across the main asphalt. Reflection probes are inherited from dusk with brightness adjustments. Local puddles, aquaplaning, windshield accumulation, wipers, tire spray and an advancing day cycle are outside this version. Physical headset tracking, VR performance and speaker playback still require hardware checks.

## Final Windows player validation

Unity 6000.7.0f1 built the Windows x64 player. [Player log excerpts](Runs.txt) include six accelerated runs using automated drivers. The player checked the asphalt material, all twelve wheel friction settings, pause, finish, retry and return to menu. The changing-weather checks also required full wetness and a damp surface after the rain ended. All six runs finished without recovery.

| Run | Conditions | Player | Event | Seconds |
| --- | --- | --- | --- | --- |
| 14 | Rain at dusk | F09 | Pro race | 147.50 |
| 15 | Morning rain | R7 | Trial against a saved ghost | 175.67 |
| 16 | Changing at noon | R7 | Two laps | 302.03 |
| 17 | Changing at noon | R7 | One lap | 156.69 |
| 18 | Clear morning | F09 | Pro race | 132.37 |
| 19 | Clear dusk | R7 | Sport race | 148.66 |

An earlier wet Pro run required an AI recovery. The final driver checks local corner radii and braking distance before picking its approach speed. The repeat passed. These times reflect scripted driver inputs and targets, not a benchmark of vehicle capability.

The following images are camera captures from run 17. The desktop HUD renders separately.

![Clear at the start](Noon.png)
![Rain at 37 seconds](Shower.png)
![Drying surface at 86 seconds](Drying.png)
