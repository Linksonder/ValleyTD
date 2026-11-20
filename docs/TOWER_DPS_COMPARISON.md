# Tower DPS / gold comparison

Level 1 tower stats. Density: **5 units per hex**. A radius-1 hex has area 2.598; density is 1.925 units per square unit.

Splash hits = density × pi × radius². Piercing hits = density × range × 0.44 (the implemented full line width). Both have a minimum of one target. The pack column caps that estimate at five creatures. Single-target arrows and beams always hit one.

These are idealized capacity estimates, not measured combat DPS: terrain occupancy, overkill, cooldown timing, target changes, crowd blocking and slow effects alter real outcomes. Large splash circles need multiple crowded hexes to reach their dense estimate. No shard-level damage multipliers are included. Support is separate; do not rank its zero direct DPS as zero value.

| Trait | Tier | Tower | Gold | Single DPS | Est. hits | Dense DPS | Dense DPS/gold | 5-unit pack DPS/gold |
|---|---:|---|---:|---:|---:|---:|---:|---:|
| Justicars | 1 | Dawn Mortar | 12 | 3.6 | 8.0 | 29.1 | 2.42 | 1.51 |
| Justicars | 1 | Justicar Watchtower | 10 | 20.0 | 1.0 | 20.0 | 2.00 | 2.00 |
| Justicars | 2 | Judgment | 30 | 16.7 | 13.6 | 226.7 | 7.56 | 2.78 |
| Justicars | 2 | Sun Arbalest | 28 | 100.0 | 1.0 | 100.0 | 3.57 | 3.57 |
| Justicars | 2 | Votive Chapel | 24 | 0.0 | 1.0 | 0.0 | 0.00 | 0.00 |
| Justicars | 3 | High Justicar | 70 | 375.0 | 1.0 | 375.0 | 5.36 | 5.36 |
| Justicars | 3 | Solar Bastion | 75 | 62.5 | 24.2 | 1511.5 | 20.15 | 4.17 |
| Runekeepers | 1 | Arcane Burst | 12 | 3.3 | 8.0 | 26.7 | 2.22 | 1.39 |
| Runekeepers | 1 | Runekeeper | 10 | 24.0 | 1.0 | 24.0 | 2.40 | 2.40 |
| Runekeepers | 2 | Arcane Lance | 28 | 47.6 | 5.1 | 241.9 | 8.64 | 8.50 |
| Runekeepers | 2 | Frost Rune | 24 | 72.0 | 1.0 | 72.0 | 3.00 | 3.00 |
| Runekeepers | 2 | Storm Glyph | 28 | 14.7 | 13.6 | 199.5 | 7.13 | 2.62 |
| Runekeepers | 3 | Cataclysm | 75 | 59.1 | 24.2 | 1429.1 | 19.05 | 3.94 |
| Runekeepers | 3 | Prism Beam | 65 | 333.3 | 1.0 | 333.3 | 5.13 | 5.13 |
| Sporeborn | 1 | Sporeborn | 12 | 6.2 | 7.3 | 45.7 | 3.81 | 2.60 |
| Wildfang | 1 | Thorn Piercer | 12 | 15.6 | 4.2 | 65.9 | 5.49 | 5.49 |
| Wildfang | 1 | Wildfang Lookout | 10 | 25.0 | 1.0 | 25.0 | 2.50 | 2.50 |
| Wildfang | 2 | Briar Volley | 26 | 15.7 | 13.6 | 213.8 | 8.22 | 3.02 |
| Wildfang | 2 | Huntmaster | 28 | 47.5 | 5.1 | 241.3 | 8.62 | 8.48 |
| Wildfang | 2 | Snarefang | 24 | 80.0 | 1.0 | 80.0 | 3.33 | 3.33 |
| Wildfang | 3 | Elderfang | 65 | 360.0 | 1.0 | 360.0 | 5.54 | 5.54 |
| Wildfang | 3 | Worldthorn | 75 | 190.9 | 5.9 | 1131.6 | 15.09 | 12.73 |

Votive Chapel: no direct attack. Its actual benefit is +24.0 bonus DPS to a single-target ally if each blessing is consumed on time. Splash/piercing allies can multiply that bonus by the number they hit; unused or overlapping blessings reduce it.
