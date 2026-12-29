# Thrust-to-weight calculation

To hover, total thrust must equal the drone's weight. To fly well, total
**maximum** thrust should be at least **2× the weight** (2:1 thrust-to-weight).

## Estimated weight (all-up)

| Part | Qty | Each (g) | Total (g) |
|---|---|---|---|
| 3D printed body, arms and legs (PETG, if solid) | 1 | ~540 | 540 |
| Power board | 1 | ~10 | 10 |
| 2212 920KV motors | 4 | ~55 | 220 |
| 30A ESCs | 4 | ~25 | 100 |
| 10×4.5 props | 4 | ~10 | 40 |
| 3S LiPo 2200 mAh | 1 | ~180 | 180 |
| ESP32 + MPU6050 + UBEC + receiver | | | ~45 |
| Wires, straps, screws | | | ~50 |
| **Total** | | | **~1,185 g** |

The printed weight comes from the volume of the SolidWorks models. A 3S 5000 mAh battery does not fit this body.

## Thrust available

A 2212 920KV motor with a 10×4.5 prop on 3S makes roughly **800 g** of thrust
at full throttle (typical manufacturer figure; check your motor's datasheet).

4 × 800 g = **~3,200 g total thrust**

## Result

| Battery | Weight | Thrust : weight | Hover throttle (approx.) |
|---|---|---|---|
| 3S 2200 mAh | ~1,185 g | ~2.7 : 1 | ~37% |

This is above 2:1, so the drone can lift itself with plenty of margin for
control and wind. Rule of thumb: keep all-up weight under ~1,600 g (half the
total thrust).

## Why each motor only needs ~1/4 of the weight

Hover thrust per motor = weight ÷ 4 = 1,185 g ÷ 4 ≈ **296 g**, well under the
800 g each motor can make.
