# QUADCOPTER 🛩️

A 5-inch quadcopter flown by a **custom ESP32 flight controller** that I'm writing from scratch.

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
| Frame | 5" quad frame (~220 mm wheelbase), TBD | Carbon or 3D printed |
| Flight controller | ESP32 dev board | |
| IMU | MPU6050 (I²C) | Gyro + accelerometer |
| Motors | TBD (4×, 2205–2306 class) | |
| ESCs | TBD (4-in-1 or 4× single) | |
| Propellers | 5" (4×) | |
| Battery | TBD | |
| Radio / receiver | TBD | |

Full list with prices: [hardware/parts-list.md](hardware/parts-list.md)

## Wiring
| MPU6050 | ESP32 |
|---|---|
| VCC | 3.3V |
| GND | GND |
| SDA | GPIO 21 |
| SCL | GPIO 22 |

Diagram: coming soon (save it as `hardware/wiring.png`)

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
hardware/   parts list, wiring, schematics
docs/       build log, photos, notes
```

## Build log
See [docs/build-log.md](docs/build-log.md) for progress, problems, and fixes.

## License
MIT
