# Multiplayer match foundation

## Current networking (protocol 27)

Each human simulates and validates their own board, including placement, gold, waves,
movement and tower combat. The host simulates its board and all bots. Other human
boards are snapshots, so their creatures cannot reject local placement.
The host distributes the shared rules/seed, waits for all board owners to initialize,
and publishes the match clock. Clients step locally between clock updates and stop
extrapolating after 0.4 seconds without an update. Board reports arrive every 0.2 seconds;
the host relays watched boards and terrain previews rather than running their combat.
Paid summons and escaped creatures travel through the host, which binds the source
to the connection, chooses the destination, validates payloads and rejects replayed transfers.
Board owners are trusted for combat/economy outcomes; this is not competitive anti-cheat.
Disconnect takeover restores the last reported layout, inventory, economy and visible
living creatures to a host bot. Pending entrance queues, projectiles and cooldowns are
not checkpointed yet. Solo and local bot matches still run entirely locally.
All network participants must rebuild together; older protocols cannot join.
Manual check: start two matching builds with bots, place hexes/towers during a large
wave on both human boards, then check sends, portal transfers and spectating.

The older networking/protocol sections below describe historical implementations.

Current playtest uses one shared shop in solo and multiplayer. It offers the four base trait towers, individual hexes, plus two additional playable Justicar designs: Sunspire Beacon (splash attack) and Sanctuary of Grace (support blessing). The Justicar Watchtower remains the starter. Other historical catalogue entries are retained but absent from the current shop. Older roster and protocol sections below are historical.

Open **Tools > Tower Defense > Multiplayer > Open Setup**, then enter Play Mode.
The authored 16x10 board is preserved. Both **Solo** in the menu and direct Play
in TowerDefense now use the same authoritative match engine as multiplayer.
Solo runs one board locally without listening on a network socket. Return to menu
works from either entry. The legacy route spawner and scene tower combat are disabled
inside these matches. Solo summons enter your own board; solo game over and highscore remain later tickets.

## Local testing

- **Jij + 7 bots** starts one human and seven computer players locally.
- **8 bots — observeren** runs a fully automated match; select player cards to watch.
- **Solo** runs one playable board with shared rounds, gold, lives and combat.

Bots use the same purchase, refresh and summon commands and gold costs as humans.
They are simple test opponents, not strategic maze-building AI.

## Host and join

Games support 2–8 participants, including odd counts and mixed humans/bots.
Host a match, let other players join and ready up, optionally add bots, then start.
Use `127.0.0.1` on the same computer or the host's displayed internal IPv4 address on Wi-Fi.
The default UDP port is 7777. Peers need matching map and protocol revisions.
A disconnected guest becomes a bot; host migration is not implemented.

## Match rules

The cycle is **Build → PortalRotation → Combat → Rest**. Default durations are
20, 3, 25 and 8 seconds; configure these and the seed through Match Session's rules.
Tower purchases and shop refreshes are allowed during Build, Combat and Rest.
Monsters can only be bought during Combat. PortalRotation pauses both shops. The Build phase is reserved for an additional
choice menu in a future update. New waves and queued summons enter
only during Combat. Existing monsters walk and towers fire in every phase:
the breathing room comes from the gap in spawning, not clearing enemies.

All portals form one closed directed cycle, including with three players.
The cycle changes at the start of Rest (the recurring build window), before new purchases. Existing monsters retain
their original attacker and board when portals rotate.

