# Wizarder

An offline, third-person action RPG for Windows. The campaign opens in the High Court of Orra, facing south. Aurel is level 1 and knows one spell, **Springbolt**. The unlocked proving ground is still available on **F9**.

[Explore the Marches](Tools/Marches.html) · [See the wizard, spells and creatures](Tools/NightWatch.html) · [Study the movement](Tools/Movement.html) · [Build for Windows](#build-for-windows)

## First five minutes

1. Run `Builds/Windows/Wizarder.exe`. At the gate, **E** picks up the swimming floats. Close the journal with **Tab**.
2. The view starts on a Bone pilgrim. **Click once** to cast, then click a second time during the gesture to queue another bolt. The shot follows your aim at release. Nearby cover can catch it.
3. Follow the south road, explore the western graves and hunt the roaming dead. When the XP bar fills, leave combat and press **X**. Wait until Aurel sits in lotus, then press **G** to spend a point. **Ember Lance** gives you a quick second school. A new spell goes into the first empty slot and becomes your selection.
4. On another enemy, press **1**, click, tap **right mouse**, click. Springbolt and Ember Lance produce **Scald** if both hits land together within 4.2 seconds. You can practise on the bronze bell just east of the road. **G**, then **C** shows its location and reward.
5. **M** opens the map. Try the Western Graves and kindle the hearth with **E**. Watch the amber warnings before the Sexton strikes. Follow any route you like. The last objective is to defeat the Keeper at Starfall and align the Lens beyond it with **E**.

## Controls

| Input | Action |
| --- | --- |
| WASD, mouse, left Shift | Move, look around and sprint. By default a held direction stays fixed while you orbit. Release or change keys to steer relative to the new view. |
| T | Switch between free orbit and steering a held direction with the camera. |
| Space | Dodge along your movement direction, or step back from a standstill. Cancels a held spell and queued clicks. Released spells continue. |
| Left click | Cast a quick spell, send a brood, or swing Vesper Blade. Repeated clicks of one quick spell buffer the next cast. Up to three follow-up clicks can be queued in a mixed sequence. |
| Hold left mouse | Charge a heavy spell. Release when the line fills to commit the aim. Early release cancels. Keep holding Stormspire to steer the funnel. |
| 1–0, Q | Equip a bound spell or the learned staff blade. An in-progress cast keeps its original element. |
| Right click, scroll | A tap advances in binding order, then through unbound spells. Scroll either way. A marked combo can restrict this cycle. |
| Hold right mouse | After 0.17 s, move toward an icon and release to select. The second ring appears past ten spells. Release in the centre to cancel. The wheel keeps all learned spells and leaves camera aim alone. |
| X | Meditate on steady ground outside combat. When seated, press G to learn or improve skills. Press X to stand. |
| G | Inspect and equip spells and set hotkeys. Spend points while meditating. Navigate with WASD or arrows, then choose the action or press Enter. |
| G, then C | See six reactions. Choose a card to track its bell. |
| M | Track guardians, inspect nearby patrol levels or travel to a lit hearth outside combat. Right-click terrain to pin a destination. Right-click the pin again or use Backspace to clear it. |
| M, then a bridge | Inspect the crossing and alternate roads. Q and E switch routes, B reverses direction and Enter pins the starting fork. |
| M, then L | Open dungeon plans in the current province. Use **Q / E** or the title tabs to switch dungeons. Select a floor, click a stair or scroll to change floors. Right-click a floor to pin a destination there. |
| E, Tab | Interact with the nearest object or hearth. Tab opens and closes the journal. Turn pages with A and D or the arrow keys. |
| R | After death, press to return. While alive, hold for 1.2 seconds to recall to camp. In practice, press to reset the whole field. |
| Esc | Pause, see the field guide, switch save slots, enter practice or save and quit. Esc also backs out of a panel. |
| F1 / F2 / F3 | Use 67%, 83% or full internal resolution. |
| F8 | Open the character and creature Archive. The world pauses and live spells clear. |
| F9 / F11 | Enter or leave practice. F11 toggles incoming damage in practice. |
| F10 | Reduce flashes from Forked Sky. Movement and lightning preferences are saved per journey. |
| F12 | Enter the developer yard or open its controls. F9 leaves the yard. |

## Developer yard

Press **F12**, select **Developer yard** in the pause menu, or launch the player with `-developer`. The yard uses a temporary wizard. Your journey, unlocks, slots and combat record stay separate.

- **Wizard** lets you adjust level, spell power and casting speed. Shift changes five steps at a time. Click a spell to toggle it or right-click to try it alone. You can also enable or disable the entire book. **Inspect portrait** opens a rotating close-up.
- **Study movement** opens a separate view of the wizard. Choose **Movement**, **Dodge** or **Cast**. Preview a turn, a stop, meditation, any of eight dodge directions or any spell, including disabled ones. Toggle a sprint to see a running dodge or cast. Drag the figure to orbit, right-drag to pan and scroll to zoom. **P** follows the face. Click the timeline to pause at any point, then press the arrow keys to move one frame at a time. **Space** pauses or plays and **Esc** returns to the same build.
- **Creatures** lists one of each of 36 creatures, including local variants and the seven dungeon guardians. Attacks start off. Press **F11** to enable or stop them.
- **Objects** lists 239 displays, including reduced models of large buildings. Individual parts and assemblies cover 559 different object types. Follow the turquoise aisle north and match the number on a tile to its entry. Aim at a nearby exhibit to see its name. Click a name in either directory to visit it or right-click for a close-up. A broken object can still be inspected.
- Press **Ctrl + F** or click the search box. Try *skeleton*, *guardian*, *bedrock*, an object number or a component such as *Harp neck*. **Enter** visits the first match. **Esc** clears an active search.
- In a close-up, **A/D** browses the creatures or objects matching your search. Move the mouse to rotate and pan, scroll to zoom or press **R** to reset the camera. On a creature, right-click to preview its attack. On an object, hold **Shift** and move the mouse vertically to tilt. Use **↑/↓** to inspect a building's parts. **Space** shows the whole model. **Esc** returns to the directory.
- **Page Up** and **Page Down** move between matching viewing positions. **Home** takes you to the centre. **R** restores creatures and objects with your test build intact. **F9** returns you to your previous mode.

**Bind a combo.** In G, select a learned spell, then press a number or click the slot. Moving a bound spell onto another swaps them. Right-click a slot to clear it. Mark a few occupied slots with **Shift + number** or **Shift + click**. Right-click now loops just those slots from left to right. Other number keys and the wheel still work. **V** toggles between all learned spells and your marked loop, or all assigned slots if none are marked.

## Experience and saving

XP stays with your journey through death and reloading. Press **X** on stable ground outside combat, or **E** beside a lit hearth, to meditate. Aurel sits down, regains health and converts stored XP into levels. Common foes return. Named guardian victories and damage to the landscape persist. Cancel before settling to leave everything unchanged.

Each level earns one point. Spend it in **G** while seated or save points for a deeper branch. **Esc** returns to the seated view, then **X** stands up. The level cap is **75**, enough for every spell and rank. The first level costs 360 XP. Each later threshold rises by 52 XP, then by 74 after level 38. Lower-level foes pay less as you outgrow them. Fighting the same sentry repeatedly also pays less. Each time it appears among your last ten ordinary kills, the next award falls by a quarter, down to 25%. The XP bar shows the percentage whenever this happens. Take another road for ten ordinary kills to restore the full reward. Named guardians pay extra and never count as repeats. Relics, new hearths, the western shrine, six wayside bells and hidden treasures also grant XP.

| Investment | Cost of each successive rank | Effect |
| --- | --- | --- |
| Spell power | 1, 1, 2, 2, 3, 3, 4, 4 | From 100% to 200% damage across all spells and reactions. |
| Casting speed | 1, 1, 2, 2, 3, 4 | From 100% to 160%. Divide charge time, the blade swing or brood recovery by this multiplier. |
| Each school | Root 1, two first branches 1 each, two advanced branches 2 each, final spell 3 | Follow either path independently. Both advanced spells are needed for the final spell. Springbolt is free. |
| Vesper Blade | 2 | Requires the roots of any two schools. Its strikes carry gravity. |

While meditating at the starting court or a lit hearth, choose **Return all points** in **G** to rebuild your wizard. This resets spells, bindings and ranks to the starting build and keeps every earned point. Confirmation is required.

The three journeys live in `%USERPROFILE%\AppData\LocalLow\Wizarder\Wizarder\Journeys`. Choose **Saved journeys** from Esc to switch wizards or start in an empty slot. The game remembers your last slot. It saves studies, bindings, progress, collected relics, kindled hearths, hidden finds, pins and guardian victories. A backup protects against a damaged primary file. A journey resumes at the last camp. Defeat keeps XP. Travel, recall and loading restore common foes and rebuild the landscape. Meditation leaves destruction in place. The first time a hearth is kindled it becomes the return point and heals you.

The nine guardians before the Keeper are optional. After aligning the Lens, continue exploring or use **M**, then **V** out of combat to try **ascended hunts**. Enemies return at levels 38–75. This optional second pass shares levels, learned spells, lit hearths, bells and relics. Each hunt has its own guardian victories and return point. Switch back through the same menu.

## The four schools

Read each branch from left to right. In a quick sequence, the spell you equip during a cast is the one that starts on your **next** click. Charge times and damage below assume 100% speed and power, before reactions, cover, falloff and level resistance. The book displays estimates for your current build.

| School | Root | First path | Second path | Master spell |
| --- | --- | --- | --- | --- |
| Water | Springbolt | Rime Swarm → Winter's Wake | Tidebreaker → Bitter Rain | The Drowned Bell |
| Fire | Ember Lance | Cinder Halo → Magma Choir | Furnace Brand → Ashen Pilgrims | Crown of Wildfire |
| Wind | Razorwind | Galeshear → Cathedral Echo | Forked Sky → Thunderclap | Stormspire |
| Gravity | Orbit | Tidal Reversal → Black Hole | Reality Fracture → Gravity Crush | Starfall |

| Spell | Input | Damage | Best use |
| --- | --- | --- | --- |
| Springbolt | Tap, 0.36 s | 32 | Rapid water bolts to 52 m. Prime a target while it closes. |
| Rime Swarm | Tap, 0.16 s | 26 | Fast ice shards, 1.85 s slow. |
| Tidebreaker | Tap, 0.48 s | Up to 80 | A 46 m jet that drives the target back. |
| Winter's Wake | Hold, 0.71 s | 91 | Raise a line of ice until the path hits an obstacle. |
| Bitter Rain | Hold, 0.77 s | Up to 21 × 5 | Chill a group with five volleys. Roofs shelter enemies. |
| The Drowned Bell | Hold, 0.78 s | 18 + 81 | Suspend a group inside water, then drop them. |
| Ember Lance | Tap, 0.34 s | 38 | A fast, precise hit up to 58 m away. |
| Cinder Halo | Hold, 0.65 s | Up to 143 | A rolling fire disc that breaks masonry. |
| Furnace Brand | Tap, 0.55 s | Up to 104 | Place a fire trap on a path. It also marks the ground when placed. |
| Magma Choir | Hold, 0.68 s | 119 | Fan out volcanic vents. Each creature takes one direct hit. |
| Ashen Pilgrims | Click, 0.70 s recovery | 11 per moth | Nine seekers spread among visible targets. |
| Crown of Wildfire | Hold, 0.92 s | 74–129 | Clear an advancing pack with an expanding fire wall. |
| Razorwind | Tap, 0.32 s | 27 per foe | Pass a cutting crescent through a line of enemies. |
| Galeshear | Tap, 0.38 s | 62 | Cut across a point up to 56 m away. |
| Forked Sky | Tap, 0.29 s | 38 + 24 per arc | Jump between up to three exposed foes. |
| Cathedral Echo | Tap, 0.59 s | 28 + 8 per bank, then up to 70 | Bounce off up to three surfaces before a delayed impact. |
| Thunderclap | Hold, 0.63 s | 97 | Blast a cone of pursuers back up to 14 m from the caster. |
| Stormspire | Hold, 0.86 s, then steer | 3–7 per pulse | Lift a pack in a moving funnel. Keep holding to sustain it. |
| Orbit | Tap, 0.41 s | Up to 31 | Pull creatures into a cluster at the contact point. |
| Tidal Reversal | Hold, 0.56 s | 61 + 42 | Reverse gravity along a lane. Airborne targets take the second hit. |
| Reality Fracture | Hold, 0.65 s | 118 | Cut a plane through foes, objects and structures over 30 m. |
| Black Hole | Hold, 0.88 s | 22 + 174 | Draw a crowd inward, then collapse the singularity. |
| Gravity Crush | Hold, 0.69 s | 216 | Strike a 4.55 m radius column from above. |
| Starfall | Hold, 1.10 s | Up to 296 | A meteor falls after 0.9 s. A roof can intercept it. |
| Vesper Blade | Click to chain | 54 / 56 / 69 / 116 | Carry a four-cut sequence through nearby foes. Follow with another school. |

### Reactions

A direct hit marks a moving enemy. An impact on terrain can mark the area instead. Hit the mark with another school **within 4.2 seconds**. Either order works. Solid obstacles block reactions. The icons beside a marked enemy's health bar show the current mark and the predicted next element.

| Pair | Reaction | Result | Strong against | Bell XP |
| --- | --- | --- | --- | ---: |
| Water + fire | Scald | A burst of steam staggers enemies and pushes them apart. | Ice | 85 |
| Water + wind | Whiteout | Ice splinters slow the group. | Glass | 210 |
| Water + gravity | Undertow | A whirlpool draws targets inward and chills them. | Timber and leaves | 175 |
| Fire + wind | Firestorm | A pillar of flame pulls enemies in and burns three times. | Timber and leaves | 150 |
| Fire + gravity | Red Star | A collapsing core detonates after a short delay. | Ice and glass | 306 |
| Wind + gravity | Upheaval | Lift the group and drive it back down. | Stone and rock | 436 |

A third distinct school gives its reaction **43%** extra damage. A fourth gives **105%** extra and begins a fresh chain with the last element. Each cast can trigger one reaction. Standing water in the fen can supply the first water mark. Each bell gives its bonus once per journey. The reaction itself always remains available.

**Try these sequences**

- Learn Ember Lance, Razorwind and Orbit with your first three points. Set slots 1–4 to Springbolt, Ember Lance, Razorwind and Orbit. On a durable target, a click followed by three right-left pairs can chain Scald, Firestorm and Upheaval.
- Trap an approach with Furnace Brand. Fire Orbit at the same spot to pull enemies into the seal and start Red Star.
- For a group, pull enemies together with Orbit and drop Bitter Rain on their path. Catch the wet pack in Razorwind while the marks last.

## Explore the Marches

Beyond the High Court lies a continuous **2,016 × 2,016 m** playable landscape. The skyline extends much farther than the traversable ground. The chart follows terrain height and roads, with north at the top. Use the provincial tabs to inspect the routes and set a destination. The guardian list suggests an order. No invisible level gate blocks travel. From three levels above you, enemies start taking less damage, resisting control and dealing more damage. Some predict a sprint and commit to a fixed target partway through the warning. A late turn or dodge can save you.

| Region | Guardian | Level | Landmark or tactic |
| --- | --- | ---: | --- |
| Western Graves | The Sexton | 5 | Two narrow spires over the reliquary. Read the expanding funeral ring. |
| Amber Vale | Sluice Maw | 8 | The raised aqueduct. Move out of the tongue's path or the marked surge. |
| Lanternglass Fen | Mother of Reeds | 12 | Green mist, shallow water and spore mortars. Water can prime a reaction. |
| Firwood | The Hollow Forester | 13 | Dark trunks and exposed roots. Step across the warned line. |
| Dark Pass | The Witness | 16 | Look for light bent around a dark centre. Break the creature's gaze behind stone. |
| Sun Court | Salt Augur | 21 | An eclipse over the ruins. Cross the inward tide with a timed dodge. |
| Saffron Sea | Glassjaw | 25 | Hunt among sand and fossil galleries. Watch for a pounce or glass fangs. |
| Saint's Meadow | The White Crown | 26 | Alpine flowers beneath the great arch. Leave the marked row before the ice hits. |
| Crown Pass | Old Avalanche | 32 | Snow channels lead into the peaks. Follow the pass or visit the two distant signal towers. |
| Starfall | Keeper of the Lens | 38 | Beneath the aurora, dodge the stars, sweep and expanding wave. The Lens lies farther south. |

### Beyond Orra

There are 29 hearths plus the starting court. Walk out through the forest, fen or high passes to reach the next province. The road behind the Last Lens descends directly into the southern valleys. Mark a place on **M** and watch the bearing and distance as you travel. Fast travel requires a kindled hearth.

Look for carved signposts at 48 junctions. Each arm points along the first bend of a road. Red enamel marks a dungeon route. Twin amber spires lead to the Hanging Abbey along roads that stay open if the bridge at Riven Gorge falls. Green enamel marks the **Low Road** beneath Sun Canal. If the bridge falls, follow the green arrows toward the Last Canal or back toward Glasswind Rift. Individual boards can be broken off and the post can be felled.

**Plan a walk.** On **M**, choose **World** to compare the seven legacy dungeons. The list shows guardian levels, victories and distances from your position. Select a dungeon to see the suggested starting hearth, directions and the walking distance from that hearth. **Show approach** traces the road in teal. Press **N** to hide or show place names. **Pin entrance** puts the gate on the compass. On the approach, the turquoise diamond leads around the next bend and the distance follows the road. Take your own path and the gold diamond points directly at the entrance. Viewing a route keeps your current pin and leaves your wizard in place. The arrow keys select a dungeon and an action. Press **Enter** to use the selected action.

**Follow the sealed letter.** Turn east near the first skeleton on the road from Orra. A winged bronze rook marks the entrance to an old post house. The west stair runs down to the letter vault. Follow the light through the north aisle or shoot the red wax seal on the lower gate. Its counterweights draw back the shutters and lower the bridge over your head. You can also break through the shutters directly. The eastern stair leads back up to the Firwood road. Search the north aisle for **The last letter**. To find **The courier’s quill**, cross the raised gallery and turn left just before the stairs to the Postmaster. Break the gilt wicket and cross onto the slate roof. A feather marks the shutter of the pigeon loft. The quill falls into the north aisle if the roof gives way. Elemental marks travel with the bridge, so aim at the moving planks to trigger a second spell.

**Cross the Kite Stair.** Find the golden bird on the ridge southwest of Glassmere. The 176 m gallery passes above the lakeside trail. A mourner patrols the crossing. If you lose the span, follow the turquoise markers along the 215 m lower route. An ibex watches the sealed entrance beneath the bird.

**Cross the Blue Fault.** From Storm Glacier, follow the snow road northeast and look for blue pinnacles to the east. The lower track shelters you from the snow. Look for a brass sphere in the open shaft. A smaller star marks the ice door across the gallery. Aim at fresh ice after firing through it. To avoid falling ice, climb the exposed shelf from either end. Both paths meet the long climb from Windharp Vale to Dawnwatch.

**Find Snowbell Refuge.** Follow the bronze harps around the bends on the way to Dawnwatch. On the far side of the glacier fork, look up the left bank for a copper bell tower. Press **E** to kindle the hearth in the middle of the open hall. The bell also sounds when you meditate. Breaking a window lets you fire through it. Break a central pier to bring down the belfry. The hearth still works under the open sky.

**Reach the Lost Caravan.** Follow the eastern pass from Ivory Steps towards the Pale Choir. Look for red sails above the bend. The largest ice sledge has a frozen hold facing the road. Aim Springbolt and then Ember Lance at the centre of the ice. The masts, yards and stays can be broken separately.

**Find a way around.** On **M**, select the bridge in Westreach or Eastreach. The map shows damage to the deck. A red cross on the world map also opens a broken crossing. **Q** and **E** compare the length and direction of each route. **B** reverses the arrows. Pin the departure fork when you are ready to leave. The map keeps your existing pin while you explore the choices.

| Crossing | Bypass | Distance between forks | On the ground |
| --- | --- | ---: | --- |
| Riven Gorge | Eastern rim | 171 m | Cross the saddle on the east bank. |
| Riven Gorge | Abbey circuit | 632 m | Watch for the twin spires on the way to the high road. |
| Sun Canal | Glasswind rim | 732 m | The flood keepers guard the east bank. |
| Sun Canal | Salt Gardens | 962 m | The inland road passes a hearth. |
| Sun Canal | Low Road | 990 m | Follow the green signs under the arch. Wait for falling stone to settle. Walk around the blocks or cut a gap in the debris. |

In Eastreach, look for paired wheel tracks in the sand. The northern loop winds past the dunes to **Jade Wells**. Follow the shore to see the wheel lifting water to the stone channel. The keeper’s stairs lead to a flooded walk above the wheel. Look for a seal behind the guard. Break the channel to spill the water, or knock out the bearing to bring the wheel down. The waterwheel in **F12** is a separate working model.

**Read a dungeon.** Click a gold key on the map, or open its province and press **L**. Where there are two dungeons, **Q** and **E** switch between them. Use **Pin entrance** to find the approach. If you're inside, the plan opens on your current floor. Brass arrows mark the way up and teal arrows point down, matching the plaques in the world. A cross marks a fallen stair. The plan follows the surviving masonry, including holes in a bridge or a broken wall. A pin on a gallery stays on the compass when you pass underneath. If the floor beneath it falls, the plan warns you and lets you move the pin. **Esc** returns to the regional map.

| Province | Legacy dungeon | Guardian | Approach |
| --- | --- | --- | --- |
| Orra | The Rookery | The Postmaster, level 5 | Follow the red letter east from Orra or approach from Amber Vale. Watch the ground at the Postmaster’s feet and step between the ink trails. |
| Orra | The Lantern Kilns | The Glassblower, level 9 | At the fork west of the graves, turn towards the chimneys. Follow the north towpath, climb the glass gallery or shoot the red ring to open the southern shutter. When the bubble bursts, stand between the cracks. |
| Westreach | The Heartwood Barrow | Stag of the Ninth Ring, level 19 | Follow the red arm off the road to Stag’s Rise. Wind through the roots, cross the upper ring or skirt the tombs. A falling ash can destroy the western walk. Find the gap between rows of rising thorns. |
| Eastreach | The Cistern of Measures | The Weigher, level 23 | Follow the low road west of Jade Wells, or enter on the high rim from the Salt Gardens. Cut the balance to open the sluice at the cost of the crossing. A direct breach leaves the walk intact. Dodge across the beam, then stay between the scales. |
| Westreach | The Hanging Abbey | The Broken Cantor, level 32 | Beyond Riven Gorge, follow the teal inlays down into the crypt or the amber inlays up to the galleries. The high bridge spans the choir. Watch for a second set of fire circles. |
| Eastreach | The Sunken Crown | Lady of the Well, level 34 | Take the bridge over Sun Canal or descend to the canyon floor. Slip through the moving gap in the wave before it closes around you. |
| High South | Dawnwatch | The Last Harp, level 38 | Round Glassmere and follow the beacon roads up to the mountain amphitheatre. Move into a gap between the rows of ice and watch for the next volley. |

All seven dungeons are optional. Some doors and walls hide shorter ways through. Breaking a bridge can leave you with a longer walk. Look for **22 hidden treasures** in the provinces and dungeons. There are two in the Rookery, one in the Kilns, five in Westreach, six in Eastreach and eight in the High South. Break through the cover and press **E** near the light. Smashing its vessel leaves the prize available. Each treasure pays XP once in each hunt.

Common enemies return when you meditate. A cleared guardian stays down for the current hunt. The blue line beneath your health refills over 0.94 seconds after a dodge. After about eight seconds without injury you gradually recover. During a windup the amber warning and ground marks show what is coming. A diving drake also announces itself with a bell. Study the 17 species, their variants and their attacks in [The silent choir](Bestiary.md).

**Western reliquary.** Defeat the Sexton or bring down the western tower by striking its base. Heavy masonry can stagger or kill enemies. When the grille sinks, approach the glowing basin to restore your health and gain brief protection. Restoring it also earns XP.

**The sky and the journal.** Collect five original objects in any order, including a nurse's tally near the graves and a ferryman's eyecup on the tower road. They introduce [The Mercy of Distance](MercyOfDistance.md). The [NASA star chart](Assets/StreamingAssets/SkyCredits.txt) uses La Palma's latitude at 18 hours local sidereal time. Clouds, the accretion disk, atmospheric light and the eclipse change as you travel. Aligning the Lens changes the summit sky.

## Proving ground and Archive

**F9** swaps your journey for a resettable proving ground with all 25 spells. The original test layout has 73 creatures. Practice does not earn campaign XP or change your journey. **F11** switches between free casting and live combat here. Tune power from 50% to 200% with **minus / equals** and speed from 50% to 160% with **[ / ]**. Press **R** for an immediate reset. **F9** returns to the campaign at its last checkpoint.

The original spell keys remain available in practice. Keys **1–0** start with Reality Fracture through Gravity Crush. **Ctrl + 1–6** selects Winter's Wake through The Drowned Bell. **Q** selects Vesper Blade. Use G or the full wheel for the other spells. Practice travel keys are **F5** for the south gate, **F6** for the graves, **F4** for the ridge and a second **F4** for the Witness, and **F7** for the Sun Court.

**F8** opens the Archive. Browse with A and D or the arrows. Move the mouse to orbit and pan, scroll to zoom, and use R to recenter. Hold the left button to study movement. On Aurel's page, P toggles a portrait, V picks the next spell and right-click plays its gesture. On a creature, V changes form when available and right-click previews the attack. F8 or Esc returns to the field.

The bundled head and [optional local likeness](LIBRARY.md#local-portrait) both have swept hair and a beard. The neck blends between the head and the upper body. The coat responds to stride, turns and dodges. Repeated quick casts alternate gestures. Local reference photos, fitted meshes, screenshots and standalone builds stay outside version control.

## Structural damage

A hit carries the power of the spell you cast, even if you switch spells before it lands. Fire is particularly effective against timber and glacial ice. Thunder and resonance can also crack the ice. Rime Swarm leaves shallower marks. Gravity and resonance work well on masonry. Forked Sky conducts through iron. Light hits accumulate wear. Heavy impacts can open a local breach, remove paving or excavate the ground. The collision surface changes with the visible hole.

Reality Fracture cuts a 3.8 m wide path up to 30 m long. The front accelerates over 0.83 seconds, slicing each target as it passes. Hits layer a thunderclap with breaking stone and a 4.5-second rolling decay. Misses play a shorter rumble. Rebuild the original nine stereo WAV files from the recordings in `Tools/Audio` with `node Tools/Render-Veilcleave.cjs`. See [audio credits and licenses](Assets/StreamingAssets/AudioCredits.txt), included with the Windows player.

Aim at leaves to thin the canopy or at wood to fell a tree. Missing leaves change the shade beneath the tree. The crown falls with the upper trunk, keeping any gaps you have already cut. A hit to the old ash in the Barrow can knock out a plug of wood and send splinters through the opening. Repeated hits bring the tree down across the western walk. The stairs on the far side remain accessible from the east.

Try cutting the railings, severing a lantern's support or taking out a tower pier. A falling section can strike another structure or crush an enemy. Narrow bridges and floors can fall away under a patrol. Loose rubble collides with the world. Most cut pieces use simplified convex surfaces. Very thin cuts are skipped. Cuts have a five-generation limit. At 100 additional prop fragments the game recycles distant loose debris first. If every candidate is close or still moving nearby, cuts wait until there is room. The central stone has a separate 32-piece limit.

Meditating preserves the damage. Recall to camp, travel to another hearth or reload to restore the roads and buildings. In practice and the yard, press **R**. World boundaries, the safety floor, distant scenery beyond the map and magical quest markers stay in place.

Try walking into the barrel beneath the courtyard lantern or the pails at the first camp. Freestanding barrels, casks, coffers, lanterns, ladders, logs and pails can move before breaking. Heavy objects resist the wizard's push. A hit near an edge turns an object, and a second cut carries its motion into the new pieces. Resetting puts everything back.

Rime Swarm sends 64 fragments spiraling down a single path at 36 m/s for up to 62 m. The spiral expands to 2.08 m across against creatures. Its narrower core checks terrain and cover. A cast deals damage once, then shatters on contact. The suspended ice trail drifts and fades over 3.2 seconds. Forked Sky strikes instantly within 51 m and jumps to up to two other monsters within 8 m of the hit. Cover blocks the jumps. The flanking bolts and ground arcs deal no additional damage. Aim at timber or masonry to try their different impact strengths.

Cinder Halo raises a 1.5 m ring of fire around the caster as a steeply tilted, spinning disc forms below the reticle. On release, the flames draw into the hovering disc over 0.25 s. It tips edge-first before launch and flies straight toward the target at 23 m/s. It rolls continuously left at 9° per metre around its line of flight, keeping the rim forward. Solid cover shields creatures from the blast. Partial exposure reduces damage. A direct hit drives debris forward. A glancing hit sends flame and embers along the surface before the smoke rises. A cast into open sky burns out after 95 m. The disc's spinning rim is visual. Use the crates just outside the gate for a close-range test.

## Resources and credits

[Landscape credits](Assets/StreamingAssets/LandscapeCredits.txt) lists the CC0 scans and 2K maps. The converted meshes are included. To repack them, put the corresponding Poly Haven 2K glTF, bin and diffuse files in `Logs/Scans` and run `node Tools/Pack-Meadow.cjs`.

Render the nine original mono movement, creature and shrine cues with `node Tools/Score.cjs`. The newer spells and biome contact sounds are generated by `Tools/Grimoire.cjs` and `Tools/Weather.cjs`.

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

## Reusable content

See [the library guide](LIBRARY.md) for the characters, spells, environments and material sources. [Library credits](Assets/StreamingAssets/LibraryCredits.txt) ship with the game.

## Graphics

The PC profile starts at native resolution with SMAA. **F1** selects 67% render scale, **F2** selects 83% and **F3** restores native resolution. At 1920 × 1200 these correspond to approximately 1280 × 800, 1600 × 1000 and 1920 × 1200.

Launch with `-batchmode -veilBench` to compare the three scales. The player renders a 1920 × 1200 offscreen view with camera movement and four casts per sample covering shoulder targeting, fracture, fire, lightning, the courtyard, the valley and the basin. A fifth scene stresses the debris pool with seven simultaneous deaths and reports its own frame rate. The overall average includes that scene. The test synchronizes with the GPU every three rendered frames and at each scene boundary, so the final scene is timed independently. These short rendering tests exclude window presentation and are not sustained gameplay measurements.

Use `-batchmode -regionBench` to sample the field loop at the Court, Graves, fen, forest, wells, lake, seven dungeon approaches and developer yard. The test reports the mean FPS, 95th percentile and worst three-frame group, simulation cost, active creature count and allocated memory for each visit. Use `-lowImpact` for 67% scale.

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

## Standalone verification

From PowerShell at the project root, run the player checks below. The script launches a separate process for each check, writes logs and a CSV summary to `Logs/Checks`, and reports a nonzero result on failure. Test journeys are isolated under `Logs/JourneyTests`. Use `-playtest` on the executable for a disposable interactive wizard or `-practice` to start in the proving ground.

```powershell
.\Tools\Test-Windows.ps1 -Build
.\Tools\Test-Windows.ps1 -Checks wizardCheck,controlCheck,journeyCheck,ascendCheck
.\Tools\Test-Windows.ps1 -Checks yardCheck,headCheck,lotusCheck,meditationCheck,underfootCheck
.\Tools\Test-Windows.ps1 -Checks westCheck,eastCheck,southCheck,atlasCheck,planCheck,guideCheck
.\Tools\Test-Windows.ps1 -Checks linkCheck,jadeCheck,alpineCheck,faultCheck,windowPlans
.\Tools\Test-Windows.ps1 -Checks guideCheck,caravanCheck,windowAtlas,windowDetours
.\Tools\Test-Windows.ps1 -Checks bearingCheck,timberCheck,weatheringCheck,breakAudit
.\Tools\Test-Windows.ps1 -Checks kilnCheck,barrowCheck,cisternCheck,abbeyCheck,crownCheck,dawnCheck,postCheck,legacyCheck,treasureCheck
.\Tools\Test-Windows.ps1 -Checks fenCheck,barrowWalk,cisternWalk,kilnDuel,barrowDuel,cisternDuel,abbeyDuel,crownDuel,dawnDuel
.\Tools\Test-Windows.ps1 -Checks waterCheck,weatheringCheck,timberCheck,lampCheck,terraceCheck,valleyCheck
.\Tools\Test-Windows.ps1 -Checks breakAudit,earthCheck,coverCheck,hearthCheck,ruinCheck,supportCheck,aimCheck
.\Tools\Test-Windows.ps1 -Checks artsCheck,reactionCheck,bellCheck,endCheck
.\Tools\Test-Windows.ps1 -Checks patrolCheck,realmCheck -Timings
.\Tools\Test-Windows.ps1 -Checks interfaceCheck,windowRoad
.\Tools\Test-Windows.ps1 -Checks tourCheck -Mastery
.\Tools\Test-Windows.ps1 -All
```

The default checks cover progression, controls and a live run to the first hearth. **tourCheck** walks the map and fights with synthetic keyboard and mouse events inside Unity. It starts at level 1 and uses no grants, teleports or edits to the actors. **-Mastery** extends the run through the second set of hunts. The pilot knows the map and enemy positions, so its timing will differ from a first playthrough.

**motionStudyCheck** opens the wizard from the F12 controls, checks frame stepping, all eight dodge angles and the complete spell list, then returns to the original build. **kiteCheck** walks both routes under the brass bird and tests the supports. **convoyCheck** fires at the ice between the runners and tests access to the hold, separate sail cuts and mast collapse.

**rookWalk**, **barrowWalk** and **cisternWalk** each test a single expedition. They grant the XP for a level 5, 19 or 23 wizard, spend the points while seated and start at the nearest hearth. From there the pilot follows the road on foot, fights the guardian, leaves by a different gate and meditates at the next hearth. **alpineCheck** crosses between the shoulders of the high roads, tests spell strength against granite and ice, and checks that opening a roof lets in snow. **faultCheck** takes both paths through the glacier, breaks each side of an arch in turn and checks the escape route. **linkCheck** walks the seven suggested dungeon approaches in both directions and checks the chart distances and compass bearings.

**rookCheck** walks the stairs, vault and rooftop, breaches both seals, then checks the routes and treasures after a collapse. **runeCheck** tracks spells on a moving bridge. **foundationCheck** tests the effect of digging away part of a tower’s footing. **liftCheck** tests the working drawbridge in the field and in the yard. **rookDuel** fights the Postmaster with Springbolt alone. **stoneCheck** times 16 isolated impacts on the same roadside crag and compares the resulting meshes and colliders.

**windowAtlas** checks the seven dungeon approaches and the route traced on the map. **windowDetours** brings down the two crossings in separate tests, waits for the debris to settle, then walks the five bypasses both ways. It checks the visible routes, direction controls and pins. **caravanCheck** compares the wheel tracks to the Eastreach roads and cuts a crater across a terrain seam.

**bearingCheck** tests breaches in supporting columns, remaining passages and the smaller models in the yard. **timberCheck** fires at the ash and measures successive cuts. **weatheringCheck** tests intersecting passages through stone, surface marks, branches and material restoration. **breakAudit** checks object coverage and destruction in the campaign and yard separately.

**-ShowInterface** adds a windowed capture pass and a 1920 × 1200 borderless road test. Both use throwaway saves and close on completion. **-Timings** measures offscreen rendering and adds the pack and courtyard benchmarks. **-LowImpact** reduces the size of supported captures. The windowed road test measures visible field frames with the HUD, excluding menus and initial warmup.

For the [local viewers](Tools/NightWatch.html), use `-All -ShowInterface` and then `-Checks grimoireCheck,beastCheck,nightCheck -LowImpact`. The [regional viewer](Tools/Marches.html) combines the `realmCheck` relief with the individual route and dungeon captures. Run `node Tools/Check-Marches.cjs` to check the views and marker spacing. `node Tools/Check-NightWatch.cjs` checks the gallery, spells and sound clips. A fresh checkout contains the viewers and generates images locally.

For an individual command, use `Builds\Windows\Wizarder.exe -batchmode -force-d3d11 -journeyCheck` and substitute a check name. `-interfaceCheck` needs a visible window. `-stockHead -portraitCheck` exercises the bundled face even on a machine with a local likeness.

### Additional destruction and animation checks

Run `-batchmode -resetCheck` for 19 resets with automatic physics and offscreen rendering. The test interrupts charges, casts, tower impacts and mixed debris, then checks the player, reticle, spells, floor and world after physics resumes. An interactive reset records a request, cleanup and restoration in Unity’s `Player.log` under `%USERPROFILE%\AppData\LocalLow\Wizarder\Wizarder`.

After building, run `-batchmode -physicsCheck` to compare the same impact on wood and stone, check falling and settling, cut a spinning slab, fell trees, break the paving and topple one of the paired towers into its neighbor. The check runs with fixed physics steps and saves snapshots under `Logs`. Look for `Tower pair physics + destruction` to compare the median, 95th percentile, 99th percentile and peak cost of a step across a full collapse. These timings cover simulation and structural updates. Rendering and saving the snapshots are excluded.

Use `-batchmode -spellCheck` for a short check of shoulder targeting, disc flight, ice, lightning and tree destruction. Launch with `-batchmode -veilTest` to check early cancellation, sustained charge, release, suspension, recovery, splitting, recutting, prop and paving damage, range, crossing the south gate, fire-disc hits in the courtyard and fields, shoulder targeting, overlapping shots, angled cuts, partial structural damage, support loss, moving creatures, kills, quick casts, the southern route, observatory collapse and reset. Add `-lowImpact` for 672 × 420 stills in `Logs/Preview` and to cap the full `-veilTest` at 30 FPS. Other captures go to `Logs`. A failed check returns a nonzero exit code.

Run `-batchmode -grimoireCheck -lowImpact` to check the expanded spellbook in the Windows player. It stages a target, tries early release, tests contact and reset, and saves charge, release, and recovery frames. Add `-artOnly=7` to isolate Stormspire. These test indices start at zero.

Run `-batchmode -nightCheck` for sky captures, collection and reset, casting speed, cover and the Witness. Run `-batchmode -beastCheck` for foot contacts, attacks and sting alignment.

Run `-batchmode -combatCheck` to test the ten attacks, dodging, damage, cover, heavy contacts and both shrine routes. Use `-batchmode -flightCheck` to sample ten simulated seconds of flight, capture the stroke sequence and check dismemberment and reset.

Use `-batchmode -artCheck` for the Archive, close-ups and outdoor views. Use `-batchmode -packBench` to render the original seven species at full detail together at 1920 × 1200. This short offscreen check animates the rigs at fixed positions, reports the average frame rate and the 95th percentile of three-frame averages, and saves `Logs/HuntLineup.png` after timing.
