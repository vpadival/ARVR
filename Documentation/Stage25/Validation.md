# Stage 25 | Southpoint Handling

Open UnityProject with Unity 6000.7.0f1, then load Assets/Horizon25/Southpoint Handling.unity and press Play. Use Tools > Horizon > Build Stage 25 PC XR to rebuild. The Windows player is generated under Builds/Stage25.

## Garage

![Car and handling settings](Garage.png)

Choose the Kestrel F09 or Meridian R7. Start with automatic shifting, ABS and traction control enabled. Toggle each independently in Garage before an event. The computer opponents retain their assists. In manual mode the clutch is automatic and you select forward gears.

| Action | Keyboard | Gamepad | PC VR |
| --- | --- | --- | --- |
| Shift up | E | Right bumper | Right stick up |
| Shift down | Q | Left bumper | Right stick down |
| Reverse | Hold B | Hold B | Right secondary |
| Pause and inspect tires | Esc | Start | Left secondary |

Release the stick between shifts. The limiter cuts drive torque at redline. If the next lower gear would over-rev the engine, brake before trying again. The desktop HUD shows gear, RPM, assist activity and remaining tread bars. Pause or finish for numeric tire readings. Each combination of car, conditions, gearbox and assists has its own Stage 25 time-trial reference.

## Model

Both cars have seven forward ratios expressed as speed at redline. Launch clutch slip, a torque curve, a brief torque interruption on shifts and engine braking are modeled. The F09 uses a 14,500 RPM ceiling and 58 ms shift cut. The R7 uses 8,200 RPM and 105 ms. Physics runs in 10 ms steps. The limiter uses vehicle speed as a shaft-speed approximation.

Each tire accumulates heat and wear from load, speed, slip and braking. Weather affects cooling. Temperature and wear multiply the wet-weather friction settings. Recovery preserves tire state while restarting restores fresh tires. ABS releases brake pressure on slipping wheels. Traction control trims drive torque per rear wheel.

The engine mix combines the prior loops with a synthesized layer driven by RPM, throttle and shift events. [Kestrel sample](Kestrel.wav) and [Meridian sample](Meridian.wav) isolate that layer during the straight-line checks. They exclude the base loop, weather and opponent audio.

## Limits

These values are prototype tuning. No measured tire compounds, full clutch simulation, transmission damage or pit-service system are included. The machine reported no OpenXR runtime. Physical controller mappings, headset comfort and the final speaker mix still need hardware checks.

## Validation

![Wet race results](Results.png)

Unity 6000.7.0f1 built the Windows x64 player. [Player excerpts](Runs.txt) show the six final checks. Full events used accelerated simulation, a scripted driver and simulated menu inputs. In manual races the test driver explicitly requests shifts. The two straight-line runs used simulated keyboard events for throttle, shifting and braking at normal time scale.

| Run | Test | Observed |
| --- | --- | --- |
| 10 | R7 manual, Pro, rain | Three upshifts and two downshifts. Both assists intervened. |
| 11 | F09 automatic, two laps, changing weather | No assist intervention with both off. Tread remaining ranged from 89.7% to 93.1%. |
| 12 | R7 automatic, rainy trial | A previously recorded ghost loaded and the car finished without recovery. |
| 13 | F09 manual, straight | First gear limited at 78.5 km/h. E shifted up. Q was rejected above 91 km/h and accepted after braking. |
| 14 | R7 manual, straight | First gear limited at 72.5 km/h. The same shift sequence passed. |
| 15 | F09 manual, Pro, dry | ABS off registered zero intervention while traction control remained active. |

The four full events completed without recovery. Checks included tire wear, temperature bounds, RPM bounds, weather-adjusted grip, pause, restart and fresh tires. Assist counts in the log measure individual wheel physics steps. The mono 44.1 kHz engine-layer captures peaked below digital clipping. The screenshots use the player camera and omit the desktop driving HUD rendered separately.
