# Firmware

ESP32 flight controller code (PlatformIO). Planned modules:

- `imu` — MPU6050 read over I²C (SDA 21, SCL 22)
- `attitude` — complementary filter
- `pid` — rate/angle PID loops
- `mixer` — motor mixing
- `rx` — receiver input
