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
| Sluice Maw | An eyeless amphibian spreads two orange fans | Each jaw carries a comb. The gaps admit a hooked tongue. |
| Salt Augur | A coiled shell floats above the sand | The siphon has a three-part beak, two curling feelers and twin trains of ink. |
| The Witness | A swollen head sways on two narrow legs | Nineteen eyes blink on different beats. The long nerves at the temples reach for movement. |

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

## Three solitary encounters

Each has a single patrol in the 73-creature field. Their three Archive studies follow the Veiled Mourner. From Aurel's page, tap **A** once for the Witness, twice for the Augur or three times for the Maw. Hold **LMB** to see them move and use the wheel to study the joints. **F9** disables attacks in the field.

### The Witness

The tower watch sent an armless clerk to count the eyes that each watchman had surrendered. On the road he still pauses to make his tally. Two bundles of exposed nerves drag past an open cage of ribs. He walks on the points of eight black nibs. Turn the study around to see how far the eyes spread across the back of the skull.

Press **F4 twice** from the courtyard. The Witness patrols near (8.4, −204), with 164 HP and a base pace of 0.82 m/s. A clear forward sightline within 16 m builds exposure over 4.17 seconds. At full exposure the bell sounds, Aurel loses 31 HP and the eyes close for 3.2 seconds. Strike the moving eye mass to interrupt its gaze, or step behind stone to drain a full bar in under two seconds. Close in and it sweeps both nerve bundles forward for 18 damage. Move sideways as they spread.

### Sluice Maw

Follow the eastern valley to the north side of the aqueduct, near (37, −111). Look for the orange vanes. Rows of sound pits replace the eyes. The broad rear legs fold under the flanks, then the webbed toes spread to take the weight. The upper plate lifts and the lower comb drops as it braces for a strike.

The Maw has 149 HP and a base pace of 1.23 m/s. It commits to a line during the 0.94-second warning. Step sideways before the barbed tongue reaches you. Its tip extends to about 6.25 m and deals 23 damage on the outward stroke.

### Salt Augur

Press **F7** and face the observatory. The Augur hangs above the causeway near (−1.7, −292). Follow the spiral inward from the last open chamber to the worn center. The spines grow shorter with each turn. Its feelers curl forward while the longer strands trail behind.

The Augur has 113 HP and a base pace of 1.41 m/s. As the shell rolls to one side, the animal rises and draws in its feelers. The salt tide travels out in every direction from 1.43 to 9.1 m. Stay within a metre of the center, move beyond the edge or dodge through it. Each wave can hit once for 20 damage.

### Checks

Run `-batchmode -beastCheck -lowImpact` for the ten turntable studies, ankle and release measurements, and additional views of the three solitary creatures. Look in `Logs/Preview` for `Front`, `Rear`, `Detail` and `Wild` followed by `Maw`, `Augur` or `Witness`, or open the Creatures tab in the [local viewer](Tools/NightWatch.html). The check also visits both detail ranges. Run `-combatCheck` for the committed tongue line and swept rear arc of the tide, and `-nightCheck` for sight, cover, interruption and reset.
