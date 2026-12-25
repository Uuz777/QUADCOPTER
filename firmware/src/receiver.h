// receiver.h - reads the FlySky FS-iA6B receiver over iBUS.
//
// iBUS frame (sent every ~7 ms at 115200 baud):
//   byte 0 = 0x20 (length 32), byte 1 = 0x40 (command)
//   bytes 2..29 = 14 channels, 2 bytes each, low byte first (values 1000..2000)
//   bytes 30..31 = checksum = 0xFFFF - (sum of bytes 0..29), low byte first
#pragma once
#include <Arduino.h>

class Receiver {
 public:
  static constexpr int NUM_CHANNELS = 14;

  void begin(int rxPin);

  // Call every loop. Reads whatever bytes have arrived; never waits.
  void update();

  // Channel value in microseconds (1000..2000). ch is 1-based (1 = first channel).
  int channel(int ch) const;

  // true if a good frame arrived within timeoutMs
  bool signalOk(uint32_t timeoutMs) const;

  uint32_t framesReceived() const { return frames_; }
  uint32_t badChecksums() const { return badChecksums_; }

 private:
  uint8_t buf_[32];
  int pos_ = 0;
  uint16_t ch_[NUM_CHANNELS];
  uint32_t lastFrameMs_ = 0;
  uint32_t frames_ = 0;
  uint32_t badChecksums_ = 0;
  bool everReceived_ = false;
  void parseFrame();
};
