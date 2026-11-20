# Justicar progression — first playable slice

Three forms establish the progression rules before expanding to the planned fifteen. Placeholder stone/blue/light models and floating labels identify forms; final artwork comes later. Existing five legacy towers remain available and do not contribute Justicar affinity.

| Form | Price | Affinity unlock | Placement requirement | Effect at Level 1 |
| --- | --- | --- | --- | --- |
| Justicar Watchtower | 10 gold | 0 | Empty raised hex; or feed an existing Justicar | 20 damage, every 1.3s, range 4 |
| Sun Arbalest | 25 gold | 3 | Watchtower, exactly Level 1, no pending shards | 50 damage, every 2.2s, range 5 |
| Votive Chapel | 25 gold | 3 | Watchtower, exactly Level 2, no pending shards | Every 3s bless one nearby attacker within 3.5 range; +8 damage on its next attack |

Evolution replaces the source with a **Level 1 tower with empty shard progress**, including evolution from a Level 2 Watchtower. Chapel does not attack. Blessings do not stack, are consumed by an attack, and can benefit legacy attackers too. Armour and evil-unit modifiers are future work.

## Levels and affinity

Place another Watchtower card on any of these three Justicar forms to add one shard. Two shards complete Level 2; five additional shards complete Level 3. Partial investment grants no stats or affinity. Damage and blessing power multiply by 1 / 1.25 / 1.6 at Levels 1 / 2 / 3. Level 3 cannot receive further shards.

Affinity is the sum of completed Justicar tower levels. The highest affinity reached remains unlocked, so a Level 2 to Level 1 evolution cannot remove previously earned shop access. A refresh rolls newly eligible evolution cards. Cards require both the affinity unlock and a compatible source tower. A Watchtower with pending shards must finish that level before evolving: Level 2 closes the Sun branch, and Level 3 closes the Chapel branch.

## Try it

1. Enter Play Mode and choose Solo or the local player-and-bots match.
2. Buy Watchtowers; place on raised hexes. Use Raise Hex first where necessary.
3. Place two more Watchtower cards on one Watchtower to complete Level 2. Another Level 1 Watchtower brings affinity to 3.
4. Refresh the shop. Place a Chapel card on the clean Level 2 Watchtower, or a Sun Arbalest card on the clean Level 1 Watchtower.
5. Open **TOWER TREE** for the visual branches, or click a trait in the left affinity rail after owning two towers of that trait. Hover cards, tree portraits, relationship locks or placed tower models for details. Press **L** to toggle floating shard diamonds.

All nine cards appear in one row with portraits, names and Tier. Tier means form depth; Level means shard investment. Prices and requirements appear on hover. Two diamonds show Level 1 progress and five show Level 2 progress; filled diamonds use the trait colour. Maximum-level towers show MAX. Legacy forms currently have no shard progression.

The visual tree groups portraits by Tier and connects evolutions. Affinity-locked portraits are greyscale. Relationship padlocks mean the earned affinity or exact clean source-tower requirement is missing; hover explains both. Current affinity can fall after evolution while the earned unlock stays available. Legacy trait trees show only existing base forms.

Evolution and shard purchases use the authoritative shared match engine; invalid placements spend no gold. Protocol 12 snapshots include levels, shards, blessings, affinity and authoritative card availability/prices. Clients must use matching builds.

## Editing

Use **Tools > Tower Defense > Justicar Definitions**, or inspect `Assets/ValleyTD/Shared/Resources/Towers/Justicars/Progression.asset` and its three form assets. These versionable ScriptableObjects define costs, thresholds, source requirements, stats, shard requirements and level multipliers. Changes apply to new matches. The prototype generator menu recreates missing placeholder assets while preserving existing definitions.

The current enum, shop and combat behaviours support these three forms. Additional forms and aura behaviours require corresponding code extensions; the remaining twelve and hybrid-trait unlocks are not implemented yet.

## Validation

- Full EditMode run: 74/75 passed; the remaining existing catalogue assertion still expected health before the earlier requested doubling. Corrected that assertion to the current catalogue values, then the 20-test catalogue/progression subset passed. All 75 distinct tests passed across these runs.
- Runtime check passed solo and local multiplayer: real shop placement, shards, affinity, both evolutions, blessing consumption, serialized snapshots, remote rendering, tree open/close and board switching.
- Windows player build succeeded. Main editor Solo preview and readable tree visually checked.
- No separate network host/client session was run for this slice.

Evidence: `artifacts/JusticarTests.xml`, `artifacts/JusticarFocusedTests.xml`, `artifacts/JusticarSlice.log`, `artifacts/JusticarBuild.log`.

The subsequent interface pass (TD-027 through TD-029) adds nine portrait assets, shared hover content, trait-coloured shard diamonds, a clickable affinity rail, Tier tree nodes, connecting lines and relationship locks. Native editor checks covered shop and locked-tree hover, visible connectors, placed-model hover and a single filled shard. Updated runtime smoke covers both solo and local multiplayer, all nine icon resources, tree structure, affinity visibility, source locks, level-scaled hover stats, direct model selection and the existing progression/snapshot flow. Runtime/build logs: `artifacts/TowerUXClickRuntime.log`, `artifacts/TowerUXClickBuild.log`. Portrait provenance: `Tools/Art/TowerIconPrompts.md`.
