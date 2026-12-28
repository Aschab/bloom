# From strokes to a scroll
![Panoramic direction](../Art/Valley.png)
The 3D valley and the gallery painting consume the same events. The gallery is a separate 2D composition. This wide concept shows the intended visual hierarchy.
 
## How it works now
The finished picture is hidden in the paper from the start, as a faint sketch. **Only the player's strokes bring it out.** Each stroke covers part of the canvas with its colour and bristles; ink drawings show dark inside it, pale shapes stay bare paper, and black paint reverses the two. Where no stroke went, there is no picture.

`Chronicle` remembers the battle (strokes, surf paths, fallen soldiers, deeds, statistics). `Composer` turns that, the kit and a seed into a `Painting`: the hidden picture, then the strokes in the order they were struck, then the seal. `Brushwork` draws strokes and subjects that have no image. `PaintingView` renders any painting at any size and moment, so the still, the timelapse and the 4K export share one path.

- **Left to right:** the scroll is a long sheet read in the order things happened. x is time, measured in brushwork, so busy moments get more room and pauses none. y is how far up the battlefield it was. A chapter is 3.1 times as wide as high, a free fight 2.3 (`aspect` of the composition). The window follows the brush, then draws back until the whole scroll is in sight.
- **Placing strokes:** a stroke keeps its shape and direction, starts from its place in time and moves to where paper is still bare, up or down rather than along (`faithful`). Colours prefer to gather into fields. The girl is always fully painted.
- **How far it reaches:** a chapter's paint covers 46% of the sheet at the start and all of it when every place is cleared. The rest stays bare, with the next guardian barely sketched.
- **How it ends:** the last stretch shows the outcome. Won: the girl standing, gold clouds, cranes, a tree in bloom, the seal. Fallen: her colours run out into black before the end, ink spills, it rains, crows leave, her brush stands in the ground with the ribbon tied to it, no seal. Subjects choose with `won>0` and `lost>0`; end slots are `figure`, `ending`, `offering` and `veil`.
- **Any length of fight:** at most `strokes` strokes are used, heaviest first. Numbers in the kit are for a 16:9 sheet and grow with the length of the scroll. Few strokes are drawn bigger, and a short fight lays its strokes again until the sheet is covered. The timelapse always lasts 10 seconds, or about 1 when skipped.
- **Hard parts** (`"hard": true`: Serpent, Wolf, Temple) take no paint until a heavy foe is beaten, so they stay bare silhouettes. The strokes that landed on that foe paint the part, from tail to head, in the colours used. In a chapter each guardian owns one part (`foe`): Serpent, Wolf, and Temple for the General. In a free fight the Oni stands in. A part shows its three strongest colours as broad fields, so the picture stays readable.

- **Deeds:** what the player did leaves its own picture, at its moment of the scroll, painted by the brush that did it at that moment of the timelapse. Perfect dodge: butterflies. Counter: crows. Combo of 100 or more: lanterns. Twelve or more beaten with one stroke: parasols. Long ride: koi. Oni in a chapter: its mask. Inkwell restored: a tree. A fall: red leaves. The Goddess is painted in gold when the girl becomes her. The best moments are named with their time during the timelapse (`captions`).
- **Places:** a guardian stands at the moment it was beaten, and two never stand in each other. A crowded place moves a picture aside or makes it smaller; it never covers the girl or the seal. The girl can appear twice, once as the Goddess: old scrolls do the same to tell a story.

Same battle, kit and seed give the same painting. Saving stores the finished composition (JSON beside the PNG), so adding art later never changes old paintings. Never rename or delete a shipped image or recipe.

## Adding variation
Everything in a painting is a **subject** in `Assets/BloomGame/Resources/Data/Painting.json`. A subject has any number of **variants**.

