# Projectile effect reuse notes

## Current decision

Develop the first stylized explosion in one deliberately self-contained script:
`Assets/ValleyTD/Shared/Projectiles/Runtime/StylizedExplosionVisual.cs`. Tune the look first. Do not build
a generic module framework until a second effect demonstrates what really needs
to be shared. The lab already supports editor preview, sliders and preset assets.

The explosion has four independently enabled layers: Flash, Shockwave, Smoke and
Sparks. It uses native Particle Systems for particles and a LineRenderer for the
ground ring. It owns its mesh, materials and a settings snapshot, so editing a
preset or destroying a projectile cannot invalidate an existing explosion.

## What Spore Mortar has taught us

| Phase | Responsibility | Likely reusable part |
| --- | --- | --- |
| Flight | Move a main visual to a destination; optionally follow a curve | Motion plus a visual prefab/mesh |
| Flight trail | Continuous streak with soft edges and fading alpha | Ribbon/trail settings and material |
| Flight particles | Emit small independent fragments along a moving path | World-space mesh emitter, rate, scatter, size, lifetime |
| Main impact | Brief large readable hit, flash, splash or explosion | Burst timing and scale envelope |
| Impact fragments | Small spores, sparks or debris flying away | One-shot particle burst with gravity/drag |
| Cloud | Expanding, drifting smoke or spore puffs | Staggered particle births, size/color/alpha over life |
| Lingering effect | Residue that stays and slowly fades | Lifetime, fade, anchor and cleanup |

Flight particles must be independent after birth, not child balls following the
projectile. They can reuse the projectile mesh but have no targeting or damage.
Overlapping puffs need different birth times, velocities, sizes and colors to
avoid looking like one rigid object. Transparency needs a compatible shader;
changing a color's alpha on an opaque material is insufficient.

## Deferred design: simple composition

A future projectile preset can enable Trail, Flight Particles, Impact Burst,
Impact Sparks, Cloud and Lingering independently. Keep shape, motion and impact
choice independent: an arrow should be able to use an explosion impact too.
Most new projectiles should be a duplicated preset plus a different visual and
effect choices. Add custom behavior only where those choices are insufficient.

The lingering phase has two distinct anchors:

- **Ground:** fixed at the hit position, e.g. scorch mark, poison pool or spores.
- **Hit unit:** follows the actual struck unit, e.g. burning, poison or stuck arrow.

Do not attach gameplay residue to the projectile, which is destroyed on impact.
Pass the actual hit transform as context; a ground hit has no hit unit. Define
what happens if the unit dies, is disabled or returns to a pool. Keep lab preview
objects owned by a preview root even when they visually follow a unit, so Stop,
scene closing, compilation and Play Mode transitions clean up everything.

## Extraction candidates, after the look is approved

1. Particle-system creation/configuration shared by flight sparks and impact sparks.
2. Reusable envelopes/gradients for flash, growth, shrink, alpha and dissipation.
3. A common explicit effect clock (`Tick(deltaTime)`) for runtime and editor.
4. A small effect context: origin, hit position, hit unit, owner and visual settings.
5. Independent effect lifetimes and resource cleanup, then pooling for production.

An optional scripted effect asset or prefab could extend a phase without editing
the flight code. Avoid a large inheritance tree or one script per projectile.
Custom effects must support explicit preview ticking; arbitrary MonoBehaviour or
Animator logic is not automatically simulated in Edit Mode.

## Not yet implemented

Generic phase/module assets, lingering residue, hit-unit attachment, shader erosion,
debris collision, gameplay damage/status effects and production pooling. The
current explosion is an initial visual study, not a recreation of the reference.

## Iteration loop

Load Stylized Explosion study > Preview Impact > adjust sliders > Preview Impact.
For behavior changes, edit the explosion script, let Unity compile, then click
Preview Impact again. No Play Mode required. Preset changes persist; temporary
preview objects do not. Compile success does not substitute for checking the look.
