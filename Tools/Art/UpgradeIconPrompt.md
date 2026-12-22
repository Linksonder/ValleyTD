Update the existing Valley TD upgrade icon generator to match the current gameplay catalogue. Make the changes in the generator's source data and drawing code, regenerate the exports, and return the updated generator and PNGs. If the generator source is missing, ask me to attach it before creating a replacement.

Keep the existing art direction, drawing primitives, faction palettes, stroke widths, cream badges with dark outlines, transparent backgrounds, padding and export workflow. The icons need to read at 32–48 px in the shop. Preserve the existing symbol whenever it still describes the effect. Review every existing badge against the catalogue below. Keep correct icons unchanged. Do not add a badge to every icon just for consistency.

Use the following rules for badges.

- Use one short, legible value for the main effect. Use symbols for secondary effects or omit the number when a single number would mislead. Keep exact details in the generator's description field if available. Never round a percentage to a different value. Do not draw upgrade names, gold costs, affinity or rarity on the icon.
- Holy Weapon and Arcane Infusion now scale with base damage. Replace flat +5 with +20%. Keep light and magic visually distinct.
- Frenzy is +20% speed. Predator adds 20 percentage points of crit chance. Savage Strike adds 75 percentage points of crit multiplier and 5 points of crit chance. Use a critical-hit motif and avoid implying +75% ordinary damage.
- Spell Echo repeats every fourth attack. Use a repeat symbol with 4 or 4th, never a four-hit burst. Runic Inscription is 15 damage per rune. Unstable Energy adds +150% magic damage on its charged attack.
- Toxic Weapon adds poison equal to 10% of hit damage per second. Incendiary Rounds burns for 15% per second. Remove old flat damage badges. Expansion is +30% radius, not +1 hex.
- Heavy Caliber gives +80% damage and -20% attack speed. Show the speed penalty with a downward arrow or a second concise symbol. Efficiency means 25% less heat or a 25% seed conservation chance. Executioner uses a 10% health threshold and 5% against bosses. Do not present it as bonus damage.
- For capped or conditional effects, show the condition through the central symbol. Arcane Corruption caps at 10 stacks per tower per enemy. Spell Resonance stores up to 5 runes, each worth 30 bonus magic damage. Avoid showing a cap as a multiplier.

Draw five new icons using the closest existing faction icons as references.

1. Radiant Reach — Justicars gold. A tower radiating two expanding rings and a +1 badge. Distinguish it from Divine Reach's single outward arrow.
2. Sanctuary — Justicars gold. Inward arrows entering a shield, +25%. This upgrade strengthens incoming buffs.
3. Judgment — Justicars gold. A sword striking the same mark used by Holy Mark, +10%.
4. Momentum — Wildfang coral. Three rising speed chevrons, +5% per stack, up to 40%. Keep it distinct from Frenzy's lightning bolt.
5. Overdrive — Scraplings orange. A dial with its needle in the high zone and a damage arrow. Up to +50% damage from heat or depleted seeds. Avoid implying permanent damage.

The following list is authoritative. Each line gives action | exact relative PNG path | display name | rarity | gameplay effect. Review means update only if needed. NEW means add it to the generator, preview and export. Preserve the exact case of folder names and file stems. Do not change IDs, add unreleased upgrades or alter gameplay code.

Review | Justicars/justicars_holy_weapon.png | Holy Weapon | Basic | Adds 20% of base damage as light damage.

Review | Justicars/justicars_blessing.png | Blessing | Basic | +10% damage and attack speed.

Review | Justicars/justicars_inspiration.png | Inspiration | Basic | Adjacent towers gain +10% attack speed.

Review | Justicars/justicars_divine_reach.png | Divine Reach | Advanced | +1 attack range.

Review | Justicars/justicars_holy_mark.png | Holy Mark | Basic | Marks enemies for 3 seconds. Tower hits deal 10% more damage to marked enemies.

Review | Justicars/justicars_greater_blessing.png | Greater Blessing | Advanced | Adjacent towers gain +10% damage and attack speed.

NEW | Justicars/justicars_radiant_reach.png | Radiant Reach | Advanced | +1 aura radius.

NEW | Justicars/justicars_sanctuary.png | Sanctuary | Advanced | Incoming buffs are 25% stronger.

NEW | Justicars/justicars_judgment.png | Judgment | Advanced | Marked enemies take 10% more damage from this tower.

Review | Justicars/justicars_divine_socket.png | Divine Socket | Special | Adds one upgrade slot; consumes no slot.

