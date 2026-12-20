# Wizarder

Wizarder is a wizard game with a third-person shoulder camera set in an original Gothic horror world. The player should feel powerful enough to reshape the streets they walk through. Spectacular magic and a fully destructible environment are the core of the game.

## Current priority

The campaign starts at level one with Springbolt. Use the four schools, the growing cost of spell power and speed, and XP banked until meditation. X seats the wizard, grants earned levels and respawns ordinary enemies. Only a seated wizard spends points. Keep **F9** fully unlocked and **F12** separate from campaign saves. The local portrait and short swept hair supersede the earlier long-hair concept in [The night watch](NightWatch.md). Keep the private portrait pack local.

Keep the Windows courtyard as a resettable proving ground. Test changes to a province with its own player check and the routes at its borders. Keep architecture, signposts, trees and props breakable, including anything added for wayfinding. Show their failure in the scene, collisions and floor plans. Maintain a way out of each dungeon after a major bridge loss.

## Windows field checks • 20 December 2026

The opening run used eight kills to cross the first threshold with Springbolt. Meditation at Western Graves granted level 2, restored the patrols and let the wizard buy Ember Lance. The Keeper took one point of damage from a level 1 shot. A separate trained level 38 wizard defeated it in 13.2 seconds with 44 casts, 43 reactions and three dodges. The pilot uses synthetic inputs and knows the attack timings.

The Direct3D 11 window on Intel Arc reported 1680 × 1050 at full render scale with the HUD and a 60 FPS cap. These short samples exclude menus and loading. Read the Late entries in each log alongside the cast and collection counts.

| Scene | Measured frames | Average FPS | 95th percentile | Slowest | Over 33.34 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Opening road | 2,468 | 59.4 | 18.81 ms | 45.94 ms | 1 |
| Keeper | 789 | 59.8 | 17.44 ms | 36.52 ms | 1 |

The slowest opening frame coincided with a garbage collection and included a 34.92 ms impact. The outlier in the Keeper fight included a 20.72 ms camera submission. On this Mono player the per-thread allocation counter read zero even during calibration. Managed figures report positive changes in used heap size. The nested measurements overlap and should be read separately. Check several runs before drawing conclusions about a stall.

Use `-regionBench` for separate 1920 × 1200 offscreen samples. Use the individual dungeon checks with `-linkCheck` for the connecting roads. The road check and the level 38 duel are independent. Test the yard after adding new scenery, including a sealed or broken example where appropriate. Check both the registry and the miniature's actual geometry with `-breakAudit`.

## What the playtests taught us

- Aim for mature, grounded fantasy. The strongest change came from believable silhouettes, scale, weathering and material response. Use detailed models, worn iron, stone reliefs, convincing trees and imperfect surfaces. Check lamps and fencing up close. Keep a common physical language across oppressive Gothic streets and brighter, more colorful countryside.
- Make power take time. Give a cast anticipation, a decisive release, readable travel, contact and a settling tail. Reality Fracture requires a 0.65-second hold. Early release cancels, full charge can be held indefinitely, and release commits the aim. Make readiness visible in the world.
- Let magic affect the entire view. The favorite effect was a dark tear with a thin silver edge. During charge, bend the scene most near the arc, easing out toward the corners. Lift grit, disturb light and fog, and keep the crosshair stable. Avoid flat neon projectiles, thick glowing outlines and uniform screen shake.
- Make the sound carry weight. Layer recorded low-frequency rumble, a sharp transient, material breakup and a long natural decay. Give each spell its own sound. Avoid high-pitched synthetic chirps. Crossfade loops and leave headroom when sounds overlap.
- Keep visual and physical timing together. The fracture travels 30 m through a 3.8 m corridor. Damage starts at contact. Brief suspension, recoil and slow motion let players read the separation before gravity and debris take over. Leave visible damage until reset.
- Prefer one memorable, tested identity per spell. Retire rejected variants and their controls. Judge effects in motion, in stills and against both dark and bright backgrounds. Check long holds, cancellation, recasts, misses, collision and reset. Use one simple test impact to exercise destruction before polishing any spells.

## Art direction

Use Bloodborne as an atmospheric reference. Create original architecture, characters, lore and locations. Aim for grounded, moderately detailed realism with strong silhouettes.

