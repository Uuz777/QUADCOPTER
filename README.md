# QUADCOPTER 🛩️

A quadcopter with a 3D printed body, flown by a **custom ESP32 flight controller** that I'm writing from scratch.

> Status: 🚧 In progress (electronics bring-up)

<!-- Add a photo: put it in docs/images/ and uncomment -->
<!-- ![Drone photo](docs/images/drone.jpg) -->

## Goals
- Learn flight control end to end: sensors, filtering, PID, motor mixing
- Write my own firmware instead of using Betaflight/ArduPilot
- Document everything so others can learn from it

## Hardware
| Part | Model | Notes |
|---|---|---|
| Body | 3D printed, 455 mm motor to motor | Own design, not printed or tested yet |
| Power board | PDB-XT60 | Shares battery power to the ESCs |
| Flight controller | ESP32 dev board | |
| IMU | MPU6050 (I²C) | Gyro + accelerometer |
| Motors | 2212 920KV (4×) | |
| ESCs | 30A (4×) | |
| Propellers | 10×4.5 (4×) | |
| Battery | 3S LiPo, 2200 mAh "shorty" | 75 × 34 × 26.5 mm |
| Radio / receiver | TBD | |

Full list with prices: [hardware/parts-list.md](hardware/parts-list.md)

## Layout
![Drone layout](hardware/drone-layout.svg)

## 3D model
![SolidWorks model of the quadcopter](hardware/cad/images/Assembly_Picture_view.png)

SolidWorks parts, assembly, drawings and STEP files: **[hardware/cad/](hardware/cad/)**

## Wiring
![Wiring diagram](hardware/wiring-diagram.png)

Full design with diagram, power, and safety checklist: **[hardware/wiring.md](hardware/wiring.md)**

| ESP32 pin | Connects to |
|---|---|
| GPIO 25 / 26 / 27 / 13 | ESC 1–4 signal (motors M1–M4) |
| GPIO 21 / 22 | MPU6050 SDA / SCL |
| GPIO 16 | FS-iA6B receiver iBUS |
| VIN (5V) | ESC 1 BEC (only one ESC) |
| 3V3 | MPU6050 VCC |

## Firmware
Located in [`firmware/`](firmware/). Built with PlatformIO.

- [ ] Read raw IMU data
- [ ] Complementary filter for attitude
- [ ] PID loop on test rig
- [ ] Quad X motor mixing
- [ ] Receiver input
- [ ] First tethered flight

## Repo layout
```
firmware/   ESP32 source code
hardware/   parts list, wiring, schematics, 3D model
docs/       build log, photos, notes
```

## Build log
See [docs/build-log.md](docs/build-log.md) for progress, problems, and fixes.

Thrust and weight estimate: [docs/thrust-calculation.md](docs/thrust-calculation.md)

How and why it flies (physics, motor mixing, PID, flight time): [docs/flight-physics.md](docs/flight-physics.md)

## References
Guides and sources used for this build: [docs/references.md](docs/references.md)

## License
MIT
