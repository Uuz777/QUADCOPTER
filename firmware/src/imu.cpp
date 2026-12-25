// imu.cpp - MPU6050 driver (no extra library needed).
#include "imu.h"
#include <Wire.h>

namespace {
constexpr uint8_t MPU_ADDR = 0x68;  // AD0 pin low (default on GY-521)

// MPU6050 registers we use
constexpr uint8_t REG_CONFIG       = 0x1A;
constexpr uint8_t REG_GYRO_CONFIG  = 0x1B;
constexpr uint8_t REG_ACCEL_CONFIG = 0x1C;
constexpr uint8_t REG_ACCEL_XOUT_H = 0x3B;
constexpr uint8_t REG_PWR_MGMT_1   = 0x6B;
constexpr uint8_t REG_WHO_AM_I     = 0x75;

// Scale factors from the datasheet for the ranges we pick below
constexpr float GYRO_LSB_PER_DPS = 65.5f;   // +-500 deg/s range
constexpr float ACCEL_LSB_PER_G  = 4096.0f; // +-8 g range
}  // namespace

void Imu::writeReg(uint8_t reg, uint8_t value) {
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(reg);
  Wire.write(value);
  Wire.endTransmission();
}

bool Imu::begin(int sdaPin, int sclPin) {
  Wire.begin(sdaPin, sclPin);
  Wire.setClock(400000);  // fast I2C (400 kHz) so a read takes well under 1 ms

  // Check the chip answers with its ID (0x68)
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(REG_WHO_AM_I);
  if (Wire.endTransmission(false) != 0) return false;
  if (Wire.requestFrom(MPU_ADDR, (uint8_t)1) != 1) return false;
  if (Wire.read() != 0x68) return false;

  writeReg(REG_PWR_MGMT_1, 0x01);    // wake up, use the gyro's clock (more stable)
  delay(100);
  writeReg(REG_CONFIG, 0x03);        // built-in low-pass filter ~44 Hz: cuts motor vibration
  writeReg(REG_GYRO_CONFIG, 0x08);   // gyro range +-500 deg/s
  writeReg(REG_ACCEL_CONFIG, 0x10);  // accel range +-8 g
  delay(50);
  return true;
}

bool Imu::readRaw(int16_t raw[7]) {
  // 14 bytes in a row: accel X,Y,Z, temperature, gyro X,Y,Z (each 2 bytes, high byte first)
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(REG_ACCEL_XOUT_H);
  if (Wire.endTransmission(false) != 0) return false;
  if (Wire.requestFrom(MPU_ADDR, (uint8_t)14) != 14) return false;
  for (int i = 0; i < 7; i++) {
    uint8_t hi = Wire.read();
    uint8_t lo = Wire.read();
    raw[i] = (int16_t)((hi << 8) | lo);
  }
  return true;
}

void Imu::calibrateGyro(int samples) {
  // A still gyro should read 0, but every chip has a small offset. Average it and subtract it.
  double sum[3] = {0, 0, 0};
  int good = 0;
  int16_t raw[7];
  for (int i = 0; i < samples; i++) {
    if (readRaw(raw)) {
      sum[0] += raw[4];
      sum[1] += raw[5];
      sum[2] += raw[6];
      good++;
    }
    delay(2);
  }
  if (good == 0) return;
  for (int k = 0; k < 3; k++) gyroOffset_[k] = (float)(sum[k] / good);
}

bool Imu::read() {
  int16_t raw[7];
  if (!readRaw(raw)) return false;
  ax = raw[0] / ACCEL_LSB_PER_G;
  ay = raw[1] / ACCEL_LSB_PER_G;
  az = raw[2] / ACCEL_LSB_PER_G;
  tempC = raw[3] / 340.0f + 36.53f;  // formula from the datasheet
  gx = (raw[4] - gyroOffset_[0]) / GYRO_LSB_PER_DPS;
  gy = (raw[5] - gyroOffset_[1]) / GYRO_LSB_PER_DPS;
  gz = (raw[6] - gyroOffset_[2]) / GYRO_LSB_PER_DPS;
  return true;
}
