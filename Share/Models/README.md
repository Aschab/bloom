# 3D models to make in Tripo
In order of how much each one improves the game.

**State.** 16 models were generated (the girl twice) before the Tripo credits ran out.
- **In the game:** Girl, Brush (our own bristles), Ashigaru, Spear, Umbrella, Oni, Crow, CrowWing (Tripo made a whole crow, we use its two wings), General, Katana.
- **Good, waiting for a use:** Goddess, Fan, Wolf (plain, without the hollow in the chest; ours stays for now).
- **From the second delivery, in the game:** Bow, Club, SerpentHead (came without colour, so its paint is copied from your pictures; the jaw, tongue and lower teeth open and close) and the eight forms of Tabi. The Bow, Club and SerpentHead they replaced are in `Replaced/`, used nowhere.
- **Still to make, best first:** the six small enemies in part 5b (ours are rough), Satchel, GoddessStaff, SerpentBody, SerpentTail, SerpentClaw, then the valley in part 6.

## How to work
1. **Pictures give better results than words.** The concept art is already cut into views in `Reference/`. They are small, so first ask your image AI to redraw them large and clean with the *picture prompt*, using our view as the reference image.
2. Give those pictures to Tripo: multiview when there are three or four views, single image otherwise. The *Tripo prompt* is for when a picture is not enough.
3. Make 3 or 4, keep the best 1 or 2, and save them as `Share/Models/New/<Name>/<Name>.glb` (or `.fbx`) **with textures**. I move them to `Share/Models/<Name>/` once they are in the game. Highest detail is fine.

**You do not need to** fix the size, reduce polygons, rig, or clean the mesh. I cut, simplify, rig and paint each model for the game's ink look. Please leave Tripo's own rig off.

**Check before sending:** the outline is readable when the picture is tiny. The arms are away from the body. Sleeves, legs and fingers are not melted together. No weapon is stuck to a hand. The back looks as good as the front, because we see her back most of the time.

Add this to the end of every Tripo prompt:
> stylized anime game asset, large clean shapes, smooth surfaces, flat hand-painted colors, no baked shadows, single object

---
## 1. The girl
References: `Girl_Front`, `Girl_Left`, `Girl_Back`.

Leave out the brush, the long ribbons, the loose hair of the ponytail, the long cape panel and the satchel. They move by themselves in the game, so they must be separate.

**Picture prompt** (once per view: front, left side, back)
```
Character turnaround of the same young woman, [front] view, standing straight in a T-pose, arms straight out to the sides, fingers slightly apart, legs slightly apart. Black hair in a short high bun with messy fringe, red headband without tails, cream kimono top with short wide sleeves and red collar, red sash with a small bow, puffy red hakama trousers gathered below the knee, dark forearm wraps, dark leggings, red ankle ties, straw sandals. No bag, no weapon, no cape, no ribbons. Full body, flat even light, plain white background, clean ink outlines, flat colors.
```
**Tripo prompt**
```
young woman warrior in T-pose, black hair in high bun, red headband, cream kimono top with short wide sleeves, red sash, puffy red hakama trousers gathered below the knee, dark forearm wraps, straw sandals, empty hands
```
| Separate piece | Tripo prompt |
|---|---|
| `GirlHair` | messy black high ponytail, thick pointed locks, hair only, no head |
| `Satchel` | small yellow leather painter satchel with a red flower painted on the flap, six small brushes standing inside |

## 2. The giant brush
Reference: `Brush_Front`. It is on screen in every frame.
```
giant Japanese calligraphy brush, long straight handle in black and red lacquer, engraved gold bands, gold collar above the bristles, full round white bristles ending in a black ink tip, perfectly straight, upright
```
I cut the bristles off and bend them in the game. Leave out the tassel; it hangs by itself.

## 3. The Goddess
References: `Goddess_Front`, `Goddess_Left`, `Goddess_Back`. Leave out the halo, the teal ribbons and the staff.

**Picture prompt** (front, left side, back)
```
Character turnaround of the same serene goddess, [front] view, standing straight, arms held out to the sides at shoulder height. Very long smooth white hair falling down her back, gold flower hairpieces, cream robe with very wide sleeves and gold patterns, navy skirt with gold moons and star lines over a cream underskirt, large gold bow at the waist, wooden sandals. No halo, no ribbons, no staff. Full body, flat even light, plain white background, clean ink outlines, flat colors.
```
**Tripo prompt**
```
serene goddess with arms held out to the sides, very long white hair, gold flower hairpieces, cream robe with very wide sleeves and gold patterns, navy skirt with gold moons, large gold bow at the waist, empty hands
```
Separate piece `GoddessStaff` (reference `Staff_Front`):
```
slender golden ceremonial staff with a white calligraphy brush tip on top, two gold rings below the bristles, pointed carved base, perfectly straight, upright
```

## 4. The army
These are drawn up to 300 at once and are small on screen. **Big shapes and few colors win.** Weapons are separate files. Put arms out to the sides on every one.

