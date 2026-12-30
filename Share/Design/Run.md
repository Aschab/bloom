# Objectives, builds and memory
One chapter is one coherent painting. Start with Scarlet Crescent, Awakening Spring and Flowing River. Future runs may choose any discovered base in each colour. Keep equipped items, health and technique tiers across chapter boundaries, heal 30% max HP on transition, clear temporary counters. Only discoveries, cosmetics, story and paintings survive a run.
 
## In the game now
Where this section and the rest differ, this section is right.
- Three chapters make one run: the pass, the river, the lake (`Valley.md`). The General, each well and the Serpent offer three cards, chosen with the battle paused, and so do hidden scrolls. Two woken trees offer a masterpiece. The General teaches secondary colours and the Serpent tertiary ones (`Colour.md`). Wells offer techniques, the Serpent an evolution. The offer is saved before it is shown, so leaving and returning never rerolls it.
- One painting is made of all three chapters. She enters the next one with at least 80% health.
- **Ink** is what beaten enemies leave. It is kept between runs, also after a fall. A banner gives 30 more, a well 40, a tree 50, and a hidden jar twice as much. Free painting earns none.
- **The colour wheel** opens between two chapters, after the last one and from the title. Each of the twelve colours has a boost with three ranks (80, 160, 280 ink for a primary, about 20% and 50% more for secondary and tertiary ones) and two variations (220, 260 or 300), of which one is in use. Changing between owned variations is free.
- **What the hand remembers** (900, then 1800 ink) lets every new scroll start with secondary, then tertiary colours.
- Everything together costs 18 690 ink. Prices and effects are in `Resources/Data/Wheel.json`; the rules in `Core/Wheel.cs`.
- Not built yet: Inspiration, replacing cards at a cap, difficulty levels.

## Rewards
No kill XP. Each objective issues one idempotent reward keyed by run, chapter and objective ID. Bank offers without interrupting combat. Resolve oldest first at player request or before guardian. Freeze simulation while choosing. Save offer IDs before showing. Reopening never rerolls. Use a separate seeded random stream per reward. Draw distinct eligible options without replacement. If fewer than three remain, offer heal 20% or add one white as fallback. No unwanted auto-replacement.
 
- A well offers three evolutions, one per primary colour.
- General and shrine offer regular modifiers from Data/Upgrades.json, optional grove draws utility first. Equip eight distinct regular modifiers max. At cap choose a replacement or pass. For a mixture slot at most one override per pair. Show affected attacks before confirming.
- Serpent awards two tier decisions in the slice, one per exposed scale and victory respectively, the first banked at half HP. Pick colour then branch. Each base has two tier-two options, each leading to two final choices. Apply parent plus leaf effects once. Can spread upgrades. Full game splits decisions across two minibosses. 
- Guardian gives one of three distinct Masterpieces for the next chapter. On last chapter convert to one permanent sketchbook discovery, never offer an unusable run buff. Three equipped maximum.
 
## Inspiration
Count successful actions only, one award per attack ID per category. A repeat is eligible again after three different action IDs by category and colour, or 8 s. Switch +2, mixture +3, primary finisher +5, aerial +3, surf attack +4, perfect evade +5, black +6, white +8, body collision +5. Maximum 10 per swing. Start at zero, cap 100. No base penalty. Lose 2/s only after 10 s of idle time in active combat. Freeze outside threat, in menus and during transitions. A red-only player can use landing, collision, surf, finisher and counter.
 
Each 20 points opens a petal and adds 3% additive primary damage up to 15%. Average rank sampled at 1 Hz during objective engagement. At 40 give one reroll, at 80 add fourth eligible option, at 100 do both with double rare weight. Initial weight 3 common to 1 rare. Fixed binary evolutions ignore extra choices, bank one reroll instead. Avoid changing frame data or tying artistic quality to rank.
 
## Beyond the slice
Choose two distinct unseen landscapes from the remainder at each fork. Show guardian silhouette, dominant motifs and likely rewards. Offer three difficulties (Story ×0.7 incoming, Standard ×1, Master ×1.2 and one more attack slot). On first finished chapter unlock its alternate illustration set. First encounter registers a sketch. First win against a guardian opens its alternate move next visit. Permanent pigment buys horizontal choices only. Award one per new subject found and two per completed chapter, alternative starter costs three, seal costs two. Archive before spending. No duplicates on retries. Test zero-cost default loadout through epilogue.