Review | Justicars/justicars_ascension.png | Ascension | Mastery | Adds two upgrade slots; consumes no slot.

Review | Wildfang/wildfang_frenzy.png | Frenzy | Basic | +20% attack speed.

Review | Wildfang/wildfang_predator.png | Predator | Basic | +20 percentage points critical chance.

Review | Wildfang/wildfang_savage_strike.png | Savage Strike | Basic | +75 percentage points critical damage and +5 percentage points critical chance.

Review | Wildfang/wildfang_double_strike.png | Double Strike | Basic | 20% chance to attack twice.

Review | Wildfang/wildfang_bloodlust.png | Bloodlust | Basic | Kills grant +40% attack speed for 4 seconds.

NEW | Wildfang/wildfang_momentum.png | Momentum | Advanced | Each attack grants 5% attack speed, up to 40%. Resets after 3 seconds without attacking.

Review | Wildfang/wildfang_executioner.png | Executioner | Advanced | Execute enemies at 10% health or less (5% for bosses).

Review | Sporeborn/sporeborn_toxic_weapon.png | Toxic Weapon | Basic | Adds 10% of hit damage as poison per second for 4 seconds, on top of innate poison.

Review | Sporeborn/sporeborn_rapid_growth.png | Rapid Growth | Basic | +35% resource recovery.

Review | Sporeborn/sporeborn_persistence.png | Persistence | Basic | +30% debuff and damage-over-time duration.

Review | Sporeborn/sporeborn_contagion.png | Contagion | Basic | On death, poison spreads to a nearby enemy with its full duration.

Review | Sporeborn/sporeborn_potency.png | Potency | Advanced | +40% damage over time.

Review | Sporeborn/sporeborn_accelerated_decay.png | Accelerated Decay | Advanced | Damage-over-time effects tick 35% faster.

Review | Sporeborn/sporeborn_proliferation.png | Proliferation | Advanced | Poison spreads to two additional targets on death.

Review | Scraplings/scraplings_heavy_weapon.png | Heavy Weapon | Basic | +25% attack damage.

Review | Scraplings/scraplings_expansion.png | Expansion | Basic | +30% blast radius.

Review | Scraplings/scraplings_overcapacity.png | Overcapacity | Basic | +40% resource capacity.

Review | Scraplings/scraplings_opening_shot.png | Opening Shot | Basic | First hit against each enemy deals 75% bonus damage.

Review | Scraplings/scraplings_incendiary_rounds.png | Incendiary Rounds | Basic | Burns for 15% of hit damage per second for 3 seconds.

Review | Scraplings/scraplings_heavy_caliber.png | Heavy Caliber | Advanced | +80% damage, -20% attack speed.

Review | Scraplings/scraplings_efficiency.png | Efficiency | Advanced | 25% less heat per shot or a 25% chance to conserve a seed.

NEW | Scraplings/scraplings_overdrive.png | Overdrive | Advanced | Up to +50% damage as heat rises or seeds run low.

Review | Runekeepers/runekeepers_arcane_infusion.png | Arcane Infusion | Basic | Adds 20% of base damage as magic damage per attack.

Review | Runekeepers/runekeepers_spell_echo.png | Spell Echo | Advanced | Every fourth attack repeats for free. Echoes cannot trigger another Echo.

Review | Runekeepers/runekeepers_arcane_focus.png | Arcane Focus | Advanced | Gain 10% damage per consecutive second attacking the same target, up to 50%.

Review | Runekeepers/runekeepers_runic_inscription.png | Runic Inscription | Basic | Hits apply a Rune. Later non-magic hits consume one for 15 magic damage. Maximum 3 stacks.

Review | Runekeepers/runekeepers_unstable_energy.png | Unstable Energy | Special | Every 5 seconds, the next attack adds 150% of its damage as magic damage.

Review | Runekeepers/runekeepers_arcane_corruption.png | Arcane Corruption | Special | Damage adds a 3-second stack dealing 2 magic damage per second. Maximum 10 per tower per enemy. Corruption cannot trigger itself.

Review | Runekeepers/runekeepers_spell_resonance.png | Spell Resonance | Mastery | Kills on runed enemies store one Rune, up to 5. The next attack adds 30 magic damage per Rune.

Export the complete set of 40 transparent 256 × 256 PNGs under valley-upgrade-icons-256px-png/ using the paths above. Include a contact sheet grouped by faction, with a small-size preview, and a short list of changed and new files. Check that the archive contains exactly 40 unique icons, no clipped badges or opaque backgrounds, and no stale values. Keep previews and generator source outside the PNG folder. Leave Unity .meta files alone.