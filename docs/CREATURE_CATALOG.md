# Monster guide — multiplayer playtest

Open **Tools → Tower Defense → Creature Catalog** in Unity for models and editable definitions. All 16 models are reused.

## Buying and attacking

Switch to **Offense during Fight** to buy creatures for your current enemy. Purchases are repeatable and spawn promptly with priority over the ordinary wave queue. Each purchase sends one creature for this round; it never becomes a permanent recurring investment. Build/Rest allows towers only; Portal allows towers and refresh; monsters remain Fight-only. Existing creatures continue moving after the buying window closes.

Most creatures increase permanent income, paid at the next Fight. Four highlighted assault cards instead give **zero income**: spend on immediate pressure instead of growing the economy. All values below are base purchase values before the normal wave scaling.

| Assault | Role | Gold | HP | Speed | Lives on leak | Income gain |
|---|---|---:|---:|---:|---:|---:|
| Skeleton Warrior | Attack tank | 12 | 850 | 0.75 | 2 | 0 |
| Alien Undercover | Attack runner | 9 | 100 | 2.8 | 2 | 0 |
| Werewolf | Attack runner | 12 | 220 | 2.25 | 2 | 0 |
| Minotaur | Attack tank | 18 | 1400 | 0.55 | 3 | 0 |

Send tanks first to absorb fire, then runners to exploit gaps and long weapon cooldowns. Fast units can still be slowed or blocked by crowds. Strong single-target towers counter tanks; area damage counters groups. These are initial playtest values, not guaranteed leaks.

## Complete roster

Wave stats are separate from purchased assault stats. Automatic waves keep their original HP, speed and one-life leak profile. Purchased creatures use the assault override above when present; the other twelve use the wave base stats below. Existing per-wave HP and speed growth also applies to purchases. Kill gold stays at the normal species value, including assault units.

| Creature | Role | Wave HP | Wave speed | Kill gold | First auto wave | Buy gold | Income gain |
|---|---|---:|---:|---:|---:|---:|---:|
| Chicken | Swarm | 24 | 1 | 1 | 1 | 2 | 1 |
| Orc | Balanced | 100 | 0.9 | 1 | 1 | 3 | 1 |
| Penguin | Slow swarm | 48 | 0.7 | 1 | 1 | 2 | 1 |
| Skeleton | Light | 60 | 1.15 | 1 | 1 | 2 | 1 |
| Cat | Runner | 36 | 1.35 | 1 | 2 | 2 | 1 |
| Dog | Balanced | 70 | 1.2 | 1 | 2 | 3 | 1 |
| Alien Grunt | Balanced | 130 | 0.95 | 1 | 3 | 4 | 1 |
| Deer | Runner | 100 | 1.45 | 1 | 3 | 4 | 1 |
| Skeleton Warrior | Attack tank | 200 | 0.8 | 2 | 3 | 12 | 0 |
| Alien Undercover | Attack runner | 80 | 1.6 | 1 | 4 | 9 | 0 |
| Horse | Heavy | 180 | 1.1 | 1 | 4 | 6 | 2 |
| Skeleton Mage | Light | 110 | 0.9 | 2 | 4 | 3 | 1 |
| Tiger | Fast heavy | 220 | 1.4 | 1 | 5 | 8 | 2 |
| Werewolf | Attack runner | 180 | 1.5 | 2 | 5 | 12 | 0 |
| Alien Leader | Tank | 320 | 0.8 | 3 | 6 | 7 | 2 |
| Minotaur | Attack tank | 480 | 0.65 | 3 | 7 | 18 | 0 |

## Editing

Runtime definitions: `Assets/ValleyTD/Shared/Resources/Monsters/*.asset`; list: `MonsterCatalog.asset`. Edit through the Inspector and restart the match. Keep stable IDs and `.meta` files. Multiplayer `useAttackStats`, `attackHealth`, `attackSpeed` and `attackLeakDamage` override only purchased multiplayer units. `stats` remains the ordinary wave profile; `incomeGain: 0` marks pure attack spending.

Models: `Assets/ValleyTD/Shared/Monsters/Units`; animal sources: `Assets/ThirdParty/ithappy/Animals_FREE`; walk controllers: `Assets/ValleyTD/Shared/Monsters/WalkCycles`. Seven animals and Orc use walk animations; remaining monsters use bob movement. Changing speed does not require a new model. `Tools/Monsters/catalogue.json` is an import manifest, not the live balance source.

All players need the same protocol-22 build and assets.