- Frame narrow streets with leaning stone facades, iron railings, pointed arches and distant spires. Let the player glimpse a landmark through the fog before reaching it.
- Contrast cold moonlight on wet cobbles with a few warm windows and lanterns. Reserve the brightest colors for magic.
- Keep the wizard's hands, the target and the result of each impact readable. Let light spill across nearby surfaces and let dust settle quickly enough to reveal the damage.
- Make destruction change the atmosphere. A collapsed roof should admit moonlight. A shattered wall should reveal the room behind it.

## Working technical choices

Start with a native, offline, single-player Windows build using Unity 6 LTS, C#, Universal Render Pipeline and DirectX 11. Record the exact editor and package versions when the project is created. Use Blender for custom models as needed.

Use Shader Graph, particles and a small number of short-lived lights for early effects. Test GPU-heavy effects on the target machine before committing to them. Keep lighting on destructible surfaces responsive to geometry changes.

The target PC has an Intel Core Ultra 7 155H, integrated Intel Arc graphics, 32 GB RAM and a 1920 × 1200 display. Start at native resolution with SMAA. F2 and F1 reduce internal resolution to about 1600 × 1000 and 1280 × 800. Aim for 45–60 FPS during normal play and at least 30 FPS during major collapses.

Before the character and creature art pass, two standalone Windows runs of `-batchmode -veilBench` with 73 creatures placed across the world gave the following mean FPS. The seven-death scene places one of each species in front of the camera and fills the 88-piece debris pool. Its time is included in the full run.

| Render scale | All scenes, run 1 / run 2 | Seven deaths, run 1 / run 2 |
| --- | --- | --- |
| 100% | 57.6 / 99.0 | 59.7 / 94.8 |
| 83% | 73.7 / 105.3 | 68.4 / 111.0 |
| 67% | 90.3 / 109.9 | 76.5 / 109.6 |

With the textured adult head, new creature meshes, terrain-aware movement and screen-space occlusion on characters and landscape, the 14 December 2026 standalone run averaged 95.2 FPS at native, 118.3 FPS at 83% and 145.6 FPS at 67%. The seven-death scene averaged 92.8, 110.8 and 129.9 FPS respectively.

Treat these as short offscreen measurements. Window presentation, long sessions and minimum frame rates still need separate testing. Run-to-run variance was substantial. Keep the GPU synchronization every three frames and at each scene boundary. A single readback at the end charged earlier rendering work to the last scene.

## Structural destruction goals

Build a compact Gothic courtyard with a two-storey stone house, a timber floor and a visibly load-bearing wall.

1. Launch a standalone build, walk around with WASD and look around with the mouse. Provide a quick way to reset the courtyard.
2. Aim a simple test projectile at different points on the wall. Each hit should remove material where it lands and update collision so the player can walk through a sufficiently large opening.
3. Remove enough support to bring down the floor or roof. Leave the damage in place until reset.
4. Repeat the test in a standalone build on the target PC. Record resolution, graphics settings, typical FPS, slowest frames during collapse and any visible stalls. Compare CPU and GPU frame times before choosing optimizations.

## Destruction design

The long-term goal is to let players cut, breach or collapse buildings, props and terrain anywhere in the playable space. Keep structural destruction as a separate milestone. Courtyard paving and many props can break. Buildings now have individual damageable sections, local mesh removal and assigned supports. Test repeated hits, dependent collapse, fresh collision and reset. Ground hits now deform the near terrain and update its collision. Probe the height at both sides of a tile edge and check the scarring, planting and water depth after a strike.

- Prototype chunked volumetric data for local damage and a support graph for structural collapse. Keep intact geometry inexpensive. Rebuild only affected meshes and colliders.
- Keep damage operations independent of individual spells. Allow for both a localized blast and a broad planar cut. Avoid relying exclusively on predetermined break points.
- Give large detached pieces physical mass and collision. Use particles for small chips. Put settled debris to sleep and preserve openings and changes to traversal.
- Profile mesh generation, collider updates and support checks. Use Jobs and Burst where measurements justify the added complexity.

## Spell direction

**Reality Fracture** uses cuts aligned with the full 3D aim direction, brief suspension and delayed separation. Preserve its full-screen charge lens and the link between wave travel and damage. Test previously separated fragments and rows of supported props.

**Cinder Halo** uses the same full-charge input. Keep the forming disc below the aiming point. Tilt the vortex toward the caster at 47° while charging. Turn it edge-first during the stationary merge. During flight the velocity must stay in the plane of the disc, with a continuous left roll of 9° per metre around the travel axis and a thin volumetric rim. Preserve the deep ember reds around the hotter filaments. Draw the surrounding 1.5 m ring of volumetric fire into the held disc over 0.25 s. Lock the disc center to the collision path from the held position to the target chosen on release. Check the shoulder camera while turning after launch. On impact, carry debris forward and deflect the expanding fire and embers along the hit surface. Let the smoke rise as the flames die. Check direct and grazing impacts in the Windows player. Protect color and texture in the brightest areas and keep the impact audio distinct from the launch.

