# Progress

**Now:** the prologue and the rivers after the user's last playtest (`Share/Design/Notes/2026-12-31.md`, end). Lights run from the pool to every colour, hundreds of leaves and fireflies circle Sumi, colour runs out from her once she has used it and lights the lanterns, a koto answers. The brush forgets its colours after 0.7 s. On every map rivers flow and only the brush crosses them. It waits for the user to play it.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- **Prologue** "The First Stroke": black water, Tabi's fox, the brush, three pigments at the end of three paths, in any order, the deer, the first painting. It can be skipped, and played again from the journey or the pause menu.
- **The journey:** the prologue and the Valley can be played; the paths after them are white paper.
- **The Valley, one run, is three maps:** the Banner Pass (General), the Dry River (Serpent), the Sleeping Lake (Wolf). In each, two of three quests open the way (`Valley.md`).
- **The last stroke:** eight stagings in fourteen colours, rare to repeat (`Guardians.md`).
- **Combat:** 39 three-colour phrases, up to three strokes in one jump, finishers after a held breath, strokes out of a dodge, held strokes, white, black, the Goddess (`Combat.md`).
- **The colour wheel:** 69 upgrades, 12 of them ways to strike with a primary, one in use per colour, each shown in a clip (`Run.md`).
- **Music:** seven songs in stems, cut into parts that loop until the next is wanted (`Presentation.md`).

## Checked
- 126 rule tests pass, 27 of them new: only the brush crosses a river on any map, soldiers stop at the bank, whoever is thrown in is beaten, the brush forgets after 0.7 s, automated runs still finish. The real game was driven with a simulated controller, silent: the whole prologue, lessons, rivers, a run through all three guardians, the wheel, painting, bug reports, an older save. No failures.
- Filmed and looked at: all three colours of the prologue from the pool to the way home, rivers on the pass and the Dry River, the hint at the bank at 1280x800.
- Nobody has judged yet: the sound of the koto (computed, compared with the plucked strings of the songs only by numbers) and of the river, whether 0.7 s is right, whether the held breath can still be hit, whether crossing rivers in a fight is fun.
- M4 Pro at 1920 wide, median ms a frame: pass 5.3, river 5.4, crowd of 300 6.4, prologue 5.7 to 8.0 (about 1 more than before), up to 10.5 at the 99th percentile. Not measured on a mid-range PC or Steam Deck.

## Decisions
- The prologue and the three guardians are the long tutorial. The real challenge starts with the later worlds (`World.md`).
- Growth is permanent and only on the wheel. A run is a journey and a painting, not a build.

## Waiting for the user
- Play the round and say how it feels.
- Which later world comes first.
- Should scrolls where she falls hang in the gallery too? Today only winning ones do.
- Paintings of the deer and the General (`Share/Art/PROMPTS.md`); stand-ins hang there now. A sound for `poised`, the glint of the brush.
- 3D models, best first: the six small enemies, Satchel, GoddessStaff, SerpentBody, SerpentTail, SerpentClaw (`Share/Models/README.md`). For the prologue: the deer, a maple, a great cedar.

## Next
1. Fix what the playtest shows, then tune prices, map size and difficulty.
2. Carry the look and pace of the prologue into the chapters: arrivals, guardians, endings.
3. The first chapter after the Valley: paths, three guardians from a selection, guardians that do not depend on their map. The last chapter pairs beaten guardians (`World.md`).
4. The Goddess model, then a better Wolf. Button rebinding. Time it on Windows and Steam Deck.

## Open risks
- Without cards one run is much like the next, apart from the map. If that is felt, runs need another source of surprise.
- Long fights leave dense plants and colour; the girl can still be hard to find.
- White pigment is weak on cream paper.
- The held breath has only 0.36 s now that the brush forgets after 0.7 s.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
