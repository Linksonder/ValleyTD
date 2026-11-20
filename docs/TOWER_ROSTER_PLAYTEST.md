# Multiplayer playtest — Sporeborn joins the roster

Normal matches now start with **60 gold** and a **60-second first build phase**. Combat remains 25 seconds and recurring Rest is now 30 seconds. The balance sample below uses this 60-gold / 45-second opening and the updated tower stats.

**New opening:** place five free Starter Hexes to shape the route. The fifth placement automatically opens the normal tower shop for free. All 60 starting gold remains available. Later raises and refreshes cost 5 gold; each player and bot gets its own one-time opening.

Seven forms per trait: two Tier 1 starters, three Tier 2 forms at **10 earned trait affinity**, and two Tier 3 forms at **30**.

- Affinity is the sum of completed tower levels of that trait. Incomplete shards give no affinity or damage bonus.
- Tiers and placed-tower levels are separate: higher-tier forms build directly on an empty raised hex once unlocked.
- Each shop refresh keeps all six starter types and Raise Hex. Two extra cards provide variety; unlocked Tier 3 gets a guaranteed slot. **Refresh after unlocking** to find new forms.
- Either Tier 1 card of a trait can feed an existing tower of that same trait. Two shards complete Level 2; five further shards complete Level 3. Higher-tier cards build new towers.
- Select a card: **blue surface = valid new placement**, **purple = valid shard upgrade**. Right-click / Escape cancels; switching to Offense or spectating clears highlights.
- Defense: towers during Build/Rest and Fight. Offense: monsters during Fight only. Tower building and refresh stay available during Portal rotation; monsters remain Fight-only.
- Justicars now share the original Paladin model, with a royal-blue, gold-edged banner, gold sun emblem and battlement trim. Wildfang and Runekeeper art is reused for their seven forms.

## Roster (Level 1 stats)

| Trait | Tier | Tower | Gold | Damage / interval | Range | Effect |
|---|---:|---|---:|---|---:|---|
| Justicars | 1 | Dawn Mortar | 12 | 8 / 2.2s | 4 | Area blast; radius 1.15 |
| Justicars | 1 | Justicar Watchtower | 10 | 20 / 1s | 4 | Single arrow |
| Justicars | 2 | Judgment | 30 | 30 / 1.8s | 4.5 | Area blast; radius 1.5 |
| Justicars | 2 | Sun Arbalest | 28 | 160 / 1.6s | 5 | Single arrow |
| Justicars | 2 | Votive Chapel | 24 | 0 / 2s | 0 | Bless next attack +48 damage; range 4 |
| Justicars | 3 | High Justicar | 70 | 450 / 1.2s | 6 | Single arrow |
| Justicars | 3 | Solar Bastion | 75 | 150 / 2.4s | 5 | Area blast; radius 2 |
| Wildfang | 1 | Thorn Piercer | 12 | 28 / 1.8s | 5 | Pierces a line |
| Wildfang | 1 | Wildfang Lookout | 10 | 10 / 0.4s | 4 | Single arrow |
| Wildfang | 2 | Briar Volley | 26 | 22 / 1.4s | 4.5 | Area blast; radius 1.5 |
| Wildfang | 2 | Huntmaster | 28 | 95 / 2s | 6 | Pierces a line |
| Wildfang | 2 | Snarefang | 24 | 60 / 0.75s | 4.5 | Single arrow; 40% slow for 1.5s |
| Wildfang | 3 | Elderfang | 65 | 90 / 0.25s | 5 | Single arrow |
| Wildfang | 3 | Worldthorn | 75 | 420 / 2.2s | 7 | Pierces a line |
| Runekeepers | 1 | Arcane Burst | 12 | 6 / 1.8s | 4 | Area blast; radius 1.15 |
| Runekeepers | 1 | Runekeeper | 10 | 6 / 0.25s | 4 | Locked beam |
| Runekeepers | 2 | Arcane Lance | 28 | 100 / 2.1s | 6 | Pierces a line |
| Runekeepers | 2 | Frost Rune | 24 | 18 / 0.25s | 4.5 | Locked beam; 40% slow for 1.5s |
| Runekeepers | 2 | Storm Glyph | 28 | 22 / 1.5s | 4.5 | Area blast; radius 1.5 |
| Runekeepers | 3 | Cataclysm | 75 | 130 / 2.2s | 5 | Area blast; radius 2 |
| Runekeepers | 3 | Prism Beam | 65 | 50 / 0.15s | 5 | Locked beam |

