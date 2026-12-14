# Wizarder

Third-person Gothic fantasy prototype for Windows. The Courtyard scene generates a starlit spell-testing arena at runtime. See [vision.md](vision.md) for the design and [agent.md](agent.md) for the larger destruction milestone.

Move the mouse to orbit Aurel. Holding the same **WASD** keys keeps your heading while you look around. Change the movement keys or release and press again to steer relative to the new view. Aurel turns to aim while charging, and the cast follows the reticle. His stride follows actual travel, including when he strafes or backpedals. **Left Shift** lengthens the stride and lowers the staff into a diagonal carry.

## The night watch

[Browse the Windows captures](Tools/NightWatch.html) or [play Aurel's six stride loops](Tools/Movement.html). These local viewers use the images in Logs. To populate a new checkout, run the player in batch mode with each of the following options in separate runs. Use `-nightCheck`, `-portraitCheck`, `-motionCheck`, `-beastCheck`, `-spellCheck` and `-packBench`. The earlier-fit button appears only if a corresponding earlier capture exists in Logs/FinalPortrait.

All six spells are unlocked here. The [design brief and campaign proposals](NightWatch.md) describe the intended progression. Picking up a fragment gives you a little more of the story, with no required order.

Press **E** by the two brass tokens near spawn. **Tab** opens the collection, **A / D** or **Left / Right** turns the page and **Tab / Esc** closes it. Reading pauses play and clears active spells just like the Archive. **R** in the field resets the five objects. They are local to the current run.

| Destination | What to look for |
| --- | --- |
| **F5** south gate | Face south and look up about 30 degrees to see the bright center of the Milky Way. The bell keeper's scroll is on the road. |
| **F6** graves | Search near the trail for a child's rubbing. The western sky stays dark. |
| **F4** western ridge | The wizard faces the black hole. Look for the warped star field around the bright gas. |
| **F4** again near the ridge | An empty eyecup and the Witness wait on the road to the twin towers. |
| **F7** sun court | Look a little left of the observatory for the eclipsed sun. A letter lies beside the approach. |

The sky uses a [NASA star chart](Assets/StreamingAssets/SkyCredits.txt) at La Palma's latitude, fixed at 18 hours local sidereal time. Clouds and the accretion disk move. Exposure, the size of the black hole and eclipse, and the light on the ground are art directed. Walking between areas blends the skies. Campaign events and time of day remain open design questions.

## Surviving a hunt

Combat starts enabled. Follow the amber warning as an enemy winds up. **Space** dodges along your movement direction or steps back from a standstill. A dodge cancels your current hold. Already released spells continue. The blue bar refills in 0.94 seconds. Injuries heal gradually after eight seconds without taking a hit. **R** restores the world after defeat.

Use **F9** to switch between combat and free casting. Free casting restores Aurel's health and lets you practise without enemy attacks. **F10** reduces lightning flash intensity. **F8** pauses the world and opens the Archive.

## Explore the Marches

Turn around at spawn and walk south through the open fence. Hold **Left Shift** to run. The path opens onto 240 × 384 m of open country. Follow the cross trails west to the misty graves and paired spires or east to the amber groves and raised aqueduct. Supply caches, statues, headstones and trees provide outdoor targets. Look for shrines and extra supplies along both cross trails. The land and scattered outcrops are fixed scenery.

Keep going south into the Sunstone Basin. The twelve censers mark the road to the ruined observatory. Break its central support to bring down three bronze rings. East of the observatory, curved fossils rise above the dust. Basalt pillars mark the western ridge.

Use **F5** for the first hunting ground, **F6** for the western graves, and **F7** for the observatory. Travel cancels active spells and preserves damage. **R** returns to the courtyard and resets the world.

### The western reliquary

Press **F6** or follow the western trail toward the paired towers. The Palehart charges between the headstones. Follow the path between the spires and defeat the Cairn Keeper or bring down the west tower by striking its base. Heavy falling masonry can stagger or kill creatures. Once the grille sinks, approach the glowing basin beyond it to restore your health and gain five seconds of protection. **R** restores the gate, the shrine, the guardian and the spires.

## Camera and targeting

Move with **WASD** and aim with the mouse. The camera retracts near walls. The center reticle selects the target, and the spell travels from the wizard toward that point. Nearby cover can intercept your cast. Aurel can wear a fitted portrait with a swept crop and short full beard. The bundled fallback has long black hair and a pointed beard. His heartwood staff frames a pale stone in twisting roots. Watch the wrist turn as he gathers a spell, then snap forward on release.

## Structural damage

Reality Fracture and Cinder Halo can breach buildings. Hits remove a local volume of masonry and update the collision mesh. Gate and buttress sections take up to three hits. Aqueduct piers and lower tower floors take five. Large facades take nine. Concentrated damage can exhaust a smaller mesh earlier. An upper section falls when its assigned support fails. The courtyard foundation, railings and map limits remain fixed. When its support fails, a tower tips in the direction of the strike and can bring down a neighboring structure. Hard collisions break floors and spires into individual blocks. Up to 144 tower blocks and 38 other structural fragments stay in the world. **R** restores the structures.

[Landscape credits](Assets/StreamingAssets/LandscapeCredits.txt) lists the CC0 scans and 2K maps. The converted meshes are included. To repack them, put the corresponding Poly Haven 2K glTF, bin and diffuse files in `Logs/Scans` and run `node Tools/Pack-Meadow.cjs`.

## Spells

Use **1–6** or scroll between spells while ready. For **1–4**, hold left mouse until the release cue, aim, then let go. Releasing early cancels the hold. **5** fires on press and repeats while held. **6** fires on release at any charge. Each shot keeps its original trajectory.

While ready, use **minus / equals** to tune spell power from 50% to 200%, and **[ / ]** to tune casting speed from 50% to 160%. Both start at 100%. Values persist across courtyard resets for repeated tests and return to normal when restarting the player. The table gives base values. Damage scales once per hit, including chains. Charge time and apprentice recovery divide by cast speed.

| Key | Spell | Hold | Creature damage | Effect |
| --- | --- | --- | --- | --- |
| 1 | Reality Fracture | 0.65 s | 118 | Piercing cut, 30 m |
| 2 | Cinder Halo | 0.65 s | 38–143 | Fire blast, up to 95 m |
| 3 | Rime Swarm | 0.16 s | 26 | 64 ice fragments, 1.85 s slow |
| 4 | Forked Sky | 0.29 s | 38 + 24 per jump | Lightning arcs to two nearby targets |
| 5 | Starshot | Instant | 17 | One target up to 78 m, 0.32 s repeat |
| 6 | High Tide | Tap to 0.85 s | 14–58 | A wave expands 2.8–6.4 m from the caster, 0.46 s recovery |

Rime Swarm sends 64 fragments spiraling down a single path at 36 m/s for up to 62 m. The spiral expands to 2.08 m across against creatures. Its narrower core checks terrain and cover. A cast deals damage once, then shatters on contact. The suspended ice trail drifts and fades over 3.2 seconds. Forked Sky strikes instantly within 51 m and jumps to up to two other monsters within 8 m of the hit. Cover blocks the jumps. The flanking bolts and ground arcs deal no additional damage. Both spells can fell a tree with a direct hit and leave buildings intact.

Cinder Halo raises a 1.5 m ring of fire around the caster as a steeply tilted, spinning disc forms below the reticle. On release, the flames draw into the hovering disc over 0.25 s. It tips edge-first before launch and flies straight toward the target at 23 m/s. It rolls continuously left at 9° per metre around its line of flight, keeping the rim forward. Solid cover shields creatures from the blast. Partial exposure reduces damage. A direct hit drives debris forward. A glancing hit sends flame and embers along the surface before the smoke rises. A cast into open sky burns out after 95 m. The disc's spinning rim is visual. Use the crates just outside the gate for a close-range test.

## Play Reality Fracture

Run `Builds/Windows/Wizarder.exe` or press Play in Courtyard. The Windows player opens in borderless fullscreen at your monitor’s resolution. Use `-screen-fullscreen 0` to request a window. Move with **WASD**, look with the **mouse** and **hold the left mouse button for at least 0.65 seconds**. Releasing early cancels the charge. Once charged, the lensing stays active as long as you hold the button. Release to send a cutting plane along the aim direction. Pitch up or down to tilt the plane through your target. Aim directly at a fallen piece to cut it again. **R** restores the court and starting view. **Esc** exits the player or releases the cursor in the editor.

Reality Fracture cuts a 3.8 m wide path up to 30 m long. The front accelerates over 0.83 seconds, slicing each target as it passes. Hits layer a thunderclap with breaking stone and a 4.5-second rolling decay. Misses play a shorter rumble. Rebuild the original nine stereo WAV files from the recordings in `Tools/Audio` with `node Tools/Render-Veilcleave.cjs`. See [audio credits and licenses](Assets/StreamingAssets/AudioCredits.txt), included with the Windows player.

Render the nine original mono movement, creature and shrine cues with `node Tools/Score.cjs`.

Every standing tree can fall, including the amber trees in the eastern valley. Aim at a trunk with any spell. The crown falls with the upper trunk and **R** restores both.

Cut the monument, lamps, tree trunks, statues, reliefs, plinths, lanterns, barrels and mossy rock clusters. Sever a plinth to dislodge the statue. Aim at the ground to break paving into rubble. The foundation, perimeter fence and distant scenery are fixed. Loose rubble collides with the world. Most cut pieces use simplified convex surfaces. Very thin cuts are skipped. Cuts have a five-generation limit. At 100 additional prop fragments the game recycles distant loose debris first. If every candidate is close or still moving nearby, cuts wait until there is room. The central stone has a separate 32-piece limit.

Try walking into the barrel beneath the courtyard lantern or the pails at the first camp. Freestanding barrels, casks, coffers, lanterns, ladders, logs and pails can move before breaking. Heavy objects resist the wizard's push. A hit near an edge turns an object, and a second cut carries its motion into the new pieces. **R** puts everything back.

Run `-batchmode -resetCheck` for 19 resets with automatic physics and offscreen rendering. The test interrupts charges, casts, tower impacts and mixed debris, then checks the player, reticle, spells, floor and world after physics resumes. An interactive reset records a request, cleanup and restoration in Unity’s `Player.log` under `%USERPROFILE%\AppData\LocalLow\Wizarder\Wizarder`.

After building, run `-batchmode -physicsCheck` to compare the same impact on wood and stone, check falling and settling, cut a spinning slab, fell trees, break the paving and topple one of the paired towers into its neighbor. The check runs with fixed physics steps and saves snapshots under `Logs`. Look for `Tower pair physics + destruction` to compare the median, 95th percentile, 99th percentile and peak cost of a step across a full collapse. These timings cover simulation and structural updates. Rendering and saving the snapshots are excluded.

Use `-batchmode -spellCheck` for a short check of shoulder targeting, disc flight, ice, lightning and tree destruction. Launch with `-batchmode -veilTest` to check early cancellation, sustained charge, release, suspension, recovery, splitting, recutting, prop and paving damage, range, crossing the south gate, fire-disc hits in the courtyard and fields, shoulder targeting, overlapping shots, angled cuts, partial structural damage, support loss, moving creatures, kills, quick casts, the southern route, observatory collapse and reset. Add `-lowImpact` to `-veilTest` to cap the player at 30 FPS and render only the saved 960 × 600 snapshots. The test writes camera captures to `Logs` and returns a nonzero exit code on a failed check.

## Bestiary

Run `-batchmode -nightCheck` for sky captures, collection and reset, both starter spells, cover and the Witness. Run `-batchmode -beastCheck` for foot contacts, attacks and sting alignment.

See [The silent choir](Bestiary.md) for the design research and what to look for on each creature.

There are 73 creatures across the two regions. Follow the south road to meet the first Palehart. The Marches also contain Crypt weavers, Bell drakes, Cairn keepers, Briar tusks, Iron scourges and Veiled mourners. Each species has its own attack, audio cue and recovery. A bell warns of a diving drake. Moving across its approach line can evade it. Watch for a lowered antler rack, a gathering leap or a raised arm. Hitting the mouth above the Iron Scourge’s tail interrupts its sting. Kills eject body parts, blood and entrails. The last 24 stains remain until reset. Press **R** to revive everything and clear the debris.

Run `-batchmode -combatCheck` to test the seven attacks, dodging, damage, cover, heavy contacts and both shrine routes. Use `-batchmode -flightCheck` to sample ten simulated seconds of flight, capture the stroke sequence and check dismemberment and reset.

Use `-batchmode -artCheck` for the Archive, close-ups and outdoor views. Use `-batchmode -packBench` to render all seven living species at full detail together at 1920 × 1200. This short offscreen check animates the rigs at fixed positions, reports the average frame rate and the 95th percentile of three-frame averages, and saves `Logs/HuntLineup.png` after timing.

## Graphics

The PC profile starts at native resolution with SMAA. **F1** selects 67% render scale, **F2** selects 83% and **F3** restores native resolution. At 1920 × 1200 these correspond to approximately 1280 × 800, 1600 × 1000 and 1920 × 1200.

Launch with `-batchmode -veilBench` to compare the three scales. The player renders a 1920 × 1200 offscreen view with camera movement and four casts per sample covering shoulder targeting, fracture, fire, lightning, the courtyard, the valley and the basin. A fifth scene stresses the debris pool with seven simultaneous deaths and reports its own frame rate. The overall average includes that scene. The test synchronizes with the GPU every three rendered frames and at each scene boundary, so the final scene is timed independently. These short rendering tests exclude window presentation and are not sustained gameplay measurements.

The courtyard uses 2K diffuse, OpenGL normal and packed occlusion, roughness and metalness maps from Poly Haven, released under CC0. Source assets are [Cobblestone Pavement](https://polyhaven.com/a/cobblestone_pavement), [Medieval Blocks 02](https://polyhaven.com/a/medieval_blocks_02) and [Dark Rock](https://polyhaven.com/a/dark_rock).

### Courtyard models

The following models are available under [CC0](https://creativecommons.org/publicdomain/zero/1.0/). The game uses local copies. No account or network access is needed to load them.

| Model | Source and credit |
| --- | --- |
| Sentinel | [Gothic Statue](https://polyhaven.com/a/gothic_statue) by Benny Weimer |
| Lion | [Lion Head](https://polyhaven.com/a/lion_head) by Tina |
| Tree | [Jacaranda Tree](https://polyhaven.com/a/jacaranda_tree) by Rico Cilliers with guidance from Rob Tuytel |
| Gate | [Large Iron Gate](https://polyhaven.com/a/large_iron_gate) by Josh Dean |
| Moss | [Rock Moss Set 01](https://polyhaven.com/a/rock_moss_set_01) by Kless Gyzen |
| Barrel | [Barrel 03](https://polyhaven.com/a/barrel_03) by Serhii Khromov |
| Lantern | [Wooden Lantern 01](https://polyhaven.com/a/wooden_lantern_01) by James Ray Cock |
| Cathedral, Buttress, Tower, Belfry, Spire | Rose Window Wall, Flying Buttress, Bell Tower Base, Bell Tower Stage and Spire from [Vampire Crypt and Gothic Cathedral](https://3dassets.dev/packs/vampire-crypt-and-gothic-cathedral) by 3D Assets. The publisher identifies this modular pack as AI-generated. |

The original glTF models were converted to static meshes, with foliage removed and fine branch clusters pruned for the winter trees. The architecture uses the courtyard's own stone and glass shader. `Assets/Editor/RelicImporter.cs` imports the packed meshes under `Assets/Resources/Relics`. Each little-endian file starts with 32-bit vertex and index counts, followed by nine floats per vertex (position, normal, UV, surface ID) and 32-bit triangle indices. To adjust placement, edit `Assets/Relics.cs`.

## Character archive

Press **F8** to inspect the human sorcerer, all seven species and the Witness. Use **A** and **D** or the arrow keys to browse. Move the mouse sideways to turn the model, move it vertically to pan and scroll to zoom. **Hold LMB** for a casting pose or creature movement. **R** recenters the current model.

On Aurel’s page, press **P** for a portrait. The turntable follows his head, and the staff moves out of view. Press **P** again for the full figure. The portrait uses the same animated character as the field. See [the local portrait guide](LIBRARY.md#local-portrait) for the optional fitted head.

**F8** or **Esc** returns to the field. Opening the archive clears active spells. Creature health, kills and structural damage are preserved.

## Reusable content

See [the library guide](LIBRARY.md) for the characters, spells, environments and material sources. [Library credits](Assets/StreamingAssets/LibraryCredits.txt) ship with the game.

## Open the project

1. In Unity Hub, add the existing project folder containing `Assets`, `Packages` and `ProjectSettings`.
2. Use Unity **6000.7.0f1**. If Hub does not list the editor, locate `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe`.
3. Open `Assets/Scenes/Courtyard.unity`. Use the PC quality level and press Play to generate the courtyard.
4. For C# debugging, select Visual Studio Code under Unity's **Edit → Preferences → External Tools** and open a script. Use Microsoft's Unity extension.

## Build for Windows

Use **Wizarder → Build Windows** in Unity, or close the editor and run the following from the project root in PowerShell.

```powershell
.\Tools\Build-Windows.ps1
```

The script reads the editor version from `ProjectSettings/ProjectVersion.txt` and uses the standard Hub installation directory. It builds enabled scenes for 64-bit Windows with Direct3D 11. Find the player at `Builds/Windows/Wizarder.exe` and the batch log at `Logs/WindowsBuild.log`.

Keep Unity's `.meta` files and `Packages/packages-lock.json` in Git. The generated Library, build output and local editor settings are ignored.