Paladin arrow towers deal 20 damage once per second. Wildfang nature towers deal
10 damage every 0.4 seconds (2.5 shots per second). Both have range 4 and cost 10 gold.
Runekeeper crystal towers maintain a continuous laser: 2 damage every 0.25 seconds
(8 DPS), with range 4 and price 10. Their crystals float, rotate and bob locally on
both owning and spectator boards. Active laser targets are host-authoritative;
the visual beam follows the interpolated target and crystal every frame.
Every shop roll includes all three tower types and a raise-hex offer; the fifth slot
is random. Tower type is preserved in authoritative boards and spectator snapshots.
Orcs start with 50 HP and speed 0.9. Each combat round compounds health, movement
speed and automatic spawn frequency by 15%: multiplier `1.15^(round-1)`. HP rounds
to the nearest integer (50, 58, 66, ...). Queued summons use that round's stats and
dispatch frequency, without multiplying paid unit quantities or changing prices.
Already spawned monsters retain their original stats. `orcGrowthPerRound` in match
rules controls the rate. HP bars and walking animations respect scaled max HP/speed.
The connected runtime now reads monster stats from
`Assets/ValleyTD/Shared/Resources/Monsters/MonsterCatalog.asset`: **Orc** starts at 50 HP / speed .9;
**Skeleton** starts at 30 HP / speed 1.15. Each currently gives 1 killgold and leaks
for 1 life. Each asset specifies its own HP/speed growth (.15 initially). The legacy
`orcGrowthPerRound` match setting now controls spawn-frequency growth in catalogue
matches; it remains the full legacy growth setting for core-only callers without a
catalogue. Existing monsters retain their spawn-time stats.

Automatic waves now use seeded budget plans from `Resources/Monsters/WaveSettings`.
Each species' Wave profile defines base threat cost, unlock round and weight.
Costs account for actual scaled HP/speed. All multiplayer boards receive the same
computer plan; shop/bot/portal RNG does not affect it. Budget growth replaces the
old automatic spawn-frequency multiplier, while existing paid summons retain their
interval/economy. Composition shares, equal-type streaks and spawn jitter are bounded.
Disabling budget waves explicitly retains the old alternating spawner.
Skeleton uses a bob fallback because its
pack model has no walking clip; OrcAnimated retains its controller. Actor pools
are keyed by stable monster ID for both live and snapshot presentation. HexMonsters'
testPrefab no longer selects match visuals; its palette still supplies the common
material. The existing multiplayer summon action still sends only Orc, without
new passive income. Solo hides and rejects this offensive action without spending.

Protocol revision **7** carries monster IDs instead of model indices. All peers
must use the matching build and map; connection approval additionally checks the
catalogue configuration/prefab-name and wave-settings hashes. This is not a full model-content hash.

Kills currently earn 1 gold for both configured types. Defaults:
30 starting gold, 20 lives, 5 round income, tower 10, raise hex 5, shop refresh 5,
summon orc 3. Lives stop at zero and play continues for testing.

## Simulation and viewing

The maintained in-editor test scenes are **Projectile Lab** and **Tower Tester**,
under `Assets/ValleyTD/Playtests`. **Wave Balance** edits the shared production
wave recipes. Automated match and wave tests live in `Shared/Match/Tests`.

The host simulates all boards and validates commands, purchases, combat and gold.
Clients do not run independent authoritative combat. Local bot matches use the
same engine without opening network sockets.

Only **one physical map and its actors** are displayed per process. Selecting a
player reuses that map to present the selected board's state. Other boards
continue as simulation data. Clients receive player summaries and detailed snapshots
only for their selected board, at 5 Hz. The local authoritative view samples every
simulation tick (normally 10 Hz) directly from simulation data, without building a
local snapshot; actor movement interpolates between samples. Detailed snapshots
are created only on demand for network subscribers or explicit queries, and reuse
their arrays and records while sizes remain unchanged. Multiple subscribers to the
same board share its serialized payload for that publication.
Other players' boards are read-only.

Tower shots have unique per-board IDs and are retained briefly for network delivery.
The presentation launches one pooled low-poly arrow per new shot and animates its
flight every frame, independently of snapshots. Damage remains host-authoritative
and is applied at firing time; the arrow is a visual effect, not a physics projectile.

## Performance controls

Press **Tab** or click **Prestaties [Tab]** to toggle diagnostics. The panel reports
rolling FPS, average and longest frame, simulation CPU time per frame/tick, board
presentation CPU time, snapshot/publication time, snapshot counts, unit counts,
managed heap usage and GC collection counts. Simulation and board CPU timings
apply to multiplayer; a client has no local authoritative simulation. GPU timing
is not measured. Results inside the editor include editor overhead.

