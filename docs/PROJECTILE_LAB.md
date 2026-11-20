# Projectile Lab

## Spore Mortar reference study

Select **07 Spore Mortar** in the lab controller's **Preset Library**, then
**Fire volley (preview)**. Watch Scene View; no Play Mode required. Tune settings
and click again to restart the shot with those settings. **Loop preview** repeats
the complete effect; **Stop / Clear preview** removes it. The dummy stays still
during editor preview. Preview objects are temporary and are cleaned up before
scene closing, script reload or Play Mode. Custom prefab scripts/Animator playback
are not simulated by this preview; the lab's built-in flight and effects are.
The saved `07 Spore Mortar` preset uses a faceted yellow-green core, trailing spores,
an arcing ground shot, and a splash/cloud that grows and settles. New lab scenes
start with this preset; existing scenes retain their selection until you load it.
Tune Size, Arc Height, Impact Droplets, Impact Radius, Cloud Lobes, Cloud Height and
Cloud Duration. Ground Height should match the top of your floor. Duplicate the
preset before making a separate variant. This is an initial procedural visual study,
without damage, poison status or a finished transparent glow/smoke effect.

**Flight Particles** emits independent mesh particles along the flight path, rather
than attaching small balls to the projectile. They scatter in world space, shrink,
and finish their lifetime after the projectile hits. Tune Particles per Second,
Relative Size, Lifetime, Scatter Speed, Scatter Spread (0 = backward, 1 = all
directions), and Inherit Flight Velocity. The first MeshFilter on the visual supplies
the particle shape and material; the spore core therefore emits matching faceted
miniatures. This is also available on other non-beam presets. Impact Droplets only
controls the splash. Both flight particles and impact work in editor preview.

Trail, Flight Particles and Impact each have an **Opacity** slider (0 = invisible,
1 = fully opaque). Their separate transparent shader blends alpha and honors vertex
colors: the trail fades toward its end and has soft ribbon edges, while sparks and
the cloud fade over their lifetime. The main spore core stays solid. These materials
are local to the lab effects; the shared GameplayUnlit material is unchanged.

## General use

### Stylized explosion study

Select **08 Stylized Explosion** in the lab controller's **Preset Library**, then **Preview Impact**.
This plays the impact alone at the target, without Play Mode or projectile flight.
`08 Stylized Explosion` is an initial orange/charcoal study with a short flash,
an expanding ground ring, rising smoke puffs and scattered sparks. It is not an
exact recreation of the reference and does not yet include eroded smoke edges.

Tune Impact Radius/Opacity and the **Stylized Explosion** group: Hot Color, Smoke
Color, Duration, Smoke Puffs, Sparks and Smoke Rise Speed. Duplicate the preset and
choose yellow-green/green colors for a spore variant. Effect Style is independent
of the projectile shape; the old Spore Mortar cloud remains available as Default.

The reusable `StylizedExplosionVisual` script assembles native Particle Systems;
Unity handles particle motion, size curves and color/alpha gradients. The shared
transparent shader handles their appearance. Edit the script for new behavior,
let Unity compile, then click Preview Impact again. Slider changes do not need a
script compilation. Preview objects and effect-owned resources are temporary.

Open Unity and choose **Tools > Tower Defense > Projectile Lab**.
The first run creates `Assets/ValleyTD/Playtests/ProjectileLab/Scenes/ProjectileLab.unity` and six preset assets
under `Assets/ValleyTD/Playtests/ProjectileLab/Draft Presets`. Later runs open the existing scene.
Save your current scene when Unity asks before switching.

1. Select **Projectile Lab - select to tune** in the Hierarchy and press Play.
2. Choose a preset in the Inspector. Its settings appear directly below the lab controls.
3. Adjust size, color, speed, arc, trail, interval, volley count, spread and impact.
4. Disable Auto Fire for the **Fire volley** button. Disable Move Target for a stationary dummy.
5. Use **Save As…** to copy the current settings into a named preset and load it in the lab.
   **Preset Library** switches between saved projectiles and **Ping Asset** locates the current
   preset in the Project window. Preset changes persist during Play Mode;
   changes to scene objects during Play Mode do not persist.

**Export Prefab** saves a launcher prefab under `Assets/ValleyTD/Shared/Projectiles/Exports` and a
copy of its preset under `Assets/ValleyTD/Shared/Projectiles/Exports/Presets`. Move the prefab in
Unity's Project window when ready. The prefab keeps referencing its preset by GUID.
Place it at a turret's muzzle, or set its **Muzzle** reference on the scene instance.

To compare two setups, place two scene turrets under a common parent and give each
a **Projectile Launcher** component or an exported launcher child. Assign the two
launchers to **Compare Turrets** on the lab controller. **Preview From** selects
the preset and muzzle, and **Show Turret A/B** toggles the launcher object's visibility.
Attach the launcher to the turret root if you want that toggle to control the whole
turret. Both setups use the lab target.

Starter families: arrow, energy laser, energy orb, spore, cannonball and cleaving arrow.
These are deliberately simple shape and motion studies. The impact is an expanding pulse;
it is a placeholder for a finished particle explosion. Laser glow/radiance needs suitable
materials and Bloom later. The default arrow uses a stretched block to judge scale and motion.

For a custom shape, assign **Visual Prefab** on the preset. Its local +Z points forward;
the Size multiplier scales its authored dimensions. Keep the prefab visual-only: no damage,
collision or autonomous movement scripts. Use Blender for distinctive arrowheads, fins or
shell silhouettes; author trails, particles, materials and timing in Unity.

This lab does not apply damage or change existing tower weapons. Shots aim at the target's
position at firing time; they are not homing. Spread fans around that position. Continue
Distance previews travel beyond the target, without detecting extra targets or applying cleave.
The capsule can be replaced with a unit visual; point Target at its desired aim point.

Once a look is approved, connect the preset/visual to the existing weapon presentation and
keep hit timing, damage, area damage and piercing in the gameplay simulation. A production
integration should also pool shots and impacts; this small preview uses Instantiate/Destroy.
