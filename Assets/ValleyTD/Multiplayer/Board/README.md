# Default multiplayer — six-player ring

Open **Tools > Tower Defense > Multiplayer > Open Setup**, enter Play Mode and choose **You + 5 bots**. This is now the normal multiplayer entry point. The separate V2 setup/build menu entries and eight-player option have been removed. Lobby and local simulation capacity are capped at six.

## Current maps

The overview uses a canonical wedge repeated by exact 60-degree hex-coordinate rotations. Each player has **189 overview hexes**, with identical outlines and identical static river/bridge projection. The ring has 1,362 coordinates: 1,134 player cells and 228 reserved cells. Its outer radius is 36 and its empty inner radius is 13.

Two-hex wall reservations remain in the layout but **their grey renderer is hidden**. These gaps are unowned and cannot select a player. Space remains available for future walls. Portal connections still cross the gaps. Tilted and top-down views remain available.

The detailed playable boards are unchanged: **193 tiles, including 22 river/bridge tiles and two portal tiles**, leaving 169 potential building hexes before preserving route space. The overview wedge is still a display projection, not the detailed gameplay shape.

## Controls and scene state

Scroll selects Close, Whole board and the overview scene. Close permits arrow/middle-drag movement within the selected map's convex boundary; Whole board is fixed. Build and Send units are shop tabs that do not move the camera. Full read-only neighbour boards show the target's battle.

The session, simulation and networking stay alive across presentation scene changes. The overview renders terrain previews only. The detailed scene uses three authored boards; clients subscribe to at most three detailed states. Full neighbour rendering remains intentionally unoptimized.

## Entry points and files

- Normal menu: `Assets/ValleyTD/Multiplayer/Scenes/Multiplayer.unity`.
- Detail: `Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefense.unity`.
- Overview: `Assets/ValleyTD/Multiplayer/Board/Scenes/TowerDefenseOverview.unity`.

Only these three scenes are included in the normal build configuration. Their internal prototype filenames remain to preserve references. Earlier scene assets are retained on disk but are not startup/build alternatives. **Multiplayer > Build Test Player** uses the scene pair; **Multiplayer > Rebuild Maps** recreates the scenery-free detailed maps from the original camera/light/shop template. Regeneration replaces hand edits to the detailed map assets.

## Verification

The isolated Unity check passed from the **normal multiplayer menu**: six-player capacity, rejection of eight-player sessions, hidden grey reservation rendering, exact territory rotations and counts, two-hex clearance, terrain projection, camera toggles, scene travel, preserved state and clean return to the normal menu. Log: `artifacts/MultiplayerDefaultRing-Smoke.log`.

Actual LAN host/client play, frame rate and visual composition still need interactive checks. The earlier unrelated broad regression baseline failures were not changed by this default-menu promotion.
