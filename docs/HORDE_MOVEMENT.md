# Horde movement

Creatures now occupy small configurable ground circles and spread over the route instead of sharing its centreline. Visual models may overlap: ground radii are deliberately independent of the doubled presentation scale.

## Configuration

Edit a creature definition in **Tools → Tower Defense → Creature Catalog → Edit stats → Stats → Ground Radius**. The catalog cards also show the radius.

- Small (Chicken, Penguin, Cat): **0.07**.
- Medium: **0.10**.
- Large (Horse, Tiger, Werewolf, Alien Leader, Minotaur): **0.13**.

Supported radius range: 0.05–0.30 world units. Runtime definitions are copied at match start. The creation manifest carries the same defaults for newly created species.

## Movement

- The existing goal-distance field is shared by every creature on a board. It is rebuilt for terrain changes, not for moving creatures.
- A preferred next-hex table and ordered spawn-to-goal hex sequence are cached per board. Every creature starts on the same route. Terrain edits rebuild the cache; ordinary movement does not. Side offsets still vary within that route.
- Only after two seconds of blocked progress may a creature select a substantially less occupied downstream alternative from the existing distance field. There is a two-second retry cooldown. No independent path search is run; a maze with only one downstream exit makes creatures queue.
- Creatures aim through the shared edge of neighbouring hexes, with a side offset. Entering a downstream hex advances the route without requiring a visit to its centre.
- A separate 0.65-unit spatial grid checks only nearby ground circles. Buckets and minions are reused.
- Desired steps slide along nearby contact tangents. Bounded steering/substep attempts handle blocked movement; every accepted position checks separation and nearby walkable terrain.
- Approaches respect the width of the next passage so small fast creatures cannot surround a large predecessor beyond the passage's available width.
- Raising terrain checks both route occupancy and circles touching the target hex.

No per-creature A*, NavMeshAgent or Rigidbody was added. The same board simulation drives solo, local multiplayer and the authoritative network host. Clients interpolate the supplied positions.

## Spawn pressure and timing

Wave recipes still submit their orders over the first 20 seconds. A FIFO entrance queue admits creatures only when there is free ground space. Each queued creature retains its ID, attacker, original wave, health, speed and radius; no creature is dropped or upgraded while waiting.

A crowded entrance can keep releasing creatures after those 20 seconds and during later phases. Narrow passages reduce throughput; faster creatures may wait behind slower ones. Queues from successive waves can coexist.

The player card shows an English **waiting** count. `BoardSimulation.PendingSpawns` exposes the queue size; `PendingCreatures` exposes its contents for reports. `Spawned` / `MatchEngine.TotalSpawned` now count accepted spawn requests, including those waiting to enter; actual admission emits the existing `spawn` event. Active `Minions` excludes the queue.

Balance JSON separates active `remaining` from queued `pending`, with the same species/wave/attacker breakdown. Engine report version is `horde-flow-v1`. Earlier balance references predate crowd congestion.

Network compatibility is now **protocol 10**; all participants need the same updated build and catalog.

## Verification

- **61/61 EditMode tests passed**: all existing combat/catalog/wave checks, 500-unit bursts, strict ground separation, repeatability independent of global IDs, terrain-footprint protection, and complete drainage through two narrow bends for small, medium, large and mixed-size/mixed-speed groups.
- The mixed actual-map runtime check released all **500** creatures, peaking at **223 active**, and completed after **150 simulated seconds**. Live actors and a serialized remote-board snapshot were checked. This deliberately submitted all 500 at once to stress the entrance.
- The separate 500-active-agent test measured roughly **1–1.5 ms per simulation tick** in the isolated editor on this machine, with roughly 1,300 local neighbour checks per tick. This is a scenario-specific CPU measurement, not a rendering/FPS/network guarantee.
- Evidence: `artifacts/HordeTests-final.xml`, `artifacts/HordeRuntimeChecks.log`, and the follow-up report tests in `artifacts/HordeReportTests.xml`.

No final balance calibration or new network host/client session was performed. Start a fresh match after importing the changes.

## Denser crowds and calmer facing

