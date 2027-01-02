# Progress

**Now:** the prologue is the whole tutorial. After the stag a second half teaches third colours, ink and every kind of blow, ends with Tabi's tale and a first visit to the wheel, and the Valley's three maps come in a new order each run. It waits for the user to play it. All thirty guardians of `Share/Design/Bosses.md` and the Valley's three can be fought from *Guardians* on the title. All 33 follow one idea, the Blight: find out how to remove it, expose the guardian, unleash everything (`Share/Design/Guardians.md`). Thirty bodies are stand-ins. The game has a working name, Inkfinity.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- **Prologue** "The First Stroke": black water, Tabi's tree, the brush, three pigments in any order, the deer that rises as a huge stag; then the empty page with the Wishing Doll, the first painting and the wheel. Scenes can be skipped, it saves at every step, and it can be played again.
- **The journey:** the prologue and the Valley can be played; the paths after them are white paper.
- **Guardians:** 33 on seven pages, one for each world. Three forms each, three washes, a page with time and openings after the fight. All fights are logged in `trials.csv` beside the saves.
- **The Valley, one run, is three maps in any order:** the Banner Pass (General), the Dry River (Serpent), the Sleeping Lake (Wolf). In each, two of three quests open the way (`Valley.md`).
- **The last stroke:** eight stagings in fourteen colours, rare to repeat.
- **Combat:** 39 three-colour phrases, up to three strokes in one jump, finishers after a held breath, strokes out of a dodge, held strokes, white, black, the Goddess in free painting (`Combat.md`).
- **The colour wheel:** 69 upgrades, prices that rise with every purchase, 26 of them open only after a guardian (`Run.md`).
- **Music:** eight songs in stems, cut into parts that loop until the next is wanted (`Presentation.md`).

## Checked
- 335 rule tests pass: every guardian falls to an automated player who solves its riddle, twice in the first wash and once in the darkest; strokes alone never open a shell; every attack no dodge helps against leaves a way out; an open one closes and has changed; a bug report brings back all 33 in every form; the empty page can always be finished, and skipped.
- Simulated players, ten fights with each of the 33 in the first wash: average reactions win 36%, about three tries, pure mashing 20%. With perfect dodges, second wash 85%, third 62% (26 of the 33 measured). These are models of people, not people.
- Ran without errors: all 33 in all three forms, title, the whole prologue, the three maps, the way from a guardian over the wheel to the next map. Looked at: every scene of the second half, the doll's seven blows, the six white strokes. The ink between two places covers everything in all 288 measured cases.
- The user answered the first sound review (1 January 2027): no harp anywhere, two or three pops at most, koto and taiko for right and wrong but never often. Measured in 13 recorded fights: no harp, never more than three pops in a row (before: about 190 in 45 s, now about 45), right chords at least 5 s apart. Her steps on the water: every 23 frames, never off by more than one.
- Not checked: whether the riddles can be found without help, how it sounds (new moments use sounds that exist), a controller in the hand.
- M4 Pro at 1600x900, median ms a frame: the heaviest new ones 3.4 to 5.9 (Mother of Whirlpools), Jade Dragon 6.4. Not measured on a mid-range PC or Steam Deck.

## Decisions
- The prologue is the whole tutorial, the Valley's three are ordinary guardians. White is a combo in six orders, never saved up. The real challenge starts with the later worlds (`World.md`).
- Growth is permanent and only on the wheel. A run is a journey and a painting, not a build.
- The Goddess is met in the chapter after the valley, not before.
- First wash: three to five tries. The wrong colour or the wrong time is punished by a blow nothing stops; everything else leaves a way out. Colour on an enemy only means "hit this with that colour".
- The Great Wave had one rework, around waves to strike, ride or jump. If it is still unclear, it goes.

## Waiting for the user
- The ink between two places (`Share/Art/Ink`): the picture and the 2.4 s are right; does it pour and clear now instead of moving across, and how does `pour` sound? It was mixed from the user's ink recordings.
- The prologue as a whole: is it too long, and are the orbs fair? And the song *First Stroke*: keep it, or back to `dawn` (one word in `World.json`)?
- `Share/Audio/Review.html`: three proposals are still open (the wet sounds of a wrong stroke, the squelch of every bit of shell, one dragon roar for nine guardians), and the balance of music and effects.
- Play the first ten guardians again, then go on after the Drowned Bell, with notes in `Share/Design/Bosses.html`. Then the ones to keep get their own maps, bodies and music.
- Should scrolls where she falls hang in the gallery too? Today only winning ones do.
- Paintings of the deer and the General (`Share/Art/PROMPTS.md`); stand-ins hang there now. Sounds for `poised`, `shift` (a guardian dissolves) and `wave`.
- 3D models, best first: the six small enemies, Satchel, GoddessStaff, SerpentBody, SerpentTail, SerpentClaw (`Share/Models/README.md`). For the prologue: the deer, a maple, a great cedar.

## Next
1. Fix what the next notes show, drop what does not work, then tune prices. The Eraser needs another riddle: swinging into the crowd paints soldiers in every colour, and that is its answer, so mashing beats careful play. The Salt Captain's ship hides behind the health bar.
2. The first chapter after the Valley with the guardians the user picks: paths, three from a selection, guardians that do not depend on their map, the Goddess at its gate. The last chapter pairs beaten guardians (`World.md`).
3. Carry the look and pace of the prologue into the chapters: arrivals, guardians, endings.
4. The Goddess model, then a better Wolf. Button rebinding. Time it on Windows and Steam Deck.

## Open risks
- The settings menu has two debug rows, "unlock all" and "reset all" (`Flow.cs`, `Options`). They must go before the release.
- Runs still only use the Valley's three. The thirty are in the menu, not in a chapter, and nothing on the wheel depends on them.
- The 24 new ones share one set of attacks. If they feel alike, that is where to look first.
- The chapters use the reworked General, Serpent and Wolf. They were tested there by the automated player only, and are harder to understand than before.
- Prices were set by counting, not by playing. Whoever collects everything has no measured time yet.
- White answers every colour a guardian asks for, and now comes with any three different strokes. If guardians fall too easily to it, that is the first thing to change.
- The Valley's three are as strong whether they come first or last; only the soldiers grow.
- Long fights leave dense plants and colour; the girl can still be hard to find (`Share/Screenshots/general_2.jpg`).
- White pigment is weak on cream paper.
- The held breath has only 0.36 s now that the brush forgets after 0.7 s.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
