// imu.h - reads the MPU6050 gyro + accelerometer over I2C.
#pragma once
#include <Arduino.h>

class Imu {
 public:
  // Starts I2C and configures the sensor. Returns false if the MPU6050 isn't found.
  bool begin(int sdaPin, int sclPin);

  // Measures the gyro's zero offset. The drone MUST be completely still while this runs.
  void calibrateGyro(int samples = 1000);

  // Reads one new sample. Returns false if the I2C read failed.
  bool read();

  // Latest values, already converted to real units.
  float ax = 0, ay = 0, az = 0;  // acceleration in g (1 g = gravity)
  float gx = 0, gy = 0, gz = 0;  // rotation rate in degrees per second
  float tempC = 0;               // chip temperature in deg C

 private:
  bool readRaw(int16_t raw[7]);
  void writeReg(uint8_t reg, uint8_t value);
  float gyroOffset_[3] = {0, 0, 0};
};