## Short balance check

Historical sample before the five-free-hex opening was added. Nine deterministic multiplayer runs: three seeds × defensive / balanced / greedy purchase policies, with two fixed defensive opponents, normal starting gold/lives and the real map/waves. Runs stop after eight fights; no winner is claimed at the cap.

| Policy | Mean lives left | Mean income per fight | Mean monster spending |
|---|---:|---:|---:|
| Defensive | 20.0 | 5.0 | 0 |
| Balanced | 20.0 | 22.0 | 51 |
| Greedy | 18.7 | 57.7 | 158 |

This is an initial smoke comparison using simple purchase heuristics, not proof of final balance. The larger opening makes the first eight fights forgiving under these simple policies. Buying economic monsters increases later income; the four assault cards trade that income for immediate pressure. Human timing and attack choices remain untested. Runekeeper's starter beam was brought from 8 to 24 DPS at its existing 10-gold price, near the other single-target starters.

Raw results: `artifacts/TowerRosterBalance.csv`. Definitions: `Assets/ValleyTD/Shared/Resources/Towers/Roster/Definitions`. All peers need matching protocol-22 builds and configuration.

## Unlock value and attack units

See `TOWER_DPS_COMPARISON.md` for all 21 forms at five units per hex, including a conservative five-creature pack comparison. Tier 3 single-target forms now give over twice their starter’s DPS per gold. Tier 3 crowd forms give about 50% more DPS per gold than their Tier 2 counterpart even with the same five targets. Prices and affinity gates are unchanged.

The monster shop now marks four zero-income assault options: Skeleton Warrior and Minotaur tanks, Alien Undercover and Werewolf runners. See `CREATURE_CATALOG.md` for purchase stats. Their ordinary wave profiles stay unchanged.

Offense stays visibly locked outside Fight with a reason. During Fight it glows, pulses for the last five seconds, and shows a 3–2–1 buying countdown. Opening/closing notices refer to monster buying: units already on the board keep fighting.

## Watching attacks between phases

The camera stays on your selected board when sending closes or the next Fight begins. On enemy boards the monster shop remains visible with disabled cards, a reopening countdown and your next opponent. Rest includes the three-second Portal wait (normally 33 seconds total). Next attack and incoming enemy are shown before Portal. Click Offense to select the current attack target; Return to Defense goes home. Other boards are read-only scouting; eliminated players may keep spectating.

## First playtest follow-up

Click a placed tower with no shop card selected, then click Upgrade to buy its next level directly. Cost equals remaining shards at the cheapest starter price for that trait (normally 20 gold to Level 2 and 50 to Level 3); partial shard progress is credited. No refresh or matching card required. Classic feeding remains available. Opening Build is 60 seconds, recurring Rest 30 seconds, Combat 25 seconds and Portal 3 seconds. Nature was repopulated at much lower density; icons are unchanged.

## Sporeborn starter

The new fourth trait has its first playable mushroom tower. Guaranteed among the starter types in the normal shop: 12 gold, 10 area damage every 1.6 seconds, range 4, blast radius 1.1. It uses the Blender mushroom, dripping spores and purple impact clouds in multiplayer. Level upgrades cost 24 / 60 gold before partial-shard credits. It has its own affinity counter and codex tab; the other three traits retain their seven forms.
