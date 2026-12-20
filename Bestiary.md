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
| Bone pilgrim | A skeleton with one shoulder plate and a rusted cleaver | A frayed cord winds around the wrist. The empty hand swings wide to balance the raised blade. |
| Gallows husk | A hanged prisoner shambles in a torn coat | The noose pulls the head to one side. Exposed ribs show through the folds. |
| Fen bellower | A bed of rushes walks on four webbed feet | The mottled throat swells before it spits. Cattails bend back as it exhales. |
| Ashwood walker | A forked tree carries a carved mask | Embers shine through the split chest. Fresh shoots grow from both wrists. |
| Glass jackal | A low hunting animal wears a ridge of black glass | Ember lines cross its muzzle and back. It drops onto its haunches before the pounce. |
| Rime ibex | Ice hangs from a pair of ridged horns | A bronze bell swings below the beard. The head rises to draw breath. |
| Keeper of the Lens | A winged figure hovers beneath the observatory | Two moving brass rings share a pivot with the astronomer's last eye. |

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

`BeastRig.cs` binds each moving limb once for each mesh detail level. Both levels share the same bones. Only one renderer per limb draws at a time. `BeastMotion.cs` advances the gait from displacement and turning, holds supporting feet in world space and solves knees against the local ground. The turntable uses the same joint poses with a stationary return stroke. Breathing and head movements continue through the windup.

- Watch the Palehart lower its antlers and the Briar Tusk lift its snout. Their rushes extend the stride into a bound. Look for level hooves on landing.
- Watch the Weaver tuck its legs in flight. The Scourge braces on eight feet and swings its mouth along with the vulnerable tail.
- Check the Keeper's weight transfer through each slow step and the movement of both wrists as it strikes. The Mourner's outer hands reach past the praying pair while its head tilts independently.
- In flight, check the Drake's inside wing on a bank, flare before the dive and talons unfolding below the breast.

Run the Windows player with `-batchmode -beastCheck` to measure planted ankle motion and foot clearance on a straight three-metre track and inspect the transition from windup to attack. The player saves `Logs/Walk*.png`, `Logs/Brace*.png` and `Logs/Strike*.png`. Use `-flightCheck` for the free flight path and `-combatCheck` for hit timing. In play, check sharp turns, uneven slopes and interrupted attacks separately.

## Hunting in the Marches

The roads around Orra hold 221 enemies, including ten regional guardians. Six sentries and the Postmaster guard the Rookery in Amber Vale. Another six sentries guard the Glassblower in the Lantern Kilns. Hundreds more patrol the outer provinces. Look for sentries on the upper levels of bridges and galleries. Breaking a support can drop them to the ground. The chart suggests one route through the guardians. You can take the western fen or the eastern forest first, reach the desert by either bank, then follow the mountain road or leave the trail. At the gate, a level-one Bone pilgrim has 59 HP. The Gallows husk farther down the road has 82. Step sideways when the cleaver rises or the husk draws both hands back.

From level three, watch for two kinds of equipment among the undead. A Pilgrim guard can stop part of one frontal blow before its shield breaks loose. Cast from the flank or wait until it lifts the cleaver. A wounded Lantern husk raises its lamp, drawing any exposed pilgrims and husks within 18 m. Watch for the sparks around their heads as they answer. An intact wall blocks the call. Nearby footfalls follow the supporting leg and stir the water in the fen.

