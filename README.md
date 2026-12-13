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
