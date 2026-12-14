# The silent choir

An affliction in the Marches grows *memories of people* inside animals, clothing and masonry. The older the host, the closer it comes to completing a human gesture. Keep this ambiguous. The player should be able to wonder whether the creature is hunting, grieving or trying to speak.

## Research behind the direction

In [Miyazaki’s interviews on Bloodborne](https://www.bloodborne-wiki.com/2017/01/interviews.html), the familiar logic of Gothic horror makes the eventual shift into cosmic horror more disturbing. In [his discussion of beauty and tragedy with PC Gamer](https://www.pcgamer.com/games/rpg/i-asked-dark-souls-director-hidetaka-miyazaki-about-his-now-legendary-undead-dragon-quote-and-he-had-a-great-response-something-beautiful-needs-something-depraved-or-tragic-to-embolden-that-beauty/), even a decaying creature should retain dignity.

Two production lessons shaped this pass. The [V&A exhibition material on the Cleric Beast](https://www.bloodborne-wiki.com/2018/12/bloodborne-exhibition-in-victoria-and.html) shows how secondary movement carries the silhouette through an animation. The [Winter Lantern’s singing and torn clothing](https://bloodborne.fandom.com/wiki/Winter_Lantern) give an impossible anatomy a recognizably human behavior. In Wizarder, the shared motifs are closed eyes, devotional metalwork and a struggle between the host’s gait and the passenger’s stillness.

## Read the silhouette first

| Host | From across the field | Up close |
| --- | --- | --- |
| Palehart | A stag trails a veil from its antlers | The crown of its skull has begun to feed. Its head snaps sideways while the body keeps walking. |
| Crypt weaver | A sleeper rides above a spider | A ring of shell has grown around the tear tracks. The small feeding mouth is on the actual animal below. |
| Bell drake | A pair of fans opens inside the wings | Branchial arches and long filaments flank the suspended throat bell. |
| Cairn keeper | A walking shrine carries a row of faces | The reliquary is split down the middle around a single narrow pupil. |
| Briar tusk | A thicket grows through a charging boar | The halves of the snout have drawn apart around a second set of teeth. |
| Iron scourge | A segmented spine carries an open flower | The flower is a mouth. The sting curls beneath it. |
| Veiled mourner | A broken sun rises over a bowed figure | The outer hands reach down while an inner pair prays. Only the middle face has its mouth open. |

Aurel wears the courtyard’s compass as a sign of his order. Its intact geometry and clear blue stones are a reminder of what the creatures’ broken crowns might once have meant.

## Review in motion

Open **F8** and rotate each study. Look under the brood sac, behind the keeper’s split mask and between the mourner’s arms. Hold the left mouse button to see the gait and the posture each creature takes as it closes in. The loose cords should lag behind their anchors. In the field check the outline against both grass and sky. Keep the eyes, jaw, claws and weight-bearing joints readable as the articulation changes.

The extra forms share their host’s moving meshes and materials. Build them once per species. Check the archive, outdoor lighting and the close approach frames (`Logs/Stalk*.png`) with `-batchmode -artCheck`, then test casts, kills and reset with `-batchmode -veilTest -lowImpact`.

## Anatomy and surface review

The [Scourge Beast model gallery](https://www.bloodborne-wiki.com/2024/08/scourge-beast-gallery.html) shows ragged clumps separating at joints, small eyes under a heavy brow and material changes along the same limb. Use those observations to judge weight and wear on the original hosts here. The game uses its own meshes, textures and rigs.

- The Palehart and Briar Tusk have separate guard hairs along the ridge, cheeks, brisket and fetlocks. The coarse locks should follow the skeleton, while the fine ends stir slightly. Look for a continuous lower jaw and recessed eyes when the Hart lowers its head.
- On the Bell Drake the folded gills sweep back into the neck. Check the throat bell from below and the wing veins across both the downstroke and the return. The wing carries its bind position in UV channel 1 so the texture stays attached.
- On the Weaver and Scourge, look at the overlaps in the shell at each joint. The uneven black eye clusters sit on the animal. The mask on the Weaver belongs to the passenger. The Scourge still has a separate interruptible mouth.
- The Weaver, Mourner and Keeper use deformed impressions of the project's adult head. Check the broken edge where the Weaver's shell meets the temples, the praying hands framed by the Mourner's mantle and the weight on the Keeper's divided stone feet.

The Archive, approaches and native close-ups are saved under `Logs/Study*.png`, `Logs/Stalk*.png` and `Logs/Detail*.png`. The Archive and close-ups use the full mesh. The outdoor check retains the level of detail selected from the wizard's position at the start of the hunt, so distant creatures can have fewer fine hairs or smaller teeth. Flight poses can differ between captures.

## Movement and contact

`BeastRig.cs` binds each moving limb once for each mesh detail level. The bones share a single renderer per limb. `BeastMotion.cs` advances the gait from displacement and turning, holds supporting feet in world space and solves knees against the local ground. The turntable uses the same joint poses with a stationary return stroke. Breathing and head movements continue through the windup.

- Watch the Palehart lower its antlers and the Briar Tusk lift its snout. Their rushes extend the stride into a bound. Look for level hooves on landing.
- Watch the Weaver tuck its legs in flight. The Scourge braces on eight feet and swings its mouth along with the vulnerable tail.
- Check the Keeper's weight transfer through each slow step and the movement of both wrists as it strikes. The Mourner's outer hands reach past the praying pair while its head tilts independently.
- In flight, check the Drake's inside wing on a bank, flare before the dive and talons unfolding below the breast.

Run the Windows player with `-batchmode -beastCheck` to measure planted ankle motion and foot clearance on a straight three-metre track and inspect the transition from windup to attack. The player saves `Logs/Walk*.png`, `Logs/Brace*.png` and `Logs/Strike*.png`. Use `-flightCheck` for the free flight path and `-combatCheck` for hit timing. In play, check sharp turns, uneven slopes and interrupted attacks separately.

## The Witness

One Mourner on the tower road carries a sighting instrument grown through its forehead. Six eyes sit in the inner arc, twelve line the outer arc, and the nineteenth stares out of the center. The pale ribs around them twitch with the head. The sighting instrument and its apertures share two meshes between the field and the last Archive study.

This variant moves at 0.82 m/s before pursuit modifiers and has 164 HP. In combat, a clear forward sightline within 16 m builds exposure over just over four seconds. At full exposure the bell sounds, Aurel loses 31 HP and the eyes close for 3.2 seconds. Duck behind stone, move out of its view or strike the central cluster to interrupt the gaze. A solid obstruction drains a full bar in under two seconds. The ordinary dirge still has a separate windup.

Use F4 twice from the courtyard to reach the encounter or F8 then A from the first Archive page to see the instrument. F9 disables both the gaze and the dirge for inspection. The Witness replaces one of the 73 field creatures.
