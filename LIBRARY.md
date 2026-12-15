# Wizarder resource library

The Windows player assembles the world from shared meshes, local textures and C# builders at startup. Open the [Courtyard scene](Assets/Scenes/Courtyard.unity) to play. The builders produce runtime objects. They are available for reuse in code and do not depend on a network connection.

Press **F8** to browse live models. [Archive.cs](Assets/Archive.cs) reuses the wizard and creates display instances of creatures as needed. These instances have disabled colliders and stay outside the combat registry. The player reuses each one on subsequent visits. In the field, creatures share a second set of lighter meshes beyond 22 m and return to full detail inside 18 m. The close portrait uses the full hair mesh. The older short hair exports live under Tools/HeadSources. See [the controls](README.md#character-archive).

## Find an asset

| Collection | Source | How it is used |
| --- | --- | --- |
| Human sorcerer | [Wizard.cs](Assets/Wizard.cs), [locomotion](Assets/WizardMotion.cs), [regalia](Assets/Regalia.cs), [locks and staff](Assets/WizardArt.cs), [hair shader](Assets/Resources/Raven.shader), [head and fabric](Assets/Resources/Library) | Call `Advance` once after moving the controller. `Pose` combines the stride, charge, pitch and time since release. The animated hand positions the visible spell. |
| Sculpted parts | [Shape.cs](Assets/Shape.cs) | Build smooth surfaces from cross sections and parametric grids. Use `Seam` for piping or veins and `Curve` for tapered organic forms. Mount one mesh per animated joint. |
| Creatures | [CreatureArt.cs](Assets/CreatureArt.cs), [Anatomy.cs](Assets/Anatomy.cs), [Revenants.cs](Assets/Revenants.cs), [corrupted anatomy](Assets/Nightmare.cs), [Bestiary shader](Assets/Resources/Bestiary.shader) | Each species has one shared template with a capsule, material, named limbs and head. The skin is projected in local space. |
| Solitary creatures | [Sluice Maw](Assets/SluiceMaw.cs), [Salt Augur](Assets/SaltAugur.cs), [Witness](Assets/Watchman.cs), [gaze](Assets/Observer.cs), [corneas](Assets/Resources/Cornea.shader) | Each has bespoke surfaces and joint layouts. [BeastMotion](Assets/BeastMotion.cs) uses the same advancing tongue and tide as the combat checks. The gaze target follows the eye mass. |
| Encounters | [Hunt.cs](Assets/Hunt.cs), [Remains.cs](Assets/Remains.cs) | Spawn, move, freeze, damage, dismember and reset. Creature hitboxes use layer 12. Debris uses the Ignore Raycast layer. |
| Flight | [DrakeFlight.cs](Assets/DrakeFlight.cs) | Each wing has shoulder, elbow, wrist and finger weights. The body banks with speed and turn rate. Flapping, gliding, tuck and recovery respond to the flight state. |
| Combat | [Combat.cs](Assets/Combat.cs), [impact contacts](Assets/MobContact.cs), [western shrine](Assets/GraveBell.cs) | The warning and attack phases share a committed direction. A creature owns all its hit volumes. Damage from physics is resolved outside contact callbacks. |
| Positional sound | [WorldAudio.cs](Assets/WorldAudio.cs), [cue generator](Tools/Score.cjs) | Twelve reusable voices for footsteps, taps, wings, warnings, impacts and the shrine. |
| Quick casts | [Elements.cs](Assets/Elements.cs), [ElementArt.cs](Assets/ElementArt.cs), [SpellMesh.cs](Assets/SpellMesh.cs), [Arc shader](Assets/Resources/Arc.shader), [Rime shader](Assets/Resources/Rime.shader) | The book sets charge time, range, damage, color and audio key. Each shot owns its release point, impact time and visual state. |
| Heavy spells | [Cleave.cs](Assets/Cleave.cs), [Veil.cs](Assets/Veil.cs), [Pyre.cs](Assets/Pyre.cs), [fire circle](Assets/Resources/FireCircle.shader), [impact](Assets/Resources/Pyre.shader), [shared volume code](Assets/Resources/Cinder.hlsl) | The wave cuts along the aimed plane. Cinder Halo shares a 3D noise field across the ring, disc and impact plume. The disc travels in a straight line until collision or range expiry. |
| Spell recordings | [Audio](Assets/Resources/Audio), [renderer](Tools/Render-Veilcleave.cjs) | Run `node Tools/Render-Veilcleave.cjs` to rebuild the stereo clips. |
| Terrain | [Marches.cs](Assets/Marches.cs), [Downs shader](Assets/Resources/Downs.shader), [regional lighting](Assets/Resources/Marches.hlsl) | Call `Marches.Height(x,z)` for ground placement. The main road runs toward negative Z. |
| Ruins | [Basin.cs](Assets/Basin.cs), [Masonry.cs](Assets/Masonry.cs), [Structures.cs](Assets/Structures.cs) | Construct mesh sections, assign strength and link supported pieces. The Sunstone supports the three meridians. |
| Imported architecture and props | [Relics.cs](Assets/Relics.cs), [importer](Assets/Editor/RelicImporter.cs) | Place packed meshes and register destructible props or sections. The README describes the mesh format. |

## Add a creature

1. Append a species and matching definition in the same order. Set health, pace, scale, height, radius and the surface file stem. Add a build branch in `CreatureArt.Build`.
2. Use separate mounted parts for moving or detachable pieces. Match the joint names in `Hunt.Animate`. Store shoulders and leg roots at the point around which each joint rotates. Reuse shared materials so per-hit tinting works.
3. Add a description and check the framing in `Archive`. Add an explicit spawn in `Hunt` in catalog order. The first ten spawns double as the bestiary camera subjects. Keep the main route clear and check the capsule from each side.
4. Verify the first hit, a second cast while the first is in flight, death and reset. A preallocated ring of 88 physical remains collides with terrain and scenery. These fragments ignore the player, creatures and one another. The last 24 stains persist until reset. Creatures stop animating beyond 62 m and deactivate beyond 103 m.

## Source materials

The packed human head and fitted accessories are included. To rebuild, place the MakeHuman base OBJ as `MH.obj` and `caucasian-male-young.target` in `Logs/Scans`. Extract the OBJ and MHClO pairs for short03, eyebrow002 and high-poly eyes from [MakeHuman system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) to that same folder. Include short03_diffuse.png, eyebrow002.png, brown_eye.png and young_lightskinned_male_diffuse.png. Run `node Tools/Pack-Head.cjs` to fit the pieces to the adult male morph and rebuild the packed meshes with UV seams intact. The [library folder](Assets/Resources/Library) contains the seven color maps shared across clothing, hides, rock and the basin floor. Four additional 1K maps supply surface normals and packed occlusion, roughness and metallic data for the [jacquard fabric](https://polyhaven.com/a/quatrefoil_jacquard_fabric) and [brown leather](https://polyhaven.com/a/brown_leather). Keep the `_nor_gl_1k` and `_arm_1k` suffixes so [the texture importer](Assets/Editor/StoneworkImport.cs) reads the data in linear space.

The [portrait shader](Assets/Resources/Portrait.shader) uses the fitted mesh's second UV channel. The [clothing shader](Assets/Resources/Vestment.shader) projects its weave in local space and reads the material class from vertex alpha. Keep the alpha intact when shading a seam. The archive and field share each mesh.

Keep credits alongside the build. See [head and surface provenance](Assets/StreamingAssets/LibraryCredits.txt), [landscape sources](Assets/StreamingAssets/LandscapeCredits.txt), [audio licenses](Assets/StreamingAssets/AudioCredits.txt) and the [courtyard model table](README.md#courtyard-models).

## Review a build

Use `-batchmode -motionCheck` to render six 16-frame stride sheets and check leg reach, staff clearance, pivot steps, third-person orbit at rest and in motion, casting across a run, stopping against the monument and direction changes while charging. Open the [movement viewer](Tools/Movement.html) locally after the run. The PNGs stay in `Logs`.

Use `-batchmode -spellCheck` for a short 960 × 600 review of Aurel, shoulder targeting, staff clearance, fire convergence, straight, edge-first flight from the held disc, debris momentum, grazing impacts, ice trails, chain damage, tree falls and collision after reset in `Logs`. Use `-batchmode -artCheck` for close portraits, the third-person view and all ten species in the field and Archive. Run the Windows player with `-batchmode -veilTest`. Check the exit code and inspect the PNGs in `Logs`, particularly Human, Shoulder, Hart, Weaver, Drake, Colossus, Tusk, Scourge, Mourner, Maw, Augur, Witness, Rupture, Rime, Storm, Observatory, Fossils, CourtSorcerer and the Study captures. Rupture and some impact captures contain gore. Run `-batchmode -veilBench` separately to compare render scales without screenshot encoding.

## Creature surfaces

[Coat.cs](Assets/Coat.cs) builds the guard hairs and eye sockets. [Chitin.cs](Assets/Chitin.cs) builds shell plates, sensory bristles and eyes. The human impressions always use the stock MakeHuman head mesh. Each one is warped and merged into an existing moving part. Small casts and distant models weld adjacent vertices.

Run `node Tools/Husk.cjs` from the project root to regenerate `Assets/Resources/Library/Husk.tga`. Keep it in linear colour space with mipmaps and alpha. Red and green store the slopes of a periodic surface, blue stores stains and cracks, and alpha holds the fine fibre pattern. [Bestiary.shader](Assets/Resources/Bestiary.shader) samples the packed map at two scales. Vertex alpha supplies gloss or, for negative values, the amount a cord or lock can move. [Shape.ShadeFolds](Assets/Shape.cs) estimates local crowding from triangle areas on a 5 cm grid once per moving part of each shared template and darkens the vertex colours in crevices.

## Local portrait

[The fitted head](Assets/Likeness.cs) uses a private pack in `Assets/Resources/PortraitLocal/`. Without it, the wizard loads the bundled MakeHuman head and long hair. The six source JPEGs, baked meshes and texture stay outside Git. The baker streams decoded pixels directly to Node in memory. Local Windows builds include the fitted likeness when the pack is present. Review which version you are distributing before sharing a build.

Run [Bake.ps1](Tools/Portrait/Bake.ps1) from PowerShell with Node installed to regenerate the pack from the original six 1920 × 2560 references. The rig and projection are specific to these photos. They are the six JPEGs with 19-digit filenames at the root of Assets. In ascending filename order they show the frontal study, left-facing profile, right-facing profile, right-facing low angle, left-facing low angle and second front view. Keep these orientations and framing intact.

- [Sculpt](Tools/Portrait/Sculpt.cjs) defines the head sections, orbital relief, nose, lips, ears and neck. [Fit](Tools/Portrait/Fit.cjs) places them on the animated neck pivot.
- [Atlas](Tools/Portrait/Atlas.cjs) maps the plates into a single 2048 × 2048 skin and hair texture. The unseen back of the head is extrapolated. The player does not load the JPEGs.
- [Groom](Tools/Portrait/Groom.cjs) writes strand axes into the normal channel. Its second UV channel carries pigment, width, side and distance from the root. [The strand shader](Assets/Resources/Groom.shader) filters coverage against pixel size.
- The field uses 28,816 head triangles and 11,082 hair triangles. Within 1.3 m and in the Archive, the denser pair uses 107,020 and 161,728. Both pairs share the neck joint and switch without regenerating geometry.
- After rebuilding, run the Windows player with `-batchmode -portraitCheck`. It saves the field view, full figure, seven angles, a native portrait, two blink phases and a casting pose under Logs. It checks that the staff is hidden in portrait mode and restored when leaving.
