# Firmware

ESP32 flight controller code, built with PlatformIO in VS Code.

## Open and upload
1. In VS Code, **File → Open Folder** and pick this `firmware` folder (not the repo root).
2. Plug in the ESP32 with a USB-C **data** cable.
3. Click **→ (Upload)** in the blue bar at the bottom, then the **plug icon (Serial Monitor)**.

## Code layout
| File | Job |
|---|---|
| `src/config.h` | Every pin, channel, limit and PID gain in one place |
| `src/imu.h/.cpp` | Reads the MPU6050 gyro and accelerometer |
| `src/attitude.h` | Complementary filter: roll and pitch angles |
| `src/receiver.h/.cpp` | Decodes the FlySky iBUS signal (14 channels) |
| `src/motors.h/.cpp` | ESC signals (1000 to 2000 us) using the ESP32's hardware PWM |
| `src/pid.h` | PID controller |
| `src/main.cpp` | The 250 Hz loop: sense, listen, decide (arm/failsafe), control, act |

## How it flies (angle / self-level mode)
1. Sticks set a **wanted angle** (up to 30 deg) for roll and pitch, and a **wanted spin rate** for yaw.
2. Angle loop: `wanted rate = 2.0 x (wanted angle - measured angle)`.
3. Rate PIDs turn the rate error into a motor correction in microseconds.
4. The Quad X mixer adds or subtracts that correction from each motor.

## Safety features
- Can't arm unless: arm switch flipped OFF then ON, throttle at the bottom, radio OK, drone roughly level.
- Can't arm at power-on even if the switch was left on.
- **Failsafe:** no radio for 0.5 s = motors stop.
- Tilted more than 60 deg while armed = motors stop.
- Low battery (under 10.5 V) = LED blinks fast. Land.

## Status LED
| LED | Meaning |
|---|---|
| Slow blink | Disarmed, ready |
| Solid | **ARMED**, motors spinning |
| Fast blink | Low battery |
| Very fast blink, nothing printed | MPU6050 not found |

## Build stages
**Props stay OFF until Stage 7.**

| Stage | What it adds | Status |
|---|---|---|
| 1 | Bench test: LED blink + raw MPU6050 values | ✅ Done |
| 2 | IMU driver, gyro calibration, roll/pitch angles, 250 Hz loop | ✅ Code written |
| 3 | Receiver: FlySky sticks over iBUS (GPIO 16) | ✅ Code written |
| 4 | Motors: ESC signals, ESC calibration, arm/disarm switch | ✅ Code written |
| 5 | PID controllers + Quad X mixer | ✅ Code written |
| 6 | Failsafe, crash cut-off, low-battery warning | ✅ Code written |
| 7 | Tethered first hover and PID tuning | ⏳ After all bench tests pass |

## Transmitter setup (FlySky FS-i6X), once
1. Bind the FS-iA6B receiver to the transmitter (see the FlySky manual).
2. **Functions setup → Aux. channels → Channel 5 → SwA.** SwA is now the ARM switch.
3. Set **output mode** to **iBUS** (System setup → RX setup → Output mode → iBUS).
4. Wire the receiver's iBUS **servo** port signal to GPIO 16.

## Bench tests (PROPS OFF, in this order)
1. **Sensors:** power by USB, open the Serial Monitor. Tilt the drone: right side down → roll +, nose up → pitch +.
2. **Radio:** move each stick and check the `RX` numbers: roll stick right → `r` goes up, throttle up → `thr` goes up, SwA → `arm` about 2000.
   If pitch stick forward makes `p` go **down**, reverse channel 2 on the transmitter (Functions setup → Reverse).
3. **ESC calibration** (once):
   - unplug ESC 1's red wire from the ESP32, power the ESP32 by USB
   - transmitter on, **throttle stick at FULL**, reset the ESP32
   - follow the Serial Monitor: plug in the battery, wait for the beeps, throttle down, wait for the beeps
   - unplug everything, put ESC 1's red wire back
4. **Motor direction:** arm, raise the throttle a little. Check each motor spins the right way (see `hardware/drone-layout.svg`).
   Wrong way = swap any two of that motor's three wires.
5. **Mixer check:** armed, throttle about 1/3. Tilt the drone by hand:
   - right side down → the **right** motors (M1, M2) should speed up
   - nose down → the **front** motors (M2, M4) should speed up
   If one is backwards, **stop**: that axis's sign needs fixing before props go on.
6. **Failsafe:** armed, then switch the transmitter off. The motors must stop within half a second.