The current presets use about 30% smaller radii (0.07 / 0.10 / 0.13), independently of model size. Entrance spacing is derived from each creature radius rather than a fixed 0.21-unit lattice. Logical circles remain separated; visible models can overlap.

Facing now follows exponentially filtered net travel over a simulation tick instead of the last avoidance substep. Near-stationary corrections retain the previous heading, and turns are limited to 160 degrees per second. The actor renderer also limits angular speed when consuming snapshots. These changes affect neither attack damage nor route selection. No group-centre attraction or full boids system was added.

Background: Craig Reynolds, Steering Behaviors for Autonomous Characters — https://www.red3d.com/cwr/steer/gdc99/.

Density follow-up validation: 63/63 tests passed in `artifacts/HordeDensityTests.xml`, including bounded facing and stationary heading. The same mixed500 actual-map stress check passed with **413 peak active** creatures (previously 223) and all 500 drained after **100 simulated seconds**. Evidence: `artifacts/HordeDensityRuntime.log`. This confirms increased simultaneous occupancy in that scenario; it is not a rendering benchmark.

## Shared path and compact packs

Progression waves now emit packs of up to12 creatures. Each pack is released within0.6 seconds (compressed when necessary to stay within its allotted part of the20-second window). The first wave of12 chickens therefore arrives together, instead of being spaced over20 seconds. Counts and species are unchanged. Configure Progression Pack Size and Pack Release Seconds in WaveSettings.asset.

Pack members share route choices. A gentle pace adjustment slows members more than1 metre ahead of their pack average, down to a minimum20% of their native speed; trailers retain their native maximum speed. Cohesion is measured along the shared route, so creatures are not pulled across walls or maze corners. Ground separation and bounded turning remain enabled.

Network protocol is now11. Verification:66 EditMode tests passed in artifacts/HordeSharedPathTests.xml, including shared routing, cache invalidation and compact wave timing.

Opening-pack visual check passed on the actual map:12 chickens, maximum separation1.25 world units after6 seconds, following a cached18-hex sequence. Render: artifacts/HordePack-wave1.png; log: artifacts/HordePackVisual.log.

Cached-route mixed500 actual-map check also passed: peak409 active, all500 drained after102.5 simulated seconds, including live actors and serialized remote-board presentation. Evidence: artifacts/HordeSharedPathRuntime.log.

## Local flocking and pair throughput

The shared route now supplies the dominant direction, with light local steering from nearby packmates (within1 world unit): alignment uses their previous-tick travel directions; cohesion adds only a small lateral attraction when at least3 neighbours are present. Base weights are alignment0.25 and cohesion0.15, bounded to a small total bias. Both remain subject to walkable terrain and circle separation.

Movement is ordered front-to-back using cached progress along the route. This frees a leader's previous space before a trailer moves; sorting does not change stable IDs or the public minion list. A pair keeps its current side offset rather than trying to swap assigned lanes. Groups of4+ retain a weak0.08 side preference. Explicit pack leader pacing applies only to groups of4+.

No unit's position is pushed by a neighbour. Each unit chooses its own allowed movement. A genuinely full corridor can still slow units; the intent is to avoid unnecessary blocking, rather than promise congestion-free traffic.

Validation:68-test suite passed (artifacts/HordeFlockingTests.xml), including all500-unit cases and straight-line pairs. Additional bend-pair check passed (artifacts/OrcPair-bends.xml): solo42.65s vs pair42.75s. The old straight-line baseline already passed, so that fixture did not reproduce the exact observed issue. The500-active open-grid CPU check measured approximately2.35ms/tick on this machine; this is not a rendering benchmark.

Actual-map follow-up passed with500 mixed creatures: all released and drained in110 simulated seconds, peak379 active. Live actors and serialized remote-board presentation checked. Evidence: artifacts/HordeFlockingRuntime.log. No new network host/client session or balance calibration.

## Size adjustment

Current creature models are65% of their previous doubled size (35% reduction), retaining species proportions. Current ground radii are75% of their prior values: small0.0525, medium0.075, large0.0975. Both definition assets and creation manifest were updated. This replaces the earlier size presets; flocking/path logic is unchanged. Static numeric validation passed for all16 entries; no simulation run was performed for this data-only adjustment.
