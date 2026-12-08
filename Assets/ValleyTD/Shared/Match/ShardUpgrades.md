# Trait and shard upgrade foundation

The unified shop, earned affinity, faction shard inventory, combat attacks, hex placement and snapshot transport are reused. The old per-form upgrade arrays, level damage tables and shard-per-level fields remain serialized for compatibility but no longer drive player upgrades. The old direct Upgrade command is rejected. Runekeeper assets remain available for legacy content but are excluded from this iteration's shop. No new tower types, currencies or upgrade shop were added.

## Implementation

- Four factions, three standalone shop towers each. Affinity is uncapped and earned unlocks remain earned.
- `TowerProgressionAsset.shardUpgrades` configures tower milestones (0/3/6), shard/basic unlocks (3), advanced (6), special (9), mastery (12), resource values and shared upgrade definitions.
- Tower click -> choose an owned faction shard -> three distinct weighted eligible cards -> choose one -> consume exactly one shard. The simulation owns the offer; closing/reopening does not reroll. A stale selection revision cannot spend another shard. If fewer than three eligible definitions remain, application is disabled and the shard is retained.
- Eligibility combines shard faction, capability flags, affinity, per-definition stacks and optional tower limits. Cross-trait use follows exactly the same path.
- Additive modifiers support damage, speed, range, critical chance/damage, AOE, effects, auras, periodic tick rate and shared resources. Representative advanced modifiers are double cast, focus fire, high-heat damage and execute. Other proposed behaviors are intentionally deferred.
- Scraplings start cold; firing generates heat, overheating blocks firing, cooling to zero resumes it. Sporeborn start without seeds, regrow continuously during simulation, release their accumulated seeds on an attack and scale its damage. Seed efficiency retains a fraction for regrowth. Sporeborn attacks apply poison; repeated hits refresh one poison per source and target.
- Tower upgrade IDs, resource state, focus state and pending cards are included in board snapshots and takeover/resume state. Free relocation transfers the complete tower state. Moving a tower leaves its raised hex; moving an empty raised hex transfers its height and empowerment with a route check. Towers and empty raised hexes have paid destruction actions.
- Card icons support a custom Resources sprite and fall back to existing stat glyphs. Faction stripes identify the shard. Range and aura previews and tower tooltips include modifiers.

## Open balancing decisions

All defaults are playable placeholders, not approved balance decisions. Consuming a shard currently grants zero affinity; cross-trait use checks shard affinity only; tower upgrade count and individual repeats are unlimited. Configure `affinityPerShard`, `requireTargetAffinity`, `maxUpgradesPerTower`, and each definition's `maxStacks` (zero means unlimited) to change those policies. Percentages, weights, critical baseline, heat/cooling and seed/poison numbers are configurable. Each upgrade currently costs one shard, as requested. Add future milestones by extending the tier data and definitions.

Visual layout, gameplay pacing and resource balance require a user-driven Unity check. No gameplay/regression tests are part of this change.