| Level | Guardian | Territory | What to watch |
| ---: | --- | --- | --- |
| 5 | The Sexton | Western Graves | A broken bell arch rises over its shoulders. At range, dodge through the ring of stone after the hammer blow. Up close, leave the slam radius. |
| 8 | Sluice Maw | Amber Vale | Step outside the paired turquoise lines as the vanes draw in water. At close quarters the Maw lashes its tongue instead. |
| 12 | Mother of Reeds | Lanternglass Fen | Look above the rushes for three crimson fungi. Leave the marked patch before the spores land. At half health the next volley covers three patches. |
| 13 | The Hollow Forester | Firwood | Red leaves fill its crown. Step clear of the two warning lines. Below half health, root strikes fork into three lanes. |
| 16 | The Witness | Dark Pass | A red eye closes on the ground. Step towards the Witness or back away across its short axis. Stone breaks the sightline. |
| 21 | Salt Augur | Sun Court | Watch the shell. Up close a wave moves outwards. At a distance the arrows point inwards and the tide closes around you. Dodge across the approaching edge. |
| 25 | Glassjaw | Saffron Sea | Long obsidian fangs frame its snout. Move between the glass volleys at range and dodge the pounce at close quarters. |
| 26 | The White Crown | Saint's Meadow | The crown tips sideways before a row of icicles appears over the snow. Move across the row. At close range step out of the breath cone. |
| 32 | Old Avalanche | Crown Pass | The low horns push a broad bank of snow down the slope. Leave the channel or dodge through the front. A stamp of the hooves sends ice in every direction. |
| 38 | Keeper of the Lens | Starfall | Leave the falling star circles, dodge across the sweeping beam, then cross the expanding tide. At half health, watch for the second beam and the inward wave. |
| 5 | The Postmaster | The Rookery | The black wing mantle opens and a quill draws five ink trails on the ground. Move between them before the feathers fly. Below half health the fan spreads to seven trails. |
| 9 | The Glassblower | The Lantern Kilns | A green globe swells at the end of the pipe. Leave the centre and step between the five lines before the globe shatters. At half health, watch for seven lines and a wider pool. |
| 19 | Stag of the Ninth Ring | The Heartwood Barrow | The stag raises its antlers, then stamps. Leave the centre and stay in the quiet band before the first row of shoots. Three rings become four when wounded. |
| 23 | The Weigher | The Cistern of Measures | Step off the beam before it strikes, then stay between the falling pans. The blue pan drops first. A wounded Weigher casts a wider beam and heavier weights. |
| 32 | The Broken Cantor | The Hanging Abbey | Step out of the centre circle. The bells sound around its edge in order. Additional circles leave smaller gaps when the Cantor is wounded. |
| 34 | Lady of the Well | The Sunken Crown | The wave closes on a marked point. Move through the rotating gap in its crest, dodge across it or outrun the initial ring. Stay away from the centre. |
| 38 | The Last Harp | Dawnwatch | The strings sound one after another. Cross into a quiet lane before your own row erupts. The second pattern has two extra rows. |

The first nine guardians in Orra notice you at 20 m. An opening shot can draw a reply from up to 39 m away. Wounding one of them cuts any remaining hearth protection to one second. A well-timed stagger can interrupt an early warning. Once the mark settles, the attack keeps its timing through frost and pulls. Dodge, change course or put solid cover between you and the guardian.

Beyond the opening fields, look for a lookout beside a patrolling companion. An unhurt Fen bellower, Ashwood walker, Glass jackal or Rime ibex can answer an attack on its companion once from up to 28 m away. Watch for sparks above its head and a single patch of spores, line of thorns, glass fang or ice spike. Wound the lookout first or separate the pair with cover. A distant blast can also bring a guardian off its usual patrol. It still has to close the distance before attacking.

After a chase, enemies can retreat and mend. Up to two levels above the wizard, ordinary enemies still take full damage and full control effects. Larger gaps increase damage taken by the wizard and reduce knockback, freeze, stun and lift. A guardian can break free of a sustained pull. Defeated guardians remain dead after a rest or a return to the same save. The second sky has its own victories. Its guardians can open with their stronger patterns even at full health.

From three levels above Aurel, creatures begin aiming their ranged attacks ahead of his stride. At six levels above, a straight sprint can take him directly into the strike. Watch for a brief brightening of the warning on the ground. The aim holds from that moment, giving you time to change direction or dodge.

Press **F9** for the separate 73-creature proving ground. It has a fully unlocked spellbook, practice travel shortcuts and no incoming attacks. Press **F9** again to return to the journey. **F8** opens the Archive in either mode. It shows each species' base HP. Field health also depends on level and guardian status.

