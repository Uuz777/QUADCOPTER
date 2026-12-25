// receiver.cpp - FlySky iBUS decoder on UART2.
#include "receiver.h"

void Receiver::begin(int rxPin) {
  for (int i = 0; i < NUM_CHANNELS; i++) ch_[i] = 1500;
  ch_[2] = 1000;  // throttle (channel 3) starts LOW, never mid-stick
  Serial2.begin(115200, SERIAL_8N1, rxPin, -1);  // receive only
}

void Receiver::update() {
  while (Serial2.available()) {
    uint8_t b = (uint8_t)Serial2.read();
    // Wait for the 2-byte header 0x20 0x40 before collecting a frame
    if (pos_ == 0 && b != 0x20) continue;
    if (pos_ == 1 && b != 0x40) { pos_ = 0; continue; }
    buf_[pos_++] = b;
    if (pos_ == 32) {
      parseFrame();
      pos_ = 0;
    }
  }
}

void Receiver::parseFrame() {
  uint16_t sum = 0xFFFF;
  for (int i = 0; i < 30; i++) sum -= buf_[i];
  uint16_t rxSum = buf_[30] | (buf_[31] << 8);
  if (sum != rxSum) {
    badChecksums_++;
    return;
  }
  for (int i = 0; i < NUM_CHANNELS; i++) {
    uint16_t v = buf_[2 + i * 2] | (buf_[3 + i * 2] << 8);
    ch_[i] = v & 0x0FFF;  // top 4 bits are not part of the value
  }
  lastFrameMs_ = millis();
  everReceived_ = true;
  frames_++;
}

int Receiver::channel(int ch) const {
  if (ch < 1 || ch > NUM_CHANNELS) return 1500;
  return constrain((int)ch_[ch - 1], 1000, 2000);
}

bool Receiver::signalOk(uint32_t timeoutMs) const {
  return everReceived_ && (millis() - lastFrameMs_ < timeoutMs);
}
