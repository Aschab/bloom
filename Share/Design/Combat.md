# The hand and the brush
## Control contract
| Action | Gamepad | Keyboard |
|---|---|---|
| Move / camera | LS / RS | WASD / mouse |
| Red, yellow, blue | East B, North Y, West X | LMB, RMB, Q |
| Jump | South A | Space |
| Dodge, then hold to surf | RB | Shift |
| Goddess, once she has been met and the gold ring is full | LB | F |
| Lock / change | RS click / flick | MMB / wheel |
| Map, pause | View, Menu | Tab, Esc |

Colours, phrases, statuses and buffs are described in `Colour.md`. R Y B mean pigments, never physical button letters. Use action glyphs in prompts. All bindings remappable with conflict warnings. One press yields one action. No autofire or beat scoring. Sample edges before simulation. Queue the latest valid attack for 150 ms, ignore input carried from menus until released. Movement remains live.
 
## Locomotion and camera
One metre per unit. Ground acceleration 48 m/s², brake 65. Run 7 m/s, sprint 11 after 1.2 s continuous movement out of combat. Turn max 720°/s. Camera-relative input. Auto-step 0.35 m, slide above 48° slope. Soft separation against fodder, sweep against terrain and heavy cores. Jump at 10 m/s with gravity 25 m/s², 80 ms coyote grace. One air dodge per jump, and one stroke until Wings are owned (below). Air R dive radius 5 m at 145 damage, Y lift in 6 m circle for 70, B dash 8 m for 80. No air reset until landing.
 
Dodge 5 m over 0.32 s, immune [0,0.20). A blow that would land in the first 0.15 s of a dodge makes it perfect, once per dodge. It grants black ink for a few seconds, refresh only. Three sequential dodges, refill all after 0.8 s without starting one. Holding past dodge enters surf on ground at 16 m/s, steer 220°/s, no continued immunity. Release brakes. Jump retains momentum for 0.4 s. Attack exits surf with 3 m extra sweep, damage unchanged. The last colour shown sets the wake, default dry ink. Surf trails are cosmetic and sparsely sampled.

**After a hit** nothing can hurt her for 1 s, or 1.4 s after a heavy blow (`mercyMs`, `mercyHeavyMs`). Her colours drain to blank paper that pulses, and a paper ring at her feet runs out with the time left. Enemies hold new attacks until the ring is nearly gone, so protection never hides a blow that lands the moment it ends.

**In the air** a counter dives to the ground before it strikes, and neither a dodge nor a stroke keeps upward speed.
 
Camera defaults 8 m back, downward 25°, vertical FOV 55°. Above 20 threats within 16 m approach 12 m/40° over 0.6 s, return below 12 for 1 s. Exploration 6 m/18°. Boss frames player, nearest weak point and warning polygon up to 16 m/48°. Sphere cast to avoid walls, fade canopy, never invert controls. Manual yaw suspends recenter for 2 s. Free aim uses stick then facing, correct at most 12° towards densest visible group within reach. Lock officers within 24 m, release beyond 30 m or after 1 s occlusion. Dodge direction always manual.
 
## Moves that are bought
She starts with the phrases, the jump, the dodge, white and black. The rest is bought with ink on the colour wheel (`Run.md`) and shown there in a clip. The user's direction: more action game, fewer crowds for their own sake.

| Move | Buttons | What it does |
|---|---|---|
| **Wings**, two ranks | strokes in the air | two, then three strokes in one jump. Red ends the flight with a crash that hits 35% harder for every stroke before it. The third yellow or blue in the air is a finisher of its own. The first rank is the Serpent's gift |
| **Held breath** | two strokes, wait for the glint, strike | a finisher of its own for each colour. The brush glints after 0.34 s and stays ready until the colours are forgotten at 0.7 s |
| **Out of a dodge**, one for each colour | dodge, colour | Passing Flame whirls through them, Comet thrusts a long way, Rising Tide sweeps them into the air |
| **Held stroke**, yellow and blue | keep the button down | Sun Lance, a beam through everyone; Great Wave, as wide as a street |

- A move adds its colour to the phrase like any other stroke; one out of a dodge starts a new phrase.
- White has no button (below).
- Finishers for every upgrade that names them: the third stroke of a phrase, the third stroke in the air, and the one after a held breath.

