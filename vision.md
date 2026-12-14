# Wizarder

*A third-person wizard game where every spell can change the shape of the city.*

You stand in a moonlit courtyard, looking up at a stone house. A fireball tears through the ground floor. For a moment the upstairs windows hang in the air. Then the timber gives way, the roof pitches forward and a wave of dust rolls across the cobbles. When it clears, you can walk through the house. You raise a hand and the fallen stones rise with it.

That's the experience to build toward. This document collects design ideas and technical proposals. [agent.md](agent.md) describes the current milestone and how to test it. **Get the game running on the target PC before developing the spell roster.**

## A city built for magic

Take atmospheric inspiration from Bloodborne and give the city its own architecture, history and inhabitants. Aim for grounded realism at moderate detail. A distant spire glimpsed between leaning houses should draw the player down a narrow street. Around the corner, the street opens onto a courtyard with enough room to bring that spire down.

Use weathered masonry, wet cobbles, iron railings and pointed arches. Behind the stone facades, timber floors and individually breakable furniture give rooms a different character. Cold moonlight filters through fog and ruined roofs. Lanterns, windows and drifting embers provide small pockets of warmth.

Keep the palette muted so a spell can briefly dominate the scene. Light from the player's hands should travel across nearby surfaces. A flash can throw long shadows down an alley. Once the dust settles, a new shaft of moonlight through a broken roof should reveal what changed.

## What casting should feel like

The player sees the spell take shape in their hands and feels its weight through sound, animation, subtle camera movement and the world's reaction. Give charging, release and impact distinct rhythms.

Imagine charging **Gravity**. Your fingers spread. Purple light gathers between your palms. A pebble rattles against a paving stone, then floats upward. Dust spirals inward and the air bends around your hands. At release, a section of the building tears free. The low hum cuts out. Individual stones clatter back to earth.

Keep the target visible through the spectacle. The player needs to read where the spell will land, what broke and where they can go next.

## Spell ideas

| Spell | What the player sees | What changes in the world |
| --- | --- | --- |
| Fireball / Inferno | A charged ball of swirling flame, sparks and heat distortion | Blasts an opening, scorches stone and ignites timber |
| Lightning | Branching arcs and a brief, intense flash | Chains through conductive surfaces and electrifies water |
| Frost | Ice crystals spread under a veil of freezing mist | Makes materials brittle and forms temporary crossings |
| Gravity / Telekinesis | Distorted air and debris orbiting the hands | Pulls masonry loose, lifts rubble and redirects projectiles |
| Vortex | Dust and fragments trace a tightening spiral | Tears at weakened structures and carries loose objects |
| Solar Beam | A narrow, intensely bright beam | Carves a continuous path through walls as the player aims |
| Singularity | A dark sphere edged by luminous rings | Draws in nearby objects and sections of buildings before bursting |
| Area Slice | A broad, fleeting line sweeps across the scene | Cuts through many objects in one cast, leaving separate pieces with exposed interiors |

**Area Slice** should let the player bisect a whole row of pillars at once. The upper halves might stay balanced for a beat, slide sideways or topple under the weight of the gallery above. The chosen cutting plane and the remaining supports determine the outcome. Explore range, orientation and aiming once the game runs.

### Combinations worth trying

- Freeze a tower, then shatter it with a shockwave.
- Ignite a vortex and send it through a timber building.
- Lift fallen masonry and launch it as a barrage.
- Flood a courtyard, then cast lightning into the water.
- Create an ice bridge across a crater you just made.
- Catch an incoming projectile with telekinesis and send it back.

## A fully destructible world

The long-term goal is to let players breach walls wherever they aim, break through floors, remove stairs, undermine pillars, dig craters and eventually level a village. Destruction should change routes and leave useful material behind. A missing staircase might force a new approach. A collapsed roof might become a ramp.

Try a hybrid system that combines detailed visible meshes, hidden volumetric data for local damage and a graph that tracks which pieces support one another.

1. **Resolve the hit.** Find the affected region and apply the spell's shape and material response. Stone fractures, wood splinters or burns, and metal can deform.
2. **Change the geometry.** Rebuild nearby surfaces and collision together. Support localized blasts and cuts across multiple objects. Test whether clean slices need a separate mesh-cutting technique.
3. **Check the remaining supports.** Release unsupported sections into physics. Let their weight and collisions determine how they fall.
4. **Settle the scene.** Keep large pieces physical, use particles for small chips and let resting rubble sleep. Preserve the damage and any new paths until reset.

Keep intact buildings inexpensive to draw. Update only damaged regions, simplify distant simulation and spread expensive work across CPU threads where profiling shows a benefit. Test whether settled rubble can be combined without losing the ability to lift it again.

## Technology and performance

Start with a native, offline, single-player Windows game. Unity 6 LTS with URP and C# is the working choice for balancing visual effects, custom destruction and performance on integrated graphics. Unreal Engine 5 with Chaos was the strongest alternative for built-in destruction. Godot would also need custom destruction work, and a custom Vulkan engine would add substantial engine development before the first playable build.

| Area | Starting approach |
| --- | --- |
| Rendering | DirectX 11, URP render scaling, test FSR upscaling |
| Effects | Shader Graph, particles and selective VFX Graph experiments |
| Lighting | Mixed lighting with a few short-lived spell lights and selective dynamic shadows |
| Geometry and physics | Chunked destructible meshes, procedural terrain and PhysX |
| CPU work | Unity Jobs and Burst for measured bottlenecks |
| Art and audio | Blender and Unity Audio |

Spend the graphics budget on the player's hands, spell lighting, atmosphere and impacts. Avoid relying on ray tracing, expensive real-time global illumination or extreme mesh detail. Check that lighting still makes sense after walls disappear.

The target PC has an Intel Core Ultra 7 155H, integrated Intel Arc graphics, 32 GB RAM and a 1920 × 1200 display. Start at 1280 × 800 internally and upscale. **Aim for 45–60 FPS in ordinary play and at least 30 FPS during major collapses.** These are unverified targets. Measure frame times in a standalone build, especially when a structure first breaks apart.

## Roadmap

1. **Playable foundation.** Build a compact Gothic courtyard with third-person movement, a two-storey house, a simple test projectile, a reset control and performance monitoring. Walk through a new opening and bring down a floor or roof by removing its support.
2. **Destruction sandbox.** Expand the courtyard with a stone tower, wooden house, bridge, trees and barrels. Test material reactions, persistent rubble, terrain deformation and structural collapse under repeated impacts.
3. **Spellcraft.** Add visible hands, charging and a polished fireball. Develop Area Slice and the other spells, then explore combinations, magical shields, sound and lighting.
4. **Combat and progression.** Introduce enemies, combat AI, mana, spell customization, objectives and larger environments. Build encounters that reward changing the terrain.

Keep the original courtyard as a benchmark throughout development. Return to the same house after each major change and check whether the player can still bring it down, see what happened and walk through the result smoothly.
