// My QUADCOPTER flight controller - Lesson 2
// Talk to the MPU6050 over I2C and print acceleration + rotation.

#include <Arduino.h>
#include <Wire.h>          // the I2C library

const int LED_PIN = 2;
const int SDA_PIN = 21;
const int SCL_PIN = 22;
const uint8_t MPU_ADDR = 0x68;   // the sensor's I2C address

// Write one value into one register of the sensor
void writeRegister(uint8_t reg, uint8_t value) {
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(reg);       // which register
  Wire.write(value);     // what to put in it
  Wire.endTransmission();
}

// Read one register from the sensor
uint8_t readRegister(uint8_t reg) {
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(reg);
  Wire.endTransmission(false);
  Wire.requestFrom(MPU_ADDR, (uint8_t)1);
  return Wire.read();
}

// Each measurement is 2 bytes: high byte first, then low byte
int16_t read16() {
  uint8_t high = Wire.read();
  uint8_t low  = Wire.read();
  return (int16_t)((high << 8) | low);
}

void setup() {
  Serial.begin(115200);
  pinMode(LED_PIN, OUTPUT);
  delay(500);

  Wire.begin(SDA_PIN, SCL_PIN);

  // 1. Is the sensor there?
  uint8_t id = readRegister(0x75);
  Serial.print("WHO_AM_I = 0x");
  Serial.println(id, HEX);
  if (id != 0x68) {
    Serial.println("MPU6050 not found - check wiring!");
    while (true) {                 // stop here and blink fast
      digitalWrite(LED_PIN, !digitalRead(LED_PIN));
      delay(100);
    }
  }

  // 2. Wake it up
  writeRegister(0x6B, 0x00);
  Serial.println("MPU6050 is awake");
}

void loop() {
  // 3. Ask for 14 bytes starting at register 0x3B
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(0x3B);
  Wire.endTransmission(false);
  Wire.requestFrom(MPU_ADDR, (uint8_t)14);

  int16_t rawAx = read16();
  int16_t rawAy = read16();
  int16_t rawAz = read16();
  int16_t rawTemp = read16();
  int16_t rawGx = read16();
  int16_t rawGy = read16();
  int16_t rawGz = read16();

  // 4. Convert raw numbers to real units (datasheet, default ranges)
  float ax = rawAx / 16384.0;   // g   (1 g = gravity)
  float ay = rawAy / 16384.0;
  float az = rawAz / 16384.0;
  float gx = rawGx / 131.0;     // degrees per second
  float gy = rawGy / 131.0;
  float gz = rawGz / 131.0;
  float tempC = rawTemp / 340.0 + 36.53;  // chip temperature (datasheet formula)

  Serial.printf("accel  x:%5.2f  y:%5.2f  z:%5.2f g  |  gyro x:%6.1f  y:%6.1f  z:%6.1f deg/s  |  %.1f C\n",
                ax, ay, az, gx, gy, gz, tempC);

  digitalWrite(LED_PIN, !digitalRead(LED_PIN));  // heartbeat
  delay(200);
}