## Being attacked, dodging and countering (in the game now)
Every threat answers three questions before it lands: **who** (the attacker glows red, a dab of ink hangs over it, a crescent at Sumi's feet points to it), **when** (a ring closes on her) and **what to press** (the ring turns gold, the weapon glints with its own sound and the dodge button appears beside her, about a quarter of a second before the blow). Hints can be turned off in Settings.

| Attack | Answer | Sign on the ground |
|---|---|---|
| Plain | dodge, then counter | black ink, straight white edge |
| Heavy | dodge only, it gives no ink for a counter | black ink, jagged white edge |
| No dodge helps | jump over it, or run out | rolling lines: jump. Solid black: run |
| Orb | strike it with its colours, or dodge | none: it is the one thing that flies in colour |

**Orbs** carry one, two or three primary colours and follow her slowly. A stroke takes the colours it is made of (a mixture both, white and black all), and each right one knocks the orb back. With the last colour gone it flies home and hurts whoever sent it. A colour it does not hold does nothing. Any guardian can use them: `orb1` to `orb7` in its `acts` name the colours (red 1, yellow 2, blue 4, added up), `orb` is any one, `orb8` any two, `orbs` one of each. The prologue teaches them; so far only the Wishing Doll uses them.

Signs have no colour, because all colours are hers. `blow` on a move in `Bosses.json` (`heavy`, `sweep`), or `=` `!` `~` before an act, says which kind it is.

- **An empty dodge**, away from nothing while something could strike her, leaves her sliding and open for 0.23 s, and the next one is dull for 0.75 s. Holding the button to ride the brush stays free.
- **Healing** in guardian fights is small on purpose: `relief` when a shell opens, `thirst` for what beaten soldiers give.
- **Perfect dodge:** time slows, colour drains to an ink wash, she leaves black ghosts, the brush is loaded with black.
- **Counter:** any colour while the brush is black. She dashes up to 9 m back at whoever attacked, or at the enemy the stick points to. An arrow shows the target.
- **Stagger:** everyone hit is stunned for 2.6 s, giants 3.2 s, those standing close 1.3 s. Stunned enemies turn pale, cannot attack and take half again as much damage. Bosses reel out of their move and lose about a fifth of their poise.
- **Beaten soldiers** fill with the colour that beat them, float for a moment and burst into ink of that colour. The drops fly to Sumi and give its short buff. Now and then something alive leaves with the ink. Each burst plays the next note of a scale.

Numbers are in `Combat.json` (`perfectMs`, `counterDash`, `daze...`) and `Bosses.json` (`reel...`).

## Fixed-step resolution
Resolve pause, death, Goddess, dodge, jump, primary in that order. A primed black overrides a plain attack. A colour whose held stroke is owned starts its normal stroke at once and goes over into the held one after 300 ms.
 
A colour adds one stroke to the phrase; the strike is the one named after the phrase in `Combat.json`. Timings are startup, active, recovery in ms, rounded up to 60 Hz ticks per segment. Deduplicate targets across the active sweep. The phrase advances at the first active tick even on a miss. Dodge cancels any grounded stroke and keeps the phrase. The next swing can cancel the final 35% of recovery. No damage or resources on cancelled startup. A phrase ends after three strokes or 2.5 s.

**Rivers** are too deep to wade, on every map. She stops at the bank, and a jump carries three metres at most. Riding the brush carries her over, and she may jump and strike from it on the way. Whoever lets go in the middle is back on the bank with a splash, unhurt. The bridges in the Valley are broken; the only whole one is on the way home in the prologue. Pools and the lake of the Wolf are shallow. Soldiers stop at the bank too, so a river is also a wall to breathe behind, except from Kappa, Toad and Lantern Ghost (`swims` in `Enemies.csv`). Whoever is thrown into a river is washed away and counts as beaten. The rules are in `Ford.cs`, the depth of the water in `Banks.cs`.

**White is a phrase.** Red, yellow and blue one after the other, in any order, always end in white, from the first day on. There is nothing to save up. Each of the six orders ends in a strike of its own (table below), and the pot of the button that would finish it turns white beforehand.

## Special actions
**White**, the six orders (`Combat.json`):

| Order | What happens | Good for |
|---|---|---|
| R Y B | a wide burst that throws everyone away, the strongest | getting free |
| Y B R | a white dragon through a long lane | a guardian that lies open |
| B R Y | a garden that pulls everyone in, three pulses | gathering a crowd |
| R B Y | roots that hold everyone around her | a breath |
| Y R B | two blows that lift | going on in the air |
| B Y R | a great half circle | a wall of shields |

Every soldier a white stroke beats returns 4 health, a giant 35: drops of light fly back to her. To a guardian that wants one colour, white counts as that colour; the strokes on the way there do not.

**Black.** Black consumes token. R Sever deals 280 in 8 m cone and breaks guards, Y Bind deals 140 within 9 m and roots for 2 s, B Vanish pierces 12 m for 215 after 0.25 s. Start 0.08 s, active 0.3 s, recovery 0.2 s. Air black plunges to ground then applies same effect. Ink does not overwrite primary memory.
 
**The Goddess** is the answer to a guardian or a crowd that is too much. She belongs to the chapter after the valley (`World.md`); until then only free painting has her. She is earned apart from white:
- **The gold ring** around the blossom closes only while five or more *different* buffs are at work, in 20 seconds with five and faster with more. With fewer it opens again, in 7 seconds. Every wound takes a quarter of it. So it asks for a spread of colours, kept up, without being hit. In tests an automated player that presses at random got her never in four minutes against 60 soldiers and one to four times against 300 (`graceColours`, `graceMs`, `graceLossMs`, `graceWound` in `Combat.json`).
- Full, the ring stays usable until it has lost a quarter.

She lasts 15 seconds:
- Rising heals 35% and strikes everything within 15 m.
- **Every stroke holds every colour**: armour, scales, cages and forbidden colours give way.
- **Strokes fly on** for 12 m with 45% of their damage. Reach +40%, damage +35%.
- **Everyone she beats heals her** by 14, she takes only 35% of any damage, and nothing throws her over.
- The bar in the middle shows what she gives and the seconds left. When the ring is full it pulses with the button beside it.
 
## Reactions
Sumi 1000 HP. Hit grants 0.45 s immunity. No repeated stun within 0.8 s. Fodder launch 1 s, drag 0.35 s, knockback 6 m. First two bodies struck by a launched target take 30 damage, no recursion. Poise breaks for 1.2 s then refills, bosses expose a weak point instead. Hit-stop once per swing, 25/55/80 ms light/heavy/finisher, 100 ms counter. Use presentation clock, cap total at 120 ms per 500 ms. Simulation timers and enemy strikes freeze together. Reduced impact mode disables camera impulse.
