# Firmware

ESP32 flight controller code, built with PlatformIO in VS Code.

## Open and upload
1. In VS Code, **File → Open Folder** and pick this `firmware` folder (not the repo root).
2. Plug in the ESP32 with a USB-C **data** cable.
3. Click **→ (Upload)** in the blue bar at the bottom, then the **plug icon (Serial Monitor)**.

## Current stage
`src/main.cpp`: bench test. Blinks the LED and prints raw MPU6050 accelerometer and gyro values.

## Planned modules
- `imu`: MPU6050 read over I²C (SDA 21, SCL 22)
- `attitude`: complementary filter
- `pid`: rate/angle PID loops
- `mixer`: Quad X motor mixing
- `rx`: FlySky iBUS receiver input
