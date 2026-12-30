# Progress

**Now:** the round after the user's fourth playtest is built and waits for them to play it. Each guardian has its own bigger map to explore and its own minions. Tabi's lessons stop the game and show a clip. The Goddess heals, protects and says what she does. The user's exact words are in `Share/Design/Notes/2026-12-30-evening.md`.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- Title: Continue, Begin a scroll, The colour wheel, Free painting, Gallery, Settings, Quit.
- One run is three chapters: the Banner Pass (General), the Dry River (Serpent), the Sleeping Lake (Wolf). In each, two of three quests open the way. Places are new in every run, nothing points to them but smoke, veins and petals. Tabi leads after about 75 s without progress (`Valley.md`).
- Ink blots everywhere; drummers in the pass, kappas and toads at the river, shadow wolves and lantern ghosts at the lake.
- 39 three-colour phrases, colours learned from guardian to guardian, ink buffs, cards, the colour wheel between chapters (`Colour.md`, `Run.md`).
- 43 lessons and hints, each with a clip filmed in the game (`Tabi.md`).

## Checked
- 51 rule tests pass. The real game was driven with a simulated controller, silent: lessons (four times), painting, a run to the end through the wheel, bug reports, and a run saved by the version before. No failures.
- An automated player that knows every place needs about 1 minute for the pass, 1.5 for the river, 2 for the lake. A person who explores needs far longer; nobody has measured it yet.
- Filmed and looked at: the three maps, every guardian in its place, all clips, the cards.
- M4 Pro at 1920 wide, while another program used about nine cores: median 4.6 to 5.3 ms a frame on the three maps, 6.0 to 7.1 at the 99th percentile, 13.5 at worst. Not measured on a mid-range PC or Steam Deck.
- Not judged by anyone yet: size of the maps, whether the clues are enough, pace of the lessons, strength of the Goddess, the new enemies, all sounds since the third playtest.

## Decisions
- The three guardians are the long tutorial. The real challenge starts with the later worlds (`World.md`).
- The masterpiece card comes before the Wolf, not after, so that it is of use.

## Waiting for the user
- Play the round and say how it feels.
- Which later world comes first.
- Should scrolls where she falls hang in the gallery too? Today only winning ones do.
- 3D models, best first: the six small enemies, Satchel, GoddessStaff, SerpentBody, SerpentTail, SerpentClaw (`Share/Models/README.md`).

## Next
1. Fix what the playtest shows, then tune difficulty, map size, buffs and prices.
2. The first world of the real challenge.
3. The Goddess model, then a better Wolf.
4. Button rebinding. Time it on Windows and Steam Deck.

## Open risks
- Long fights leave dense plants and colour; the girl can still be hard to find.
- The three charges of white are easy to earn for a good player: the Goddess may come too often now that she heals.
- White pigment is weak on cream paper.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
