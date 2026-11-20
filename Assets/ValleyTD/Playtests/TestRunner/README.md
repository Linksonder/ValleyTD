# Wave Test Runner

Open **Tools > Tower Defense > Test Runner > Open Scene**, or open `Scenes/TestRunner.unity` directly. Select **Test Runner** and assign a JSON file from the Project window in **Run JSON**. The Inspector shows a summary of the selected setup before you enter Play Mode.

The scene starts with **Wave 02 - River Crossing** selected. Press Play to load the shared hex board. Between runs, **Choose JSON…** in the right-hand panel opens a different scenario for the current session. To change the default, select a JSON asset under **Run JSON** in Edit Mode and save the scene. Clearing that field uses `PlaytestData/test-run.json` as a fallback.

- Edit `raisedHexes` and `towers` using the board's `x` and `y` grid coordinates and catalogue tower IDs. Selecting a layout costs no gold. The spawn-to-goal path must stay open.
- Set `waveNumber` and `seed` and leave `customWave` empty to use the game's wave settings. To write your own wave, add groups like `{"monsterId":"orc","count":10,"startSeconds":0,"intervalSeconds":0.5}` to `customWave`. The wave number still controls creature stat scaling.
- Click **Reload JSON** between runs to load changes. **Pause**, **Step Tick**, and the speed buttons control the fixed-step simulation. **Rerun Same Wave** resets the board and replays the loaded scenario and spawn plan.
- Hover over a tower on the board to see its hex coordinates, damage dealt, shots, damage per shot, and kills for the current wave. The leaderboard and saved report include each tower's shot count. One projectile counts as one shot even if it misses or hits several enemies. Each damaging beam pulse counts as one shot.
- Add a `monsters` entry such as `{"monsterId":"chicken","hp":52,"speed":1.005}` to set the exact spawn HP and movement speed (world units per simulated second) for that creature. Both values must be positive. Unlisted creatures use the game's stats and wave scaling. This works with authored and custom waves. Saved reports include the overrides in their scenario.
- After a run completes or reaches its time limit, add optional **Run Notes** above **Save Report**. Saving writes a JSON file in `PlaytestData/Reports` with your notes, the UTC save time, wave number, tower count, and results at the top, followed by the scenario, resolved spawns, and damage leaderboard. Damage counts HP actually removed. Support bonuses are credited to the tower that dealt the hit.
- Report filenames use `report-wave{waveNumber}-{scenarioFilenameWithoutExtension}-{utcTimestamp}.json`.

## Wave balance checkpoints

Start with Wave 2, then test Waves 5, 10, 15, and 20. Use each accepted layout as the starting point for the next checkpoint.

| Wave | Scenario | Added gold | Total gold | Result |
| --- | --- | ---: | ---: | --- |
| 2 | Wave 02 - River Crossing | 42 | 42 | Approved in playtest. The wave cleared at the last tower. |
| 5 | Wave 05 - River Maze | 139 | 181 | Wave narrowly beat the layout in playtest. 13 gold unspent before combat. |
| 10 | Wave 10 - River Maze Reinforced | 402 | 583 | 17 leaks with Tier 1 towers. 8 gold unspent before combat. |
| 15 | Wave 15 - River Maze Expanded | 766 | 1349 | Positive playtest feedback. 303 gold unspent before combat. |
| 20 | Wave 20 - River Maze Full Board | 372 | 1721 | 100 leaks with 113 Tier 1 towers. Player judged the result fair. 1630 gold unspent before combat. |

Wave 2 costs 32 gold for three Tier 1 towers and 10 gold for two hex raises at 5 gold each. The Runekeeper uses an existing raised tile. The gold ledger counts towers and terrain placed for the scenario.

Wave 5 keeps the Wave 2 layout and adds nine Tier 1 towers (94 gold) on nine new raises (45 gold). The build budget is 194 gold from starting gold, full clears of Waves 1–4, and base round income. The scenario keeps the game's Wave 5 composition and timing and uses twice the usual spawn HP, following the Wave 2 playtest.

Wave 10 keeps all 12 Wave 5 towers and adds 27 Tier 1 towers (282 gold) and 24 new raises (120 gold). The 591 gold budget is 60 starting gold, 486 from full clears of Waves 1–9, and 45 in base round income. There is no summon income in the budget. The scenario keeps the game's Wave 10 composition and timing and uses twice the usual spawn HP.

Wave 15 rearranges the defense into long north–south lanes across both riverbanks. It uses 89 Tier 1 towers (934 gold) and 83 raised hexes (415 gold), a net increase of 50 towers and 48 raises over Wave 10. The prototype places individual hexes and does not model the hex pieces needed to build the layout. The 1652 gold budget is 60 starting gold, 1522 from hypothetical full clears of Waves 1–14 after the spawn cap, and 70 in base round income. The 17 actual Wave 10 leaks are tracked above. Wave 15 uses the capped authored wave of 192 enemies at twice the usual spawn HP. The 260-second run limit gives slow enemies time to reach the goal.

Wave 20 keeps the Wave 15 zigzag and fills all 24 remaining buildable hexes outside the route with Tier 1 towers (252 gold) on new raises (120 gold). The 3351 gold budget is 60 starting gold, 3196 from hypothetical full clears of Waves 1–19 after the spawn cap, and 95 in base round income. The capped authored wave has 192 enemies at twice the usual spawn HP.

### Wave 10 single-trait comparison

Both Wildfang scenarios use the same 37 tower positions, 33 raises, and 34-step route. They keep Wave 10's enemy stats, composition, timing, and seed. Two tower positions and their raises were dropped from the mixed-trait baseline to fit nine Ballistas within the 591 gold budget.

| Scenario | Wildfang Lookouts | Fang Ballistas | Total gold | Result |
| --- | ---: | ---: | ---: | --- |
| Wave 10 - Wildfang Tier 1 Control | 37 | 0 | 535 | Awaiting playtest |
| Wave 10 - Wildfang Tier 2 Test | 28 | 9 | 589 | Awaiting playtest |

The Justicar and Sporeborn tests use the same 34 placements, with eight Tier 2 towers on matching tiles. Three more placements and raises were dropped to fit the pricier Sporeborn base towers under 591 gold. The 34-step route and Wave 10 settings are the same as the Wildfang tests.

| Scenario | Tier 1 | Tier 2 | Total gold | Result |
| --- | ---: | ---: | ---: | --- |
| Wave 10 - Justicar Tier 2 Test | 26 Watchtowers | 8 Sunspire Beacons | 538 | Awaiting playtest |
| Wave 10 - Sporeborn Tier 2 Test | 26 Sporeborn | 8 Spiral Totems | 590 | Awaiting playtest |
