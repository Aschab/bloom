# The First Stroke
## Playable prologue · Unity implementation brief

**Start** on the first silent black frame with the girl unarmed. **End** when the first painting gives way to the journey, the scroll with all chapters. Hand control back to the existing game flow there. Target 7–10 minutes for a first playthrough. Never rush a player who stops to look.

The player creates the path by walking, restores the forest by discovering colour, then helps a creature find its shape again. The first encounter should make the player understand what fighting means in this world.

### In the game now

What was built differs from the brief below in these points. Where they disagree, this list is right.

- **The forest is closed.** She can only walk in the clearing, on the trail that leads there and on three paths. The trail grows shut behind her when she takes the brush. Every path ends in its place, 140 to 170 m away. When she has practised the pigment there, a wall of trees melts away in its colour and opens a shorter way home. Nobody can get lost, and no path is walked twice.
- **Tabi and lights lead.** Once Tabi has said "Something is missing.", and not before, lights in the three colours slowly come up in the pool and run without a break along the whole of each path to what holds the colour; on the red path leaves fly among them. When she has used a pigment, they lead her home the same way. On a path the fox runs ahead of her.
- **What holds a colour never lost it.** The river is blue and runs from the start, the fireflies are yellow, the great maple is red. Over two hundred fireflies and as many red leaves live there, and most of them circle her: close when she stands, wide and trailing when she runs.
- **A pigment is taken in a longer scene, about 13 seconds.** First the picture settles on her and on what holds the colour, with nothing moving, until Tabi has spoken. Then it wakes, climbs into the bristles in three long streams, and it is hers: her clothes and her strokes have it, the land does not yet. The brush scene also shows both before she reaches out.
- **Every pigment has a task, and she cannot leave before it is done.** When the colour is hers the trees close behind her, she turns to what waits to be painted, and the camera ends on it. It glows in the colour she holds, a ring opens around it now and then, Tabi waits beside it and the hint counts (`1 / 3`). Blue: strike the water, then hold to ride the stream over it; holding is enough, no press needed. Yellow: strike the three lanterns. Red: hold for a heavy stroke through the three roots. Then the colour runs out from her over the whole land, the way home opens, and the game saves. A colour that needs two pigments shows the one that is there: with blue alone the forest is blue, with yellow it turns green. All stone lanterns are dark until yellow reaches them. The deer comes when all three tasks are done.
- **A koto answers every colour:** an open chord when it stirs, three rising chords for the three streams, a full one when it is hers, one for each lantern, and a sweep over all strings when it runs out over the land. It is always in the key of the song.
- **Every step on water sounds like water** and leaves its ring exactly when her foot comes down. Before she has the brush she walks and runs with free arms.
- **It can be played again** from the journey ("The First Stroke") and from the pause menu ("Start the prologue again").

- **Tabi speaks as a crane.** The tree folds into a crane when she touches it, the crane says all his lines, and then folds once more into the fox that runs ahead of her.
- **White is the third stroke of any phrase with all three colours** (`../Combat.md`). That is what opens the deer at the end.
- **What the deer really is:** a stag two and a half times as large, in every colour, with a crown of branches that blossom in six of them. It rises out of its shell, walks to her, the flowers bow, and both kneel. Then black and white ink pours over everything.

The rules are in `Prologue.cs`, the map is the `prologue` block of `World.json`.

### The second half: the empty page

A new place, black and white (`blank` in `World.json`, rules in `Blank.cs`, scenes in `EmptyPage.cs`). Everything she remembers gives it a colour back: red, yellow, blue. It saves at each step, and each scene can be skipped.

| Step | What she learns | How it ends |
|---|---|---|
| Arrival | there is more to remember | she walks to the middle |
| Third colours | two strokes of one colour and one of another, on soldiers Tabi draws for her. They do not strike back | three different ones have hit |
| Ink | the awakened turn into ink, each colour makes her better at something, it fades, what is left over can be spent | three colours at work at once |
| **The Wishing Doll** | every kind of blow, one after the other, each repeated until it has been answered: straight edge (dodge, then strike back), jagged edge (only dodge), solid black (get out), rolling lines (jump), orbs of one, two and three colours | every right answer cracks the Blight. It opens, closes again, mixes all it knows, and falls |
| Tabi's tale | a world that forgot about itself | the first painting, the name of the game, and the colour wheel with enough ink for one colour |

The doll is a daruma: a round wishing doll that forgot its wish and lost both eyes. The first opening gives it one eye back, the last stroke the other. It waits while Tabi explains a blow, hops away before it lets go of an orb, and nobody can lose against it. It is not in the *Guardians* menu.

