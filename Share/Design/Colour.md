# Colour
Source: the user's notes in `Notes/2026-12-30.md`. This file says how the game does it. Numbers live in `Combat.json`.

## Rule in one sentence
**Order picks the technique, proportion picks the colour.** Three presses make one phrase, then a new one begins.

| Letter | Colour | Made of | On enemies | Buff for Sumi, 5 s |
|---|---|---|---|---|
| R | Red | R | bleeding | more damage |
| Y | Yellow | Y | dazzled, cannot attack | faster strokes |
| B | Blue | B | slowed | shorter recovery |
| O | Orange | R + Y | bursts when beaten | wider strokes |
| G | Green | Y + B | rooted | slow healing |
| P | Purple | R + B | takes more damage | critical hits |
| V | Vermilion | 2R + Y | burning | life for hits |
| A | Amber | 2Y + R | lightning jumps on | faster running and surfing |
| H | Chartreuse | 2Y + B | poison that spreads | more ink |
| T | Teal | 2B + Y | frozen | a shield for one small blow |
| I | Indigo | 2B + R | pulled together | longer perfect dodge |
| M | Magenta | 2R + B | damage passes to neighbours | phantom strokes |
| W | White | R + Y + B | staggered, cleansed | healing |
| K | Black | perfect dodge | stunned | stronger counters |

Red is heavy and wide, yellow quick and precise, blue flowing and moving. A mixed stroke takes its weight from the button pressed and its magic from the colour shown.

## Buttons
Colours sit where an Xbox pad has them: **B red, Y yellow, X blue, A jump**. Keyboard: left click red, right click yellow, Q blue, Space jump.

## Phrases
| Stroke | Same colour | Mixed |
|---|---|---|
| First | R, Y, B | |
| Second | RR, YY, BB | RY YR orange, YB BY green, RB BR purple |
| Third | RRR, YYY, BBB | RRY RYR YRR vermilion, YYR YRY RYY amber, YYB YBY BYY chartreuse, BBY BYB YBB teal, BBR BRB RBB indigo, RRB RBR BRR magenta, all six orders of R Y B white |

Each of the 39 has its own animation (`clip`) and its own look (`draw`, a short list of brush shapes). A phrase is forgotten 0.7 s after its last stroke, and the next one starts pure: red, a wait, then blue is blue. The small pots beside the three large ones shrink as that time runs out. Dodging does not break it.

## Learning colours
- **In the prologue** she finds the three pigments one by one, in any order, and mixes the first two of them.
- **From the first chapter:** the second stroke mixes. The third stays pure.
- **After the General:** the third stroke mixes too, white included.
- White charges (three different colours landed in a row) and black counters work at every tier. A charge turns the end of the next phrase white (`Combat.md`).
- **The Goddess** comes after the valley. Five different buffs at once call her.

What was learned stays for every later run.

## Ink from the beaten
A beaten soldier bursts into ink of the colour that beat it, and the ink flies into her brush as long strokes, like the ones she paints with. It gives that colour's buff for five seconds. More kills refresh the time and never raise the strength. Different colours add up. Draining drops under the health bar show them.

The same ink is the currency of the colour wheel, where each primary has four ways of striking and every colour two or three kinds of ink to choose from (`Run.md`). It is kept between runs, also after a fall.

## Land without colour
Guardians and big enemies drain the land where they walk and strike (`Guardians.md`). Every stroke of hers gives it back, in the colour of the stroke. A big enemy that falls, a banner won or a well filled clears the ground around it.

## Damage against guardians
Ordinary strokes 100%, a colour that suits the moment 150%, a perfect answer 250% and a stagger. Everything can be won with any colour. A check that demands one colour is short, announced and shown by Tabi.
