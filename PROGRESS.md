# Progress

**Now:** bosses that change shape, a slower ramp, and thirty guardians on paper (`Share/Design/Notes/2026-12-31.md`, end). The deer teaches black ink until one counter works. White is the end of a phrase, the Goddess is a ring of five colours that waits for the next chapter. It waits for the user to play it and to go through `Share/Design/Bosses.html`.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- **Prologue** "The First Stroke": black water, Tabi's fox, the brush, three pigments at the end of three paths, in any order, the deer, the first painting. It can be skipped, and played again from the journey or the pause menu.
- **The journey:** the prologue and the Valley can be played; the paths after them are white paper.
- **The Valley, one run, is three maps:** the Banner Pass (General), the Dry River (Serpent), the Sleeping Lake (Wolf). In each, two of three quests open the way (`Valley.md`). Each guardian has a shape of paint in which nothing can hurt it, and there are three difficulties, the washes (`Guardians.md`).
- **The last stroke:** eight stagings in fourteen colours, rare to repeat.
- **Combat:** 39 three-colour phrases, up to three strokes in one jump, finishers after a held breath, strokes out of a dodge, held strokes, white, black, the Goddess in free painting (`Combat.md`).
- **The colour wheel:** 69 upgrades, prices that rise with every purchase, 26 of them open only after a guardian (`Run.md`).
- **Music:** seven songs in stems, cut into parts that loop until the next is wanted (`Presentation.md`).

## Checked
- 148 rule tests pass; new: shapes cannot be hurt and always end, dodging well ends them sooner, waves can be ridden or jumped, harder washes know more, guardians open the wheel, white ends a phrase, the Goddess needs five colours, the deer mends every wound and one counter ends its lesson. The real game was driven with a simulated controller, silent, in fourteen parts: the prologue in several orders, lessons, rivers, a run through all three guardians, the wheel with locks and prices, washes, painting, bug reports, older saves. No failures at the end.
- Filmed and looked at: all three shapes, also in harder washes, the lesson with the deer up to the first painting, a chapter's end, the wheel, the page of washes.
- Nobody has judged yet: whether the shapes are fun or too long, whether the lesson with the deer is patient enough, prices, the ring of the Goddess, the placeholder sounds `shift` and `wave`, and the two taiko.
- M4 Pro at 1920 wide, median ms a frame: General 4.0, Serpent 6.1, Wolf 5.2 (with their shapes), crowd of 300 6.0, prologue 7.1. Not measured on a mid-range PC or Steam Deck.

## Decisions
- The prologue and the three guardians are the long tutorial. The real challenge starts with the later worlds (`World.md`).
- Growth is permanent and only on the wheel. A run is a journey and a painting, not a build.
- The Goddess is met in the chapter after the valley, not before.

## Waiting for the user
- Play the round and say how it feels. Mark the thirty guardians: love, keep, change, cut. The first batch proposed is the Lions, the Peony and the Jade Dragon.
- Should scrolls where she falls hang in the gallery too? Today only winning ones do.
- Paintings of the deer and the General (`Share/Art/PROMPTS.md`); stand-ins hang there now. Sounds for `poised`, `shift` (a guardian dissolves) and `wave`.
- 3D models, best first: the six small enemies, Satchel, GoddessStaff, SerpentBody, SerpentTail, SerpentClaw (`Share/Models/README.md`). For the prologue: the deer, a maple, a great cedar.

## Next
1. Fix what the playtest shows, then tune prices, washes and map size.
2. The first chapter after the Valley with the guardians the user picks: paths, three from a selection, guardians that do not depend on their map, the Goddess at its gate. The last chapter pairs beaten guardians (`World.md`).
3. Carry the look and pace of the prologue into the chapters: arrivals, guardians, endings.
4. The Goddess model, then a better Wolf. Button rebinding. Time it on Windows and Steam Deck.

## Open risks
- The settings menu has two debug rows, "unlock all" and "reset all" (`Flow.cs`, `Options`). They must go before the release.
- Until more guardians exist, washes are the only thing that makes a second run different.
- Prices were set by counting, not by playing. Whoever collects everything has no measured time yet.
- Long fights leave dense plants and colour; the girl can still be hard to find.
- White pigment is weak on cream paper.
- The held breath has only 0.36 s now that the brush forgets after 0.7 s.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
