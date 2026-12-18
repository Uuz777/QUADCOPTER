# QUADCOPTER 🛩️

A quadcopter on an F450 frame, flown by a **custom ESP32 flight controller** that I'm writing from scratch.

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
| Frame | F450 (450 mm) | Built-in power distribution board |
| Flight controller | ESP32 dev board | |
| IMU | MPU6050 (I²C) | Gyro + accelerometer |
| Motors | 2212 920KV (4×) | |
| ESCs | 30A (4×) | |
| Propellers | 10×4.5 (4×) | |
| Battery | 3S LiPo, 2200–5000 mAh | |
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

Thrust and weight estimate: [docs/thrust-calculation.md](docs/thrust-calculation.md)

## License
MIT
