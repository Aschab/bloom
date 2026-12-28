# From strokes to a scroll
![Panoramic direction](../Art/Valley.png)
The 3D valley and the gallery painting consume the same events. The gallery is a separate 2D composition. This wide concept shows the intended visual hierarchy. The standalone runtime plate is 16:9.
 
## How it works now
`Chronicle` remembers the battle (strokes, surf paths, deeds, statistics). `Composer` turns that, the kit and a seed into a `Painting`: an ordered list of placed things, each with the moment it is painted. `Brushwork` draws subjects that have no image, stroke by stroke. `PaintingView` renders any painting at any size and any moment, so the still, the timelapse and the 4K export share one path.

Same battle, kit and seed give the same painting. Saving stores the finished composition (JSON beside the PNG), so adding art later never changes old paintings. Never rename or delete a shipped image or recipe.

What the player did decides what appears: strokes become water and earth where they were struck, plants grow where a colour is thickest, long surfs become currents, deeds bring landmarks and beasts at the moment they happened, and the figure depends on play style.

## Adding variation
Everything in a painting is a **subject** in `Assets/BloomGame/Resources/Data/Painting.json`. A subject has any number of **variants**.

- **New look for a subject:** put a picture on plain white in `Share/Art/Painting/` with a name that starts with the subject, such as `Temple_Snow.png`, `Peaks3.png` or `Lily_White.png`. Run the menu Bloom > Rebuild art and arena. It joins the draw with equal weight. No code, no data.
- **Rules for that look:** add `{ "id": "Snow", "when": ["b>.3"], "weight": 2, "scale": 1.1, "tint": "C" }` to the subject's `variants`. `tint` recolours the accent colour of an image.
- **New subject:** add an entry with a `slot` (its place in a composition) or `grows` (the pigments it grows from), then add its picture.
- **New layout:** add a composition: the ground band, and slots with ranges for x, y and size. Every layout can also appear mirrored.
- **New drawn shape:** write a method in `Brushwork.cs` and name it as the subject's `recipe`. Drawn shapes and images can share a subject; `drawn` sets the weight of the drawn one.
- **New paper:** any `Paper*.png`.

`when` lines are alternatives; the terms inside one line must all hold. Statistics: `kills combo seconds goddess perfect white hurt falls surf surfing oni general serpent wolf`, and the share of each pigment `r g b m y c w k` (0 to 1). `body: true` keeps white areas inside a picture opaque, for figures and buildings. `mist` hides the feet of something large. Tests catch misspelt statistics and slots.

## Export
- Preview 960 × 540. Default gallery still 1920 × 1080, optional 3840 × 2160 PNG in sRGB. Export from commands on clean background, no menus. Use tiled rendering with 64 px bleed or greater than maximum brush footprint. Crop bleed, check seams. Async readback in bounded queue, avoid allocations on combat thread.
- Adjacent plates stay immutable. Generate matching 6% edge bands on composite only. Share horizon height, slope, pigment and connector type. Use mist to absorb mismatched landscape types. Keep landmarks outside blend. Test two plates before full 11520 × 2160 three-panel strip. Stream rows when over texture limits.
- Timelapse 30 s at 30 fps 1080p. Allocate first 27 s by cumulative event weight (give landmark reveals 6× weight), preserve order, interpolate stroke lengths. Last 3 s show complete saved composition. Empty recording dissolves to paper. Full scroll video pans left to right with ease at joins. Last frame matches still within colour tolerance before encoding.
- Windows x64 prototype an out-of-process or native Media Foundation H.264 MP4 writer early. Verify actual availability, licensing and redistribution before ship. Feed timestamped frames with back-pressure, never buffer the film. On unsupported systems offer a numbered PNG sequence explicitly. This fallback does not satisfy the MP4 milestone. Use a user-chosen local directory, capacity check, temporary file, atomic rename, progress and cancellation. No automatic upload. On save failure keep original work and retry. 

## Special event coverage
Emit one weighted stroke on first active tick for air, counter K, white W and each Goddess attack as well as ordinary primaries. Goddess preserves pigment and adds gilded style flag. Store ability ID, form, tick and brush trajectory. White after a held normal records both actions separately. Miss weight 24, basic contact 96, finisher 155, special 210. A transformation-end seal creates one ornamental imprint at actor position with weight 180, distinct from the final signature. No proc or repeated collider emits another primary. During Final Stroke only record the committed subject event. For aerial, delayed and passive kills use the player's last grounded X at the instant damage becomes lethal, clamped within lake bounds. Never resample on animation completion.
