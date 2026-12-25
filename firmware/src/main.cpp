// QUADCOPTER flight controller - full version (stages 1-6)
//
// ESP32 + MPU6050 + FlySky iBUS + 4 ESCs on an F450 frame, self-levelling ("angle") mode.
//
// !!! SAFETY: test with PROPS OFF until every check in firmware/README.md passes. !!!
//
// Every 4 ms (250 Hz) the loop does:
//   1. SENSE    read the gyro + accelerometer, work out roll and pitch angles
//   2. LISTEN   read the sticks from the receiver
//   3. DECIDE   arm / disarm / failsafe
//   4. CONTROL  angle loop -> rate PID loops -> motor mixer
//   5. ACT      send the four motor speeds to the ESCs
//
// Status LED:  slow blink = disarmed, solid = ARMED, fast blink = low battery,
//              very fast blink forever = MPU6050 not found.

#include <Arduino.h>
#include "config.h"
#include "imu.h"
#include "attitude.h"
#include "receiver.h"
#include "motors.h"
#include "pid.h"

Imu imu;
Attitude att;
Receiver rx;
Motors motors;

// Inner (rate) loop PIDs: wanted rotation speed (deg/s) -> motor correction (us)
Pid pidRollRate (cfg::RATE_RP_KP,  cfg::RATE_RP_KI,  cfg::RATE_RP_KD,  cfg::PID_I_LIMIT, cfg::PID_OUT_LIMIT);
Pid pidPitchRate(cfg::RATE_RP_KP,  cfg::RATE_RP_KI,  cfg::RATE_RP_KD,  cfg::PID_I_LIMIT, cfg::PID_OUT_LIMIT);
Pid pidYawRate  (cfg::RATE_YAW_KP, cfg::RATE_YAW_KI, cfg::RATE_YAW_KD, cfg::PID_I_LIMIT, cfg::PID_OUT_LIMIT);

bool armed = false;
bool armSwitchSeenLow = false;  // the arm switch must be OFF once before we can arm (no arming at power-on)
float vbat = 0;                 // battery voltage (filtered)

uint32_t lastLoopUs = 0;
uint32_t loopCount = 0;
uint32_t maxWorkUs = 0;
uint32_t imuErrors = 0;

// ------------------------------------------------------------------ helpers

void haltWithBlink(int periodMs) {
  motors.writeAll(cfg::MOTOR_OFF_US);
  while (true) {
    digitalWrite(cfg::PIN_LED, !digitalRead(cfg::PIN_LED));
    delay(periodMs);
  }
}

// Stick position as -1.0 .. +1.0 (centre = 0), with a small dead zone in the middle.
float stick(int ch) {
  int v = rx.channel(ch) - 1500;
  if (abs(v) < cfg::STICK_DEADBAND_US) return 0.0f;
  return constrain(v / 500.0f, -1.0f, 1.0f);
}

void resetPids() {
  pidRollRate.reset();
  pidPitchRate.reset();
  pidYawRate.reset();
}

void disarm(const char* reason) {
  armed = false;
  armSwitchSeenLow = false;  // must flip the switch OFF and ON again to re-arm
  motors.writeAll(cfg::MOTOR_OFF_US);
  resetPids();
  Serial.printf(">>> DISARMED: %s\n", reason);
}

float readBattery() {
  return analogReadMilliVolts(cfg::PIN_VBAT) / 1000.0f * cfg::VBAT_DIVIDER;
}

// ESC calibration: teaches the ESCs where 1000 us (stop) and 2000 us (full) are.
// Do it ONCE, PROPS OFF, ESP32 on USB with ESC 1's red wire unplugged (see README).
void escCalibration() {
  Serial.println();
  Serial.println("*** ESC CALIBRATION MODE - PROPS MUST BE OFF ***");
  motors.writeAll(cfg::MOTOR_MAX_US);
  Serial.println("Sending FULL throttle. Plug in the battery NOW.");
  Serial.println("Wait for the ESC beeps, then pull the throttle stick all the way DOWN.");
  while (true) {
    rx.update();
    if (rx.signalOk(cfg::RX_TIMEOUT_MS) && rx.channel(cfg::CH_THROTTLE) < 1100) break;
    digitalWrite(cfg::PIN_LED, (millis() / 100) % 2);
    delay(5);
  }
  motors.writeAll(cfg::MOTOR_OFF_US);
  Serial.println("Sent ZERO throttle. Wait for the confirmation beeps...");
  delay(4000);
  Serial.println("Calibration done. Unplug the battery and USB, then reconnect normally.");
  haltWithBlink(1000);
}

