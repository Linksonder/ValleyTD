# Basic siege turrets

Five turret types are available in the shared solo/multiplayer shop. Each refresh offers all five plus Raise Hex, shuffled across six cards. Cannon and Ballista currently use the standard turret price (10 gold by default).

| Turret | Damage per creature | Cadence | Range | Area |
| --- | ---: | --- | ---: | --- |
| Cannon | 24 | Once per 2.5 seconds | 4 | Radius 1.15 around the targeted creature |
| Ballista | 32 | Once per 2 seconds | 5 | Forward segment, half-width 0.22 |

The cannon has a hollow iron barrel, timber carriage, stone footing and an arcing cannonball with a blast flash/radius ring. The ballista has a broad timber bow, string, iron rail and a large straight-flying bolt. Both weapons turn smoothly toward nearby creatures; the supporting tower remains stationary. Models have no gold/red decoration or special traits.

Damage uses horizontal map distances. Cannon splash can hit creatures just beyond targeting range if they are inside the blast circle. The ballista continues past its selected target to maximum range, hitting each creature on the segment once. No falloff, armor or target cap. Like existing arrows, shared simulation damage is resolved when firing; projectile flight is presentation. Kill rewards are guarded against duplicate awards.

Prefabs: Assets/ValleyTD/Shared/Resources/Towers/CannonTower.prefab and BallistaTower.prefab. Native builder: Tools → Tower Defense → Create Siege Tower Assets; existing prefabs/materials are preserved. CLI --rebuild-siege-towers regenerates prefabs. Materials and barrel mesh live in Assets/ValleyTD/Shared/Towers/Siege. Snapshot protocol is now 9, including six shop cards and five tower kinds; use matching host/client builds.

Validation: 53/53 EditMode tests passed in artifacts/SiegeTowerTests.xml. Weapon yaw and stationary-base checks passed. Visual-only effects were subsequently expanded; the camera clarity render check compiled the latest source. No new network host/client session or balance sweep was run.
