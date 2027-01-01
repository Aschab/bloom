# A run and what stays
Sumi grows in one way only: with ink, on the colour wheel, for good. There are no cards or other upgrades inside a run (the user's decision, `Notes/2026-12-30-night.md`). Prices and effects are in `Resources/Data/Wheel.json`, the rules in `Core/Wheel.cs`, the styles and strikes in `Combat.json`.

## One run
- The prologue comes before the first run (`Prologue/The_First_Stroke.md`). After that three chapters make one run: the pass, the river and the lake, in any order (`Valley.md`). They paint one picture together. She enters the next one with at least 80% health.
- Those three are one chapter of the journey, the scroll that opens after the prologue, after a finished run and from the title. The chapters after it are not built (`World.md`).
- Every cleared place saves. After a fall the player goes on from the last one, or gives the scroll up. Ink and everything bought stay either way.
- The three maps come in an order drawn from the seed of the run (`WorldDef.Route`). The soldiers grow stronger with the place in that order, the guardians are as strong as ever. All three strokes mix from the start (`Colour.md`). The Serpent leaves her leap: the first rank of Wings, free.

## Ink
What beaten enemies leave. A banner gives 30 more, a well 40, a tree 50. A hidden jar gives twice that, a hidden scroll four times, a guardian five times. Free painting earns none. In tests an automated player who wastes no time earned about 550 in the pass, 1100 at the river and 690 at the lake.

Darker washes leave more: half as much again in the second, 220% in the third (`Guardians.md`).

## The colour wheel
It opens after the prologue, with enough ink for a first colour, between two chapters, after the last one and from the title. Twelve colours in a ring, white and black in the middle, Sumi herself below them. Whatever is chosen shows a short clip of itself, with the buttons lighting up as they are pressed.

| Group | What it is | Price |
|---|---|---|
| Boost | three ranks for each colour: 6% more damage and a stronger buff | 160, 420, 950 for a primary, up to 300, 700, 1500 for a mixture |
| Moves | new strokes with their own button (below) | 380 to 500 |
| Its strokes | how a primary behaves. Four for each, **one in use** | 520 |
| Its ink | what a colour does to enemies and to her. Two or three for each, **one in use** | 340 to 600 |
| Sumi | life (four ranks), wings (two), held breath, light feet, fast ink | 160 to 1700 |

**The ramp.** Every purchase makes the next one 3% dearer (`grow`). The 101 purchases cost 60 000 ink before that and about 178 000 with it. A first run leaves about 2300, enough for a handful of things, never for one of each. So a build is chosen, and filling the wheel is the work of a whole game. Changing between owned variations is free, and a variation can be set aside.

**What has to be earned first.** Some rows are pale and say after whom they open (`after` in `Wheel.json`):

| After | Opens |
|---|---|
| The General | Crimson Cyclone, Reed Bed, Current, Passing Flame, Sun Lance, Held Breath |
| The Serpent | Tremor, Deep Root, Cloud Step, Comet, Rising Tide, Great Wave, light feet, Wings |
| The Wolf | Falling Sun, Lotus Heart, Dewpoint, the third ink of orange, green, purple and white |
| The Wolf in the second wash | Summit, Lake Garden, Deep Water, the third ink of magenta |

Later guardians each open one thing of their own (`Bosses.md`).

**Strokes to choose from**

| Red | Yellow | Blue |
|---|---|---|
| Crimson Cyclone: the finisher spins three times | Reed Bed: holds soldiers in place | Current: a second current follows |
| Falling Sun: the finisher drops a sun a moment later | Deep Root: finishers pull and heal | Deep Water: much wider, lifts everyone |
| Tremor: every stroke sends a wave ahead | Lake Garden: finishers leave a garden that hurts | Cloud Step: hits give dodges back |
| Summit: heavier, breaks guards and giants | Lotus Heart: heals for each soldier hit | Dewpoint: every stroke bursts again |

**Moves:** see "Moves that are bought" in `Combat.md`.

Profiles from before a change keep what they own. When the wheel was rebuilt they kept their worth too: what had no equal on the new wheel was paid back in ink, and whoever had finished a chapter owns the first Wings.

## Later
- Forks on the journey: a choice of ways, each with three guardians from a large selection.
- New moves and styles come with new worlds. Buying must keep changing how she plays, not only how hard she hits.
