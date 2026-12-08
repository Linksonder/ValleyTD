# Runekeeper crystal tower

Simple stone starter tower with gold bands, a blue south-facing rune pennant and
a faceted blue crystal. The crystal rotates at 30 degrees/second and bobs 0.06
world units over a 3.5-second cycle, independently of combat and network ticks.

- Prefab: `Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/RK_T1_Runekeeper.prefab`
- FBX: `Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Models/RK_T1_Runekeeper.fbx`
- Blender source: `Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Source~/RK_T1_Runekeeper.blend`
- Generator: `Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Source~/generate.py`
- Scale comparison: `Tools/Blender/TowerScaleComparison.blend`
- Comparison generator: `Tools/Blender/compare_tower_scale.py`

Use **Tools > Tower Defense > Create Runekeeper Tower Asset** after changing the
model. Preserve the separate `FloatingCrystal` mesh and its centred pivot. The
FloatingCrystal component animates in tower-up space, so FBX axis conversion does
not turn the vertical bob into sideways motion. It restores its rest pose when
pooled and remains active on read-only multiplayer proxies; attack logic does not.

Laser stats: 2 damage per 0.25 seconds (8 DPS), range 4, price 10 gold. The beam
stays on one living target until it dies or leaves range. It follows the floating
crystal and interpolated target every rendered frame, independently of damage ticks.
The host sends active beam targets rather than repeated projectile events. Clients
draw the beam without applying damage; direct solo play uses RunekeeperLaserTower.
Fractional tick time is retained so a 0.1-second simulation does not round every
0.25-second damage interval up to 0.3 seconds. No faction synergies yet.

The new models are approximately 1.4 units high, compared with the original
Paladin's 1.2 units. Wildfang was reduced to 62% of its first size, its upper
structure narrowed, and its pennant rotated towards the south-facing game camera.
The comparison scene includes geometry exported from the actual Paladin prefab.

## Organized art workspace

Use the tower README for the current generation workflow. Trait-specific reusable Python helpers are in Shared/Source~. The canonical gameplay prefab is beside the tower source; Legacy contains preserved builder inputs only. The old direct prototype-builder menu recreates its legacy wrapper; it does not replace the canonical gameplay prefab.

## Charged towers

Arcane Burst (tier 2) and Rune Weaver (tier 3) are standalone catalogue builds. The existing laser prefab and balance are unchanged.

Balance each tower in its adjacent Tower Form asset: Damage, Range, Charge Duration, Splash Radius, Splash Damage Fraction, Rune Damage and Max Rune Stacks. Arcane Burst starts at 150 damage / 3.5s, with 12% secondary damage in a 0.45 world-unit radius. Rune Weaver starts at a 3s charge, 2 hex rings, 24 Rune damage and 3 stacks. Existing affinity settings control tier unlocks.

Charging requires enemies in range and resets when none remain. Burst prefers the highest current health target and resolves its damage on projectile impact. Weaver marks every enemy in range. Runekeeper damage is magic and preserves Runes; other tower damage consumes one Rune for a direct, non-chaining magic hit. Rune stacks last while the enemy remains on that board. Enchantments are not enabled for Runekeepers.

Models use authored flat-shaded native meshes, with stone, gold, blue banners and emissive cyan details. TowerIdleMotion receives authoritative charge progress; pulses and Rune marks are rendered by BoardVisual, including spectated multiplayer boards. Portraits are rendered from the same geometry.

## Enchantments and icons

Runekeeper trait buttons use the supplied four-quadrant sheet in Resources/UI/Runekeepers/RK_Shared_TowerSheet.png (banner, laser / Burst, Weaver). Burst unlocks at 3 Runekeeper affinity and Weaver at 6, matching the other traits.

Enchantments use one upgrade slot, cost 10 gold, and may be placed on attacking towers of any trait. Runekeeper affinity unlocks: 3 — Arcane Infusion (+5 magic per attack), Runic Inscription (24-damage Runes, max 3); 6 — Spell Echo (every fifth attack), Arcane Focus (+10%/second, max 50%); 9 — Unstable Energy (5s, +100% magic), Arcane Corruption (independent 2 damage/second stacks over 3s); 12 — Spell Resonance (+30 magic per collected Rune).

Tune numeric modifiers, durations, focus maximum, corruption tick interval and inscription stack cap in ShardUpgradeRules definitions. Existing upgradeAffinity controls the unlock thresholds. Free echoes do not count toward another Echo or pay additional resource. Bonus magic and corruption ticks preserve enemy Runes. Corruption may be applied by ordinary damage-over-time and bonus magic, but not by its own ticks. Rune collection preserves the pre-hit Rune count so a kill that consumed the last Rune still collects it.

Arcane Burst projectile: select RK_T2_P1_ArcaneBurst in the existing Projectile Lab preset picker. The tower references this same preset. Cyan orb, short luminous trail, gold flash and expanding shockwave reuse the standard Orb and Stylized Explosion effects. Gameplay splash radius is now 0.8 world units; secondary damage remains 12%. The preset impactRadius is visual only.

Weaver wave: Rune application follows the outward-moving circular front, once per enemy per pulse, rather than happening instantly. Pulse Duration controls its travel time (1.2s by default). The local live view forwards charge and pulse state. The visible cyan/gold ring follows terrain height. New tower models use thinner gold bands and more stone on the orb pedestal / obelisk collars. The original laser model is unchanged.
