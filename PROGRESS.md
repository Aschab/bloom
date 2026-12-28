# Progress

**Now:** the vertical slice is playable from title to finished painting: lessons, Valley of a Thousand Moons, three bosses, rewards, saves, gallery. The painting is approved. Waiting for the user's first playtest of the slice.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- Title: Continue, Begin a scroll, Learn the brush, Free painting, Gallery, Settings, Quit.
- 13 lessons, each stops the world until the control is used. They run before the first chapter and can be skipped.
- Chapter: army, General, two of three inkwells, River Serpent, Moon Devourer. Three cards after each place but the last, saved each time. Defeat allows a retry from the last cleared place.
- Each boss is painted by the brushes that hit it, ends with a chosen final stroke, and opens its part of the painting. Finished paintings hang in the gallery with their timelapse.

## Checked
- 26 rule tests pass; a bot finishes the chapter with two seeds.
- The real game was driven with a simulated controller, silent: every lesson, pause, settings, cards, save and continue, defeat and retry, General and Wolf to their final stroke, results, gallery, painting screen. All pass. Pages were looked at in 1280x800.
- M4 Pro, 1080p, 4x MSAA, about 200 soldiers: 3 to 4 ms median per frame including the GPU, 11 ms worst. Not measured on a mid-range PC or Steam Deck.
- Not judged by anyone yet: feel of the bosses, difficulty, length for a human (a bot needs about 5 minutes), sound and music. Tracks were picked by name only.

## Next
1. User plays the slice once from the start.
2. Fix what that shows, then tune difficulty and chapter length.
3. Optional shrine and grove, technique evolutions.
4. Time it on Windows and Steam Deck.
5. Decide the full-game scope from what the slice cost.

## Open risks
- Long fights leave dense plants and colour; the girl can still be hard to find.
- Wolf and Serpent look rough up close; animations and models get polished if the concept is fun.
- White pigment is weak on cream paper.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
