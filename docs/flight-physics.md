# How and why the quadcopter flies

The physics behind the build, with numbers for this drone:
3D printed body, 4 × 2212 920KV motors, 10×4.5 props, 3S LiPo, about **1,185 g** all-up.

---

## 1. Why a propeller makes lift

A spinning propeller is a set of small rotating wings. Each blade is tilted (its *pitch*),
so it pushes air **down**. By Newton's third law, the air pushes the propeller **up**.
That upward force is **thrust**.

Thrust grows with the **square** of motor speed:

$$T = k_T \, \omega^2$$

- $T$ = thrust (N)
- $\omega$ = prop speed (rad/s)
- $k_T$ = thrust coefficient, set by the prop's size and shape

**Our drone:** a 920KV motor on 11.1V under load spins about 8,170 rpm (856 rad/s) and
makes about 800 g (7.85 N) of thrust. So

$$k_T = \frac{7.85}{856^2} \approx 1.07 \times 10^{-5}\ \text{N/(rad/s)}^2$$

The prop also resists turning, which twists the motor (and the frame) the opposite way.
This **reaction torque** also grows with $\omega^2$:

$$Q = k_Q \, \omega^2$$

---

## 2. Hovering: thrust = weight

To hover, the 4 thrusts must exactly cancel gravity:

$$T_1 + T_2 + T_3 + T_4 = m g$$

| Quantity | Value |
|---|---|
| Mass $m$ | 1.185 kg |
| Weight $mg$ | 11.62 N |
| Thrust per motor at hover | 2.91 N (about **296 g**) |
| Motor speed at hover | $\omega = \sqrt{2.91 / k_T} \approx 521$ rad/s ≈ **5,000 rpm** |
| Hover thrust as % of max | **37%** |
| Hover motor speed as % of max | **61%** (because $T \propto \omega^2$) |

More thrust than weight → it climbs. Less → it descends.

**Thrust-to-weight ratio:** $4 \times 7.85 / 11.62 \approx$ **2.7**. Max upward acceleration
$\approx (31.4 - 11.62)/1.185 \approx 17\ \text{m/s}^2$ (about 1.7 g).

---

## 3. Moving: tilt the thrust

A quadcopter has no wings or rudder. It moves only by making some motors **faster** than others.

### Roll (tilt left/right) and pitch (tilt forward/back)

Speed up the motors on one side and slow the other side. The difference creates a
**torque** that tilts the drone. For an X frame, each motor sits
$d = L/\sqrt{2}$ from the roll and pitch axes, where $L$ is the arm length (center to motor):

$$d = \frac{0.2275}{\sqrt{2}} = 0.161\ \text{m}$$

$$\tau_{roll} = d \,\big[(T_3 + T_4) - (T_1 + T_2)\big]$$
$$\tau_{pitch} = d \,\big[(T_2 + T_4) - (T_1 + T_3)\big]$$

Example: left motors 10% above hover, right motors 10% below →
$\tau_{roll} = 0.161 \times 4 \times 0.291 \approx 0.19$ N·m, plenty to tilt quickly.

Once tilted, the total thrust points partly sideways, so the drone **accelerates in
the direction it leans**:

- vertical part: $T_{total} \cos\theta$ (must still equal $mg$ to hold height)
- horizontal part: $T_{total} \sin\theta$ (pushes it forward/sideways)

With 2.7:1 thrust-to-weight, it can lean up to $\cos^{-1}(1/2.7) \approx 68°$ and still hold height.

### Yaw (spin left/right)

Every prop twists the frame the opposite way to its spin. That's why **two motors spin
clockwise and two counter-clockwise**, placed diagonally:

```
        FRONT
  M4 (CW)     M2 (CCW)
         [FC]
  M3 (CCW)    M1 (CW)
        REAR
```

When all four spin at the same speed, the twists cancel and the drone doesn't rotate.
To **yaw right** (nose turns clockwise seen from above), speed up the CCW motors (M2, M3)
and slow the CW motors (M1, M4). Total thrust stays the same, so height doesn't change.

$$\tau_{yaw} = k_Q \big[(\omega_2^2 + \omega_3^2) - (\omega_1^2 + \omega_4^2)\big]$$

---

## 4. Motor mixing: what the firmware calculates

The pilot (or PID controller) asks for **throttle $T$, roll $R$, pitch $P$, and yaw $Y$**.
The mixer turns those 4 numbers into 4 motor commands:

| Motor | Position | Spin | Throttle | Roll (right +) | Pitch (nose up +) | Yaw (nose right +) |
|---|---|---|---|---|---|---|
| M1 | rear right | CW | + | − | − | − |
| M2 | front right | CCW | + | − | + | + |
| M3 | rear left | CCW | + | + | − | + |
| M4 | front left | CW | + | + | + | − |

$$
\begin{aligned}
M_1 &= T - R - P - Y \\
M_2 &= T - R + P + Y \\
M_3 &= T + R - P + Y \\
M_4 &= T + R + P - Y
\end{aligned}
$$

Roll right = left side up (M3, M4 faster). Pitch nose up = front up (M2, M4 faster).
This is the `mixer` module in the firmware.

---

## 5. Why it needs a flight controller at all

A quadcopter is **unstable on its own**. A tiny tilt makes the thrust push sideways, which
makes it drift and tilt more. A human can't react fast enough, so the ESP32 runs a loop
hundreds of times per second:

1. **Measure:** read the MPU6050 gyro (rotation rate) and accelerometer (gravity direction).
2. **Estimate:** combine them into the current angle (complementary filter).
3. **Compare:** error = angle you want (from the sticks) − angle you have.
4. **Correct:** a **PID controller** turns the error into roll/pitch/yaw commands.
   - **P** (proportional): push back harder the bigger the error.
   - **I** (integral): fix small errors that persist (wind, uneven weight).
   - **D** (derivative): damp the motion so it doesn't overshoot and wobble.
5. **Mix:** send the 4 motor commands to the ESCs.

The rotational motion follows Newton's law for rotation:

$$I \, \dot{\omega} = \tau$$

where $I$ is the moment of inertia and $\tau$ is the torque from the motors. The PID's job
is to choose $\tau$ so the angle settles quickly at the target.

---

## 6. Power and flight time (estimate)

Momentum theory gives the **ideal** power to hover with one prop of disc area
$A = \pi r^2 = \pi (0.127)^2 = 0.0507\ \text{m}^2$:

$$v_{induced} = \sqrt{\frac{T}{2 \rho A}} = \sqrt{\frac{2.91}{2 \times 1.225 \times 0.0507}} \approx 4.8\ \text{m/s}$$
$$P_{ideal} = T \, v_{induced} \approx 14\ \text{W per motor}$$

Real props and motors are less efficient (prop figure of merit ≈ 0.6, motor + ESC ≈ 0.75):

| Quantity | Value |
|---|---|
| Real power per motor | ≈ 31 W |
| Total (4 motors + electronics) | ≈ 127 W |
| Current from battery at 11.1V | ≈ 11.5 A |
| Usable battery (80% of 2200 mAh) | 1.76 Ah |
| **Hover flight time** | **≈ 9 min** (expect 6–7 min with real flying) |

---

## Summary

- **Why it flies:** props push air down, the air pushes the drone up ($T = k_T\omega^2$).
- **How it hovers:** total thrust = weight (≈ 296 g per motor, ≈ 5,000 rpm).
- **How it moves:** speed differences between motors tilt it (roll/pitch) or twist it (yaw).
- **Why it needs code:** it's unstable, so the ESP32 measures, compares, and corrects with PID
  hundreds of times per second.
