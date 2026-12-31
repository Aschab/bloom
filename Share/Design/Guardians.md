# Guardian choreography
Every listed attack has authored anticipation, active window and recovery in Data/Bosses.json. Threat lines use a double outline, inward tick marks and directional audio. Lock geometry after anticipation minus 0.35 s. One hit per attack ID. Play patterns cyclically. Interrupt on phase threshold, clear pending hazards and projectiles, preserve overflow to next phase after first readable windup. One threshold per simulation step. Skip transitions after first viewing. No mandatory quick-time inputs.
 
## Guardians and the painting
Mini-bosses and bosses are the hard parts of the painting. Each owns one: it stays a bare silhouette on the canvas until that guardian is beaten, and the strokes that landed on it paint it, in the colours used. See `../Engineering/Painting.md`.

## In the game now
Where this section and the rest differ, this section is right. Health, timing, damage and move order live in `Assets/BloomGame/Resources/Data/Bosses.json`; each guardian's rules are one class in `Core/Boss.cs`.

**The corruption**
- What made them monsters is black ooze. At the start of a fight it covers a guardian almost whole: it creeps, drips, grows strands that lash when it attacks, and yellow eyes look out of it. The clean guardian underneath is what the player brings back.
- It gets less with every hit that costs health, never more. The parts that are painted come clean first. At a fifth of its strength only patches are left, and when it kneels for the last stroke all of it has slid off.
- It takes the colour out of the land. Where a corrupted guardian stands, walks and strikes, the ground turns to grey cracked paper with wet black pools, plants wither and props turn to ash. The cleaner it is, the smaller the area its blows drain.
- Her strokes wipe that away. The pools dry in nine seconds; the grey stays until it is painted over (or two and a half minutes pass). The last stroke sends its colour over all of it.
- One system for everyone: `Boss.Foul` and the column `foul` in `Enemies.csv` say how much somebody carries, `GooView.cs` draws it. Oni and Toad have it; any other enemy gets it by a number in that column. The deer of the prologue has it too.
- It changes no rule: no damage, no slower steps. Warnings, the colours a guardian asks for, the Wolf's heart and the General's plates always stay visible through it.

**Rules for every guardian**
- Any colour does 100%. A fitting colour does 150%. The perfect answer does 250% and shakes its poise. Only a colour it has hardened against does less (60%).
- Nobody has to know colour theory. What fits is always shown: on the armour, above the head or under the health bar, and a mixture shows the two colours it is made of. Tabi explains it the first time, and again to somebody who struggles.
- Each guardian calls its own minions: the General a War Drummer with his spearmen, the Serpent Kappas, the Wolf Shadow Wolves with its howl.
- Moments that ask for a colour are short, announced, and always have another way out.
- Warnings on the ground: red means dodge, orange with rolling lines can be jumped, blue is a mirrored attack.
- A counter makes any guardian reel: it drops its move, stands open for a little over a second and loses about a fifth of its poise.
- Every hit washes the nearest part of the body in the brush's colour. The last stroke is chosen from three (below).

**The General: order.** Three pieces of painted armour, each in another primary colour, and a chest under them.
- A piece breaks to its own colour. Without the helmet he calls no more spearmen, without the shoulders he reaches less far, without the gauntlets he is slower. The bare chest takes 25% more.
- *Fan:* forbids the colour used last for nine seconds. Using it brings a quick slash, which counts double when countered.
- *Prison:* six walls of ink close around her. Two strokes of a wall's colour, or any six, break it. He leaps into the middle after 4.6 s.
- *Sequence* (second half): he shows three strokes. Painting the same three breaks him.
- Beaten, he turns into an unfinished white drawing.

**The River Serpent: flow.**
- *Rush:* its head shows a colour. A stroke of that colour stops it dead. Dodging works as always.
- *Scales:* they harden for 15 s against a colour used too often. The opposite colour, or white, shatters them.
- *Spiral* (second half): it coils up and sends out four coloured waves with an opening. Go through the opening, jump, or surf in the colour of the wave. In the middle its head lies open.

**The Moon Devourer: saturation.**
- Paint stays where it was put: claws, legs, eyes, tail and back. Bare parts take 150%. Covered claws hit softer, covered legs are slow, covered eyes aim badly, a covered tail sweeps less far.
- *Shake:* when everything is covered it throws all the paint off, and loses 6% of its life. Its colours decide what flies: red bursts, yellow lines, a blue wave to jump.
- The heart still opens. All three primary colours into it break the Wolf.
- It howls in every phase and calls two files of 12.

**Shapes of paint.** Like Tabi, a guardian can dissolve and come back as something else. Every second round of its attacks it does (`Core/Guises.cs`, `Game/GuiseView.cs`; in `Bosses.json` a move with `guise`).
- Nothing can hurt it then: its bar turns grey, and it only attacks. The bar below shows how much longer the shape holds.
- It ends by itself after 9 to 14 seconds. Perfect dodges, counters and ridden waves tear it apart sooner, and then the guardian falls out of it broken. Dodging well roughly halves the time.
- *The Edict:* the General becomes a brush and writes a sign on the field, stroke by stroke. Then every stroke burns at once. Stand where the paper is white. A stroke dodged at the last moment is smudged and does not burn.
- *The Flood:* the Serpent becomes the river. Waves cross the field: jump, or ride through on the brush.
- *The Swallowed Moon:* the Wolf hangs in the sky. Beams, rings and lanes of moonlight, and at the end it falls on her.

**Three washes** are the difficulties. The second opens when the valley is finished, the third when it is finished on the second; a new scroll then asks how dark the ink is. Numbers are in `washes`; in a pattern `2:flood` means "only from the second wash".

| Wash | Health | Damage | Time between attacks | Ink | New |
|---|---|---|---|---|---|
| First | 100% | 100% | 100% | 100% | each changes shape only after its first part |
| Second | 135% | 130% | 85% | 150% | the General and the Serpent change shape from the start, crossing coloured waves, an eclipse with one safe spot |
| Third | 175% | 165% | 70% | 220% | the General's shape paints a lost piece of armour back, the Serpent changes its colour late, the moon calls shadow wolves |

Not built yet: lily pads in the eclipse phase, and the guardians of the later worlds. Thirty of them are proposed in `Bosses.md`.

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
