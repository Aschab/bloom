# Progress

**Now:** nine guardians under one idea, the Blight: find out how to remove it, expose the guardian, unleash everything (`Share/Design/Guardians.md`). All can be fought in any order from *Guardians* on the title, with a verdict after each. The bodies of six are stand-ins. It waits for the user to fight them and say which ones work. The game has a working name, Inkfinity.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- **Prologue** "The First Stroke": black water, Tabi's fox, the brush, three pigments at the end of three paths, in any order, the deer, the first painting. It can be skipped, and played again from the journey or the pause menu.
- **The journey:** the prologue and the Valley can be played; the paths after them are white paper.
- **Guardians:** General, Wolf, Serpent, Jade Dragon, Moth, Weaver, Monk, Walking Mountain, Eraser. Three forms each, three washes, a page with time and openings after the fight. All fights are logged in `trials.csv` beside the saves.
- **The Valley, one run, is three maps:** the Banner Pass (General), the Dry River (Serpent), the Sleeping Lake (Wolf). In each, two of three quests open the way (`Valley.md`).
- **The last stroke:** eight stagings in fourteen colours, rare to repeat.
- **Combat:** 39 three-colour phrases, up to three strokes in one jump, finishers after a held breath, strokes out of a dodge, held strokes, white, black, the Goddess in free painting (`Combat.md`).
- **The colour wheel:** 69 upgrades, prices that rise with every purchase, 26 of them open only after a guardian (`Run.md`).
- **Music:** seven songs in stems, cut into parts that loop until the next is wanted (`Presentation.md`).

## Checked
- 179 rule tests pass. New: every guardian falls to an automated player who solves its riddle, in the first and the darkest wash; strokes alone never open a shell; an open one closes after eight seconds and has changed; a bug report brings back all nine in every form.
- The automated player needs 60 to 290 s in the first wash, opens a shell 3 to 5 times and lands about 300 small hits in one opening. The Wolf takes longest, with up to 87 s without progress; General, Serpent and Jade Dragon are the quickest. A person will be slower: nobody has fought them yet.
- Filmed and looked at: all nine in all three forms, the menu, a whole fight against the Monk up to its page.
- Not checked: how it feels, whether the riddles can be found without help, how the new moments sound (they use the sounds that exist), a controller in the hand.
- M4 Pro at 1600x900, median ms a frame: General 5.0, Moth 5.1, Eraser 5.2, Wolf 5.5, Mountain 5.5, Jade Dragon 6.4. Not measured on a mid-range PC or Steam Deck.

## Decisions
- The prologue and the three guardians are the long tutorial. The real challenge starts with the later worlds (`World.md`).
- Growth is permanent and only on the wheel. A run is a journey and a painting, not a build.
- The Goddess is met in the chapter after the valley, not before.

## Waiting for the user
- Fight the nine guardians and give each a verdict: keep, needs work, drop. Then the ones to keep get their own maps, bodies and music.
- The other 24 on paper: love, keep, change, cut (`Share/Design/Bosses.html`).
- Should scrolls where she falls hang in the gallery too? Today only winning ones do.
- Paintings of the deer and the General (`Share/Art/PROMPTS.md`); stand-ins hang there now. Sounds for `poised`, `shift` (a guardian dissolves) and `wave`.
- 3D models, best first: the six small enemies, Satchel, GoddessStaff, SerpentBody, SerpentTail, SerpentClaw (`Share/Models/README.md`). For the prologue: the deer, a maple, a great cedar.

## Next
1. Fix what the guardians show in the playtest, drop what does not work, then tune prices, washes and map size.
2. The first chapter after the Valley with the guardians the user picks: paths, three from a selection, guardians that do not depend on their map, the Goddess at its gate. The last chapter pairs beaten guardians (`World.md`).
3. Carry the look and pace of the prologue into the chapters: arrivals, guardians, endings.
4. The Goddess model, then a better Wolf. Button rebinding. Time it on Windows and Steam Deck.

## Open risks
- The settings menu has two debug rows, "unlock all" and "reset all" (`Flow.cs`, `Options`). They must go before the release.
- Until more guardians exist, washes are the only thing that makes a second run different.
- The chapters use the reworked General, Serpent and Wolf. They were tested there by the automated player only, and are harder to understand than before.
- Prices were set by counting, not by playing. Whoever collects everything has no measured time yet.
- Long fights leave dense plants and colour; the girl can still be hard to find.
- White pigment is weak on cream paper.
- The held breath has only 0.36 s now that the brush forgets after 0.7 s.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
