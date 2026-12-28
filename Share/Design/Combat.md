# The hand and the brush
## Control contract
| Action | Gamepad | Keyboard |
|---|---|---|
| Move / camera | LS / RS | WASD / mouse |
| R, G, B | East B, South A, West X | LMB, RMB, Q |
| Jump | North Y | Space |
| Dodge, then hold to surf | RB | Shift |
| White modifier | LB + colour | E + colour |
| Goddess | LT + RT, three white charges | F |
| Lock / change | RS click / flick | MMB / wheel |
| Use / open reward | D-pad up | R |
| Map, pause | View, Menu | Tab, Esc |

R G B mean pigments, never physical button letters. Use action glyphs in prompts. All bindings remappable with conflict warnings. One press yields one action. No autofire or beat scoring. Sample edges before simulation. Queue the latest valid attack for 150 ms, ignore input carried from menus until released. Movement remains live.
 
## Locomotion and camera
One metre per unit. Ground acceleration 48 m/s², brake 65. Run 7 m/s, sprint 11 after 1.2 s continuous movement out of combat. Turn max 720°/s. Camera-relative input. Auto-step 0.35 m, slide above 48° slope. Soft separation against fodder, sweep against terrain and heavy cores. Jump at 10 m/s with gravity 25 m/s², 80 ms coyote grace. One air dodge and one air attack per jump. Air R dive radius 5 m at 145 damage, G lift in 6 m circle for 70, B dash 8 m for 80. Resolve mixture and harmony, leave grounded chain counters alone. No air reset until landing.
 
Dodge 5 m over 0.32 s, immune [0,0.20). A blow that would land in the first 0.2 s of a dodge makes it perfect, once per dodge. It grants black ink for a few seconds, refresh only. Three sequential dodges, refill all after 0.65 s without starting one. Holding past dodge enters surf on ground at 16 m/s, steer 220°/s, no continued immunity. Release brakes. Jump retains momentum for 0.4 s. Attack exits surf with 3 m extra sweep, damage unchanged. Last pigment sets wake, default dry ink. R maple, G grass, B wave, Y sparks, M blossom, C mist, W crane, K silhouette. Surf trails are cosmetic and sparsely sampled.

**After a hit** nothing can hurt her for 1 s, or 1.4 s after a heavy blow (`mercyMs`, `mercyHeavyMs`). Her colours drain to blank paper that pulses, and a paper ring at her feet runs out with the time left. Enemies hold new attacks until the ring is nearly gone, so protection never hides a blow that lands the moment it ends.

**In the air** a counter dives to the ground before it strikes, and neither a dodge nor a stroke keeps upward speed.
 
Camera defaults 8 m back, downward 25°, vertical FOV 55°. Above 20 threats within 16 m approach 12 m/40° over 0.6 s, return below 12 for 1 s. Exploration 6 m/18°. Boss frames player, nearest weak point and warning polygon up to 16 m/48°. Sphere cast to avoid walls, fade canopy, never invert controls. Manual yaw suspends recenter for 2 s. Free aim uses stick then facing, correct at most 12° towards densest visible group within reach. Lock officers within 24 m, release beyond 30 m or after 1 s occlusion. Dodge direction always manual.
 
