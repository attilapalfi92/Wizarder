# Wizarder

First-person Gothic fantasy prototype for Windows. The Courtyard scene generates a moonlit spell-testing arena at runtime. See [vision.md](vision.md) for the design and [agent.md](agent.md) for the larger destruction milestone.

## Explore the Marches

Turn around at spawn and walk south through the open fence. Hold **Left Shift** to run. The path opens onto 240 × 240 m of rolling country. Follow the cross trails west to the misty graves and paired spires or east to the amber groves and raised aqueduct. Supply caches, statues, headstones and bare trees provide outdoor targets. The land, amber trees, scattered outcrops and large architectural landmarks are fixed scenery.

[Landscape credits](Assets/StreamingAssets/LandscapeCredits.txt) lists the CC0 scans and 2K maps. The converted meshes are included. To repack them, put the corresponding Poly Haven 2K glTF, bin and diffuse files in `Logs/Scans` and run `node Tools/Pack-Meadow.cjs`.

## Spells

Use **1** for Reality Fracture and **2** for Cinder Halo, or scroll between spells while ready. Both use a full 0.65-second charge. Hold left mouse until the release cue, aim, then let go.

Cinder Halo banks and spins along the committed line of sight at 23 m/s. Its center collides with surfaces and detonates on impact, scattering nearby breakable objects. A cast into open sky burns out after 95 m. The disc's spinning rim is visual. Use the crates just outside the gate for a close-range test.

## Play Reality Fracture

Run `Builds/Windows/Wizarder.exe` or press Play in Courtyard. Move with **WASD**, look with the **mouse** and **hold the left mouse button for at least 0.65 seconds**. Releasing early cancels the charge. Once charged, the lensing stays active as long as you hold the button. Release to send a horizontal blade through the court at the height of the crosshair. Aim directly at a fallen piece to cut it again. **R** restores the court and starting view. **Esc** exits the player or releases the cursor in the editor.

Reality Fracture cuts a 3.8 m wide path up to 30 m long. The front accelerates over 0.83 seconds, slicing each target as it passes. Hits layer a thunderclap with breaking stone and a 4.5-second rolling decay. Misses play a shorter rumble. Rebuild all five stereo WAV files from the recordings in `Tools/Audio` with `node Tools/Render-Veilcleave.cjs`. See [audio credits and licenses](Assets/StreamingAssets/AudioCredits.txt), included with the Windows player.

Cut the monument, lamps, tree trunks, statues, reliefs, plinths, lanterns, barrels and mossy rock clusters. Sever a plinth to dislodge the statue. Aim at the ground to break paving into rubble. The foundation, perimeter fence and distant scenery are fixed. Loose rubble is cosmetic debris. Props use approximate collision boxes and a fragment budget. Very thin cuts are skipped. Repeated cuts beyond five generations or the 100 additional parts budget remove prop fragments. The central stone has a separate 32-piece limit.

After building, launch with `-batchmode -veilTest` to check early cancellation, sustained charge, release, suspension, recovery, splitting, recutting, prop and paving damage, range, crossing the south gate, fire-disc hits in the courtyard and fields, and reset. The test writes camera captures to `Logs` and returns a nonzero exit code on a failed check.

## Graphics

The PC profile starts at native resolution with SMAA. **F1** selects 67% render scale, **F2** selects 83% and **F3** restores native resolution. At 1920 × 1200 these correspond to approximately 1280 × 800, 1600 × 1000 and 1920 × 1200.

Launch with `-batchmode -veilBench` to compare the three scales. The player renders a 1920 × 1200 offscreen view with camera movement and three full charge and release cycles per sample covering both spells, the courtyard and the valley. These short rendering tests exclude window presentation and are not sustained gameplay measurements.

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
