# Progress

**Now:** project analysed, rules and git set up. No game code yet. Waiting on the user's answers to the opening design questions.

## Next
1. Combat toy: grey arena, girl with brush, R/G/B chains, mixtures, dodge, surf, 100+ soldiers. Gate: fun for ten minutes with no goals.
2. Painting proof, in parallel: recorded strokes become a picture worth keeping.
3. Valley chapter: wells, General, Serpent, Wolf, rewards, gallery.
4. Decide the full-game scope from what the slice cost us.

## Known gaps
- The library has locomotion, idles and dances, but no attack, hit, knockdown or death animations.
- No Japanese environment pieces, no wolf, no serpent, no brush. Fantasy Kingdom and Nature can stand in for the demo.
- No 2D motif art for the painting.
- Music library has little that fits the setting.
- Only Mono is installed for Windows builds. IL2CPP Windows builds need a Windows machine.

## Tuning to check
- Flowing River (blue) travels about 22 m/s when chained, faster than surfing at 16, and also has the best single-target damage per second.
- Green has the lowest single-target damage per second, about 40% below the others.
- All six techniques share the same six evolution effects, so branches differ mostly in name.
