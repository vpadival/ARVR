# Stage 23 | Southpoint Trial

Open UnityProject in Unity 6000.7.0f1 and load Assets/Horizon23/Southpoint Trial.unity. The Stage 22 scene remains available. The new stage reuses its car meshes, environment and audio. Use Tools > Horizon > Build Stage 23 PC XR to build for Windows.

Select a car in Garage and a camera in Race Setup. Choose Time Trial and Start Trial. The trial is one standing-start lap regardless of the race length setting. The first sector includes the approach from the grid. The split gates divide the circuit by centerline sample count. Your result screen shows each sector duration and its difference from the previous reference. Negative values mean faster.

![Trial selection](Trial.png)

## Replay and timing

The first clean finish establishes a reference. Each car keeps its fastest eligible run in a local binary file under Application.persistentDataPath. The 20 Hz recording contains elapsed time, furthest route progress, chassis position and rotation. Playback interpolates by time. Live delta compares your progress to reference time at the same station. The cyan ghost has no colliders, hides within about 3.2 m of the player and disappears at the finish. Switching it off preserves the delta. Recovery invalidates the run. The recording limit is about 30 minutes. Local times and ghosts are excluded from the repository.

![Catching the reference](Ghost.png)
![Faster run](Results.png)

## Automated verification

[Selected player log lines](Runs.txt) cover two Windows builds. Runs 2 through 7 exercised the initial build. Runs 9 through 11 exercised the final build after adding ghost removal at the finish. The test driver uses accelerated physics and a separate temporary reference folder. Simulated keyboard and gamepad events exercised menus. Camera previews omit the separate desktop HUD.

| Run | Check | Observed |
| --- | --- | --- |
| 2 and 3 | Separate first records | Kestrel 132.37 s and Meridian 148.66 s |
| 4 | Standard Pro race | Both AI cars and the Meridian finished |
| 5 and 6 | Slower attempts after restarting | Ghost visible, positive gap, both records preserved |
| 7 and 11 | Recovery | One recovery per attempt, no new record |
| 9 | Faster Kestrel | 129.33 s, all sectors faster, ghost hidden at finish, new record reloaded |
| 10 | Meridian with ghost off | No ghost, positive delta, reference preserved |

The ghost reproduces the body trajectory with fixed wheel poses. Clean eligibility uses recovery events and route progress. It does not enforce detailed track limits. The local OpenXR runtime was unavailable, so physical headset operation, controller tracking and VR frame rate remain unverified.