// ------------------------------------------------------------------ setup

void setup() {
  pinMode(cfg::PIN_LED, OUTPUT);
  digitalWrite(cfg::PIN_LED, HIGH);

  // Motors first, so the ESCs see "stop" (1000 us) as early as possible
  const int motorPins[4] = {cfg::PIN_M1, cfg::PIN_M2, cfg::PIN_M3, cfg::PIN_M4};
  motors.begin(motorPins, cfg::ESC_PWM_HZ);

  Serial.begin(115200);
  delay(300);
  Serial.println();
  Serial.println("QUADCOPTER flight controller - full version");

  rx.begin(cfg::PIN_RX_IBUS);
  analogSetPinAttenuation(cfg::PIN_VBAT, ADC_11db);  // lets GPIO 34 read up to ~3.1 V

  // Throttle stick held at FULL during power-on = ESC calibration mode
  uint32_t t0 = millis();
  while (millis() - t0 < 2000) {
    rx.update();
    delay(5);
  }
  if (rx.signalOk(cfg::RX_TIMEOUT_MS) && rx.channel(cfg::CH_THROTTLE) > 1900) {
    escCalibration();  // never returns
  }
  Serial.println(rx.signalOk(cfg::RX_TIMEOUT_MS) ? "Receiver: OK" : "Receiver: NO SIGNAL (is the transmitter on and bound?)");

  if (!imu.begin(cfg::PIN_SDA, cfg::PIN_SCL)) {
    Serial.println("ERROR: MPU6050 not found. Check VCC->3V3, GND, SDA->21, SCL->22.");
    haltWithBlink(80);
  }
  Serial.println("MPU6050 found. Calibrating gyro - keep the drone STILL and LEVEL...");
  imu.calibrateGyro(1000);
  imu.read();
  att.reset(imu.ax, imu.ay, imu.az);

  vbat = readBattery();
  Serial.printf("Battery: %.2f V\n", vbat);
  Serial.println("Ready. Throttle DOWN, then flip the ARM switch (SwA) to arm.");

  digitalWrite(cfg::PIN_LED, LOW);
  lastLoopUs = micros();
}

// ------------------------------------------------------------------ main loop

