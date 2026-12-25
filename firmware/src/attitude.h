// attitude.h - works out how tilted the drone is (roll and pitch angles).
//
// Complementary filter:
//   angle = ALPHA * (angle + gyroRate * dt)  +  (1 - ALPHA) * accelAngle
// The gyro is smooth and fast but slowly drifts.
// The accelerometer never drifts but is noisy (motor vibration).
// Mixing them gives the best of both.
#pragma once
#include <math.h>

class Attitude {
 public:
  float roll = 0;   // degrees, + = right side down
  float pitch = 0;  // degrees, + = nose up
  float yawRate = 0; // degrees per second, + = nose turning left (counter-clockwise from above)

  // Start from the accelerometer so the angle is correct immediately.
  void reset(float ax, float ay, float az) {
    roll = accelRoll(ay, az);
    pitch = accelPitch(ax, ay, az);
  }

  // Call once per loop. dt = time since last call in seconds.
  void update(float ax, float ay, float az, float gx, float gy, float gz, float dt, float alpha) {
    roll  = alpha * (roll  + gx * dt) + (1.0f - alpha) * accelRoll(ay, az);
    pitch = alpha * (pitch + gy * dt) + (1.0f - alpha) * accelPitch(ax, ay, az);
    yawRate = gz;
  }

 private:
  static constexpr float RAD_TO_DEG_F = 57.29578f;
  static float accelRoll(float ay, float az) { return atan2f(ay, az) * RAD_TO_DEG_F; }
  static float accelPitch(float ax, float ay, float az) {
    return atan2f(-ax, sqrtf(ay * ay + az * az)) * RAD_TO_DEG_F;
  }
};
