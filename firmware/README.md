# Firmware

ESP32 flight controller code, built with PlatformIO in VS Code.

## Open and upload
1. In VS Code, **File → Open Folder** and pick this `firmware` folder (not the repo root).
2. Plug in the ESP32 with a USB-C **data** cable.
3. Click **→ (Upload)** in the blue bar at the bottom, then the **plug icon (Serial Monitor)**.

## Code layout
| File | Job |
|---|---|
| `src/config.h` | Every pin and setting in one place (matches `hardware/wiring.md`) |
| `src/imu.h/.cpp` | Reads the MPU6050 gyro and accelerometer, converts to deg/s and g |
| `src/attitude.h` | Complementary filter: works out roll and pitch angles |
| `src/main.cpp` | Fixed 250 Hz control loop that ties it all together |

## Build stages
Each stage is tested on the bench before the next one starts. **Props stay OFF until Stage 7.**

| Stage | What it adds | Status |
|---|---|---|
| 1 | Bench test: LED blink + raw MPU6050 values | ✅ Done (build passed) |
| 2 | IMU driver, gyro calibration, roll/pitch angles, 250 Hz loop | ✅ Code written, test when parts arrive |
| 3 | Receiver: read the FlySky sticks over iBUS (GPIO 16) | ⏳ Next |
| 4 | Motors: ESC signals, ESC calibration, arm/disarm switch (props OFF) | ⏳ |
| 5 | PID controllers + Quad X mixer | ⏳ |
| 6 | Safety: failsafe on signal loss, low-battery warning | ⏳ |
| 7 | Tethered first hover and PID tuning | ⏳ |

## Stage 2 test (when the ESP32 and MPU6050 arrive)
1. Wire the MPU6050: VCC → **3V3**, GND → GND, SDA → GPIO 21, SCL → GPIO 22.
2. Lay the sensor flat with its printed arrow (X) pointing to the **front** of the drone.
3. Upload, open the Serial Monitor, and **don't touch it** for 2 seconds while it calibrates.
4. Lying flat, roll and pitch should both read close to **0**.
5. Tilt it and check the signs:
   - right side down → **roll positive**
   - nose up → **pitch positive**
   - turn it left (counter-clockwise from above) → **yawRate positive**
   If any sign is backwards, note which one. It's a one-line fix.
6. `loop max` should stay well under **4000 us**, and `i2c errors` should stay at 0.
7. If the LED blinks very fast and nothing prints, the MPU6050 wasn't found: check the wiring.
