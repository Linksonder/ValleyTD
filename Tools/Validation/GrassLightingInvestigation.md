# Grass lighting investigation

No base colors, scene lighting, profiles or project color-space settings changed.

## Findings from source and serialized assets

- ProjectSettings.asset: m_ActiveColorSpace = 0 (Gamma). Lighting operates differently from Linear; identical image samples do not guarantee identical rendered pixels. Do not switch the whole project as a permanent fix without checking the rest of the artwork.
- TowerDefenseMap.unity: sun intensity 1.1, RGB (1, .9451, .8745), temperature disabled. Red/green are favored over blue. White tests produce intensities .825 and .66.
- Its ambient lighting is Trilight, intensity 1, sky (.42,.48,.60), equator (.28,.33,.42), ground (.16,.18,.24). This is cool fill rather than a yellow tint, but contributes brightness. The setup utility also creates a cool directional fill at .11; verify whether it exists in the active scene.
- DioramaSceneProfile: exposure +.05 EV (about 3.5% gain), saturation +6, contrast +10, white-balance temperature +8, Neutral tonemapping, warm split-tone highlights, bloom .16. Warm sun plus warm grading is a plausible yellow-shift mechanism. These assets only describe the result when used by the active camera/volume stack.
- HexGrass uses Calm Diorama Terrain, five palette colors, variation 1 and raised lightness .0196. The shader adds .0196 to ALL channels on heights >= 1.5. In Gamma, the blue channel of the darkest olive samples increases proportionally much more than red/green. This changes both brightness and saturation independent of lighting.
- The shader does not read vertex colors, _Color, _BaseMap or normal textures. Legacy texture import settings cannot explain the current terrain appearance. HexTile supplies only _TerrainHeight through its material property block. No explicit gamma/linear conversion appears in this shader; do not add one blindly on top of Unity's Color-property handling.
- Lit path uses URP PBR, spherical-harmonic ambient, shadow maps and SSAO. Renderer SSAO is active at intensity .4, radius .16 and direct-light influence .1. Surface occlusion is 1; there is no separate material AO map sampled.
- Other scenes differ: Multiplayer.unity has Skybox ambient mode and darker serialized ambient colors. Inspect the active view rather than assuming every scene uses the map's settings.

## Temporary comparison

Open Tools > Valley TD > Grass Lighting Diagnostics, enter Play mode and click Begin temporary comparison. Use a fixed Game camera and compare the same grass region.

1. Toggle Grass Unlit and camera post bypass together. This shows the shader's albedo without lighting, grading, tonemapping or fog. Raised brightness remains unless separately bypassed. If the palette is already wrong here, investigate the sampled reference/color interpretation before tuning lights.
2. Toggle raised brightness bypass to isolate the additive shader contribution, especially on raised tiles.
3. Reset baseline. Test white sun -25%, then -40%. Compare shadow depth and hue. Toggle neutral white separately at multiplier 1 to distinguish hue from energy.
4. Reset. Reduce ambient and test neutral ambient independently. Controls scale Trilight colors directly because ambientIntensity alone is not a reliable Trilight control. Fill lights remain unchanged.
5. Reset. Compare neutral grading/no tonemap, then full camera post bypass. The neutral temporary volume affects exposure, contrast, saturation, filter, hue, white balance, split toning and tonemapping; it leaves bloom and other effects intact. The camera bypass removes all camera post effects.
6. Restore baseline. Keep Lit for any eventual production adjustment so shadows and SSAO remain.

All controls are temporary, relative to captured live settings. Closing the panel, stopping Play mode or recompiling restores them. Do not save a scene while running the comparison. No assets are saved by the tool. The neutral grading volume uses a layer visible to the main camera's volume mask; cameras with other masks may differ.

## Verification and remaining evidence

Editor utility compiled against installed Unity/URP assemblies using Roslyn. Shader source reviewed and whitespace checked. Unity shader import/GPU execution and reference matching require a user visual check; no desktop automation or refresh was performed. No single dominant root cause is proven until the fixed-camera comparisons are observed. Current evidence identifies warm illumination/grading, Gamma lighting, and the raised-surface additive brightness as separate contributors.
