# Stage 18    /    Windows validation
Unity 6000.7.0f1, Windows x64, PhysX, URP. Southpoint.unity is the only scene passed to the player build. The automated driver is enabled only with -horizon-test. It uses steering, throttle and brake commands. It does not reposition the car during the lap. The repeated closing coordinate was excluded from the 1,371 distinct stations.

## Results
The final executable passed its headless lap and handling test. The first three seconds of acceleration from the grid reached 76.1 km/h. The scripted stop reduced speed below 0.001 m/s. The subsequent reverse check reached 3.14 m/s. Grid recovery preceded one lap with a target of 22 m/s. Peak lateral displacement of the vehicle origin was 4.04 m, against 7.5 m nominal half width. No step during the lap had zero wheels grounded. This test does not certify every wheel was grounded at all times, high-speed grip, or unrestricted barrier coverage.

The DirectX 11 background graphics run used virtual Unity Input System devices with -horizon-views. W accelerated, C switched the camera, left trigger stopped the car and right trigger plus stick produced acceleration and steering. The two PNGs are camera render textures from that run, before the screen-space HUD. Direct hidden-window screenshots were unavailable. A separate unfocused non-batch test did not receive the simulated controls. Foreground manual driving, physical gamepad, mouse, audio playback quality, HUD appearance and frame timing still require hands-on review. The machine reported XR_ERROR_RUNTIME_UNAVAILABLE during OpenXR discovery. These desktop runs succeeded without a headset. No VR test or headset features are claimed.

## Final build and test log excerpts
    H18 BUILD Succeeded 147228081
    H18 key speed=16.9519 contacts=4
    H18 cockpit=True
    H18 pad brake=0.0001498931
    H18 pad throttle=5.943867 steer=9.226102
    H18 TEST BEGIN
    H18 hold 0.0001740867 contacts 4
    H18 accel=21.14414 stop=0.0001518834 reverse=3.140333
    H18 step=1000 v=0.6 station=154 err=0.00 contacts=4
    H18 step=2000 v=22.1 station=229 err=0.00 contacts=4
    H18 step=3000 v=21.4 station=316 err=0.01 contacts=4
    H18 step=4000 v=22.1 station=402 err=0.04 contacts=4
    H18 step=5000 v=21.6 station=489 err=0.15 contacts=4
    H18 step=6000 v=21.3 station=574 err=0.41 contacts=4
    H18 step=7000 v=21.6 station=659 err=0.45 contacts=4
    H18 step=8000 v=21.5 station=745 err=0.09 contacts=4
    H18 step=9000 v=21.4 station=830 err=0.19 contacts=4
    H18 step=10000 v=21.4 station=915 err=0.03 contacts=4
    H18 step=11000 v=22.1 station=1001 err=0.10 contacts=4
    H18 step=12000 v=21.8 station=1089 err=0.18 contacts=4
    H18 step=13000 v=22.1 station=1177 err=0.22 contacts=4
    H18 step=14000 v=21.9 station=1264 err=0.14 contacts=4
    H18 step=15000 v=22.0 station=1351 err=0.44 contacts=4
    H18 step=16000 v=22.1 station=67 err=0.00 contacts=4
    H18 PASS lap samples=1371 peak=21.14 m/s lateral=4.04 m airborneSteps=0 reverse=3.14 stop=0.000 hold=0.000
