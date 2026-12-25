// QUADCOPTER flight controller
// Stage 2: IMU + tilt angles. NO motors are driven yet.
//
// What it does:
//   1. Finds the MPU6050 and measures the gyro offset (keep the board STILL for ~2 s).
//   2. Runs a fixed 250 Hz loop: read sensor -> update roll/pitch angles.
//   3. Prints roll, pitch, yaw rate and loop timing 10 times a second.
//
// Test: tilt the board right, left, nose up, nose down and check the signs
// match the comments in attitude.h. See firmware/README.md, Stage 2.

#include <Arduino.h>
#include "config.h"
#include "imu.h"
#include "attitude.h"

Imu imu;
Attitude att;

uint32_t lastLoopUs = 0;
uint32_t loopCount = 0;
uint32_t maxWorkUs = 0;    // longest time the loop body took (must stay under 4000 us)
uint32_t readErrors = 0;

void haltWithBlink(int periodMs) {
  // Something is wrong: blink fast forever so you can see it without the Serial Monitor.
  while (true) {
    digitalWrite(cfg::PIN_LED, !digitalRead(cfg::PIN_LED));
    delay(periodMs);
  }
}

void setup() {
  pinMode(cfg::PIN_LED, OUTPUT);
  digitalWrite(cfg::PIN_LED, HIGH);
  Serial.begin(115200);
  delay(500);
  Serial.println();
  Serial.println("QUADCOPTER flight controller - Stage 2: IMU + attitude");

  if (!imu.begin(cfg::PIN_SDA, cfg::PIN_SCL)) {
    Serial.println("ERROR: MPU6050 not found. Check VCC->3V3, GND, SDA->21, SCL->22.");
    haltWithBlink(100);
  }
  Serial.println("MPU6050 found. Calibrating gyro - keep the board STILL...");
  imu.calibrateGyro(1000);
  Serial.println("Calibration done.");

  imu.read();
  att.reset(imu.ax, imu.ay, imu.az);
  digitalWrite(cfg::PIN_LED, LOW);
  lastLoopUs = micros();
}

void loop() {
  // ---- Wait for the next 4 ms tick so every loop has the same length ----
  uint32_t now = micros();
  if (now - lastLoopUs < cfg::LOOP_US) return;
  float dt = (now - lastLoopUs) * 1e-6f;  // seconds since last loop (about 0.004)
  lastLoopUs = now;

  // ---- Sense ----
  if (imu.read()) {
    att.update(imu.ax, imu.ay, imu.az, imu.gx, imu.gy, imu.gz, dt, cfg::COMP_FILTER_ALPHA);
  } else {
    readErrors++;
  }

  // (Later stages add here: read receiver -> PID -> mixer -> motors)

  uint32_t workUs = micros() - now;
  if (workUs > maxWorkUs) maxWorkUs = workUs;

  // ---- Report 10 times a second (every 25 loops) ----
  loopCount++;
  if (loopCount % (cfg::LOOP_HZ / 10) == 0) {
    Serial.printf("roll:%7.2f  pitch:%7.2f  yawRate:%7.2f  | loop max %4lu us  i2c errors %lu\n",
                  att.roll, att.pitch, att.yawRate,
                  (unsigned long)maxWorkUs, (unsigned long)readErrors);
    maxWorkUs = 0;
  }

  // Heartbeat: LED toggles once a second while the loop is running
  if (loopCount % cfg::LOOP_HZ == 0) digitalWrite(cfg::PIN_LED, !digitalRead(cfg::PIN_LED));
}
