# Parts list

Ordering from **Amazon Canada** (prices in CAD). 
| Part | Model | Qty | Price | Link | Notes |
|---|---|---|---|---|---|
| Body and arms | 3D printed, see [cad/](cad/) | 1 set | filament below | | Replaces the F450 frame, so no frame kit is needed |
| Power board | Matek PDB-XT60, 36 x 50 mm, 30.5 mm holes, 3S-4S | 1 | check listing | [Amazon CA](https://www.amazon.ca/dp/B0CMDMH3MC) | **New.** Shares battery power to the 4 ESCs. The F450 frame had this built in. One shop lists 25 A per ESC output. XT60 needs soldering |
| Flight controller | ELEGOO ESP-WROOM-32 dev board, USB-C, CP2102 (3-pack, model EL-SM-012) | 1 (+2 spares) | C$26.99 / 3 | [Amazon CA](https://www.amazon.ca/dp/B0D8T53CQ5) | Sold by ELEGOO, free delivery |
| IMU | MPU-6050 GY-521 module (3-pack, XKD store) | 3 (1 + 2 spares) | C$22.06 + C$5.18 delivery | [Amazon CA](https://www.amazon.ca/dp/B0DYDBMVYK) | I²C, headers included |
| Motors | havcybin kit: 2212 920KV (2 CW + 2 CCW) | 4 | C$91.14 + C$6.30 delivery (motors + ESCs + props) | [Amazon CA](https://www.amazon.ca/dp/B0BW5H7Y8Q) | 3.5 mm bullet connectors pre-fitted |
| ESCs | 30A (in motor kit) | 4 | incl. | (motor kit) | Built-in 5V BEC: use red wire from one ESC only |
| Propellers | 1045 (in motor kit) + spares: SPARKHOBBY 1045 GF nylon CW/CCW, 1 pair × 2 | 4 + 4 | incl. + C$24.44 | [Amazon CA](https://www.amazon.ca/dp/B0D4DWJQJ4) | Spares arrive Jan 12 – Feb 1 |
| Battery | Zeee 3S 2200 mAh 50C Shorty, XT60 (2-pack) | 2 | C$39.94 Prime (C$42.29 non-Prime) | [Amazon CA](https://www.amazon.ca/dp/B0D5LKXHBK) | Needs a LiPo balance charger |
| Radio / receiver | FlySky FS-i6X transmitter + FS-iA6B receiver (Mode 2) | 1 | C$82.99 | [Amazon CA](https://www.amazon.ca/dp/B0B1MLXNY7) | iBUS to ESP32; needs 4× AA |
| Charger | HTRC B6 V2 80W 6A balance charger (with power adapter + LiPo safe bag) | 1 | C$50.39 | [Amazon CA](https://www.amazon.ca/dp/B0G651Z8ZQ) | Always balance-charge; charge inside the safe bag |
| **Total so far** | | | **≈ C$350** (parts above with a price) + body parts below + tools | | |

## For the 3D printed body

Price and stock are not checked yet for these or for the power board. Check the size, price and seller before buying.

| Part | What to get | Qty needed | Link | Used for |
|---|---|---|---|---|
| Filament | ELEGOO PETG 1.75 mm, black, 1 kg | 1 roll | [Amazon CA](https://www.amazon.ca/dp/B0D41Y3WWZ) | Body, cover, deck, arms (about 540 g if solid). Skip it if a print shop supplies the plastic |
| Long M3 screws | Kit with 18 to 40 mm lengths | 16 of 30 mm, 4 of 35 mm | [Amazon CA](https://www.amazon.ca/dp/B01N3YT1OZ) | 30 mm: arms. 35 mm: cover |
| Short M3 screws | Kit with 4 to 25 mm lengths | 22 of 8 mm, 4 of 10 mm | [Amazon CA](https://www.amazon.ca/dp/B0742DDLQ1) | 8 mm: motors (16), power board (4), camera (2). 10 mm: battery deck |
| M3 lock nuts | Nylon insert, stainless, 100 pack | 16 | [Amazon CA](https://www.amazon.ca/dp/B07YV8HWK6) | Arms |
| Battery strap | 15 x 200 mm, rubberized, 6 pack | 1 | [Amazon CA](https://www.amazon.ca/dp/B0DKTHGKRY) | Holds the battery on its deck |
| Cable ties | 2.5 mm wide, at least 150 mm long | 8 | [Amazon CA search](https://www.amazon.ca/s?k=cable+ties+2.5mm+150mm) | Hold the ESCs in the arms |

## Tools

| Tool | Model | Price | Notes |
|---|---|---|---|
| Soldering iron | [TXINLEI 60W adjustable kit (5 tips + stand)](https://www.amazon.ca/dp/B08K8VFTF9) | C$13.99 | Use the chisel tip at ~350–380 °C for power board pads |
| Solder | [BEEYUIHF Sn63/Pb37 rosin core, 0.8 mm, 50 g](https://www.amazon.ca/dp/B0FNW4TLFT) | C$11.59 | Leaded: wash hands after, solder in a ventilated room |
| Flux pen | [FABULETTA no-clean flux paste pen, soft brush tip](https://www.amazon.ca/dp/B0HN8DN2JC) | C$6.73 | Dab on pads before soldering XT60, ESC and motor wires |
| Heat-shrink tubing | Assortment | TBD | |
| Multimeter | [LJPXHHU digital multimeter with continuity buzzer (orange)](https://www.amazon.ca/dp/B07H65J7DQ) | C$19.98 | Check for shorts before every first power-up |