**The Marches** extend south through the open gate behind spawn. The west has fog, graves and bare trees. The brighter eastern valley has grass, amber canopies and a raised aqueduct. Farther south, the sandstone observatory and fossil galleries sit beneath an eclipse. Check new art in the graveyard, valley and basin. All standing trees respond to cuts, blasts and direct elemental hits. Check that the foliage stays with the falling trunk and reset restores the original collision. Keep the open route clear and test it with the actual character controller.

**Quick elements** trade damage for a shorter commitment. Rime Swarm spreads up to 2.08 m across, slows a moving target and leaves a drifting trail for 3.2 s. Forked Sky jumps between nearby creatures. Keep a distinct sound, silhouette, damage window and reason to use each one. Test cancellation, quick recasts and mixed casts.

## Resource library

See [The silent choir](Bestiary.md) for the design of each creature and its movement. The human court sorcerer wears a tailored black and ivory coat with embroidered teal tails, a high collar, a gold diadem, dark trousers and a full-length twisted heartwood staff. Preserve the legible shoulder silhouette, swept dark hair, shaped beard and human proportions. Review front, rear and casting poses. Keep each bestiary silhouette distinct even at a distance. Check moving creatures against uneven ground, hit reactions and the direction of ejected remains.

Use the `-batchmode -artCheck` player option to review the face at portrait distance, the shoulder view, and the seven species in both archive and landscape lighting. Check that eyes remain legible under the fringe, collar geometry stays closed, and antler branches, claws and wing membranes join the moving parts.

Open the archive with F8. Rotate each study and check the full silhouette, joint attachments and surface response. Test opening and closing it after a kill. Preserve world damage and camera framing when returning to play.

Use the [library guide](LIBRARY.md) to locate editable models, materials, sounds and test captures. Share mesh and material instances. Keep active simulation and debris bounded. Track sources and redistribution rights for each imported asset in the credits that ship with the player.

## Camera and casting

Use third person only. Keep the orbit independent of the wizard's facing and travel. Sample the camera heading when the movement keys change. Let the wizard turn toward a cast without steering a held run. Test that fire and fracture aim from the caster to the camera reticle, respect nearby cover and allow immediate recharging after release. A flying spell must retain its own trajectory, timing and effects while another spell charges. Keep character designs, equipment and animation original.

## Wizard movement

Preserve the current movement speeds and the reticle position. Advance the gait from the controller displacement once per move. Keep the feet grounded during the support phase and let the knees lift the front of the coat. The free hand, staff and hair should follow through without moving the shoulder camera. Run the Windows player with `-batchmode -motionCheck` and inspect [the stride loops](Tools/Movement.html) when tuning the animation.

## Physical destruction

Keep world units in metres and kilograms. The monument uses its exact clipped volume. For hollow props and buildings estimate the occupied fraction of the model's envelope. Preserve the parent mass on recuts and carry point velocity into both pieces. Give newly fractured pieces one contact impulse. The secondary pulse only moves surviving loose bodies. Keep canopy collision separate from trunk weight. Reuse collision meshes for identical intact props. Capture freestanding props after placement, let them sleep until contact, and restore their pose and lighting on reset.

Tower modules share pre-cut courses. Keep tower collisions tied to contact speed and mass, and stage secondary damage outside the solver. The tower pool holds 144 blocks. Prepare the bodies and impact audio at startup. As each course breaks away, subtract the released mass and retain the velocity at the new centre of mass. In the paired tower check, only the western tower receives direct spell damage. Verify that it physically strikes the eastern tower and breaks into smaller pieces. Time the individual hits independently of rendering. Measure the whole simulation step as well. The interval when the first tower clips its buttress was the main source of stalls. Preserve simple box contacts for loose buttress pieces and keep the detailed meshes for rendering and spell targeting. In two idle-priority Windows checks on two logical processors, the paired collapse released 132 blocks and its 95th-percentile step cost fell from 17.85 ms to 1.09 ms and 0.81 ms. These numbers exclude rendering.