On a creature's page, press **V** to cycle through its alternate forms if available. Press **RMB** to preview its attack pose. The bar fills during the warning and drains as the creature follows through. Try it several times on Old Avalanche or the Keeper of the Lens to see the sequence. The Archive plays the same timings on a separate model while the field is paused.

On Aurel’s page, press **V** to change the spell and **RMB** to play its casting gesture. Hold **LMB** to examine a pose or press **P** to switch to the portrait.

## Three solitary encounters

Each has one patrol in each mode. Their Archive studies follow the Veiled Mourner. From Aurel's page, tap **D** eight times for the Maw, nine times for the Augur or ten times for the Witness. Hold **LMB** to see them move and use the wheel to study the joints. The figures below describe their base attributes.

### The Witness

The tower watch sent an armless clerk to count the eyes that each watchman had surrendered. On the road he still pauses to make his tally. Two bundles of exposed nerves drag past an open cage of ribs. He walks on the points of eight black nibs. Turn the study around to see how far the eyes spread across the back of the skull.

In practice, press **F4 twice** from the courtyard. The Witness patrols near (8.4, −204), with 164 base HP and a pace of 0.82 m/s. In the journey, a clear forward sightline within 16 m builds exposure over 4.17 seconds. At full exposure the bell sounds, Aurel loses 31 HP and the eyes close for 3.2 seconds. Strike the moving eye mass to interrupt its gaze, or step behind stone to drain a full bar in under two seconds. Close in and it sweeps both nerve bundles forward for 18 base damage. Move sideways as they spread.

### Sluice Maw

Follow the eastern valley to the north side of the aqueduct, near (37, −111). Look for the orange vanes. Rows of sound pits replace the eyes. The broad rear legs fold under the flanks, then the webbed toes spread to take the weight. The upper plate lifts and the lower comb drops as it braces for a strike.

The Maw has 149 base HP and a pace of 1.23 m/s. It commits to a line during the 0.94-second warning. Step sideways before the barbed tongue reaches you. Its tip extends to about 6.25 m and deals 23 base damage on the outward stroke.

### Salt Augur

In practice, press **F7** and face the observatory. The Augur hangs above the causeway near (−1.7, −292). Follow the spiral inward from the last open chamber to the worn center. The spines grow shorter with each turn. Its feelers curl forward while the longer strands trail behind.

The Augur has 113 base HP and a pace of 1.41 m/s. As the shell rolls to one side, the animal rises and draws in its feelers. The salt tide travels out in every direction from 1.43 to 9.1 m. Stay within a metre of the center, move beyond the edge or dodge through it. Each wave can hit once for 20 base damage.

### Checks

Run `-batchmode -beastCheck` for 17 turntable studies, ankle and release measurements, and visits to both detail ranges. Look in `Logs` for `Front`, `Rear`, `Detail` and `Wild` followed by the species ID, or open the Creatures tab in the [local viewer](Tools/NightWatch.html). Use `-lowImpact` for smaller images under `Logs/Preview`. Run `-combatCheck` for the committed tongue line and swept rear arc of the tide, and `-nightCheck` for sight, cover, interruption and reset.

Use **F12**, then **Creatures**, to visit a living specimen. Turn attacks on or off with **F11**. The seven dungeon guardians also appear here. The standalone checks `-legacyCheck`, `-postCheck` and `-patrolCheck` cover their attacks, elevated patrols, support failure and regional placement.

Run `-batchmode -patrolCheck` to test campaign spawn clearance, road coverage, guardian health ordering, level resistance and the starter attack. The first nine guardians each face sustained fire at 29 m, a timed dodge and an intact wall in both hunts. Inspect `Logs/Guardian*.png` for silhouettes and `Logs/Patrol*.png` for warnings, attacks and terrain contact.

The same check exercises the four lookout responses and samples pursuit after a 99 m blast. A level-one wizard sprints from Sun Court, Crown Pass and Starfall with and without a hearth blessing, then tries a timed roll on the two high roads. A pursuing pilgrim takes the open arch and circles a solid aqueduct pier at 24 and 60 updates per second. The check measures dodge distance at 24, 60 and 144 updates per second and under irregular frame times.
