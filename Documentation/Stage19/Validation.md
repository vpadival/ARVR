# Stage 19 validation • Windows x64
## Results

Unity 6000.7.0f1 built the standalone player. The final build returned zero from all three diagnostic runs. Phase one attempted actual OpenXR startup, received XR_ERROR_RUNTIME_UNAVAILABLE and verified desktop fallback. Simulated input was then enabled explicitly for the test. No physical headset session was established.

| Run | Evidence |
|---|---|
| -binding-check | Eight checks. Virtual Unity Input System XRHMD and Touch controller events exercised the tracked pose driver and XR Interaction Toolkit readers. A 6 cm translation and 22° head rotation were followed by recentering. Throttle, braking, stick, grip steering and headset tracking loss passed. |
| -seat-check | Eleven checks. Seat limits, yaw calibration, 8 cm lean, camera switching, driver hiding, two-hand steering, stick fallback, motion, controller loss and rearming. Seated.png and LookRight.png are camera render textures from this simulated test in DirectX 11. They are mono and exclude desktop overlays. |
| -horizon-test | Stage 18 automated driver using the same PhysX car in the new scene. One completed 3.44 km lap at a target 22 m/s. The grid gate clock recorded 159.86 seconds. Maximum lateral displacement of the vehicle origin was 4.04 m. No steps had all wheels airborne. |

The configured player uses a seated XR Origin and tracked pose driver, device tracking with a calibrated offset, and single-pass instanced rendering. Actual stereo images, real XR runtime negotiation, headset audio, physical controllers and sustained VR performance have not been tested. The testing flag that substitutes a running display is restricted to the binding diagnostic. Normal startup requires a running XR display to switch to headset view.

Stage 18 source files at the scene level and original XR settings matched their pre-build hashes. The new Windows player lives in its own folder. Stage 18 is retained separately.

## Selected final log lines
    S19 profile ValveIndexControllerProfile Standalone
    S19 profile MetaQuestTouchPlusControllerProfile Standalone
    S19 profile OculusTouchControllerProfile Standalone
    S19 profile MetaQuestTouchProControllerProfile Standalone
    S19 BUILD Succeeded 147250593
    [Subsystems] Failed to initialize subsystem OpenXR Display [error: 1]
    S19 no running XR display. Desktop controls active.
    S19 OK desktop fallback
    S19 seated=True live=True
    S19 OK tracked pose driver translation and yaw (0.06, 0.00, 0.00)
    S19 OK controller recenter
    S19 OK right trigger 9.780968
    S19 OK left brake 0.000174667
    S19 OK left stick 18.85
    S19 OK two controller grip -16.82171
    S19 OK lost HMD brake
    S19 binding failures=0
    S19 desktop selected
    S19 seated=True live=False
    S19 OK seated position and yaw calibration
    S19 OK driver hidden and camera swap
    S19 OK 80 mm lean
    S19 OK seat comfort limits
    S19 OK two-hand wheel signs and scale
    S19 OK stick fallback
    S19 OK trigger accelerates on four wheels
    S19 OK lost hand tracking brake
    S19 OK reacquisition throttle interlock
    S19 OK neutral release rearms
    S19 seated=False live=False
    S19 OK desktop return
    S19 seat check failures=0
    S19 desktop selected
    S19 LAP 1 time=159.86
    H18 PASS lap samples=1371 peak=21.14 m/s lateral=4.04 m airborneSteps=0 reverse=3.14 stop=0.000 hold=0.000
