# Progress

**Now:** the user finished the chapter on the third try and finds the difficulty right. This round answers their second playtest: no more floating after a counter, a visible moment of protection after each hit, healing with white, bug reports, a scroll painted from left to right with different endings. The user's second set of 132 paintings is in the game, chosen by season, hour and how they fought. Tripo models are being made and brought in.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- Title: Continue, Begin a scroll, Learn the brush, Free painting, Gallery, Settings, Quit.
- 13 lessons, each stops the world until the control is used. They run before the first chapter and can be skipped.
- Chapter: army, General, two of three inkwells, River Serpent, Moon Devourer. Three cards after each place but the last, saved each time. Defeat allows a retry from the last cleared place.
- After a hit she is blank paper for a second and cannot be hurt. Soldiers beaten with white give back a little life.
- Pause menu or F8 saves a bug report: the last minute, replayed exactly with `-bloomreport`. The game saves one itself when something impossible happens.
- Each boss is painted by the brushes that hit it, ends with a chosen final stroke, and opens its part of the painting. Finished paintings hang in the gallery with their timelapse.

## Checked
- 37 rule tests pass, among them: she never floats away in random play, a report replays byte for byte, the scroll runs left to right, winning and falling end differently.
- The real game was driven with a simulated controller, silent: lessons, painting, a run to the end, and bug reports. None failed. Four reports replayed to the same tick and place.
- Filmed and looked at: protection, white healing, won, lost, unfinished and free scrolls, timelapse, gallery.
- M4 Pro, 1920 wide, army of 300: 3.3 ms median per frame. Not measured on a mid-range PC or Steam Deck.
- Not judged by anyone yet: how long protection should last, how much white heals, pace of the long scroll.

## Waiting for the user
- Paintings: `Fallen` first, then `Victory` (`Share/Art/PROMPTS.md`). Everything else is delivered.
- Sounds: their notes on 1 to 22 are in their browser only. They need to press "Copy my review" in `Share/Audio/Review.html` and paste it. Music stays as it is until theirs is ready.
- 3D models: `Share/Models/README.md`.
- Should scrolls where she falls hang in the gallery too? Today only winning ones do.

## Next
1. Fix what the playtest shows, then tune difficulty.
2. Bring the Tripo girl and brush into the game: cleaning, rig, textures in the ink shader (it reads vertex colours only today), then better combat animation. The owned packs hold no combat animations.
3. Soldiers, then bosses, then valley, as models arrive. Umbrella becomes the floating spirit.
4. Optional shrine and grove, technique evolutions, button rebinding.
5. Time it on Windows and Steam Deck.
6. Decide the full-game scope.

## Open risks
- Long fights leave dense plants and colour; the girl can still be hard to find.
- Wolf and Serpent look rough up close; animations and models get polished if the concept is fun.
- White pigment is weak on cream paper.
- Buttons cannot be rebound yet. Saving a 4K picture freezes the screen for a moment.
- IL2CPP Windows builds need a Windows machine.