- **New look for a subject:** put a picture on plain white in `Share/Art/Painting/` with a name that starts with the subject, such as `Temple_Snow.png`, `Peaks3.png` or `Lily_White.png`. Run the menu Bloom > Rebuild art and arena. It joins the draw with equal weight. No code, no data.
- **Rules for that look:** add `{ "id": "Snow", "when": ["b>.3"], "weight": 2, "scale": 1.1, "tint": "C" }` to the subject's `variants`. `tint` recolours the accent colour of an image.
- **New subject:** add an entry with a `slot` (its place in a composition) or `grows` (the pigments it grows from), then add its picture.
- **New memory of a deed:** give a subject `from` (`perfect counter great flow ride falls well oni goddess general serpent wolf`), `max`, `least` (smallest size that counts) and `sky` if it flies. A picture's red takes the colour of the brush unless `tint` is set.
- **New layout:** add a composition: `aspect`, the ground band, and slots with ranges for x (a share of the width), y and size. `repeat` spreads a slot along the scroll, `end` counts x from where the paint stops, `follow` from another subject. Both of those are in canvas heights.
- **Chapter layouts:** compositions with `"when": ["chapter>0"]` are used after a chapter, and a slot with `only` always holds that subject. A new chapter needs its own layouts with a slot for each guardian.
- **Trying it quickly:** `Bloom -batchmode -bloomcapture <folder> -bloomreport scroll.json -bloompaint 4` paints a saved battle four times. Every bug report holds a `scroll.json`, and a saved run works too.
- **New drawn shape:** write a method in `Brushwork.cs` and name it as the subject's `recipe`. Drawn shapes and images can share a subject; `drawn` sets the weight of the drawn one.
- **New paper:** any `Paper*.png`.

`when` lines are alternatives; the terms inside one line must all hold. Statistics: `kills combo seconds minutes pace hour month goddess perfect counter great flow ride well white hurt falls surf surfing oni general serpent wolf chapter won lost`, and the share of each pigment `r g b m y c w k` (0 to 1). `body: true` keeps white areas inside a picture opaque, for figures and buildings. `mist` hides the feet of something large. Tests catch misspelt statistics and slots.

## Export
- Preview 960 × 540. A saved PNG has as many pixels as 3840 × 2160 in the shape of the scroll, in sRGB. Export from commands on clean background, no menus. Use tiled rendering with 64 px bleed or greater than maximum brush footprint. Crop bleed, check seams. Async readback in bounded queue, avoid allocations on combat thread.
- Adjacent plates stay immutable. Generate matching 6% edge bands on composite only. Share horizon height, slope, pigment and connector type. Use mist to absorb mismatched landscape types. Keep landmarks outside blend. Test two plates before full 11520 × 2160 three-panel strip. Stream rows when over texture limits.
- Timelapse 30 s at 30 fps 1080p. Allocate first 27 s by cumulative event weight (give landmark reveals 6× weight), preserve order, interpolate stroke lengths. Last 3 s show complete saved composition. Empty recording dissolves to paper. Full scroll video pans left to right with ease at joins. Last frame matches still within colour tolerance before encoding.
- Windows x64 prototype an out-of-process or native Media Foundation H.264 MP4 writer early. Verify actual availability, licensing and redistribution before ship. Feed timestamped frames with back-pressure, never buffer the film. On unsupported systems offer a numbered PNG sequence explicitly. This fallback does not satisfy the MP4 milestone. Use a user-chosen local directory, capacity check, temporary file, atomic rename, progress and cancellation. No automatic upload. On save failure keep original work and retry. 

## Special event coverage
Emit one weighted stroke on first active tick for air, counter K, white W and each Goddess attack as well as ordinary primaries. Goddess preserves pigment and adds gilded style flag. Store ability ID, form, tick and brush trajectory. White after a held normal records both actions separately. Miss weight 24, basic contact 96, finisher 155, special 210. A transformation-end seal creates one ornamental imprint at actor position with weight 180, distinct from the final signature. No proc or repeated collider emits another primary. During Final Stroke only record the committed subject event. For aerial, delayed and passive kills use the player's last grounded X at the instant damage becomes lethal, clamped within lake bounds. Never resample on animation completion.
