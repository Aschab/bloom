# Guardian choreography
Every listed attack has authored anticipation, active window and recovery in Data/Bosses.json. Threat lines use a double outline, inward tick marks and directional audio. Lock geometry after anticipation minus 0.35 s. One hit per attack ID. Play patterns cyclically. Interrupt on phase threshold, clear pending hazards and projectiles, preserve overflow to next phase after first readable windup. One threshold per simulation step. Skip transitions after first viewing. No mandatory quick-time inputs.
 
## Guardians and the painting
Mini-bosses and bosses are the hard parts of the painting. Each owns one: it stays a bare silhouette on the canvas until that guardian is beaten, and the strokes that landed on it paint it, in the colours used. See `../Engineering/Painting.md`.

## In the game now
Where this section and the rest differ, this section is right. Health, timing, damage and move order live in `Assets/BloomGame/Resources/Data/Bosses.json`. The rules all guardians share are in `Core/Boss.cs`, `Core/Blight.cs` and `Core/Army.cs`, each guardian's own in one class in `Core/Guardians/`.

**One goal for every fight:** discover how to remove the black ink, expose the guardian, unleash everything.

**The Blight** (working name) is the black ooze that made them monsters. It is a shell: while it is closed the guardian loses no life at all, and there is always something to do about it. Each guardian has its own relation to it, and that relation is the riddle.

| Guardian | The Blight | First form | Second form | Third form |
|---|---|---|---|---|
| General | he commands it | black companies feed him: beat a company and a third of the shell breaks | they stand around him as a ring of parasols | a company charges: dodge late and it turns on him |
| Wolf | carries it in its fur | paint one part full, its Blight runs away as wolves: catch them before they are back | every part wants another colour | it jumps into soldiers |
| Serpent | spreads it through rivers | ride along its black river, any colour | each stretch in its own colour | the colours are mixtures |
| Jade Dragon | lets it circulate between two bodies | hit the drops on their way, or throw soldiers into them | warm drops need cool colours, cool ones warm | both ways at once |
| Moth | feeds on it | paint her meal, a crowd of soldiers, before she lands on it | not in the colour she tasted last | two tables |
| Weaver | builds with it | cut each thread in its colour | soldiers hold the threads | she ties herself to Sumi: ride circles around her |
| Monk | returns it | he throws strokes back: hit them again in the same colour | twice, and the colour changes | send it back through his own army, it grows with everyone it hits |
| Walking Mountain | buries itself beneath it | knock lanterns against its legs | let it come up beneath a crowd | the mud is dry: blue first, then a lantern |
| Eraser | is made of it | let it swallow painted soldiers: red, yellow, blue | orange, green, violet | all six |
| Heron | it listens through it | while its eye is open it answers every stroke with a stab nothing stops: hit it while it blinks | it blinks before it strikes | it never blinks. Its reflection lies in the water: strike that first |
| Peony Court | she has closed herself around it | three petals, three mixed colours | only the petal in front counts, and she turns | beaten soldiers leave pollen: strike it into her |
| Carp | carries it up the river | ride beside it and strike its flank | stand behind a gate and let it run into it | strike it out of the air |
| Lions | throw it to each other as a ball | strike the ball back in its colour; it bounces slowly at first, faster each time | send it to one, hit the other while it is stone | the ball glows in an open mouth: strike it in that colour |
| Great Wave | rolls it at you | strike a wave in its colour as it reaches you, or ride it: it rolls back | black waves between them cannot be struck: jump | its soldiers ride the waves and go back with them |
| Drowned Bell | tolls with it | strike on the beat | some beats are missing | drummers play against it: beat them, hold the beat |
| Lantern | hides in it | yellow ink makes light: hit what stands in it | seven lights, one throws a shadow | leave a light as bait, hit it while it eats |
| Mother of Whirlpools | drinks it with eight arms | paint an arm in the colour at its tip until it curls | colours swapped, arms uncurl | paint the soldiers she drinks, and she chokes |
| Salt Captain | trades in it | strike cannons towards his ship | his men hold them; return his shots | no powder: beat a soldier beside a cannon |
| Crowned Stag | roots of the wood feed its winter | paint each branch with the next season | seeds of beaten soldiers become traps | paint the trees that hold it up |
| Fox | wears it as nine masks | follow the one mask that glowed | nine soldiers in masks: the fox is the one that runs away | strike its fire through a gate of the same colour |
| Hill | sleeps under it | one great stroke while it breathes in | tire it: let it run, paint it blue | it walks towards noise: lead it into the rocks |
| Solar Falcon | only its shadow touches the ground | paint the whole shadow | put out burning feathers with the opposite colour | two shadows: throw soldiers up out of the real shade |
| Sundial | is time that it stopped | strike the stone under the shadow, three in a row | the hand turns back, stones have guards | beat soldiers beside a stone in its colour |
| Scarab | rolls it into a ball | strike the ball back over it | it burns: the opposite colour first | two balls: drive one into the other |
| Prism | is filled with it | turn mirrors, the light has the colour of the stroke | soldiers stand in the light | a mixed heart: two mirrors at the same time |
| Caravan | carries it as freight | break the wheels of the last wagon | beat its guards first | strike burning wagons back into the train |
| Snow Bride | it froze onto her | every colour freezes: use another each time | collect warmth from beaten soldiers and touch her | strike frozen soldiers into her |
| Brothers | each carries the other's | stand between them and leave late | one throws soldiers: let him hit his brother | paint red blue and blue red, both at once |
| Wind | has no body, only wears it | make it visible with paint, then hit it | too high: jump | strike the soldiers it carries into the middle |
| Empress | paints with it | she copies the last colour: use the opposite while she paints | she stole a colour: beat the court that carries it | six colours she has not seen |
| Dragon Dance | dancers carry it, it carries them | beat the dancers from the ends to the middle | in the colour of their cloth | run a circle until it bites its own tail |
| Hand | hangs from its fingers | jump and cut the puppet's strings, each in its colour | throw its puppets up and the strings tear | tied to it: run until the string is tight, then strike |
| Gambler | bets it on every hand | strike a card, it says what hurts him | a bet: do not get hurt until the hand is over | two rules, one hidden |