| File | Reference | Tripo prompt |
|---|---|---|
| `Ashigaru` | `Ashigaru` | faceless black shadow soldier in T-pose, wide straw cone hat, simple dark lamellar chest armor, light grey wide-sleeved shirt, grey baggy trousers tied at the knee, straw sandals, empty hands |
| `Spear` | `Ashigaru` | long Japanese spear, dark wooden shaft, steel leaf-shaped blade, straight, upright |
| `Umbrella` | `Umbrella` | floating Japanese umbrella spirit, wide open red paper umbrella, one large golden eye on the front, short red handle, small bells hanging from the rim |
| `Crow` | `Crow` | humanoid crow warrior in T-pose, black feathered legs with bird claws, pointed beak, white messy hair, cream short robe with red sash, no wings, empty hands |
| `CrowWing` | `Crow` | single large black feathered bird wing, spread open, flat |
| `Bow` | `Crow` | tall Japanese longbow, black with gold bands, no arrow |
| `Oni` | `Oni` | huge hunched ogre in T-pose, white demon mask with two curved golden horns and golden eyes, wild white hair, thick arms, cream patterned robe, thick red rope belt, empty hands |
| `Club` | `Oni` | heavy dark wooden war club with rows of golden studs, upright |

The umbrella is a man holding a parasol in the game today. Your concept, a floating spirit with one eye, is better and easier to read, so I will change him to that.

## 5. The bosses
| File | Reference | Tripo prompt |
|---|---|---|
| `General` | `General` | tall imposing samurai general in T-pose, gold and black layered armor, golden helmet with large crescent horns, golden stern face mask, long white hair, wide purple hakama with gold wave pattern, no cape, empty hands |
| `Fan` | `General` | large open golden war fan with a painted pine tree, black ribs |
| `Katana` | `General` | long curved samurai sword, black handle, gold guard, straight upright, no sheath |
| `SerpentHead` | `Serpent` | elegant river dragon head and short neck, mouth slightly open, pale silver blue scales, branching jade green antlers, flowing white mane, short white beard, glowing blue eyes |
| `SerpentBody` | `Serpent` | straight section of a dragon body, pale blue scales, dark blue fin like a breaking wave along the back, same thickness at both ends |
| `SerpentTail` | `Serpent` | dragon tail tip ending in a fan of white and blue water-like fins, straight |
| `SerpentClaw` | `Serpent` | dragon foreleg with four curved claws, pale blue scales, white fur at the elbow |
| `Wolf` | `../Art/GirlBlue.png` | giant majestic white wolf standing straight on four separate legs, head raised, mouth slightly open, thick pointed fur in large clumps, dark grey back, red eyes, dark round hollow with a gold rim in the chest |

## 5b. The new small enemies
Seen by the dozen and mostly from above, so the outline matters more than detail. Pictures of our rough versions: `Reference/Minions.png`. Keep the size and the pose, change the look as you like.
| File | Tripo prompt |
|---|---|
| `Blot` | small round drop of black ink with two white round eyes, tiny pointed tail on top, two stubby feet, glossy, cute and mischievous |
| `Drummer` | stocky Japanese war drummer in T-pose, dark armor, straw hat, headband, empty hands |
| `TaikoDrum` | round red Japanese taiko drum with gold studs and rope, one drum only; he carries it in front of his belly |
| `Kappa` | chubby Japanese kappa river spirit in T-pose, turtle shell on the back, water dish on the head with a ring of hair, short beak, green skin, webbed hands |
| `Toad` | huge fat warty toad sitting, wide mouth, small eyes, rope belt with paper charms, dark green and purple |
| `ShadowWolf` | lean wolf made of black ink standing on four separate legs, ragged brush-stroke fur, white eyes, mouth slightly open |
| `Chochin` | haunted Japanese paper lantern, torn open like a mouth with a long tongue, one big eye, wooden top and bottom ring |

## 6. The valley
| File | Tripo prompt |
|---|---|
| `Torii` | large weathered red wooden torii gate, black roof beam, thick rope with white paper streamers |
| `Bridge` | long arched red wooden Japanese bridge, railings with golden caps, worn planks |
| `Temple` | small wooden mountain temple, curved dark tile roof, red pillars, stone steps, closed paper doors |
| `Inkwell` | ancient round stone well shaped like an ink stone, carved with waves, wide empty basin |
| `Lantern` | mossy Japanese stone lantern, wide roof, glowing window |
| `Pine` | old twisted Japanese pine tree, leaning trunk, flat cloud-shaped clumps of needles |
| `Maple` | Japanese maple tree with thin dark trunk and rounded clumps of red leaves |
| `Cherry` | old cherry tree in full bloom, dark twisted trunk, rounded clumps of pink blossom |
| `Bamboo` | cluster of seven tall bamboo stems with small groups of leaves |
| `Rocks` | set of three mossy grey boulders with sharp brush-like edges |
| `Cliff` | tall narrow rock cliff with vertical cracks and a flat top |
| `Boat` | small old wooden river boat with a curved bow, one oar inside |
| `Banner` | tall black war banner on a bamboo pole, white cherry blossom emblem, torn lower edge |
| `House` | small Japanese farmhouse with a thick thatched roof |

## 7. Later worlds
Only after the first chapter is polished: Jade Dragon, Great Wave, Crowned Stag, Solar Falcon, Walking Mountain, Petalled Empress. I will write their prompts when we decide how each one fights.