void loop() {
  // Run exactly every 4 ms
  uint32_t now = micros();
  if (now - lastLoopUs < cfg::LOOP_US) return;
  float dt = (now - lastLoopUs) * 1e-6f;
  lastLoopUs = now;
  loopCount++;

  // ---------- 1. SENSE ----------
  if (imu.read()) {
    att.update(imu.ax, imu.ay, imu.az, imu.gx, imu.gy, imu.gz, dt, cfg::COMP_FILTER_ALPHA);
  } else {
    imuErrors++;
  }
  float rollRate  = imu.gx;   // deg/s, + = rolling right
  float pitchRate = imu.gy;   // deg/s, + = nose going up
  float yawRate   = -imu.gz;  // deg/s, + = nose turning RIGHT (clockwise seen from above)

  // ---------- 2. LISTEN ----------
  rx.update();
  bool rxOk = rx.signalOk(cfg::RX_TIMEOUT_MS);
  int throttleIn = rx.channel(cfg::CH_THROTTLE);
  bool armSwitch = rx.channel(cfg::CH_ARM) > 1700;
  if (!armSwitch && rxOk) armSwitchSeenLow = true;

  // Battery, 10 times a second, smoothed
  if (loopCount % 25 == 0) vbat = 0.9f * vbat + 0.1f * readBattery();
  bool lowBattery = vbat > cfg::VBAT_PRESENT_V && vbat < cfg::VBAT_LOW_V;

  // ---------- 3. DECIDE: arm / disarm / failsafe ----------
  if (!armed) {
    bool level = fabsf(att.roll) < 20 && fabsf(att.pitch) < 20;
    if (armSwitch && armSwitchSeenLow && rxOk && throttleIn < cfg::ARM_THROTTLE_MAX_US && level) {
      armed = true;
      resetPids();
      Serial.println(">>> ARMED - motors will spin!");
    }
  } else {
    if (!rxOk)          disarm("FAILSAFE - radio signal lost");
    else if (!armSwitch) disarm("arm switch off");
    else if (fabsf(att.roll) > cfg::CRASH_ANGLE_DEG || fabsf(att.pitch) > cfg::CRASH_ANGLE_DEG)
                         disarm("tilted too far (crash?)");
  }

  // ---------- 4. CONTROL + 5. ACT ----------
  float rollOut = 0, pitchOut = 0, yawOut = 0;
  if (armed) {
    if (throttleIn < cfg::ARM_THROTTLE_MAX_US) {
      // Throttle at the bottom: sitting on the ground. Idle, and don't let the I terms build up.
      resetPids();
      motors.writeAll(cfg::MOTOR_IDLE_US);
    } else {
      // Sticks -> what we want
      float wantRoll    =  stick(cfg::CH_ROLL)  * cfg::MAX_ANGLE_DEG;     // stick right = roll right
      float wantPitch   = -stick(cfg::CH_PITCH) * cfg::MAX_ANGLE_DEG;     // stick forward = nose down
      float wantYawRate =  stick(cfg::CH_YAW)   * cfg::MAX_YAW_RATE_DPS;  // stick right = yaw right

      // Outer loop: angle error -> wanted rotation rate
      float wantRollRate  = cfg::ANGLE_KP * (wantRoll  - att.roll);
      float wantPitchRate = cfg::ANGLE_KP * (wantPitch - att.pitch);

      // Inner loop: rate PIDs -> motor corrections (us)
      rollOut  = pidRollRate.update (wantRollRate,  rollRate,  dt);
      pitchOut = pidPitchRate.update(wantPitchRate, pitchRate, dt);
      yawOut   = pidYawRate.update  (wantYawRate,   yawRate,   dt);

      float throttle = map(throttleIn, 1000, 2000, cfg::MOTOR_IDLE_US, cfg::THROTTLE_MAX_US);

      // Quad X mixer (see docs/flight-physics.md)
      //   roll right  -> left motors (M3, M4) faster, right motors (M1, M2) slower
      //   nose up     -> front motors (M2, M4) faster, rear motors (M1, M3) slower
      //   yaw right   -> CCW motors (M2, M3) faster, CW motors (M1, M4) slower
      float m1 = throttle - rollOut - pitchOut - yawOut;  // rear right,  CW
      float m2 = throttle - rollOut + pitchOut + yawOut;  // front right, CCW
      float m3 = throttle + rollOut - pitchOut + yawOut;  // rear left,   CCW
      float m4 = throttle + rollOut + pitchOut - yawOut;  // front left,  CW

      motors.write(0, constrain((int)m1, cfg::MOTOR_IDLE_US, cfg::MOTOR_MAX_US));
      motors.write(1, constrain((int)m2, cfg::MOTOR_IDLE_US, cfg::MOTOR_MAX_US));
      motors.write(2, constrain((int)m3, cfg::MOTOR_IDLE_US, cfg::MOTOR_MAX_US));
      motors.write(3, constrain((int)m4, cfg::MOTOR_IDLE_US, cfg::MOTOR_MAX_US));
    }
  } else {
    motors.writeAll(cfg::MOTOR_OFF_US);
    resetPids();
  }

  uint32_t workUs = micros() - now;
  if (workUs > maxWorkUs) maxWorkUs = workUs;

  // ---------- Status LED ----------
  if (lowBattery)  digitalWrite(cfg::PIN_LED, (millis() / 100) % 2);   // fast blink
  else if (armed)  digitalWrite(cfg::PIN_LED, HIGH);                   // solid
  else             digitalWrite(cfg::PIN_LED, (millis() / 500) % 2);   // slow blink

  // ---------- Report to the Serial Monitor, 10 times a second ----------
  if (loopCount % 25 == 0) {
    Serial.printf("%s %s| roll %6.1f pitch %6.1f yawRate %6.1f | RX thr %4d r %4d p %4d y %4d arm %4d | "
                  "M %4d %4d %4d %4d | %5.2f V | loop %4lu us\n",
                  armed ? "ARMED " : "disarm", rxOk ? "" : "NO-RX ",
                  att.roll, att.pitch, yawRate,
                  throttleIn, rx.channel(cfg::CH_ROLL), rx.channel(cfg::CH_PITCH),
                  rx.channel(cfg::CH_YAW), rx.channel(cfg::CH_ARM),
                  motors.last(0), motors.last(1), motors.last(2), motors.last(3),
                  vbat, (unsigned long)maxWorkUs);
    maxWorkUs = 0;
  }
}