**Four stages.** *Discovery:* strokes on the shell do nothing or little, and it shows. After 13 seconds without progress Tabi says what to look at. *Execution:* the riddle, among attacks and soldiers. *Exploitation:* the shell bursts and it lies open for eight seconds. Nobody attacks, strokes are faster and wider, and every stroke becomes a rain of small hits (about 300 in one opening). *Transformation:* the shell grows back in a second or so, and the riddle has changed.
- The first opening cannot take more than three quarters of its life, so everybody sees at least one change.
- After the third form it stays in the third.

**It tells with its body,** never with a word like "immune":

| What was tried | What answers |
|---|---|
| Nothing gives way | black splash, a heavy muffled blow |
| A little | a small patch dissolves |
| Right | an eruption of colour and a koto |
| Nearly open | golden cracks under the ooze |
| Open | the shell explodes, the camera flies around it, the music reaches its climax |

**Armies are part of every answer:** as what feeds it, as bait, as ammunition, as something to throw, as a shield, as allies. Around a closed guardian there are always 30 to 60 soldiers; more come while it is open.

- The Blight takes the colour out of the land. Where a guardian stands, walks and strikes, the ground turns to grey cracked paper with wet black pools. Her strokes wipe that away, a burst and the last stroke most of all.
- Oni, Toad and the soldiers a guardian commands carry some as well (`foul` in `Enemies.csv`, `Agent.Black`). The deer of the prologue has it without a shell and still works by the old rule: less with every hit.