**What is left for the maps:** banners, wells, trees, hidden things and crossing rivers. **Never taught anywhere but on the wheel:** moves that are bought there, each with its clip.

### Direction for the development AI

Inspect the existing Unity project first. Reuse its player controller, combat, ink mixing, Tabi forms, camera, audio, painting renderer, input bindings, localization and save flow wherever available. The names below describe behaviour and suggested state, not assumed project APIs. Build a single continuous playable space with a central sanctuary and three looping routes. Keep all tutorial overrides local to the prologue.

The sequence, dialogue and visual beats below are the creative brief. Durations, distances, thresholds and recovery rules are initial tuning values. Expose them in the Inspector or the project's existing configuration system. Support PC controller and keyboard with remappable action glyphs. English text only at launch, no spoken dialogue.

| Beat | Target | Completion event |
|---|---:|---|
| Wake and meet Tabi | 0:45 | The tree folds into a crane |
| Follow the crane | 0:40 | Enter the sanctuary |
| Take the brush | 0:35 | Reveal three paths |
| Recover three pigments | 3 × 1:15 | Complete every route in any order |
| Return and meet the deer | 0:40 | The first enemy appears |
| First restoration | 1:30 | The stag kneels with her |
| First painting and title | 0:25 | Title handoff |

## 01 · Do you remember?

**Reference** [The distant tree](First_Stroke/01_Remember.png)

Hold black for a second and a half. Silence. Then a brush that nobody holds paints the girl onto the dark, from behind: her hair, her back, both sleeves, both legs, the water she stands on. Each white stroke falls on a beat of her song, with the sound of wet bristles; where it passes she stays, in grey clothes, and the ink beside her dries away. The last stroke is red: her ribbon, the sole exception to the monochrome world. A soft chord, and she can move, after not quite six seconds. Keep her in the lower left third. Only now a folded ivory bonsai lights up far ahead, reflected in black water. Its silhouette is the only destination marker.

Enable movement alone. Keep pause and accessibility controls available. No music, weapon, combat HUD, map or objective banner. Each step makes a white ripple that fades, and a sound: the left foot deep, the right one light, always at the same pace, two steps for every beat. She walks the rhythm before the music has begun. If she walks away, ease the camera towards the tree when she stops. After eight seconds without movement, fade in the bound Move glyph.

At arm's reach, ease the camera to a shared profile. A branch reaches out and stops just short. Tabi asks the first question. Hold for a breath. She closes the gap with her fingertips. There is no dialogue choice. Start the first koto note as he reassures her. After his last line the canopy closes, the tree folds down into a small packet, and the packet rises before her. It trembles for a good second, as if something in it wanted to get out. Then it opens into a crane that looks at her, turns, and flies ahead into the dark.

## 02 · Follow Tabi

**Reference** [The path appearing](First_Stroke/02_Follow.png)

Return control on the landing. Unlock sprint and widen the camera slightly as the player accelerates. Tabi takes a bend ahead. His narrow trail and her broad strokes expose white paper underfoot. Stones appear first, then roots, grass and ink-wash trunks. Keep the edges of the world black. Preserve every revealed stroke for the rest of the prologue.

Drive the reveal from distance travelled by both characters. Interpolate between sampled positions so sprinting leaves no gaps. Use a world-space mask shared by ground and scenery or the project's equivalent. Keep collision reliable across the full playable path. Give the player enough visible ground to steer.

Tabi looks back and waits when more than eight metres ahead. Resume below five metres. If he gets stuck, let the girl continue. Entering the clearing advances the scene independently of his navigation. Show his two follow lines after the player's first sustained run or halfway along the path if she walks.

## 03 · It waited for you

**Reference** [Brush sanctuary](First_Stroke/03_Brush.png)

A single oversized calligraphy brush stands bristles-down in a shallow pool. Tabi sits beside it. Frame the brush between cedar trunks. Show the first brush line, then a small contextual Interact glyph at the handle.

On interaction, play one continuous four-to-six-second shot.

1. Her fingers close around the lacquer. Transfer the one visible brush to her hand.
2. Follow a black drop from the bristles to the surface.
3. On contact, send a circular white wash through the forest. Lift the camera until all three entrances are visible.
4. Settle behind her. Expose the monochrome sanctuary permanently. Let the next arrangement enter on the loop boundary.

Unlock dry practice swings with the existing attack inputs. These leave fleeting black marks, cost nothing and do not count as Black defence. Tabi sniffs the bristles and delivers the remaining brush lines. At the exits, show a blue glint on flowing water, yellow flickers in tall grass and one falling red maple leaf. Keep each cue localized to its entrance until acquired.

