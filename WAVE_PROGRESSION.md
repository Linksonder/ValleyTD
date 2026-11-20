# Creature wave progression

Active settings: `Assets/ValleyTD/Shared/Resources/Monsters/WaveSettings.asset` → Settings.

- `Use Progression`: authored creature counts instead of budget selection. Disable to return to budget waves.
- `Spawn Window Seconds`: 20. The first creature appears immediately; the remainder arrive evenly with 10% slot jitter, all before the end of the window. A shorter fight compresses the window to fit.
- `Progression`: one recipe per wave; each group has a stable monster ID and count. This overrides species unlock/weight settings for automatic waves.
- `Progression Stat Growth Multiplier`: 0 initially. Base creature stats apply; escalation comes from counts and stronger species. Set to 1 to restore full per-species HP/speed growth while using progression. Applies to paid creatures too, for consistent species stats.
- `Endless Count Growth`: 12% per wave after wave 20. Waves 16–20 repeat as composition proportions, scaled from the last opening total (500), without resetting the total on each cycle.
- `Max Units`: 4,096 per automatic wave. Further growth stops at this prototype safety cap; WavePlan.capped reports it.

## Opening

| Wave | Creatures | Average spawns / second |
| --- | ---: | ---: |
| 1 | 12 | 0.6 |
| 2 | 22 | 1.1 |
| 3 | 36 | 1.8 |
| 4 | 44 | 2.2 |
| 5 | 52 | 2.6 |
| 6 | 64 | 3.2 |
| 7 | 72 | 3.6 |
| 8 | 84 | 4.2 |
| 9 | 100 | 5 |
| 10 | 120 | 6 |
| 11 | 140 | 7 |
| 12 | 160 | 8 |
| 13 | 180 | 9 |
| 14 | 220 | 11 |
| 15 | 240 | 12 |
| 16 | 280 | 14 |
| 17 | 320 | 16 |
| 18 | 380 | 19 |
| 19 | 440 | 22 |
| 20 | 500 | 25 |

Waves 1–7 contain animals; wave 8 introduces Skeleton. The complete compositions match the chat proposal and are stored directly in the YAML asset. Random seeds change spawn order and small timing offsets, while keeping exact species counts. All multiplayer boards share the same automatic plan. Normal fight duration remains 25 seconds; fighting and movement continue across phase boundaries.

At the current simulation tick, several spawns may arrive in one tick at high counts. No additional creatures are dropped. This is discrete simulation rather than a separate timer per creature.

## Multiplayer and validation

Protocol 8 supports snapshots containing up to 4,096 visible creatures per board, rather than 256. Snapshot messages accept up to 2 MiB; host and clients must use the same updated build. This remains a prototype cap on simultaneous visibility, including overlapping waves and paid creatures; performance at these counts has not been measured.

No simulations, test suite or player build were run for this change, as requested. Added regression assertions cover opening counts, seed-independent composition, timing, short fights, endless caps and independent copied settings. Existing budget tests explicitly select budget mode. Earlier balance references describe the former budget profile and should not be used as acceptance results for this progression.

## Horde movement update

Wave orders retain their twenty-second schedule; actual admission now waits for physical space at the entrance. Pending creatures can enter after that window and across phase boundaries, with no lost units. See HORDE_MOVEMENT.md. Network protocol is now 10.

## Compact pack release and shared route

The current default releases groups of up to12 units over0.6 seconds, distributed inside the20-second order window. The opening wave is therefore one compact pack, rather than12 separate arrivals over20 seconds. Creatures share a cached hex route and only try an existing downstream alternative under sustained congestion. See HORDE_MOVEMENT.md. Protocol11.