## Being attacked, dodging and countering (in the game now)
Every threat answers three questions before it lands: **who** (the attacker glows red, a dab of ink hangs over it, a crescent at the girl's feet points to it), **when** (a ring closes on her) and **what to press** (the ring turns gold, the weapon glints with its own sound and the dodge button appears beside her, about a quarter of a second before the blow). Hints can be turned off in Settings.

- **Perfect dodge:** time slows, colour drains to an ink wash, she leaves black ghosts, the brush is loaded with black.
- **Counter:** any colour while the brush is black. She dashes up to 9 m back at whoever attacked, or at the enemy the stick points to. An arrow shows the target.
- **Stagger:** everyone hit is stunned for 2.6 s, giants 3.2 s, those standing close 1.3 s. Stunned enemies turn pale, cannot attack and take half again as much damage. Bosses reel out of their move and lose about a fifth of their poise.
- **Beaten soldiers** fill with the colour that beat them, float for a moment and burst into butterflies, petals, leaves, fish, birds, dragonflies or fireflies. Each burst plays the next note of a scale.

Numbers are in `Combat.json` (`perfectMs`, `counterDash`, `daze...`) and `Bosses.json` (`reel...`).

## Fixed-step resolution
Resolve pause, death, transformation chord, dodge, special, jump, primary in that order. Chord triggers on second shoulder down while first held and eligible, including during perfect dodge. Otherwise RB remains immediate. A primed black overrides a plain attack. Explicit white modifier can preserve black. No resources means a normal attack. Hold variant starts a normal primary immediately, then schedules one additional white follow-through at first legal recovery after 300 ms held if charged. Consume only on special start. Cancel pending hold on dodge, release before threshold, menu or interruption. Option to disable hold. No aerial white except a queued landing input.
 
For a primary, use the next step of that colour in Data/Techniques.json. Timings are startup, active, recovery in ms, rounded up to 60 Hz ticks per segment. Deduplicate targets across the active sweep. Advance at first active tick even on whiff. Dodge cancels any grounded primary. Next swing can cancel final 35% of recovery. No damage or resources on cancelled startup. Independent counters expire 2.5 s after last active tick of that colour, third wraps to first. R R B R must return to the red finisher with magenta. Special cinematics suspend timers. Most recent primary within 2.5 s modifies the next one, even across a finisher. Same colour remains pure.
 
| Ordered pair | Pigment | Extra effect on incoming strike |
|---|---|---|
| RB | M | Explode at dash origin after 0.35 s, 35% damage in 4 m |
| BR | M | Send a 3 m wide wave 9 m ahead at 35% |
| RG | Y | Each of first 4 targets splashes 20% within 2 m, once per victim |
| GR | Y | Draw targets 3 m inward before the red hit |
| BG | C | Current extends reach by 3 m |
| GB | C | Carry caught fodder to dash end |

Harmony uses a separate trailing queue. Append connecting primary colours, expire after 2.5 s inactivity, keep last three. If all differ, grant one white to cap three and clear queue even at cap. Whiffs cannot farm. White, black, procs and collisions never append. RGBRGB yields two. RGBR yields one. RRGB yields one. No timer ties to music.
 
## Special actions
White costs one. R Falling Heaven deals 540 within 8 m, G Sacred Garden pulls 12 m inward for 3 pulses of 115, B White Dragon travels 20 m hitting once for 400 in 3 m radius. Start 0.15 s, resolve over 0.6 s, recover 0.25 s. Immune during active only. Black consumes token. R Sever deals 280 in 8 m cone and breaks guards, G Bind deals 140 within 9 m and roots for 2 s, B Vanish pierces 12 m for 215 after 0.25 s. Start 0.08 s, active 0.3 s, recovery 0.2 s. Air black plunges to ground then applies same effect. Ink and white do not overwrite primary memory. Every soldier a white stroke beats returns 4 health, a giant 35: drops of light fly back to her.
 
Three white charges enable Goddess. Spend all on activation. For 15 gameplay seconds retain moveset, +40% reach and +35% damage, ground glide with teleport dodge using same invulnerability. No charge gain or re-entry until end. One 10 m seal burst for 400, visual stamp once. End on death without burst. Seal never overrides chosen boss finish.
 
## Reactions
Girl 1000 HP. Hit grants 0.45 s immunity. No repeated stun within 0.8 s. Fodder launch 1 s, drag 0.35 s, knockback 6 m. First two bodies struck by a launched target take 30 damage, no recursion. Poise breaks for 1.2 s then refills, bosses expose a weak point instead. Hit-stop once per swing, 25/55/80 ms light/heavy/finisher, 100 ms counter. Use presentation clock, cap total at 120 ms per 500 ms. Simulation timers and enemy strikes freeze together. Reduced impact mode disables camera impulse.