## 04 · Three paths, any order

The player can follow any entrance immediately. Each path curves back towards the sanctuary. Give each a distinct silhouette, motion and sound so colour alone never carries navigation. Tabi leads after the player commits to a path. Avoid forced menu choices and repeated walks down an empty corridor.

Each pigment has two milestones. **Acquired** unlocks the attack, reveals its reservoir, queues music. **Practised** completes the route objective and changes the world. Save both independently. A player can backtrack, revisit an unfinished exercise and continue without replaying the pickup. Count only the local exercise towards its objective. The deer appears after all three exercises, regardless of which colour came last.

### Blue · The river

[River reference](First_Stroke/04_Blue.png)

A broken bridge frames the moving water. Tabi folds into a koi and dives. As the girl kneels and touches the river, reverse a ribbon of cobalt water up around her arm and into the bristles. End the camera orbit looking across the gap. Restore control on the first blue droplet.

- Teach a directional Blue stroke by aiming at the ripples Tabi makes. Give a clear splash and open a surfable current on contact.
- Show the actual Surf binding. Follow Tabi across the broken crossing on the brush. Keep the camera low and ahead of the current.
- Complete when she crosses the far bank trigger while surfing or lands there directly from a surf. A fall returns her to the launch bank without damage. Keep the current active.
- Tabi surfaces, folds back into the fox and delivers the success line.

### Yellow · The fireflies

[Firefly reference](First_Stroke/05_Yellow.png)

In silver grass, Tabi becomes a butterfly. The fireflies scatter as she approaches. After his invitation, have them gather when she stands still for about 1.5 seconds. Use the movement dead zone. If she keeps moving, let Tabi land on the brush after six seconds and attract them anyway. Follow one firefly from her sleeve to the brush, then let the whole clearing spiral into yellow light.

- Teach rapid Yellow strikes against three unlit stone lanterns in a gentle arc. Each lit lantern releases more fireflies towards the next.
- Light all three within a rolling five-second window refreshed by each new lantern. Allow either direction. A miss never removes ink.
- If the light fades, leave a faint trail between targets. After two failed attempts, keep each lantern lit until the exercise is complete.
- Once all three glow, fold Tabi back into the fox and take the short lit return path.

### Red · The autumn grove

[Maple reference](First_Stroke/06_Red.png)

Track one red maple leaf falling through a grey grove. The bristles catch it. Hold for a heartbeat. The girl instinctively sweeps a vermilion arc across the canopy. Her hakama recovers its red. This cinematic stroke demonstrates reach. Leave the trapped trees for the player.

- Teach a held Red attack and release. Place several black root clusters within one generous sweep in front of three maples.
- Each cluster cut frees a tree in a burst of red leaves. Let partial hits count. Keep cleared roots cleared.
- Complete when all trees are free. Tabi's success line lands as the last cascade of leaves clears the camera.

### Sanctuary colour rules

Apply the cumulative palette throughout the visible sanctuary when she has used the pigment, outward from where she stands. Build the result from the set of collected pigments so every order converges. Preserve the focal colour of each remaining pickup. The concept images isolate individual pigments for readability.

| Pigments held | Additional visible change |
|---|---|
| Blue | River, distant mountain washes and sky reflections |
| Yellow | Golden grass, sunlight and fireflies |
| Red | Hakama, maple foliage and flowers |
| Blue + Yellow | Green moss and vegetation |
| Yellow + Red | Orange foliage and sunset light |
| Red + Blue | Purple wisteria and shadows |
| All three | Mist lifts over the valley. All previous changes remain. |

## 05 · The unfinished deer

**Reference** [Return to the clearing](First_Stroke/07_Return.png)

On the first return to the centre with all three exercises complete, hold the wide view for a moment. Give the player time to recognize the paths she restored. Let the full arrangement breathe, then thin it as a young deer comes into view.

The deer is fragile black ink with pale cracks. It rubs out flowers beneath its hooves, leaving blank paper. As Tabi speaks, it tries to rub away its own outline. The girl takes one step towards it. Tabi asks the final question. His fox form folds into a crane as the frightened deer swells into a larger ink shape and sheds a handful of small shadows.

Keep the reason for the girl's forgotten past unspoken. Let the deer's behaviour carry the story. Tabi's language is gentle. The act of painting gives the creature another chance to be seen.

### First playable fight

Use the project's normal musou controls, damage reactions and generous combat camera. The encounter should feel fluid. Show one contextual hint at a time, clear it on success and credit actions already performed. Pause new attacks during short teaching close-ups.

