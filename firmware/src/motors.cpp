// motors.cpp - ESC output using the ESP32's LEDC hardware PWM.
// Works with both Arduino-ESP32 core 2.x and 3.x (the LEDC functions changed name in 3.0).
#include "motors.h"

#ifndef ESP_ARDUINO_VERSION_MAJOR
#define ESP_ARDUINO_VERSION_MAJOR 2
#endif

void Motors::begin(const int pins[4], uint32_t freqHz) {
  periodUs_ = 1000000UL / freqHz;
  for (int i = 0; i < 4; i++) {
    pins_[i] = pins[i];
#if ESP_ARDUINO_VERSION_MAJOR >= 3
    ledcAttach(pins_[i], freqHz, RES_BITS);
#else
    ledcSetup(i, freqHz, RES_BITS);  // LEDC channel i for motor i
    ledcAttachPin(pins_[i], i);
#endif
    write(i, 1000);  // start with motors stopped
  }
}

void Motors::write(int index, int pulseUs) {
  if (index < 0 || index > 3) return;
  pulseUs = constrain(pulseUs, 1000, 2000);
  last_[index] = pulseUs;
  uint32_t duty = (uint32_t)((uint64_t)pulseUs * ((1UL << RES_BITS) - 1) / periodUs_);
#if ESP_ARDUINO_VERSION_MAJOR >= 3
  ledcWrite(pins_[index], duty);
#else
  ledcWrite(index, duty);
#endif
}

void Motors::writeAll(int pulseUs) {
  for (int i = 0; i < 4; i++) write(i, pulseUs);
}