**Rules for every guardian**
- Nobody has to know colour theory. What fits is always shown under the health bar.
- Colour on a guardian only ever means "hit this with that colour". Warnings are black ink and white paper, see `Combat.md`.
- **It strikes back.** The wrong colour, or a stroke at the wrong time, is counted (`patience` in `Bosses.json`; the Heron counts to one). Then comes a blow that nothing stops, and each one until the shell opens hits harder. Strokes that hit a special soldier are never held against her.
- Everything else leaves a way out. What no dodge helps against can be jumped or left in time, and a shape of paint never lays two such areas at once. A test plays all guardians and checks this.
- An orb in primary colours flies after her and wants all of them (`Combat.md`). Only the Wishing Doll of the prologue has them so far. They are made for later guardians too: `orb` in the `acts` of a move.
- Special soldiers are larger, take half again as much, carry a white seal with a black drop, and a thread of ink ties them to their guardian.
- Whatever is right sounds the same everywhere: one koto chord for a big step, one stroke of the taiko for a small one.
- A counter makes any guardian drop its move and takes a twentieth of the shell. It helps everywhere and solves nothing alone.
- What is left of the old fights: the General's prison of ink and his sequence, the Serpent's rush that its own colour stops dead, the spiral, the Wolf's heart and shaking fur. The General's armour, his forbidden colour and the Serpent's hardened scales are gone: the shell does their work.

