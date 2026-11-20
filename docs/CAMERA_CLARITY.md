# Camera clarity and navigation

- Mouse wheel: smoothly zoom in/out around the current view centre, preserving the camera angle. Zoom changes camera distance, rather than enlarging a rendered image. Orthographic cameras change their view size.
- Home: reset zoom to the starting distance. Arrow-key/edge panning continues to work. Wheel input over UI is ignored.
- Zoom bounds default to 30%–140% of the starting distance. Tune these and scroll sensitivity on Map Camera Controller.
- Tilt shift is disabled in the PC renderer; the scene setup utility now leaves it disabled. Existing Depth of Field was already Off.
- PC URP keeps native render scale 1 and now uses 4x MSAA alongside existing high-quality SMAA. Mobile quality settings remain unchanged.
- The editor preview disables Low Resolution Aspect Ratios and resets preview scale. Tools → Tower Defense → Use Sharp Game View reapplies this for existing Game windows. Once per editor session the helper also applies it after script import.

The saved editor layout previously enabled low-resolution aspect ratios. This can enlarge pixels independently of the underlying models. Its preview was also magnified to 1.25×. The Game preview is now set to 1× and recentered with the editor zoom API, avoiding cropped HUD/shop edges. Small docked Game panels still contain fewer pixels than a large window; enlarging/maximizing the panel gives more detail.

Validation: isolated editor camera renders at 1920×1080, tilt feature inactive, native PC render scale, 4x MSAA, and a zoom check preserving focus and angle. Results: artifacts/CameraClarity.log, CameraClarity-overview.png and CameraClarity-zoom.png. No new balance simulations were run. MSAA adds GPU cost; performance has not been profiled for this change.

Mouse-wheel zoom and Home reset were also checked in the live solo scene. The Game view low-resolution checkbox was confirmed disabled, and 1x preview framing shows the full HUD/shop.