**Goedkopere minions** toggles offscreen animation suppression and replaces real
minion shadow casting with soft, instanced blob shadows. This changes presentation
only; combat continues offscreen. Static map lighting has not been rebaked.
Hexes update runtime heights and tower decoration occupancy on changes, instead of
checking and repositioning these every frame. Visual towers and combat shot records
are pooled. Bot decision scheduling is unchanged.

Each board shares a reverse breadth-first routing field among its monsters.
Terrain changes rebuild that field and reject blocked routes or occupied cells.
This is a foundation for maze building; moving towers is not implemented yet.

## Code responsibilities

- `Core/MatchModel.cs`: rules, commands, phases, portal cycle and board definition.
- `Core/MatchEngine.cs`: authoritative boards, routing, economy, combat and bots.
- `MatchSession.cs`: lobby, membership, connection and scene loading.
- `MatchRuntime.cs`: fixed-step simulation and snapshot production.
- `MatchNetworkBridge.cs`: validated commands and subscribed snapshot transport.
- `SceneBoardDefinition.cs`: captures the authored map into simulation data.
- `MatchBoardView.cs` / `BoardVisual.cs`: selected map and pooled visual actors.
- `MatchHud.cs`: player cards, phase status and summons.

Core has its own `ValleyTD.Match.Core` assembly. Run `ValleyTD.Match.Tests` in
Unity's EditMode Test Runner for repeatable core checks.

## Validation and limits

Validated: 20 core test cases, local eight-player simulation and switching all eight
views, plus network matches of three and eight participants using two editor
processes with bots filling the remaining slots. Disconnect takeover was checked.
This does not establish performance for thousands of monsters or eight real clients.
Network visual snapshots currently include at most 256 orcs on the selected board;
the simulation and direct local view have no corresponding cap. Increase or redesign
snapshot transport before relying on larger remotely visible armies.

No Relay, internet matchmaking or competitive elimination is included yet.
This update creates no player build. When ready, use **Tools > Tower Defense >
Build Multiplayer Test Player**; existing executables still contain the old version.

## Creature catalog (TD-016 / TD-017)

The active catalog now contains **16 creatures: nine monsters and seven animals**.
Open **Tools → Tower Defense → Creature Catalog** for searchable model previews,
family filters, sorting, and links to editable stat assets. See `CREATURE_CATALOG.md`
for the complete roster and prototype profiles. Earlier two-species references in
this document describe the initial integration, rather than the current roster.
All creatures use the shared simulation and type-aware snapshot pools. Local clean
prefabs live in `Assets/ValleyTD/Shared/Monsters/Units`; all seven animals use looping walk clips
and retain their materials. Orc walks; the other eight monsters use a bob fallback.
Shop economies remain separate work. Validation: 48 EditMode tests passed, all 16
creatures passed runtime presentation/snapshot/pool checks, solo/menu/multiplayer
smoke checks passed, and the Windows development player built successfully.

## Authored wave progression

The active game now uses the 20-wave creature progression in `WAVE_PROGRESSION.md`: 12 to 500 creatures, spawned within the first 20 seconds. Earlier budget descriptions and balance measurements describe the previous default. Budget mode remains selectable. Multiplayer protocol is now **8**, with up to **4,096** creatures per board snapshot and a 2 MiB message ceiling. No performance validation has been run for these larger populations.

## Cannon / Ballista and camera clarity

Two base siege turrets join the shop: Cannon (24 circular splash damage, every 2.5s) and Ballista (32 piercing-line damage, every 2s). Both weapons turn independently from their bases. All five turrets plus Raise Hex appear in six shuffled shop cards. Protocol is now **9**. See SIEGE_TOWERS.md.

Camera: mouse-wheel zoom, Home reset, tilt shift disabled, PC 4x MSAA and native render scale. The editor preview now disables low-resolution rendering and fits at 1x. See CAMERA_CLARITY.md for verification and settings.

## Horde movement / protocol 10

The shared engine now spreads creatures across the route using small per-species ground radii, local spatial-grid separation and contact sliding. Spawn pressure uses a FIFO queue; player summaries expose pendingSpawns, and Balance JSON has a separate pending breakdown. The wave's first 20 seconds schedule orders; physical entry may take longer. Use matching protocol-10 builds. See HORDE_MOVEMENT.md for configuration, performance context and checks.