**Guardians on their own.** Title, *Guardians*: all thirty-three, by world (the Valley's three and the thirty of `Bosses.md`), in any order and wash, with everything Sumi can learn. After each fight there is a page with time, first opening, number of openings, best combo, and a verdict (keep, needs work, drop). The fights are kept in `trials.json` and as a table in `trials.csv` beside the save files. Thirty of the bodies are stand-ins built from simple shapes (`Game/Puppets.cs`, `Game/Troupe.cs`), and those thirty borrow maps, music and roars from the first three.

**Wardens.** The 24 guardians that came last are one kind (`Core/Guardians/Warden.cs`): a class holds only the riddle, and every attack is a list of `acts` in `Bosses.json` (`lane`, `lanes5`, `fan`, `disc`, `leap`, `rush`, `hunt5`, `hull`, `slam`, `ring2`, `doors`, `star`, `spin`, `close`, `rain7`, `rows`, `grid`, `jaws`, `wave`, `waves`, `spot`, `bloom14`, `spray`; the number says how many). What lies or flies in the field is a `Thing`, drawn by its kind in `FieldView.cs`. What a riddle says (`Say`) gets its sound and look from one row in `Answers.cs`: grand, good, small, bad or an omen.

**Shapes of paint.** Like Tabi, a guardian can dissolve and come back as something else. All but the Heron do; the General, the Serpent, the Wolf and the Walking Mountain have pictures of their own, the others are a whirl of paint with the pieces they are made of (`Core/Guises.cs`, `Game/GuiseView.cs`; in `Bosses.json` a move with `guise`).
- Nothing can hurt it then: its bar turns grey, and it only attacks. The bar below shows how much longer the shape holds.
- It ends by itself after 9 to 14 seconds. Perfect dodges, counters and ridden waves tear it apart sooner, and then a third of the shell goes with it. Dodging well roughly halves the time.
- *The Edict:* the General becomes a brush and writes a sign on the field, stroke by stroke. Then every stroke burns at once. Stand where the paper is white. A stroke dodged at the last moment is smudged and does not burn.
- *The Flood:* the Serpent becomes the river. Waves cross the field: jump, or ride through on the brush.
- *The Swallowed Moon:* the Wolf hangs in the sky. Beams, rings and lanes of moonlight, and at the end it falls on her.
- *Under the Ground:* the Walking Mountain digs itself in and follows her. Coming up under a crowd chokes it.

**Three washes** are the difficulties. The second opens when the valley is finished, the third when it is finished on the second; a new scroll then asks how dark the ink is. Numbers are in `washes`; in a pattern `2:flood` means "only from the second wash".

| Wash | Health | Damage | Time between attacks | Ink | New |
|---|---|---|---|---|---|
| First | 100% | 100% | 100% | 100% | |
| Second | 120% | 100% | 85% | 150% | one more attack in each form, crossing coloured waves, an eclipse with one safe spot |
| Third | 140% | 110% | 70% | 220% | another one, the Serpent changes its colour late, the moon calls shadow wolves |

The first wash should take an average player three to five tries (the user's goal). `might` in `Bosses.json` says how hard everything of a guardian hits and `yields` how much of the shell each right thing takes; both only exist to make the guardians equally hard.

Not built yet: lily pads in the eclipse phase, and the other guardians proposed in `Bosses.md`.

## River Serpent
Jade antlers, flowing water mane, moon scale behind the jaw. Patrol a figure eight through (−38,−26), (35,5), (−36,20), (35,−18) at 7 m/s. Engage within 20 m. Ground contact hurts only during signalled attacks. Only head and three marked coils take damage. Deduplicate across volumes. On reaching patrol boundary redirect through player. Sample head at 4 Hz for last 12 s.
- First half. Ribbon rush locks a 24 × 4 m lane, then head rests at endpoint. Tail sweeps a 120° fan of radius 9. Dodge through the tip or jump. Head remains hittable from ground.
- Half HP. Shed first scale and queue evolution. Reflect the rush lane after 0.7 s with a separate visible dashed outline. Coil constricts a 10 m ring towards centre. Use blue to cross, jump or evade. Broken poise exposes head for 3 s at ×1.35 damage. No immunity required.
- At zero, offer the last stroke. Convert route into river. Release second evolution. If path includes bridge, add reflected lanterns. Use fallback curve for extremely short paths.
 
## Moon Devourer
![Blue vs claw](../Art/GirlBlue.png)
Giant white wolf with eclipse in chest. It has watched from the ridges since arrival. Never rely on striking a floating collider. Project weak points to accessible paw, lake and lowered muzzle. One active target group. 
1. **Hunt, 100–65%.** Paw splash marks 6 m circle, exposes paw. Crescent sweep arcs across 15 m, jump or dodge. Howl summons 12 silhouettes with two attack tokens maximum and no new summons until gone. Approach for a low bite, leaving nose accessible. Black counter breaks 40% of poise.
2. **Eclipse, 65–30%.** Ink floods sky. The wolf swallows the moon. Three dim lily pads at 12 m intervals light on any hit, restoring colour. Every lit pad adds 1 s next stagger duration, never necessary for progress. Alternate paw and crossing lanes, then expose chest reflection at lake centre. Lanes 5 m wide, second crosses 1 s later. Safe quadrants remain. 
3. **Reflection, below 30%.** Reflected claw follows real one 0.85 s later on mirrored X with separate warning. Perfect evade of either exposes heart for 3 s. Every pair ends with a 4 s grounded opening regardless. Consume no further adds. Keep hazard contrast independent of colour grade.
 
## The last stroke
A guardian at zero health kneels and the world waits. Three small scrolls unroll, one for each attack button, each with a painted preview: how will you remember it? There is no time limit, and whatever button was being hammered is ignored for 1.3 s. Rules in `Core/Finale.cs`, data in `finales` of `Bosses.json`.

| Button | Colour | Why |
|---|---|---|
| Red | the one used most in this fight | |
| Blue | the one across the wheel from it | |
| Yellow | the third, always for a reason that is written under it | never hit: white. Very close: violet. Many counters: black. The second most used, the guardian's own, the colour of the hour, or one never used |

**How it plays** is drawn separately from eight stagings: Wind, Dusk, Rain, Tide, Snowfall, Blossoms, Thunder, Lanterns. Each has its own pose, camera, weather, sky and strokes, and each likes a kind of fight: counters call the rain, surfing the wind. Ways, colours and reasons that were offered in the last fights come back less. The deer only gets the gentle ones.

The guardian fills with the chosen colour and falls apart into it. The choice stays in the profile: it colours that guardian on the chapter scroll, and it is the strongest mark in the painting of the run.

A new staging is one entry in `finales` (shots, strokes, weather, sun), one picture in `scenes` and one pose in `moves.py`.

## Wolf damage contract
Outside transitions and the last stroke the Wolf always has a grounded target. Use nearest planted paw in Hunt, chest reflection in Eclipse, foreground mirror paw in Reflection. Use a 3 m radius, project within 9 m of player on move start, freeze through recovery and show a small ink rim. Damage ×0.75 while attacking, ×1 during recovery, ×1.35 during explicit heart windows or a 3 s poise break. Highest multiplier wins. One attack may damage the Wolf once across all hit volumes. During the heart move the 4 s recovery is an explicit opening. Eclipse pads extend only the next break then fade. Last grounded X is sampled on lethal resolution even for airborne or delayed finishes. Lock that position before the choice window. Review duration after first timed run.
