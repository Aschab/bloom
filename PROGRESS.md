# Progress

**Now:** second round on the prologue after the user played it (`Share/Design/Notes/2026-12-31.md`); it waits for them to play it to the end. They had all three colours but the deer never came, because each colour also has a task the game did not show. Now a place closes until its task is done, the task glows and is counted, and their save goes straight on to the deer. Steps sound on water, Sumi runs with free arms before she has the brush, and the music is a tenth slower: the user decides whether it stays or new music comes. They have not yet said how the round before feels: music that grows with each chapter, hints instead of lessons in boss fights, moves bought on the wheel instead of cards.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- **Prologue** "The First Stroke": black water, Tabi's fox, the brush, three pigments at the end of three paths, in any order, the deer, the first painting becomes the title. It can be skipped, and played again from the title or the pause menu.
- **One run is three chapters:** the Banner Pass (General), the Dry River (Serpent), the Sleeping Lake (Wolf). In each, two of three quests open the way (`Valley.md`).
- **Combat:** 39 three-colour phrases, up to three strokes in one jump, finishers after a held breath, strokes out of a dodge, held strokes, white, black, the Goddess (`Combat.md`).
- **The colour wheel:** 69 upgrades, 12 of them ways to strike with a primary, one in use per colour, each shown in a clip (`Run.md`).
- **Music:** seven songs in stems, cut into parts that loop until the next is wanted (`Presentation.md`).

## Checked
- 89 rule tests pass, among them that nobody can leave the paths of the prologue, or a place before its colour is used. The real game was driven with a simulated controller, silent: prologue (also from a save like the user's), lessons, a run through all three guardians and the wheel, painting, bug reports, a save from an older version. No failures at the end.
- Filmed and looked at: the prologue (again after the rework), the pass, the lake, every new move, the wheel.
- Nobody has judged yet: the pace of the prologue, how the music feels in play, whether the new moves are fun, whether prices are right.
- The prologue's music was rendered to files and measured: no gaps, no clipping, no clicks where parts change.
- M4 Pro at 1920 wide: median 4.4 to 5.1 ms a frame on the three maps, about 6 at the 99th percentile. Prologue: black water 3.0 (it was 14.6 until the dark stopped computing what nobody sees), the three places 4.6 to 6.7, 7 to 10 at the 99th percentile. Not measured on a mid-range PC or Steam Deck.

## Decisions
- The prologue and the three guardians are the long tutorial. The real challenge starts with the later worlds (`World.md`).
- Growth is permanent and only on the wheel. A run is a journey and a painting, not a build.

## Waiting for the user
- Play the round and say how it feels.
- Which later world comes first.
- Should scrolls where she falls hang in the gallery too? Today only winning ones do.
- A painting of the deer (`Share/Art/PROMPTS.md`). A sound for `poised`, the glint of the brush.
- 3D models, best first: the six small enemies, Satchel, GoddessStaff, SerpentBody, SerpentTail, SerpentClaw (`Share/Models/README.md`). For the prologue: the deer, a maple, a great cedar.

## Next
1. Fix what the playtest shows, then tune prices, map size and difficulty.
2. Carry the look and pace of the prologue into the chapters: arrivals, guardians, endings.
3. The first world of the real challenge.
4. The Goddess model, then a better Wolf. Button rebinding. Time it on Windows and Steam Deck.

## Open risks
- Without cards one run is much like the next, apart from the map. If that is felt, runs need another source of surprise.
- Long fights leave dense plants and colour; the girl can still be hard to find.
- White pigment is weak on cream paper.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