## Cached shared route / protocol11

Creatures follow a cached ordered hex sequence and spread only within its corridor. Terrain edits rebuild it; moving creatures do not. A less crowded downstream alternative is considered only after two seconds of blocked progress, with a retry cooldown; single-route mazes queue. Progression waves release packs of up to12 over0.6 seconds inside the20-second order window. Pack leaders gently pace themselves. See HORDE_MOVEMENT.md.

## Local flocking refinement

Nearby packmates now contribute light alignment and lateral cohesion. Creatures ahead move before trailers, pairs keep flexible side positions, and deliberate group-pacing brakes start at4 active members. Terrain/circle checks still constrain each creature's own movement; neighbours are not pushed. Two-orc bend check:42.65s solo vs42.75s pair. Mixed500 actual-map check passed. See HORDE_MOVEMENT.md.

## Justicar progression / protocol 12

The shop now has nine portrait cards, including the Watchtower and eligible Sun Arbalest / Votive Chapel evolutions. Duplicate Watchtower cards feed any Justicar form; completed levels grant affinity. Evolution requires the exact clean source level and resets to Level 1 with empty shards. Open TOWER TREE or click a trait in the affinity rail for visual branches. Hover cards, nodes and placed towers for stats and requirements; L toggles shard diamonds. Tier identifies a form's place in the tree, while Level identifies shard progression. Definitions live in Resources/Towers/Justicars, and portrait sprites in Resources/UI/Towers. Protocol 12 synchronizes progression, blessings and card eligibility, and includes progression configuration in compatibility checks. See JUSTICAR_PROGRESSION.md for prices, rules and validation limits.

## Purchased summons (historical; replaced by Offense / Defense below)

The summon button buys an Orc in solo and multiplayer. Build/Rest purchases keep
FIFO order until combat. Combat purchases enter a separate FIFO with priority over
the saved queue, dispatching on the next simulation tick. At a crowded entrance,
combat purchases also take priority over waiting default-wave and saved creatures.
Physical crowd spacing still applies. Default waves continue on their schedule.
PortalRotation blocks units, towers, terrain purchases and refreshes.
Summon commands may specify a catalog monsterId; omitted IDs default to Orc.

## Multiplayer economy and results / protocol 13 (historical purchase timing)

The Orc button above the tower shop costs 3 gold and grants +1 permanent income
per purchased Orc. These initial playtest values live in Resources/Monsters/Orc.asset
under Multiplayer. Other catalog offers remain disabled for this first slice;
the host validates catalog enablement, price and income, never client-supplied values.
Solo summons stay one-shot with no permanent income gain.

Every active board starts with MatchRules.roundIncome (default 5). Income is paid
once at the start of Combat, not during PortalRotation. Build/Rest purchases count
for that next payout; combat purchases first contribute to the following payout.
Commands are validated against the current authoritative phase and balance. Network
sequence numbers reject duplicate/replayed commands before any purchase occurs.

Saved FIFO purchases are spread over Combat at i * combatSeconds / count; combat
purchases all dispatch on the next simulation tick, with entrance priority, without
moving saved spawn slots. Every order stores the displayed target at purchase.
No paid unit repeats in subsequent rounds. Living creatures still cross phases.

In multiplayer, zero lives eliminates a board: its creatures/entrance backlog and
shots are cleared; it receives no income, default waves, bot decisions or purchases.
Already-spawned outgoing attacks remain on active boards. Paid outgoing orders
continue on schedule, but orders to eliminated targets expire without refund or
retargeting. New purchases to dead targets are blocked until the next Rest rebuilds
the ring from survivors. Players may spectate other boards after elimination.

All boards resolve each simulation tick before the result: one survivor wins; no
survivors means draw. The finished match freezes and all clients show the same result
with Return to menu. Use matching protocol-13 builds for host and guests.

## Offense / Defense monster shop — protocol 14 (current rules)

This supersedes the Build/Rest summon purchases described above.

