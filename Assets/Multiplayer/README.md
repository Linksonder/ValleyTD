# Multiplayer match foundation

Open **Tools > Tower Defense > Open Multiplayer Setup**, then enter Play Mode.
The authored 16x10 board is preserved. Direct solo play in TowerDefenseMap remains available.

## Local testing

- **Jij + 7 bots** starts one human and seven computer players locally.
- **8 bots — observeren** runs a fully automated match; select player cards to watch.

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
Purchases and shop refreshes are allowed during Build, Combat and Rest; the brief
PortalRotation still pauses purchases. The Build phase is reserved for an additional
choice menu in a future update. New waves and queued summons enter
only during Combat. Existing monsters walk and towers fire in every phase:
the breathing room comes from the gap in spawning, not clearing enemies.

All portals form one closed directed cycle, including with three players.
The cycle changes each round where alternatives exist. Existing monsters retain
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
Kills still earn 1 gold. Defaults:
30 starting gold, 20 lives, 5 round income, tower 10, raise hex 5, shop refresh 5,
summon orc 3. Lives stop at zero and play continues for testing.

## Simulation and viewing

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
