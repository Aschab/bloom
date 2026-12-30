# Tabi
A sheet of paper that keeps Sumi company and folds itself into whatever the moment needs. Tabi only looks, points and talks: no rule of the game depends on it.

| Form | When | What it does |
|---|---|---|
| Crane | enemies near, bosses | circles above her; when a blow is coming it turns red, calls, and dives towards whoever will strike |
| Fox | running | runs beside her, a little ahead, and looks back |
| Bonsai | standing still for 2.4 s | takes root beside her; its red blossoms open one by one over seven seconds, then petals fall |
| Koi | ink surfing | swims alongside in the wet paint and leaps out of it |
| Lantern | walking away from every goal for 3.5 s, or a new goal opens | floats ahead towards the nearest goal, glowing |
| Butterfly | choosing cards, the colour wheel | flutters to the selection and settles on it |
| Lotus | Sumi falls | folds itself beside her and closes its petals |
| Dragon | Goddess | his true form, seven metres long: weaves behind her and rushes along her strokes |

A form is kept for at least 1.6 s, or 0.5 s when danger, water or a transformation calls. The dragon opens up where he would hide Sumi.

## Tabi teaches
There is no tutorial. Tabi explains each thing at the moment it is needed, once, on a small card tied to Tabi with a thread of ink. `Core/Teacher.cs` decides what and when, the profile remembers what is known.
- The first colours, dodging and countering stop the world until the button is pressed. Everything else is said while the game goes on.
- Banners, wells and trees are explained when she stands next to one. These go before other lessons.
- Guardians: Tabi says what each new move wants the first time it is seen, again when the same move has hurt her twice, and again after losing to that guardian more than once. Texts are the `tip.*` keys in `English.csv`.
- The pause menu has "I know this already". Settings can turn Tabi's explanations off, and on again from the beginning.

## How the folding works
Every model is cut into 26 to 48 flat **facets**. Facets never bend. Each one is hinged on a neighbour along the edge they share, so together they form a tree that starts at one facet in the middle of the body.

1. **Close (0.34 s).** The outermost facets turn over their edges and lie down on their neighbours, then those turn, and so on inwards. Everything ends as a packet on the middle facet.
2. **Press.** The packet is pressed into a flat paper diamond. All eight forms end in the same diamond, so the change from one to the next cannot be seen.
3. **Open (0.46 s).** The next form does the same backwards while the paper makes one full turn. The back of the sheet is bare paper.

`ArtSource/tabi.py` cuts a model, finds the hinges and writes `Tabi<Form>.fbx`, `.jpg` and `.folds.json`. `PaperView.cs` plays the folding, `Paper.shader` moves the finished form (wings, legs, fins), `Tabi.cs` decides the form and the place. A new form needs a model that already looks folded, one line in `FORMS` and one entry in `TabiForm`.

To see all forms in a row: `Bloom -batchmode -bloomcapture <folder> -bloommode tabi -bloomticks 880 -bloomevery 10`.
