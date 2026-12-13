# Wizarder

First-person Gothic fantasy prototype for Windows. The Courtyard scene generates a moonlit courtyard and a single breakable monument at runtime. See [vision.md](vision.md) for the design and [agent.md](agent.md) for the larger destruction milestone.

## Play the Veilcleave test

Run `Builds/Windows/Wizarder.exe` or press Play in Courtyard. Move with **WASD**, look with the **mouse** and **left-click** to sweep a horizontal blade through the stone at the height of the crosshair. Aim directly at a fallen piece to cut it again. **R** restores the monument and starting view. **Esc** exits the player or releases the cursor in the editor.

Only the central stone and its fragments are cuttable. The courtyard is fixed scenery. Cuts are limited to 32 pieces and skip very thin slivers. The lower section stays anchored until reset.

After building, launch with `-batchmode -veilTest` to check splitting, recutting and reset. The test writes three camera captures to `Logs` and returns a nonzero exit code on a failed check.

## Graphics

The PC profile starts at native resolution with SMAA. **F1** selects 67% render scale, **F2** selects 83% and **F3** restores native resolution. At 1920 × 1200 these correspond to approximately 1280 × 800, 1600 × 1000 and 1920 × 1200.

Launch with `-batchmode -veilBench` to compare the three scales. The player renders a 1920 × 1200 offscreen view with camera movement and two cuts per 100-frame sample. These short rendering tests exclude window presentation and are not sustained gameplay measurements.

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
