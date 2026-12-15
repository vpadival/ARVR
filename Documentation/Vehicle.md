# Kestrel F09   /   rig sheet

Local Unity coordinates use +X right, +Y up, +Z forward. Blender +Y maps to Unity +Z. Local origin is on the nominal ground plane. Wheelbase 3.55 m. Front track 1.678 m and rear track 1.620 m. The spin center follows the axle, independent of the projecting wheel nut.

|Wheel|Center XYZ in metres|Radius|Nominal tire width|Overall including hub|
|---|---|---:|---:|---:|
|Wheel_FL|-0.8390, 0.3610, 1.6200|0.361|0.275|0.3036|
|Wheel_FR|0.8390, 0.3610, 1.6200|0.361|0.275|0.3036|
|Wheel_RL|-0.8100, 0.3710, -1.9300|0.371|0.345|0.3705|
|Wheel_RR|0.8100, 0.3710, -1.9300|0.371|0.345|0.3705|

Use independent visual transforms for wheel poses. Spin on local X and steer the fronts about Y. The separate upright and caliper follow suspension and steering only. Steering rotates around local Z at (0.0000, 0.6180, 0.2060). The dashboard is its child. The cockpit trim and driver are separate. The seated driver is a static visual mesh. Hide or split the head before using the estimated eye point (0.0000, 0.9020, -0.3800) derived from the helmet and visor. Confirm visibility and IPD with real hardware. Suspension links are static at rest.

The Blender survey origin is (-145.0636, -1605.1047, 98.3482). The Unity spawn is (0.0049, 0.0447, 0.0008), forward (0.9811, -0.1112, 0.1583), up (0.1098, 0.9938, 0.0177). A 45 mm clearance allows gravity settling. Garage 08 is at (-63.4161, 6.1438, -63.9170). Apply these transforms only once. Stage 17 contains no driving code or active vehicle physics.

## Meridian R7 retained in Stage 16

The original spin axle centers below are world XYZ in the source snapshot. Dimensions are tire mesh bounds, in metres.

- FL  (0.0000, 0.0000, 0.0000) · 0.2699, 0.6920, 0.6920
- FR  (0.0000, 0.0000, 0.0000) · 0.2699, 0.6920, 0.6920
- RL  (0.0000, 0.0000, 0.0000) · 0.3272, 0.7080, 0.7080
- RR  (0.0000, 0.0000, 0.0000) · 0.3272, 0.7080, 0.7080