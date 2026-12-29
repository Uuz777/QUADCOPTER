# Quadcopter CAD

Open `Camera_Drone_Assembly.SLDASM` in SolidWorks 2025. The front of the drone is +X.
`Camera_Drone_Exploded.SLDASM` is the same drone with the lid, battery and ESCs moved apart. The assembly drawing uses it.
`step/` has copies for 3D printing and other CAD programs.

![Quadcopter](images/Assembly_Picture_view.png)

![Bottom view](images/Assembly_Bottom.png)

> **Not printed, flown or strength-tested yet.** Print one arm first and check the motor and ESC fit.

## Drawings

One sheet per part, plus the full assembly with a parts list. Each is a PDF and a SolidWorks drawing (`.SLDDRW`).

| Sheet | Part number | Quantity | Print or buy |
|---|---|---|---|
| [Full assembly](drawings/Camera_Drone_Assembly.PDF) | QC-00 | | |
| [Lower body](drawings/Body_Lower.PDF) | QC-01 | 1 | Print |
| [Cover](drawings/Body_Cover.PDF) | QC-02 | 1 | Print |
| [Battery deck](drawings/Battery_Deck.PDF) | QC-03 | 1 | Print |
| [Arm with leg](drawings/Camera_Drone_Arm.PDF) | QC-04 | 4 | Print |
| [Camera (dummy)](drawings/Camera_Dummy.PDF) | QC-05 | 1 | Print, optional |
| [Motor](drawings/Motor_2212_920KV.PDF) | QC-06 | 4 | Buy |
| [Propeller, CW](drawings/Prop_10x4.5_CW.PDF) | QC-07 | 2 | Buy |
| [Propeller, CCW](drawings/Prop_10x4.5_CCW.PDF) | QC-08 | 2 | Buy |
| [ESC](drawings/ESC_30A.PDF) | QC-09 | 4 | Buy |
| [Battery](drawings/Battery_3S_2200mAh.PDF) | QC-10 | 1 | Buy |
| [ESP32 board](drawings/ESP32_DevKit.PDF) | QC-11 | 1 | Buy |
| [MPU6050 board](drawings/MPU6050_GY521.PDF) | QC-12 | 1 | Buy |
| [Receiver](drawings/Receiver_FS-iA6B.PDF) | QC-13 | 1 | Buy |
| [Power board](drawings/Power_Board.PDF) | QC-14 | 1 | Buy |

The shopping list with links is `hardware/parts-list.md` in the [project repo](https://github.com/Uuz777/QUADCOPTER/blob/main/hardware/parts-list.md).

The sheets show the main dimensions only. Wall and floor thickness (2.5 and 3 mm), wire openings and screw hole depths are not dimensioned.

## 3D printing

- Use PETG or nylon. PLA is fine for checking the fit, not for flying.
- Print the arm with its flat top on the bed and the leg pointing up.
- Never fly on printed propellers.

## Where the sizes come from

- **Body, cover, deck, arms and legs:** own design. The look was based on a picture of a camera drone that had no dimensions.
- **Motor spacing:** 455 mm diagonal. Motor holes are 16 and 19 mm apart, from an F450-size [arm drawing](https://george-hawkins.github.io/arf-drone/docs/f450-dimensions).
- **Bought parts:** from shop listings, so measure the real ones before printing.

| Part | Modelled size |
|---|---|
| Motor | 28 dia x 24 mm |
| Propeller | 254 mm, 114.3 mm pitch |
| Battery | 75 x 34 x 26.5 mm ("shorty", other 2200 mAh packs are longer) |
| ESC | 45 x 24 x 11 mm |
| ESP32 board | 51.8 x 28.2 mm |
| MPU6050 board | 21 x 16 mm |
| Receiver | 47 x 26.2 x 15 mm |
| Power board | 36 x 50 x 4 mm, 30.5 mm hole spacing |

Propeller blade shape, circuit board thickness, header height and board hole positions are assumed.

## Good to know

- The arms are bolted on and do not fold. The camera and front eyes are only for looks.
- The MPU6050 sits 26 mm ahead of the centre, pointing the same way as the drone.
- Propeller directions match `firmware/src/config.h` (front right and rear left counter-clockwise).
- Screws, wires, the battery strap and foam padding are not modelled.
- The parts are fixed in place, not mated, and the sketches have no dimensions on them.
- `scripts/BuildCameraDrone.cs` is the C# code that built the models through the SolidWorks API. The models were made with AI help.
