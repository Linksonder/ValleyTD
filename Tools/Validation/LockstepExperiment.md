# Lockstep multiplayer

Use the existing Multiplayer scene and existing LAN or Relay lobby. No separate scene is required.
Lockstep is the default for LAN and Relay matches with up to six slots, including bots. Solo and local practice stay offline. Press Tab for network and performance counters.

## No-build editor testing

Multiplayer Play Mode 1.3.3 is included for this project's Unity 6000.0 editor.
Let Unity resolve/import the package after refreshing the project.

One-time setup in **Window > Multiplayer > Multiplayer Play Mode**:

1. Assign the main editor the tag `ValleyTD-Host`.
2. Enable **Player 2** and assign it the tag `ValleyTD-Client`.
3. Keep Players 3 and 4 disabled. Open the existing Multiplayer scene.

Press Play. The tagged main editor automatically hosts LAN in Lockstep;
the tagged virtual player joins `127.0.0.1`. Both ready automatically and the match
starts when both are connected. The client retries startup connections for up to
45 seconds if it enters Play Mode before the host. Normal source edits are shared
with the virtual player; no executable rebuild is required for this editor test.

Stop Play before editing code. Remove the role tags to return to the ordinary menu.
Explicit `--td-host`/`--td-join`/solo/bot command-line roles take precedence over tags.
Auto-connect code is compiled only in the editor and does not change release startup.
The initial virtual-player activation/import is a Unity UI step performed by the user.

## Start a test

1. On the host's MatchSession component, set **Networking Mode = Lockstep**.
   Leave **Lockstep Buffer Seconds = 0.2**. Diagnostics default to **false** for responsive play; enable **Lockstep Diagnostics** explicitly for a short determinism investigation.
   Alternatively launch the host build with `--td-lockstep`.
2. For full diagnostics connect exactly two humans using the same build. Bots are optional. For normal play use up to six humans and bots combined.
   Clients automatically adopt the host's mode, buffer, and diagnostic settings.
3. Ready both players and start through the normal lobby. Loading, the welcome intro,
   and the shared gameplay start retain their existing readiness handshake.
4. On both boards: open/place the starting gift, change terrain, place and upgrade
   towers, refresh offers, and buy creeps. Continue across a phase transition.
5. When diagnostics are enabled, press Tab and watch **compared through tick** advance on the overlay. Zero reported differences
   without a progressing comparison tick does not establish synchronization.
6. If a mismatch appears, keep the match open while its bounded detail transfer runs.
   Export debug reports from both machines. Search for `LOCKSTEP_FIRST_DIVERGENCE`,
   `LOCKSTEP_FIELD_DIFFERENCE`, and `LOCKSTEP_COMPARE_COMPLETE`.

Optional host arguments:

- `--td-lockstep-buffer-ms 200` selects a 50–1000 ms buffer.
- `--td-lockstep-no-diagnostics` disables state capture/comparison for a traffic-only check.
- Existing `--td-host`, `--td-join <address>`, and `--td-ready` arguments still apply.

Remove `--td-lockstep` and select Owner Snapshots to return to the original architecture.
Protocol 37 prevents older builds from joining this updated executable accidentally.

## What this mode does

- Every peer constructs the same MatchEngine with the host's rules/seed, the same
  board definitions/catalog, and all board simulations enabled. Entity IDs and
  cross-board transfers come from the engine's existing local logic.
- Inputs are copied and queued, never applied immediately by the UI. The host binds
  each request to its connection's player, assigns a global order, and emits one
  reliable ordered batch per fixed tick, including empty batches.
- The host also consumes its own batches through the same buffer. Batches become
  eligible at host/server network time plus the configured buffer. A client cannot
  execute tick N without batch N. At most eight ticks are consumed per rendered frame, with a 6 ms elapsed-time budget checked between ticks. Presentation is refreshed once after tick processing. A single tick or diagnostic capture cannot be interrupted.
- Rendering continues on its own frame loop, reading local board simulations and
  locally generated previews. Continuous owner reports, remote board snapshots,
  network previews, and creep-transfer messages are disabled. Startup summaries and
  the initial rules handshake are still exchanged before gameplay starts.
- Commands may be rejected by the simulator at their execution tick. A true return
  from UI submission means queued, not accepted. Both peers include the ordered
  acceptance/rejection results in the diagnostic state.
- Simulation speed controls are disabled. A guest disconnect triggers a synchronized
  bot takeover in the next host batch. Losing the host ends the match.

## Diagnostics and limits

Diagnostics are opt-in: the full reflection walk is expensive, especially with two editors running. First verify responsive gameplay with diagnostics disabled. Diagnostics read the simulator without modifying it. A canonical reflection walk
captures public/private gameplay state, including queues, entity IDs/counts, health,
positions, tower locks/targets and cooldowns, economy, terrain, upgrades, status
effects, phase/round, ID counters, and accessible System.Random internal fields.
Dictionary and set entries are ordered before comparison. Configuration objects
already covered by startup compatibility checks, delegates, rendering objects, and
spatial/object-pool caches are excluded; this is not a proof of universal determinism.

Each captured tick has an exact hash. On the first unequal tick, the peers retain
that tick and exchange actual field values. Discrete values compare exactly. Float
reports include round-trip values, exact bit patterns, and absolute numeric deltas;
there is no tolerance, rounding correction, or automatic state repair. At most the
first 64 individual field differences are logged, and all differences are counted.
Initial tick zero is captured before any gameplay tick.

The overlay shows simulation/latest/buffered ticks, missing-batch stall counts/time,
submitted/received command counts, gameplay/startup payload bytes, diagnostic payload
bytes, and comparison status. Byte counts exclude transport/Relay packet overhead
and the lobby traffic before MatchRuntime exists.

Bounds: 32 commands per tick, 256 queued inputs, 2048 received batches. Invalid/gapped
batches stop simulation rather than skipping ticks. Diagnostic history retains
at most 128 ticks / approximately 64 MiB per peer. State capture stops with an explicit
error if it exceeds 100,000 fields or its depth/string limits. It never labels
incomplete coverage as equality. A first-desync field dump sends at most one 4 KiB
page per 100 ms per peer (plus small hashes/control messages). Large comparisons can
take time; expired history is reported explicitly. No rollback, prediction, recovery,
or fixed-point arithmetic is included.

Compilation and local diagnostic checks cannot verify two independent Unity players.
The LAN/Relay test above is still required, especially across different machines.
