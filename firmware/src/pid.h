// pid.h - a PID controller.
//
//   output = Kp * error  +  Ki * (sum of error over time)  +  Kd * (how fast it's changing)
//
//   P: pushes back in proportion to the error  (the main "spring")
//   I: slowly builds up to cancel steady errors (e.g. an off-centre battery)
//   D: resists fast movement                     (the "shock absorber", stops wobble)
#pragma once
#include <Arduino.h>

class Pid {
 public:
  Pid(float kp, float ki, float kd, float iLimit, float outLimit)
      : kp_(kp), ki_(ki), kd_(kd), iLimit_(iLimit), outLimit_(outLimit) {}

  // setpoint = what we want, measured = what the sensor says, dt = seconds since last call
  float update(float setpoint, float measured, float dt) {
    float error = setpoint - measured;

    integral_ += ki_ * error * dt;
    integral_ = constrain(integral_, -iLimit_, iLimit_);  // anti wind-up

    // D on the measurement (not the error) so a sudden stick move doesn't cause a kick
    float derivative = (dt > 0 && hasLast_) ? -(measured - lastMeasured_) / dt : 0.0f;
    lastMeasured_ = measured;
    hasLast_ = true;

    float out = kp_ * error + integral_ + kd_ * derivative;
    return constrain(out, -outLimit_, outLimit_);
  }

  // Clear the memory. Called while on the ground so I doesn't build up before take-off.
  void reset() {
    integral_ = 0;
    hasLast_ = false;
  }

 private:
  float kp_, ki_, kd_, iLimit_, outLimit_;
  float integral_ = 0;
  float lastMeasured_ = 0;
  bool hasLast_ = false;
};
