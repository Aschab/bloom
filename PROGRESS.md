# Progress

**Now:** second feel test: the fight feels great, the painting was weak because only the floor was brushed. Rebuilt: the picture is hidden in the paper, the player's strokes over the whole canvas bring it out, and hard parts stay blank until a heavy foe is beaten. Waiting for the user's verdict.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor. All three colours with chains, mixtures, black ink after a perfect dodge, white strikes, Goddess, jump, dodge, surf, four enemy types, persistent ground painting with plants, sound, drums, HUD, controls page. View (Tab) turns the battle into a painting: 10 second timelapse with skip, other arrangements, 4K PNG saved to Pictures/Bloom.

## Checked
- 20 rule tests pass. Controller, keyboard and mouse actions and the painting screen were driven with simulated devices: all work.
- New pictures dropped into `Share/Art/Painting` join the paintings without code or data changes.
- M4 Pro, 1600x900, 4x MSAA, about 210 soldiers alive: 2.2 ms median, 3.3 ms p99 per frame including the GPU. Not measured on a mid-range PC or Steam Deck.
- Not judged by anyone yet: feel, sound choice and mix, rumble, difficulty.

## Next
1. User judges the paintings: worth keeping? Then more variants (see `Share/Engineering/Painting.md`).
2. Valley chapter: wells, General, Serpent, Wolf (each owns a hard part of the painting), rewards, gallery, save and continue mid-chapter. The bosses replace the Oni as the reason a beast appears.
3. Difficulty curve, once there is a chapter to pace.
4. Decide the full-game scope from what the slice cost us.

## Open risks
- Reinforcements arrive slower than strong play kills them: the army sits near 200 when 300 are asked for.
- White pigment is weak on cream paper.
- Fights with many colours give busier paintings than fights with two or three.
- The timelapse has not been timed on Steam Deck.
- Saved paintings store their composition, but there is no gallery to reopen them yet. Saving a 4K picture freezes the screen for a moment.
- Rough animations and models, to be polished if the concept is fun.
- Shake, flash and rumble have no settings page yet.
- IL2CPP Windows builds need a Windows machine.
- Product name, resolution and build scene are set by the menu Bloom > Rebuild art and arena. It has not been run in the user's editor yet.
