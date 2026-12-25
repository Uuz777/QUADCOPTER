// My QUADCOPTER flight controller - Lesson 1
// Blink the on-board LED and print a counter to the Serial Monitor.

#include <Arduino.h>

// TODO 1: a constant for the LED pin
const int LED_PIN = 2;

// TODO 2: a variable that counts the blinks
int blinkCount = 0;

void setup() {
  // TODO 3: start the Serial Monitor at 115200 baud
  Serial.begin(115200);

  // TODO 4: set the LED pin as an OUTPUT
  pinMode(LED_PIN, OUTPUT);
}

void loop() {
  // TODO 5: LED on, wait 500 ms
  digitalWrite(LED_PIN, HIGH);
  delay(500);

  // TODO 6: LED off, wait 500 ms
  digitalWrite(LED_PIN, LOW);
  delay(500);

  // TODO 7: add 1 to the counter and print it
  blinkCount++;
  Serial.print("Blink number: ");
  Serial.println(blinkCount);
}
