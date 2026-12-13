# Wizarder resource library

The Windows player assembles the world from shared meshes, local textures and C# builders at startup. Open the [Courtyard scene](Assets/Scenes/Courtyard.unity) to play. The builders produce runtime objects. They are available for reuse in code and do not depend on a network connection.

Press **F8** to browse live models. [Archive.cs](Assets/Archive.cs) reuses the wizard and creates display instances of creatures as needed. These instances have disabled colliders and stay outside the combat registry. The player reuses each one on subsequent visits. See [the controls](README.md#character-archive).

## Find an asset

| Collection | Source | How it is used |
| --- | --- | --- |
| Human sorcerer | [Wizard.cs](Assets/Wizard.cs), [head and fabric](Assets/Resources/Library) | The camera drives `Pose` from movement, charge, pitch and elapsed time since release. The animated hand positions the visible spell. |
| Sculpted parts | [Shape.cs](Assets/Shape.cs) | Build a mesh from rings, spindles, curves, gems and ribbons. Mount one mesh per animated joint. |
| Creatures | [CreatureArt.cs](Assets/CreatureArt.cs), [Bestiary shader](Assets/Resources/Bestiary.shader) | Each species has one shared template with a capsule, material, named limbs and head. The skin is projected in local space. |
| Encounters | [Hunt.cs](Assets/Hunt.cs), [Remains.cs](Assets/Remains.cs) | Spawn, move, freeze, damage, dismember and reset. Creature hitboxes use layer 12. Debris uses the Ignore Raycast layer. |
| Quick casts | [Elements.cs](Assets/Elements.cs), [Arc shader](Assets/Resources/Arc.shader) | The book sets charge time, range, damage, color and audio key. Each shot owns its release point, impact time and visual state. |
| Heavy spells | [Cleave.cs](Assets/Cleave.cs), [Veil.cs](Assets/Veil.cs), [Pyre.cs](Assets/Pyre.cs) | The wave cuts along the aimed plane. The fire disc travels until collision or range expiry. |
| Spell recordings | [Audio](Assets/Resources/Audio), [renderer](Tools/Render-Veilcleave.cjs) | Run `node Tools/Render-Veilcleave.cjs` to rebuild the stereo clips. |
| Terrain | [Marches.cs](Assets/Marches.cs), [Downs shader](Assets/Resources/Downs.shader), [regional lighting](Assets/Resources/Marches.hlsl) | Call `Marches.Height(x,z)` for ground placement. The main road runs toward negative Z. |
| Ruins | [Basin.cs](Assets/Basin.cs), [Masonry.cs](Assets/Masonry.cs), [Structures.cs](Assets/Structures.cs) | Construct mesh sections, assign strength and link supported pieces. The Sunstone supports the three meridians. |
| Imported architecture and props | [Relics.cs](Assets/Relics.cs), [importer](Assets/Editor/RelicImporter.cs) | Place packed meshes and register destructible props or sections. The README describes the mesh format. |

## Add a creature

1. Append a species and matching definition in the same order. Set health, pace, scale, height, radius and the surface file stem. Add a build branch in `CreatureArt.Build`.
2. Use separate mounted parts for moving or detachable pieces. Match the joint names in `Hunt.Animate` and mount the head last. Reuse shared materials so per-hit tinting works.
3. Add a description and check the framing in `Archive`. Add an explicit spawn in `Hunt` for a repeatable preview. The first seven spawns double as the bestiary camera subjects. Keep the main route clear and check the capsule from each side.
4. Verify the first hit, a second cast while the first is in flight, death and reset. A preallocated ring of 88 physical remains collides with terrain and scenery. These fragments ignore the player, creatures and one another. The last 24 stains persist until reset. Creatures stop animating beyond 62 m and deactivate beyond 103 m.

## Source materials

The packed human head and fitted accessories are included. To rebuild, place the MakeHuman base OBJ as `MH.obj` and `caucasian-male-young.target` in `Logs/Scans`. Extract the OBJ and MHClO pairs for short03, eyebrow002 and high-poly eyes from [MakeHuman system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) to that same folder. Include short03_diffuse.png, eyebrow002.png, brown_eye.png and young_lightskinned_male_diffuse.png. Run `node Tools/Pack-Head.cjs` to fit the pieces to the adult male morph and rebuild the packed meshes with UV seams intact. The same directory in [Resources](Assets/Resources/Library) holds seven surface maps shared across clothing, hides, rock and the basin floor.

Keep credits alongside the build. See [head and surface provenance](Assets/StreamingAssets/LibraryCredits.txt), [landscape sources](Assets/StreamingAssets/LandscapeCredits.txt), [audio licenses](Assets/StreamingAssets/AudioCredits.txt) and the [courtyard model table](README.md#courtyard-models).

## Review a build

Use `-batchmode -artCheck` for close portraits, the third-person view and all seven creatures in the field and archive. Run the Windows player with `-batchmode -veilTest`. Check the exit code and inspect the PNGs in `Logs`, particularly Human, Shoulder, Hart, Weaver, Drake, Colossus, Tusk, Scourge, Mourner, Rupture, Rime, Storm, Shale, Observatory, Fossils, CourtSorcerer and the Study captures. Rupture and some impact captures contain gore. Run `-batchmode -veilBench` separately to compare render scales without screenshot encoding.