| Moment | Playable lesson | Feedback and recovery |
|---|---|---|
| Shadows separate | Sweep the group with two different primaries. Blue + Yellow makes Green, Yellow + Red makes Orange, Red + Blue makes Purple. Either order works. | Show the mixed stroke in the world. Offer one example based on the last attack. Ordinary attacks still work. |
| Deer paws the ground | **The lesson of black ink:** it runs at her again and again, and does nothing else, until one dodge at the last moment and one counter have worked. |  A brush trail marks the lane. Allow a wide escape and a long recovery. |
| Deer sends an ink wave | Use the existing Black defensive action. | A successful defence absorbs the wave and exposes the flank. A miss gives another opening. |
| Flank exposed | Paint the deer with broad attacks. | Visible colour spreads over its cracks. Every landed stroke adds coverage. Allow a single favourite colour to finish coverage. |
| Coverage full | Guide the player through the existing White technique using all three distinct primaries. | Show the current input sequence with live glyphs. Let the deer kneel safely while the player tries. White cracks the shell and exposes the final blank shape. |
| Last stroke | Three scrolls, one for each attack button: the colour used most, its opposite, and a third (`../Guardians.md`). Only the gentle stagings. | The world waits for the choice. The chosen pigment defines the deer's dominant markings. Preserve earlier strokes as smaller patterns. |

**In the game now:** the deer waits until Tabi has explained what is coming. Every wound in this lesson closes a second and a half later, and Tabi says that he will help until it works, in other words each time, with a hint for whoever dodges too early or runs away. Painting it before the first counter does it no harm that counts. After the counter the fight goes on as described.

Prevent death during this encounter. Clamp health above zero and let Tabi draw danger away on repeated misses. Keep dodge, defence and mixing lessons optional for progression. Normalize the deer's visible health and coverage together so depletion always enters the White lesson. Suppress normal death, drops and despawn. If the White input is still unresolved after two guided attempts, Tabi demonstrates the missing strokes and the next attack completes White. Clear the combo buffer before offering the final free colour choice. Never auto-select that colour.

## 06 · The first painting

Peel the black shell away like wet paper. The small painted deer walks up, pauses and touches the girl's outstretched hand. Match the camera angle and spacing of Tabi's opening branch. This time the creature closes the gap. Bring back the solitary koto. Tabi speaks the last line.

Pull up until the clearing flattens into a scroll. Use the existing painting system to preserve the player's opening trail, recovered landmarks, combat strokes and the deer in its chosen colour. Keep a clean copy before overlaying the game's configured title. No lettering baked into the artwork. Hold the title for input using the existing menu flow.

Commit the completed prologue and painting once. Release camera, invulnerability, input restrictions, tutorial HUD and music overrides before handing off. This is the end of the implementation scope.

## Dialogue · English source strings

Use the keys below in the project's localization system. Tabi speaks through short text overlays. The girl responds through movement. No narration or voice recordings. Support text speed, manual advance and readable wrapping. Fire lines once at their indicated beats.

| Key | Cue | Tabi |
|---|---|---|
| intro.tree.01 | Branch stops | Do you remember? |
| intro.tree.02 | Fingertips meet | Ah… I see. |
| intro.tree.03 | First koto note | That's alright. |
| intro.tree.04 | Branch curls around her finger | We have all the time in the world. |
| intro.tree.05 | Before folding | Shall we find your brush? |
| intro.follow.01 | First run | There you are. |
| intro.follow.02 | Glance back | I knew you hadn't forgotten everything. |
| intro.brush.01 | Fox sits | It waited for you, too. |
| intro.brush.02 | Sniffs the brush | Hmm. |
| intro.brush.03 | Studies the bristles | Something is missing. |
| intro.brush.04 | Paths glow | All of it, apparently. |
| intro.blue.01 | Koi enters river | Water remembers every shape it has ever been. |
| intro.blue.02 | Far bank | See? Your hands remember. |
| intro.yellow.01 | Fireflies scatter | Be still for a moment. |
| intro.yellow.02 | Lanterns lit | Even the smallest light can wake another. |
| intro.red.01 | Leaf descends | This one was always your favourite. |
| intro.red.02 | Last tree blooms | There it is. |
| intro.red.03 | Fox shakes off leaves | That ridiculous strength of yours. |
| intro.deer.01 | Deer revealed | There were thousands of them, once. |
| intro.deer.02 | Flowers disappear | Each one different. |
| intro.deer.03 | Close on deer | Each one beautiful. |
| intro.deer.04 | Outline fades | Somewhere along the way, they forgot. |
| intro.deer.05 | Girl steps forward | They've forgotten that they can be anything else. |
| intro.deer.06 | Crane unfolds | Will you remind them? |
| intro.restore.01 | Hand contact | Welcome back, little one. |

