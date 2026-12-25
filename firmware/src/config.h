// config.h - every pin and setting in one place.
// Matches hardware/wiring.md. Change a value here and the whole program follows.
#pragma once
#include <Arduino.h>

namespace cfg {

// ---------------- Pins ----------------
constexpr int PIN_LED     = 2;   // on-board blue LED (status light)
constexpr int PIN_SDA     = 21;  // MPU6050 SDA
constexpr int PIN_SCL     = 22;  // MPU6050 SCL
constexpr int PIN_MPU_INT = 4;   // MPU6050 INT (optional, not used)
constexpr int PIN_RX_IBUS = 16;  // FlySky iBUS signal (UART2 RX)
constexpr int PIN_VBAT    = 34;  // battery voltage divider (10k / 2.2k)

constexpr int PIN_M1 = 25;  // ESC 1, rear right,  CW
constexpr int PIN_M2 = 26;  // ESC 2, front right, CCW
constexpr int PIN_M3 = 27;  // ESC 3, rear left,   CCW
constexpr int PIN_M4 = 13;  // ESC 4, front left,  CW

// ---------------- Control loop ----------------
constexpr uint32_t LOOP_HZ = 250;                  // control loop runs 250 times a second
constexpr uint32_t LOOP_US = 1000000UL / LOOP_HZ;  // = 4000 microseconds per loop

// Gyro vs accelerometer trust in the attitude filter (0..1)
constexpr float COMP_FILTER_ALPHA = 0.98f;

// ---------------- Receiver (FlySky FS-i6X + FS-iA6B, iBUS) ----------------
// Channel numbers as the transmitter sends them (1 = first channel).
// FS-i6X default order: 1 roll (aileron), 2 pitch (elevator), 3 throttle, 4 yaw (rudder).
// Channel 5: set SwA as "Aux channel 5" in the transmitter (Functions setup -> Aux. channels).
constexpr int CH_ROLL     = 1;
constexpr int CH_PITCH    = 2;
constexpr int CH_THROTTLE = 3;
constexpr int CH_YAW      = 4;
constexpr int CH_ARM      = 5;

constexpr uint32_t RX_TIMEOUT_MS = 500;  // no radio signal for this long = FAILSAFE (motors stop)
constexpr int STICK_DEADBAND_US  = 10;   // ignore tiny stick wobble around centre

// ---------------- Motors / ESCs ----------------
constexpr uint32_t ESC_PWM_HZ = 250;   // ESC signal rate (standard PWM ESCs accept 50-490 Hz)
constexpr int MOTOR_OFF_US    = 1000;  // ESC "stop" pulse
constexpr int MOTOR_IDLE_US   = 1150;  // slow spin while ARMED (so you can see it's armed)
constexpr int MOTOR_MAX_US    = 2000;  // full power
constexpr int THROTTLE_MAX_US = 1800;  // leave 200 us headroom so the PID can still correct at full stick
constexpr int ARM_THROTTLE_MAX_US = 1050;  // throttle must be below this to arm

// ---------------- Flight limits ----------------
constexpr float MAX_ANGLE_DEG     = 30.0f;   // full stick = 30 deg tilt (angle / self-level mode)
constexpr float MAX_YAW_RATE_DPS  = 150.0f;  // full yaw stick = 150 deg/s spin
constexpr float CRASH_ANGLE_DEG   = 60.0f;   // tilted more than this while armed = disarm

// ---------------- PID gains (STARTING POINT - tune in Stage 7) ----------------
// Outer loop: angle error (deg) -> wanted rotation rate (deg/s)
constexpr float ANGLE_KP = 2.0f;
// Inner loop: rate error (deg/s) -> motor correction (microseconds)
constexpr float RATE_RP_KP = 0.6f,  RATE_RP_KI = 2.0f, RATE_RP_KD = 0.03f;  // roll & pitch
constexpr float RATE_YAW_KP = 2.0f, RATE_YAW_KI = 4.0f, RATE_YAW_KD = 0.0f; // yaw
constexpr float PID_I_LIMIT   = 100.0f;  // max size of the I term (us)
constexpr float PID_OUT_LIMIT = 400.0f;  // max correction from one axis (us)

// ---------------- Battery (3S LiPo) ----------------
constexpr float VBAT_DIVIDER   = (10.0f + 2.2f) / 2.2f;  // 10k top, 2.2k bottom
constexpr float VBAT_LOW_V     = 10.5f;  // 3.5 V per cell: land soon (LED blinks fast)
constexpr float VBAT_PRESENT_V = 6.0f;   // below this we assume no battery (USB only)

}  // namespace cfg