DEFENSE returns to your own board and the tower shop. OFFENSE is enabled only
during Combat while your current target is alive; it switches to that opponent's
board and replaces the turret shop with monster cards. In solo it shows your own
board in offense mode, with tower placement disabled until you return to Defense.
When combat ends or the target is eliminated, offense returns to Defense.
Manual player-card spectating is read-only and does not open the monster shop.

Build and Rest allow defense purchases only. PortalRotation blocks both shops.
Combat allows turret purchases in Defense and unit purchases in Offense. The host
rejects summon commands outside Combat, regardless of client UI state.

All 16 catalog creatures are available on two pages of nine portrait-card slots.
Cards are repeatable: each click buys one unit, without consuming the card or
requiring refreshes. Gold and affordability belong to the buyer, never the viewed
enemy. Hover for base stats and reward/leak information. Units dispatch next tick
with entrance priority and do not repeat in later waves.

Solo and multiplayer prices are configured on each monster asset; multiplayer also
specifies permanent income gain (paid from the next fight). Initial playtest prices
are max(2, ceil(threatCost / 4)), with max(1, floor(price / 3)) multiplayer income.
These are starting values for TD-011, not final balance. Offer enable flags support
future availability changes. Restart matches after changing definitions.

Portraits live in Resources/UI/Monsters; regenerate missing portraits using
Tools > Tower Defense > Build Monster Icons. All peers require protocol-14 builds.

## Three-trait tower roster / protocol 15

The defense shop now rolls all six starters plus Raise Hex and two additional
cards. Higher forms require earned affinity of their own trait: 10 for Tier 2,
30 for Tier 3. Each trait has two / three / two forms across those tiers. An
unlocked Tier 3 gets a guaranteed extra slot; refresh after reaching an unlock.
Advanced cards build directly on empty raised hexes. Either same-trait Tier 1
card can also feed shards into an existing tower; completed tower levels add
affinity. The codex has three tabs and all seven forms per trait. Cards show prices.

Wildfang: fast arrows, piercing thorns, slows, briar area damage and heavy ranged
hunters. Justicars: light arrows, holy area blasts, a blessing support tower and
strong late forms. Runekeepers: beams, arcane blasts, a slowing beam and piercing
magic. The starter beam now deals 6 every .25s (24 DPS). Mechanics live in the shared
authoritative engine; client snapshots support every form and all trait affinities.

Art uses three established families. Justicars use the original Paladin tower,
royal-blue gold-edged banners, sun emblems and gold crown trim. Definitions and
model variants are in Resources/Towers/Roster; the shared progression asset is
still Resources/Towers/Justicars/Progression.asset. Model-derived portraits share
one style per trait. Restart matches after changing definitions.

Selecting a defense card highlights valid sites: translucent blue hexes for new
builds / terrain raises and purple for same-trait shard upgrades. Both use purchase
validation, ignore invalid cells and clear on cancel, purchase, spectator/offense
switches and phase locks. No collider is added to the hint surfaces.

Validation: 93 EditMode tests, local multiplayer all-form placement and snapshot
rendering, actual host/client 21-form rendering with winner/draw checks, and nine
seeded eight-fight balance runs. The sample shows greater income but weaker early
survival when buying more monsters; it is not a final balance claim. See artifacts
and TOWER_ROSTER_PLAYTEST.md. All peers require protocol-15 builds.

## Hex loot boxes (current terrain flow)

The shop contains only the ten finished tower cards. Terrain comes from the separate Hex Box button beside the shop. The first box is free; later boxes cost 50, 100, 200, 400 gold, doubling each time. Each box offers a four-hex line, four-hex zigzag, and five-hex cross with fixed, varied orientations. The footprint preview matches the offered orientation; there are no rotation controls.

Opening pays for one box. Choosing commits to that piece: place the full piece before other purchases, refreshing, or opening another box. Invalid clicks keep the piece pending. Every cell must be empty, unraised, non-river ground and avoid the entrance, exit, and active creatures. The complete footprint is validated atomically against the shared route, then raised one step. Choices that cannot fit anywhere are disabled, and a box cannot be purchased if none can fit. Box count, offered choices, and the committed piece are authoritative and included in multiplayer snapshots. All peers require protocol 25.
