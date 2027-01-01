# Tabi
A sheet of paper that keeps Sumi company and folds itself into whatever the moment needs. Tabi only looks, points and talks: no rule of the game depends on it.

| Form | When | What it does |
|---|---|---|
| Crane | enemies near, bosses | circles above her; when a blow is coming it turns red, calls, and dives towards whoever will strike |
| Fox | running | runs beside her, a little ahead, and looks back |
| Bonsai | standing still for 2.4 s | takes root beside her; its red blossoms open one by one over seven seconds, then petals fall |
| Koi | ink surfing | swims alongside in the wet paint and leaps out of it |
| Lantern | about 75 s without progress, more than 24 m from every goal | floats ahead towards the nearest goal, glowing. Nothing else in the game points the way |
| Butterfly | the colour wheel | flutters to the selection and settles on it |
| Lotus | Sumi falls | folds itself beside her and closes its petals |
| Dragon | Goddess | his true form, seven metres long: weaves behind her and rushes along her strokes |

A form is kept for at least 1.6 s, or 0.5 s when danger, water or a transformation calls. The dragon opens up where he would hide Sumi.

## Tabi teaches
The prologue teaches everything that is the same everywhere, inside its story and without cards (`Prologue/The_First_Stroke.md`). After it Tabi only explains what the maps add, at the moment it is first needed; whoever skipped the prologue gets all of it that way. `Core/Teacher.cs` decides what and when, the profile remembers what is known.
- **The world stops for a card**: a short clip of how it looks, two or three sentences, and the buttons, which light up when they are pressed in the clip. It waits as long as the player likes. Fight buttons do not close it by accident.
- **Then the player tries it.** A small card stays until it has worked. The dodge and the counter stop the world a second time, at the very moment the button counts.
- A blow or a place goes before any other lesson. Between two others there are at least eight seconds.
- **Guardians are never interrupted.** No lesson starts during a boss fight or after a chapter is won. Tabi calls out one short hint in the middle of the fight instead, when a move is seen for the first time, when it has hurt her twice, or after losing to that guardian more than once. Texts are the `learn.*` and `tip.*` keys in `English.csv`.
- The pause menu has "I know this already". Settings can turn Tabi's explanations off, and on again from the beginning.
- **The clips are filmed in the game itself.** `Share/Tools/clips.sh` acts out every row of `ArtSource/clips.csv` and writes them to `Resources/Lessons`. The colour wheel shows clips of its moves and strokes from the same folder. Film one again when what it shows has changed.

## How the folding works
Every model is cut into 26 to 48 flat **facets**. Facets never bend. Each one is hinged on a neighbour along the edge they share, so together they form a tree that starts at one facet in the middle of the body.

1. **Close (0.42 s).** The outermost facets turn over their edges and lie down on their neighbours, then those turn, and so on inwards. Everything ends as a packet on the middle facet.
2. **Press.** The packet is pressed into a flat paper diamond. All eight forms end in the same diamond, so the change from one to the next cannot be seen. He stays a packet for 0.36 s, when danger calls only 0.14 s. In the first scene, where the tree becomes a crane, everything takes about twice as long and the packet trembles in the air for a good second (`Care` in `Tabi.cs`): the user wanted to have time to see it.
3. **Open (0.56 s).** The next form does the same backwards while the paper makes one full turn. The back of the sheet is bare paper.

`ArtSource/tabi.py` cuts a model, finds the hinges and writes `Tabi<Form>.fbx`, `.jpg` and `.folds.json`. `PaperView.cs` plays the folding, `Paper.shader` moves the finished form (wings, legs, fins), `Tabi.cs` decides the form and the place. A new form needs a model that already looks folded, one line in `FORMS` and one entry in `TabiForm`.

To see all forms in a row: `Bloom -batchmode -bloomcapture <folder> -bloommode tabi -bloomticks 880 -bloomevery 10`.
