# Stage 26 | Southpoint Strategy

Open UnityProject with Unity 6000.7.0f1 and load Assets/Horizon26/Southpoint Strategy.unity. The build menu is Tools > Horizon > Build Stage 26 PC XR. Windows players are generated in Builds/Stage26.

## Drive a stop

1. Select two laps in Race Setup. In Strategy select soft tires, 5 L of fuel, a lap-one stop, hard replacement tires and +10 L.
2. Start Race. Pit assist engages near the end of the requested lap as you approach the pit entry. You may call or cancel before that point using P, D-pad up or the pause menu.
3. The car follows the existing pit road under assisted steering, braking, shifting and throttle. The central service lane is limited to 60 km/h. Entry and exit tapers are outside the speed zone.
4. Garage 08 fits a fresh set in 3.2 seconds. Fuel then flows at 2 L per second up to the 16 L capacity. The race clock keeps running. After the exit, resume driving at the control handover message.

![Strategy](Strategy.png)

## Choices

| Tire | Dry grip relative to medium | Saturated grip relative to medium | Relative wear |
| --- | --- | --- | --- |
| Soft | 1.045 | 0.94 | 1.72 |
| Medium | 1 | 1 | 1 |
| Hard | 0.976 | 0.93 | 0.63 |
| Wet | 0.895 | 1.19 | 2.60 dry to 0.83 wet |

These game tuning values multiply the weather, temperature and wear effects inherited from Stage 25. Choose a 5, 9 or 16 L start. Consumption follows distance, throttle and idle time. Each litre adds 0.745 kg. At zero indicated fuel, emergency drive limits power and requests the next available stop. Select no fuel, +5 L, +10 L or fill. Each service fits fresh tires. Time trials use 10 L, no stops and separate references by starting compound.

Pit stops are optional and apply to the player. AI opponents stay on the racing line. Service uses a timer and progress display. There are no animated mechanics, manual box positioning or pit penalties. Time of day, weather and car selection remain available. The fuel and tire values are simulation estimates.

## Windows validation

Unity 6000.7.0f1 built the Windows x64 player. The six [automated runs](Runs.txt) used accelerated physics and scripted driving. All finished without recovery. The tests checked fuel balance within 0.02 L, the speed zone, service timing, tire choice, restart and return to menu. The speed log for each station is in m/s. The summary and rejoin speeds are in km/h. The car accelerates on the exit taper after leaving the speed zone.

| Run | Event | Result |
| --- | --- | --- |
| 10 | Kestrel, two laps, scheduled stop | Soft to hard, 10 L added in an 8.20 s stop, 56.05 km/h peak inside the zone |
| 11 | Meridian, two laps, manual gearbox, rain | Called from pause menu, soft to wet, 10 L added, 56.30 km/h peak |
| 12 | Kestrel, three laps, changing weather | Lap-two stop, emergency drive, filled to 16 L, 11.21 s service |
| 13 | Meridian, one lap | Service before the finish line. A final-lap stop finishes on the parallel pit timing line. |
| 14 | Kestrel time trial | Fixed 10 L start and no pit service |
| 15 | Kestrel two-lap Pro race | Normal 16 L start and no pit service |

The first parked-car implementation locked the rigidbody and caused an exit stall. The final version uses the brakes. All three multi-lap pit runs had four tire contacts at release and rejoin. Stationary drift in the four stops was at most 1 mm in the logs. The OpenXR runtime was unavailable, so headset operation, controller input and VR performance remain unverified. Menu navigation used simulated keyboard and gamepad input. The on-demand test used the pause menu. Direct human driving and the dedicated pit hotkeys were not exercised.

![Tire change](Service.png)
![Fuel delivery](Fuel.png)
![Finish](Results.png)
