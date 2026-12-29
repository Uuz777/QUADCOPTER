# F450 drone CAD

Open `F450_Drone_Assembly.SLDASM` in SolidWorks 2025. Front of the drone is +X (red arms).
`step/` has copies for other CAD programs. `scripts/BuildDrone.cs` is the C# code that built the models through the SolidWorks API.

![Assembly](images/Assembly_Isometric.png)

![Top view](images/Assembly_Top.png)

## Drawings

One sheet per part, plus the full assembly with a parts list, as PDF and SolidWorks drawing files.

| Sheet | Part number |
|---|---|
| [Full assembly](drawings/F450_Drone_Assembly.PDF) | F450-00 |
| [Arm](drawings/Arm.PDF) | F450-01 |
| [Top plate](drawings/Top_Plate.PDF) | F450-02 |
| [Bottom plate](drawings/Bottom_Plate.PDF) | F450-03 |
| [Motor](drawings/Motor_2212_920KV.PDF) | F450-04 |
| [Propeller, CW](drawings/Prop_10x4.5_CW.PDF) | F450-05 |
| [Propeller, CCW](drawings/Prop_10x4.5_CCW.PDF) | F450-06 |
| [ESC](drawings/ESC_30A.PDF) | F450-07 |
| [Battery](drawings/Battery_3S_2200mAh.PDF) | F450-08 |
| [ESP32 board](drawings/ESP32_DevKit.PDF) | F450-09 |
| [MPU6050 board](drawings/MPU6050_GY521.PDF) | F450-10 |
| [Receiver](drawings/Receiver_FS-iA6B.PDF) | F450-11 |

The sheets show the main dimensions only. Slots, the arm's truss pattern and some thicknesses are not dimensioned.

## 3D printing

Only the arms (4), top plate and bottom plate are meant to be printed. Everything else is a bought part, modelled to check the fit.

- **The arm has not been strength-tested.** Print one first and check the fit with the real motor and screws.
- Use PETG or nylon, not PLA.
- The 1.8 mm plates suit fiberglass and are probably too thin in plastic. A thicker print version is still to do.
- Never fly on printed propellers.
## Measure these on the real parts first

| What | Model | Where it came from |
|---|---|---|
| Motor to diagonal motor | 455 mm | HJ450 drawing |
| Motor holes | 16 and 19 mm apart, 3.5 mm dia | HJ450 drawing |
| Outside of plate to outside of plate | 40 mm | HJ450 drawing |
| Motor face to foot | 53 mm | HJ450 drawing |
| Bottom plate | 180 x 113.6 mm | F450 outline (HJ450 drawing says 110) |
| Top plate | 107.5 x 107.5 mm | HJ450 drawing |
| Plate thickness | 1.8 mm | One replacement plate listing |
| Arm screw holes | 23.0, 16.5 and 21.0 mm apart | Hummingbird.UAV arm drawing |
| Motor | 28 dia x 24 mm | One 2212 920KV listing |
| Propeller | 254 mm, 114.3 mm pitch | 10 x 4.5 inch |
| Battery | 75 x 34 x 26.5 mm | Zeee "shorty" listing (other 2200 mAh packs are longer) |
| ESC | 45 x 24 x 11 mm | One 30A SimonK listing (others are up to 55 mm long) |
| ESP32 board | 51.8 x 28.2 mm | One user's measurement |
| MPU6050 board | 21 x 16 mm | GY-521 listings |
| Receiver | 47 x 26.2 x 15 mm | FS-iA6B listings |

## Assumed, no source

Arm beam depth, skin, rib and leg thickness, truss pattern, leg shape, propeller blade shape and hub height,
motor shaft length, screw pilot hole sizes, circuit board thickness, header height,
circuit board mounting hole positions, and where each electronic part sits.

Propeller directions match `firmware/src/config.h` (front right and rear left counter-clockwise).

The battery is modelled between the plates, but `hardware/drone-layout.svg` shows it strapped underneath.
The ESP32 and receiver sit side by side on the top plate here, not front and rear.

## Not modelled

Screws, wires, battery strap, and standoffs or padding under the electronics.
The assembly parts are fixed in place, not mated, and the sketches have no dimensions on them yet.

## Sources

- F450 outline, arm drawing and HJ450 drawing: https://george-hawkins.github.io/arf-drone/docs/f450-dimensions
- Plate thickness: https://zbotic.in/product/f450-frame-board/
- Battery: https://www.ypc.co.uk/product/zeee-3s-lipo-battery-2200mah-11-1v-50c-shorty-battery-with-xt60-plug-2-pack/
- ESC: https://robocraze.com/30a-esc
- ESP32: https://forum.fritzing.org/t/doit-esp32-devkit-v1/6158/9
- Receiver: https://www.flyingtech.co.uk/product/flysky-fs-ia6b-6ch-2-4ghz-afhds-receiver-rx-with-ppm-telemetry/
