# Progress

**Now:** corruption (`Share/Design/Notes/2026-12-31.md`, end). Guardians, the deer, Oni and Toad are covered in black ooze that gets less the more they are painted, and they take the colour out of the land where they walk and strike; her strokes bring it back (`Guardians.md`). The lights of the prologue wait for Tabi's line. It waits for the user to play it.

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
- 130 rule tests pass; new: the ooze only ever gets less and is gone when a guardian kneels, the lights wait for the line. The real game was driven with a simulated controller, silent: the whole prologue, lessons, rivers, a run through all three guardians, the wheel, painting, bug reports, an older save. No failures.
- Filmed and looked at: all three guardians fresh, at half and at a fifth of their strength, the last stroke of the Wolf, the deer, a crowd with Oni and Toads, the lights of the prologue.
- Nobody has judged yet: whether the ooze is monstrous enough, whether a fight can still be read through it, its placeholder sounds (`goo`, `goo_off`), whether crossing rivers in a fight is fun, whether 0.7 s is right.
- M4 Pro at 1920 wide, median ms a frame: General 4.6, Serpent 6.4, Wolf 5.8 (0.4, 1.6 and 1.0 more than without ooze), crowd of 300 6.2, prologue 6.9 to 7.2. Not measured on a mid-range PC or Steam Deck.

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
- The settings menu has two debug rows, "unlock all" and "reset all" (`Flow.cs`, `Options`). They must go before the release.
- Without cards one run is much like the next, apart from the map. If that is felt, runs need another source of surprise.
- Long fights leave dense plants and colour; the girl can still be hard to find.
- White pigment is weak on cream paper.
- The held breath has only 0.36 s now that the brush forgets after 0.7 s.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
