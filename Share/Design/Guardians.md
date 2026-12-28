# Guardian choreography
Every listed attack has authored anticipation, active window and recovery in Data/Bosses.json. Threat lines use a double outline, inward tick marks and directional audio. Lock geometry after anticipation minus 0.35 s. One hit per attack ID. Play patterns cyclically. Interrupt on phase threshold, clear pending hazards and projectiles, preserve overflow to next phase after first readable windup. One threshold per simulation step. Skip transitions after first viewing. No mandatory quick-time inputs.
 
## Guardians and the painting
Mini-bosses and bosses are the hard parts of the painting. Each owns one: it stays a bare silhouette on the canvas until that guardian is beaten, and the strokes that landed on it paint it, in the colours used. See `../Engineering/Painting.md`.

## In the game now
Health, timing, damage and move order live in `Assets/BloomGame/Resources/Data/Bosses.json`; each guardian's rules are one class in `Core/Boss.cs`.
- Guardians arrive as grey ink. Each hit washes the nearest part of the body in the brush's colour, so the player paints them.
- Warnings on the ground: red means dodge, orange with rolling lines can be jumped, blue is a mirrored attack.
- General: slash, double slash, leap, order (calls a charge). Serpent: rush, tail, mirrored rush, coil. Wolf: paw, sweep, howl, bite, crossing lanes, reflected claws, and a moment with the heart open.
- The Wolf howls in every phase and calls two files of 12, so the crowd never runs out.
- A counter makes any guardian reel: it drops its move, stands open for a little over a second and loses about a fifth of its poise.
- The final stroke waits for one colour, or two quick ones for a mixture, and falls back on the most used colour.
- Not built yet: lily pads in the eclipse phase, evolutions from the Serpent's scales.

## River Serpent
Jade antlers, flowing water mane, moon scale behind the jaw. Patrol a figure eight through (−38,−26), (35,5), (−36,20), (35,−18) at 7 m/s. Engage within 20 m. Ground contact hurts only during signalled attacks. Only head and three marked coils take damage. Deduplicate across volumes. On reaching patrol boundary redirect through player. Sample head at 4 Hz for last 12 s.
- First half. Ribbon rush locks a 24 × 4 m lane, then head rests at endpoint. Tail sweeps a 120° fan of radius 9. Dodge through the tip or jump. Head remains hittable from ground.
- Half HP. Shed first scale and queue evolution. Reflect the rush lane after 0.7 s with a separate visible dashed outline. Coil constricts a 10 m ring towards centre. Use blue to cross, jump or evade. Broken poise exposes head for 3 s at ×1.35 damage. No immunity required.
- At zero, open Final Stroke. Convert route into river. Release second evolution. If path includes bridge, add reflected lanterns. Use fallback curve for extremely short paths.
 
## Moon Devourer
![Blue vs claw](../Art/GirlBlue.png)
Giant white wolf with eclipse in chest. It has watched from the ridges since arrival. Never rely on striking a floating collider. Project weak points to accessible paw, lake and lowered muzzle. One active target group. 
1. **Hunt, 100–65%.** Paw splash marks 6 m circle, exposes paw. Crescent sweep arcs across 15 m, jump or dodge. Howl summons 12 silhouettes with two attack tokens maximum and no new summons until gone. Approach for a low bite, leaving nose accessible. Black counter breaks 40% of poise.
2. **Eclipse, 65–30%.** Ink floods sky. The wolf swallows the moon. Three dim lily pads at 12 m intervals light on any hit, restoring colour. Every lit pad adds 1 s next stagger duration, never necessary for progress. Alternate paw and crossing lanes, then expose chest reflection at lake centre. Lanes 5 m wide, second crosses 1 s later. Safe quadrants remain. 
3. **Reflection, below 30%.** Reflected claw follows real one 0.85 s later on mirrored X with separate warning. Perfect evade of either exposes heart for 3 s. Every pair ends with a 4 s grounded opening regardless. Consume no further adds. Keep hazard contrast independent of colour grade.
 
## Final Stroke
At lethal damage freeze hostile AI and give 4 s real play time, suspend in menus. Show a preview ring with last direct pigment. First primary previews its pure colour, second within 0.8 s commits the mixture or same primary. Single settles on timeout of pair. Explicit white or black can spend earned resources immediately. Perfect evades during final phase bank an extra cosmetic black finish choice until encounter end (RB). No input picks highest accumulated direct damage pigment, tie latest then R. Never let a passive steal intent. Use last grounded contact X for the Wolf. Track pigment histogram throughout. Save subject once then play reveal. If player and boss would die on same tick resolve player strikes first, cancel incoming on final stroke.

## Wolf damage contract
Outside transitions and Final Stroke the Wolf always has a grounded target. Use nearest planted paw in Hunt, chest reflection in Eclipse, foreground mirror paw in Reflection. Use a 3 m radius, project within 9 m of player on move start, freeze through recovery and show a small ink rim. Damage ×0.75 while attacking, ×1 during recovery, ×1.35 during explicit heart windows or a 3 s poise break. Highest multiplier wins. One attack may damage the Wolf once across all hit volumes. During the heart move the 4 s recovery is an explicit opening. Eclipse pads extend only the next break then fade. Last grounded X is sampled on lethal resolution even for airborne or delayed finishes. Lock that position before the choice window. Review duration after first timed run.
