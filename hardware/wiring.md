# Wiring design

How every part of the QUADCOPTER connects. Check this before soldering anything.

## Full wiring diagram

![Full wiring diagram](wiring-diagram.png)

## System diagram

```mermaid
flowchart LR
    BAT["3S LiPo 11.1V<br/>2200 mAh<br/>(XT60)"] -->|XT60| PDB["Power board<br/>(PDB-XT60, front of body)"]

    PDB -->|"+ / − 11.1V"| ESC1["ESC 1 (30A)"]
    PDB -->|"+ / − 11.1V"| ESC2["ESC 2 (30A)"]
    PDB -->|"+ / − 11.1V"| ESC3["ESC 3 (30A)"]
    PDB -->|"+ / − 11.1V"| ESC4["ESC 4 (30A)"]

    ESC1 -->|3 wires| M1(("M1<br/>rear right<br/>CW"))
    ESC2 -->|3 wires| M2(("M2<br/>front right<br/>CCW"))
    ESC3 -->|3 wires| M3(("M3<br/>rear left<br/>CCW"))
    ESC4 -->|3 wires| M4(("M4<br/>front left<br/>CW"))

    ESC1 -.->|"red: 5V BEC<br/>(ESC 1 only)"| ESP["ESP32<br/>dev board"]

    ESP -->|"GPIO 25 signal"| ESC1
    ESP -->|"GPIO 26 signal"| ESC2
    ESP -->|"GPIO 27 signal"| ESC3
    ESP -->|"GPIO 13 signal"| ESC4

    IMU["MPU6050<br/>(GY-521)"] <-->|"I²C: SDA 21, SCL 22"| ESP
    RX["FlySky FS-iA6B<br/>receiver"] -->|"iBUS → GPIO 16"| ESP
    PDB -.->|"battery voltage<br/>divider → GPIO 34"| ESP
```

## Power

| From | To | Notes |
|---|---|---|
| Battery XT60 | Power board (PDB-XT60) | 11.1V nominal, 12.6V fully charged |
| Power board pads | ESC 1–4 red/black thick wires | Red to **+**, black to **−**. Double-check polarity before plugging in the battery |
| ESC 1 BEC red wire (signal plug) | ESP32 **VIN** (5V) | Powers the ESP32, receiver, and MPU6050 |
| ESC 2, 3, 4 BEC red wires | **Not connected** | Pull the red wire out of the plug or tape it back. Two BECs fighting can damage them |
| ESP32 **VIN** (5V) | Receiver **+** | iA6B runs on 4–6.5V |
| ESP32 **3V3** | MPU6050 **VCC** | |
| All grounds | Common ground | ESC signal grounds, receiver, MPU6050, ESP32 GND |

> The power board has its own 5V and 12V outputs. Leave them unconnected, because ESC 1 already supplies the 5V.

> Never power the ESP32 from USB and the BEC at the same time when the battery is plugged in. For bench work over USB, unplug the ESC 1 red wire.

## ESP32 pin assignments

| ESP32 pin | Connects to | Purpose |
|---|---|---|
| GPIO 25 | ESC 1 signal (white/yellow) | Motor 1, rear right, CW |
| GPIO 26 | ESC 2 signal | Motor 2, front right, CCW |
| GPIO 27 | ESC 3 signal | Motor 3, rear left, CCW |
| GPIO 13 | ESC 4 signal | Motor 4, front left, CW |
| GPIO 21 | MPU6050 SDA | I²C data |
| GPIO 22 | MPU6050 SCL | I²C clock |
| GPIO 4 | MPU6050 INT (optional) | "New data ready" interrupt |
| GPIO 16 (RX2) | Receiver iBUS servo port signal | Stick inputs (UART2, 115200 baud) |
| GPIO 34 | Battery voltage divider (optional) | Low-battery warning |
| GPIO 2 | On-board LED | Status light |
| VIN | ESC 1 BEC red | 5V in |
| GND | All grounds | |

Pins avoided on purpose: GPIO 0, 2 (LED only), 5, 12, 15 change how the ESP32 boots;
GPIO 6–11 are used by the flash chip; GPIO 34–39 are input-only.

## Motor layout (Quad X, viewed from above)

![Drone layout: top and side view](drone-layout.svg)

```
        FRONT
  M4 (CW)     M2 (CCW)
       \       /
        \     /
         [FC]
        /     \
       /       \
  M3 (CCW)    M1 (CW)
        REAR
```

- Diagonal motors spin the same way, so the yaw forces cancel out.
- To reverse a motor, swap **any two** of its three wires to the ESC.
- Fit CW props on CW motors and CCW props on CCW motors (the prop nuts are threaded to tighten as they spin).

## Battery voltage divider (optional)

```
Battery + ──[ 10 kΩ ]──┬──[ 2.2 kΩ ]── GND
                       │
                    GPIO 34
```

12.6V × 2.2 / (10 + 2.2) ≈ **2.27V** at GPIO 34, safely under the ESP32's 3.3V limit.

## Safety checklist before the first power-up

- [ ] **Props OFF** for all bench testing
- [ ] Multimeter: no short between battery + and − on the power board
- [ ] Only ESC 1's red BEC wire is connected
- [ ] MPU6050 on 3.3V, not 5V
- [ ] Plug the battery in with a smoke stopper or from a distance the first time
