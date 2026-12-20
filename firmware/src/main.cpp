// Step 1: bench test. Blinks the on-board LED and reads the MPU6050.
// Wiring: MPU6050 VCC -> 3.3V, GND -> GND, SDA -> GPIO21, SCL -> GPIO22
// Without the MPU6050 connected, the LED still blinks and Serial says "not found".

#include <Arduino.h>
#include <Wire.h>

const int LED_PIN = 2;          // blue on-board LED on most ESP32 dev boards
const uint8_t MPU_ADDR = 0x68;  // MPU6050 I2C address (AD0 pin low)

void writeRegister(uint8_t reg, uint8_t value) {
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(reg);
  Wire.write(value);
  Wire.endTransmission();
}

bool mpuFound() {
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(0x75);  // WHO_AM_I register
  if (Wire.endTransmission(false) != 0) return false;
  Wire.requestFrom(MPU_ADDR, (uint8_t)1);
  return Wire.available() && Wire.read() == 0x68;
}

void setup() {
  pinMode(LED_PIN, OUTPUT);
  Serial.begin(115200);
  delay(500);
  Serial.println("QUADCOPTER flight controller - bench test");

  Wire.begin(21, 22);  // SDA, SCL
  if (mpuFound()) {
    writeRegister(0x6B, 0x00);  // PWR_MGMT_1: wake up the sensor
    Serial.println("MPU6050 found");
  } else {
    Serial.println("MPU6050 not found - check wiring");
  }
}

void loop() {
  digitalWrite(LED_PIN, !digitalRead(LED_PIN));

  // Read 14 bytes starting at ACCEL_XOUT_H: accel XYZ, temp, gyro XYZ
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(0x3B);
  if (Wire.endTransmission(false) == 0 && Wire.requestFrom(MPU_ADDR, (uint8_t)14) == 14) {
    int16_t raw[7];
    for (int i = 0; i < 7; i++) raw[i] = (Wire.read() << 8) | Wire.read();
    Serial.printf("accel x:%6d y:%6d z:%6d | gyro x:%6d y:%6d z:%6d\n",
                  raw[0], raw[1], raw[2], raw[4], raw[5], raw[6]);
  }
  delay(250);
}
