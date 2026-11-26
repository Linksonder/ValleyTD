Static atmospheric background

PC_Renderer > Atmospheric Background enables/disables this background.
Select FloatingIslandBackground.mat to replace the image and adjust brightness,
saturation, tint and crop focus. Focus X/Y ranges from 0 to 1.
The image fills the screen at its original aspect ratio; narrower views crop it.
Works with both camera projections without parallax, animation or scene geometry.
Renders only at far depth, before transparents and post-processing. Does not modify
RenderSettings, ambient light, reflection probes, camera transforms or field of view.
Game cameras rendering to textures are excluded to preserve UI purchase previews.
The source artwork is 1774 x 887; use a higher resolution replacement for very large
displays. Mipmaps and trilinear filtering avoid point-sampled pixelation.

Visual check: standalone V2 map and gameplay scene, close/mid/world zoom, narrow
and wide aspect ratios, transparent water/portals, and tower purchase preview.
