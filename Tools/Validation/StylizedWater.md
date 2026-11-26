# Stylized hex water

The existing RiverWater material now uses two tileable, linear noise maps in the existing Flowing River shader. Water positions stay static. World XZ drives both noise samples, ripples and the shore-distance mask, so there are no per-hex UV resets. Rendering stays opaque, with soft received shadows and fog; no reflection, scene-color, depth-texture, particle or fluid passes are used.

## Material controls

Select `Assets/ValleyTD/Shared/Map/River/RiverWater.mat` in Unity.

- Deep water, Shore turquoise, Ripple highlights, Shore foam: independent colors.
- Noise A/B world scale, direction (vector X/Y correspond to world X/Z), speed: independent scrolling layers. Texture slots accept other repeat-wrapped, linear noise textures; RG channels provide two-dimensional distortion.
- Master flow speed: scales all time-based motion. Zero freezes motion.
- Caustic distortion, cell density, drift speed and strength: shape and intensity of interlocking turquoise waves. Lower density makes larger cells. Caustic crest width controls thin highlights, broad wave width controls the surrounding softer tint, and stretch controls the XZ proportions.
- Wave separation shortens each independent elliptical arc. Wave coverage selects how many cells contain visible waves; Small wave count increases the density. Wave direction variety gives each arc its own orientation. These controls remain independent of shoreline foam.
- Turquoise shore width, Foam width, Foam distortion and Foam edge softness: distances in world units. Turquoise shore strength controls the bank tint independently.
- Foam coverage and opacity: irregular breakup and visibility. Coverage zero disables foam.
- Received shadow strength: matches the previous water's subtle shadow response at .28.

The default motion is intentionally slow. The two 128x128 noise textures include mipmaps. There are three explicit texture samples per water fragment, plus the main-light shadow lookup. Nine neighboring cells generate compact elliptical wavelets with hashed orientations, sizes and visibility, without extra texture reads. Both scrolling noise layers warp their world-space coordinates. Local smooth noise varies shoreline width and foam to avoid a continuous glowing outline. This is a stylized surface pattern rather than a simulation of refracted light.

## Optional wave slider component

Select the Flowing water object and use Add Component > River Wave Controls. This component exposes wave size, separation, coverage, distortion, crest width, broad wave width, brightness, speed and noise scale. Changes apply immediately in Edit or Play mode through a material property block, preserving the shoreline mask and shared material. Disable the component to return its properties to the current material values. There is no Update loop. Larger Wave Size makes broader waves; higher Separation and lower Coverage create more margin. The defaults use larger, smoother noise features to avoid fine scribbles.

Add/tune the component outside Play mode and save the scene to keep settings. Play-mode tuning is temporary. Separate water renderers need matching component settings to maintain continuity across their boundary; adjacent hexes in the same river renderer already share settings.

For the smaller multidirectional look, click **Small varied waves + natural coast** at the top of the component. This intentionally resets its wave and coast sliders to the new preset; existing serialized values are otherwise preserved. Wave Count increases the number of independent wavelets, Direction Variety randomizes orientations, and Coast Irregularity breaks up the bank tint and foam. Shore Width, Shore Strength, Foam Width and Foam Softness are available on the same component.

## Grid mask lifecycle

HexWaterShoreline attaches automatically to existing Flowing River renderers on scene load, and for editor preview after script reload or opening a scene. It reads the actual tile transforms, supporting both grid coordinate conventions and rotated V2 neighbor boards. Only a RiverHex edge with an existing non-river HexTile neighbor becomes a shoreline. Shared water edges, missing neighbors at map outlets and water beneath bridge crossings do not become foam sources.

Each water renderer receives a world-space distance texture through a material property block. Mask generation runs once on enable, with no Update loop or mesh writes. Textures/components are derived, unsaved data and are released on disable. For the legacy river outside its map hierarchy, the map can be inferred only when there is a single map in that scene.

After changing the grid, moving a map or generating new water in the editor, use **Tools > Tower Defense > Water > Rebuild Shoreline Preview**. Runtime grid changes can call `HexWaterShoreline.Rebuild()` explicitly. Animation itself does not require rebuilding. The mask covers up to two world units from land, enough for the exposed width controls.

## Verification

- C# compiled against installed Unity/URP assemblies.
- `node Tools/Validation/WaterShorelineChecks.cjs` checks the saved V2 map and detail scenes against independent shared-corner topology, including 0/+60/-60 degree rotation, shared water edges and open outlets. It also checks the static vertex path and three texture samples.
- Unity's existing editor log showed imports of both noise textures and the shader. No desktop control or Unity refresh was performed by the agent.
- GPU appearance still needs a user check: in TowerDefenseMapV2 Game view, inspect one bank and one junction between adjacent water hexes. Expect a narrow broken white band only at land, turquoise shallows, moving ripples, and no movement of the bank silhouette.
