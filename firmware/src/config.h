// config.h - every pin and setting in one place.
// Matches hardware/wiring.md. Change a pin here and the whole program follows.
#pragma once
#include <Arduino.h>

namespace cfg {

// ---- Pins ----
constexpr int PIN_LED     = 2;   // on-board blue LED (status light)
constexpr int PIN_SDA     = 21;  // MPU6050 SDA
constexpr int PIN_SCL     = 22;  // MPU6050 SCL
constexpr int PIN_MPU_INT = 4;   // MPU6050 INT (optional, not used yet)
constexpr int PIN_RX_IBUS = 16;  // FlySky iBUS signal (UART2 RX)
constexpr int PIN_VBAT    = 34;  // battery voltage divider (10k / 2.2k)

constexpr int PIN_M1 = 25;  // ESC 1, rear right,  CW
constexpr int PIN_M2 = 26;  // ESC 2, front right, CCW
constexpr int PIN_M3 = 27;  // ESC 3, rear left,   CCW
constexpr int PIN_M4 = 13;  // ESC 4, front left,  CW

// ---- Control loop ----
constexpr uint32_t LOOP_HZ = 250;                  // control loop runs 250 times a second
constexpr uint32_t LOOP_US = 1000000UL / LOOP_HZ;  // = 4000 microseconds per loop

// ---- Attitude filter ----
// How much we trust the gyro vs the accelerometer each loop (0..1).
// 0.98 = mostly gyro (smooth, fast), slowly corrected by the accelerometer (no drift).
constexpr float COMP_FILTER_ALPHA = 0.98f;

}  // namespace cfg
