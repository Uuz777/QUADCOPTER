// motors.h - sends the speed signal to the 4 ESCs.
// Each ESC wants a pulse every 4 ms: 1000 us = stop, 2000 us = full power.
#pragma once
#include <Arduino.h>

class Motors {
 public:
  void begin(const int pins[4], uint32_t freqHz);

  // Set one motor (0..3 = M1..M4) to a pulse width in microseconds.
  void write(int index, int pulseUs);

  // All four motors to the same value (e.g. stop).
  void writeAll(int pulseUs);

  int last(int index) const { return last_[index]; }

 private:
  int pins_[4];
  uint32_t periodUs_ = 4000;
  int last_[4] = {1000, 1000, 1000, 1000};
  static constexpr int RES_BITS = 14;  // 16384 steps per period: ~0.25 us resolution at 250 Hz
};
