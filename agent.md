# Wizarder

Wizarder is a first-person wizard game set in an original Gothic horror world. The player should feel powerful enough to reshape the streets they walk through. Spectacular magic and a fully destructible environment are the core of the game.

## Current priority

Get a small, playable Windows build running on the target PC. Defer detailed spell design, progression, enemies and larger maps until movement, rendering and destruction work together at a measured frame rate. Use one simple test impact to exercise destruction before polishing any spells.

## Art direction

Use Bloodborne as an atmospheric reference. Create original architecture, characters, lore and locations. Aim for grounded, moderately detailed realism with strong silhouettes.

- Frame narrow streets with leaning stone facades, iron railings, pointed arches and distant spires. Let the player glimpse a landmark through the fog before reaching it.
- Contrast cold moonlight on wet cobbles with a few warm windows and lanterns. Reserve the brightest colors for magic.
- Keep the wizard's hands, the target and the result of each impact readable. Let light spill across nearby surfaces and let dust settle quickly enough to reveal the damage.
- Make destruction change the atmosphere. A collapsed roof should admit moonlight. A shattered wall should reveal the room behind it.

## Working technical choices

Start with a native, offline, single-player Windows build using Unity 6 LTS, C#, Universal Render Pipeline and DirectX 11. Record the exact editor and package versions when the project is created. Use Blender for custom models as needed.

Use Shader Graph, particles and a small number of short-lived lights for early effects. Test GPU-heavy effects on the target machine before committing to them. Keep lighting on destructible surfaces responsive to geometry changes.

The target PC has an Intel Core Ultra 7 155H, integrated Intel Arc graphics, 32 GB RAM and a 1920 × 1200 display. Start at 1280 × 800 internal resolution and upscale to the display. Aim for 45–60 FPS during normal play and at least 30 FPS during major collapses. These are provisional goals pending benchmarks.

## First playable milestone

Build a compact Gothic courtyard with a two-storey stone house, a timber floor and a visibly load-bearing wall.

1. Launch a standalone build, walk around with WASD and look around with the mouse. Provide a quick way to reset the courtyard.
2. Aim a simple test projectile at different points on the wall. Each hit should remove material where it lands and update collision so the player can walk through a sufficiently large opening.
3. Remove enough support to bring down the floor or roof. Leave the damage in place until reset.
4. Repeat the test in a standalone build on the target PC. Record resolution, graphics settings, typical FPS, slowest frames during collapse and any visible stalls. Compare CPU and GPU frame times before choosing optimizations.

## Destruction design

The long-term goal is to let players cut, breach or collapse buildings, props and terrain anywhere in the playable space. Start by proving the wall and support behavior in the courtyard.

- Prototype chunked volumetric data for local damage and a support graph for structural collapse. Keep intact geometry inexpensive. Rebuild only affected meshes and colliders.
- Keep damage operations independent of individual spells. Allow for both a localized blast and a broad planar cut. Avoid relying exclusively on predetermined break points.
- Give large detached pieces physical mass and collision. Use particles for small chips. Put settled debris to sleep and preserve openings and changes to traversal.
- Profile mesh generation, collider updates and support checks. Use Jobs and Burst where measurements justify the added complexity.

## Spell ideas for later

**Area slice** is a requested spell. A single cast sweeps a broad cutting plane through multiple objects, splitting each intersected object into two independent halves where the geometry permits. A cut through a row of pillars should let the upper sections slide or fall and bring down anything they supported. Show fresh interior surfaces along the cut. Decide range, orientation and presentation during spell development.

Other ideas include fireballs, chain lightning, frost that makes stone brittle, telekinesis, a vortex, a solar beam and a singularity. Explore combinations once the first build runs, starting with freezing a wall and shattering it or lifting fallen masonry with gravity.

## Working practices

Keep the courtyard as a repeatable performance test. When changing destruction, verify both the visible result and collision after damage and reset. Report what was tested in the editor and what was measured in a standalone build separately. Update this file as design decisions and measured limits become clear.
