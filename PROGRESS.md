# Progress

**Now:** the big round after the user's third playtest is built and waits for them to play it. Sumi has a name and a voice and paints with red, yellow and blue. Colours are learned from guardian to guardian. Tabi folds between eight forms and teaches instead of a tutorial. Each guardian has its own colour game. The user's exact words are in `Share/Design/Notes/2026-12-30.md`.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- Title: Continue, Begin a scroll, The colour wheel, Free painting, Gallery, Settings, Quit.
- 39 three-colour phrases, each with its own move and shape. Beaten enemies become ink that gives small buffs for a few seconds (`Colour.md`).
- Chapter: two of three banners, General, two of three wells, River Serpent, two of three cherry trees, Moon Devourer. Three cards after each guardian and well, saved each time. The colour wheel afterwards, bought with ink (`Run.md`, `Valley.md`).
- Guardians: the General's painted armour, prison and forbidden colour; the Serpent's coloured rushes, hardening scales and spiral; a Wolf that keeps its paint and shakes it off (`Guardians.md`).
- The user's models are all in: girl, brush, five soldiers with their weapons, General, the Serpent's head and Tabi. The Wolf and the Serpent's body are still ours.

## Checked
- 48 rule tests pass. The real game was driven with a simulated controller, silent: lessons, painting, a run to the end, bug reports. No failures.
- An automated player pressing random colours needs 44 to 50 s for the General, 68 to 77 s for the Serpent, 104 to 114 s for the Wolf. That is longer than before.
- Filmed and looked at: every guardian's new moves, banners, trees, wheel, Tabi's forms and lessons, the new models.
- M4 Pro, army of 300, while another program used about ten cores: 4.8 ms median and 6.5 at the 99th percentile at 1920 wide; 4.0 and 5.2 at 1280. Not measured on a mid-range PC or Steam Deck.
- Not judged by anyone yet: sounds and songs, how colour combat feels, strength of buffs, wheel prices, length and difficulty of the guardians, pace of Tabi's lessons.

## Waiting for the user
- Play the round and say how it feels.
- Should scrolls where she falls hang in the gallery too? Today only winning ones do.
- 3D models, best first: Satchel, GoddessStaff, SerpentBody, SerpentTail, SerpentClaw, then the valley (`Share/Models/README.md`).

## Next
1. Fix what the playtest shows, then tune difficulty, buffs and prices.
2. The Goddess model, then a better Wolf.
3. Button rebinding, optional shrine and grove.
4. Time it on Windows and Steam Deck.
5. Decide the full-game scope: the guardians of the later worlds from the user's notes.

## Open risks
- Long fights leave dense plants and colour; the girl can still be hard to find.
- Banner texts sit over the guardian for a moment.
- Soldiers have ragged sleeve edges up close, the General a few spikes at the elbow.
- White pigment is weak on cream paper.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