## Adaptive score and camera

One original instrumental theme. Intimate koto, breathy shakuhachi, organic percussion and a gradually widening string arrangement. Preserve the opening silence. No singing, spoken lines or choir.

| Event | Musical behaviour |
|---|---|
| Tabi reassures her | Begin the transport with solo koto |
| The crane flies ahead | Add pizzicato and a soft wooden pulse |
| Brush pickup | Play a drop immediately. Add sustained strings and harp at the next loop start |
| Blue acquired | Add flowing strings and shakuhachi |
| Yellow acquired | Add light bells and rhythmic plucked strings |
| Red acquired | Add shamisen and low taiko |
| Third pigment | Introduce the full theme over all acquired parts |
| Deer reveal and fight | Thin the arrangement for dialogue, then restore its pulse for combat |
| Hand contact and title | Return to solo koto, then resolve with the full ensemble |

(First idea, before there was a song: 100 BPM, D pentatonic. What plays now is in `Presentation.md`.) Eight-bar loops. Transport stays synchronized across paths. Use the existing audio middleware or Unity DSP scheduling with aligned stems. Acknowledge each pickup immediately with a short flourish, then bring its stem in at the next two-bar boundary, at most 4.8 seconds later. Increase energy with each pickup regardless of order. Keep the first instrument sparse even if Red is first. Reserve the fullest percussion for three pigments. Combine queued changes without restarting the piece or doubling a layer.

Keep the camera behind the player through traversal. Use short guided reframes, then return facing the next playable action. Reserve input locks for pickups and transformations: three to six seconds, and about thirteen when a pigment comes back. Restore the player's prior camera settings on exit. Respect reduced motion, avoid forced camera roll and keep attack telegraphs visible. A skipped shot must apply the same final state and release control exactly once.

## State, HUD and recovery

- Track the current beat, acquired and practised pigment sets, partial local objectives, seen lines, encounter stage, final colour, painting data and completion flag. The practised set is always a subset of acquired. Derive HUD, music layers, path appearances and available actions from this state.
- Start with no HUD. Paint in each reservoir on acquisition. Show health on the first hostile action and the combo counter on the first valid chain. Show prompts with localized action names and current glyphs. Pair each pigment with a distinct shape or source symbol.
- Save at the brush reveal, each pickup, each completed exercise, the start of the deer encounter and the finished painting. If interrupted during a shot, resume at a stable beat. Persist the final colour before playing the restoration. Rebuild the same painting on retry.
- Ensure one Tabi is visible at a time. Use tree, crane, fox, koi and butterfly at the specified beats: the crane leads to the brush and lands beside it as the fox. Keep Tabi a fox during the red grove. Restore the fox between routes. Use the latest ribbon-free crane. Temporary model swaps may stand in for folding while prototyping.
- Use the seven linked images for framing, lighting and palette. Where details vary between images, follow the gameplay state and the project's existing character and brush assets.

## Acceptance checks

1. From a clean save, verify total opening silence, movement only, no visible brush and no HUD. Standing still never advances the opening.
2. Walk the entire trail without sprinting. Stop, backtrack and outrun Tabi. Verify that scenery persists and the sanctuary remains reachable.
3. Take the brush. Verify a single equipped brush, a continuous reveal and three readable exits. Test both watching and skipping the shot.
4. Complete Blue–Yellow–Red, Blue–Red–Yellow, Yellow–Blue–Red, Yellow–Red–Blue, Red–Blue–Yellow and Red–Yellow–Blue. Check each single pigment and each pair. The final world and available controls must agree across all six runs.
5. Leave a route after acquisition, reload and return. The pickup, music layer and reservoir must not duplicate. Complete each exercise with the recovery rules enabled.
6. Verify all six musical orders on headphones. Check the first silent frame, first note, loop alignment, immediate pickup sounds and steadily increasing energy.
7. Test a new player who misses every defensive cue and a veteran who rapidly depletes health. Both must reach the White lesson and keep control of the final stroke.
8. Finish once with each of the three choices. Confirm the deer and scroll reflect the chosen colour, the title appears only after hand contact, and the saved painting has no title or HUD.
9. Check remapped controls, long localized strings, reduced motion, pause and resume. Verify that no prologue restrictions survive the title handoff.