Use the Windows player with `-batchmode -physicsCheck` for fixed-step drop, friction, recut, tree, paving, support loss and reset checks. Review the contact and rest captures under `Logs` and run `-spellCheck` for the live cast and impact timing.

When changing reset behavior, run `-batchmode -resetCheck`. In play, R cancels casts and retires debris with the walker disabled. The next Update restores the saved court and resumes simulation. Keep cached, intact paving and monument geometry separate from disposable fragments. The synchronous startup and fixed-step helpers bypass the frame boundary, so the physics check alone does not cover the interactive path.

## Combat and flight checks

Use the F9 free-casting toggle when isolating movement or a spell. In combat, keep telegraphs, committed directions, sweeps and damage synchronized. The Archive uses unscaled time while world simulation pauses. Preserve the 73-creature budget, the full-detail Archive and the shared far meshes. Check Bell Drake wrist lag, folding membranes, bank and recovery in motion. The five-second shrine blessing and both gate unlock paths must reset with the towers.

Run `-batchmode -flightCheck` for a fixed-step flight path and wing captures. Run `-batchmode -combatCheck` for damage, cover, dodge and shrine checks. The wider `-veilTest -lowImpact` now exercises four rapid Fractures and mixed cast cancellation. Most older player checks are in Assets/CourtChecks.cs. Test a live dodge during a windup separately from the fixture.

## Working practices

The user wants each completed change committed and pushed to the configured remote. Check the branch and working tree before staging.

Keep the courtyard as a repeatable performance test. When changing destruction, verify both the visible result and collision after damage and reset. Report what was tested in the editor and what was measured in a standalone build separately. Update this file as design decisions and measured limits become clear.

## Creature silhouette and performance checks

The December 14, 2026 anatomy pass uses the same 73-creature population and the same joint renderer counts. Retain the two shared detail levels and the separate full-detail Archive. `-batchmode -artCheck` now saves native close-ups as well as normal Archive and outdoor views. Look for a visible connection at the edge of each face cast, antler root, digit, hoof and wing membrane. Check short-range material transitions separately from long-range silhouettes.

Standalone Windows, Direct3D 11, Intel Arc, 1920 × 1200 offscreen. One run per row. The baseline was commit `3244905`. Timings include the five original scenes, with the last scene also listed separately.

| Player | Native FPS | 83% FPS | 67% FPS | Seven deaths at native FPS |
| --- | ---: | ---: | ---: | ---: |
| Before | 81.5 | 97.8 | 117.4 | 69.3 |
| After | 79.4 | 99.2 | 117.0 | 69.4 |

The separate `-batchmode -packBench` places all seven living species near the camera in the Marches. It checks that each is active, in view and using full detail. Each rig poses at a fixed location with a scripted stride. It measured 65.3 FPS, with a 95th percentile of 16.78 ms per frame across 80 three-frame groups. These figures exclude window presentation. The lineup measures animation and rendering without pursuit or attack decisions. Check the live hunt separately. A run writes `Logs/HuntLineup.png` after timing.

## The night watch sandbox • 14 December 2026

The [brief](NightWatch.md) separates requested direction from progression proposals. Keep F4's ridge free of obstructions along the southwest sightline. A second F4 on the ridge leads to the Witness. The west and south road should read under cold starlight while the aqueduct valley stays bright. The star chart is fixed at 18 hours local sidereal time at La Palma's latitude. Test the separate eclipse at F7. Verify the three settings after edits to the shared lighting include.

Use `-nightCheck` for the sky, five pickups, journal, six spells at different stats and the gaze. Run `-beastCheck` for creature motion and the Scourge hit area. The latest straight three-metre trials measured at most 0.4 mm of movement between two consecutive supporting ankle positions. The maximum separation across 2,545 mouth vertices from the current sting transform was 0.1 mm. These are limited, flat-track tests.

One offscreen 1920 × 1200 D3D11 run on Intel Arc with the portrait active, the new sky and all 73 creatures gave these results. The later change to the lifetime of shared Archive meshes is outside this measurement.

| Render scale | Five scenes | Seven deaths |
| --- | ---: | ---: |
| Native | 84.1 FPS | 71.6 FPS |
| 83% | 100.4 FPS | 78.9 FPS |
| 67% | 117.5 FPS | 83.4 FPS |

The full-detail seven-creature lineup averaged 68.8 FPS. Its 95th percentile was 16.11 ms per frame over three-frame groups. No sustained frame-rate claim follows from these short runs. The [local capture viewer](Tools/NightWatch.html) reads the repeatable checks without putting personal images in Git.
