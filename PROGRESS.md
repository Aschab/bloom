# Progress

**Now:** the user played the slice and likes it: "really entertaining", all in. This round answered their notes: readable attacks, directional counter with heavy stagger, visual dodge and counter, floating soldiers that burst into creatures, a scroll made from place, time and deeds. Waiting for them to play it and to send the first model, sounds and paintings.

## Playable
`Builds/Mac/Bloom.app`, or scene `Assets/BloomGame/Scenes/Arena` in the editor.
- Title: Continue, Begin a scroll, Learn the brush, Free painting, Gallery, Settings, Quit.
- 13 lessons, each stops the world until the control is used. They run before the first chapter and can be skipped.
- Chapter: army, General, two of three inkwells, River Serpent, Moon Devourer. Three cards after each place but the last, saved each time. Defeat allows a retry from the last cleared place.
- Each boss is painted by the brushes that hit it, ends with a chosen final stroke, and opens its part of the painting. Finished paintings hang in the gallery with their timelapse.

## Checked
- 30 rule tests pass. The real game was driven with a simulated controller, silent: lessons, painting, and a run to the end, 87 checks, none failed.
- Filmed and looked at: dodge, counter, crowd deaths, General, Serpent, Wolf, short and long scrolls, timelapse captions.
- M4 Pro, 1920 wide, army of 300: 3.2 ms median per frame, 5.6 ms worst. Not measured on a mid-range PC or Steam Deck.
- Not judged by anyone yet: feel of the new counter, difficulty now that counters stun, how the new sounds fit.

## Waiting for the user
- 3D models: `Share/Models/README.md`, girl and brush first. Sounds: `Share/Audio/Review.html`, counter first. Paintings: `Share/Art/PROMPTS.md`.

## Next
1. Fix what the playtest shows, then tune difficulty. Counters may have made it too easy.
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
