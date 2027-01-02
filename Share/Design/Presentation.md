# Player-facing language, interface and sound
## Voice policy
Characters communicate through written overlays. No spoken lines, synthesized speech, recorded muttering or voice-like syllable tracks. A short optional brush flick or instrumental note can identify a speaker. Silence it independently. Expressions, gestures and changes in ink weight carry emotion. Never map one sound to each letter. Do not block platform screen readers.

## English first
Install the editor-compatible Unity Localization package at project creation. One English locale (en). Use String Tables for UI and narrative, Smart Strings with named arguments. Data/English.csv is the initial import source. Map its three columns to key, source value and translator note in an editor importer. Preserve persistent table IDs across reimport, never key content by English. Add translations in separate columns or tables. Save IDs, raw values, timestamps and speaker IDs, never rendered prose. Pass dynamic bindings as inline action sprites with text alternatives. Use full messages, locale-aware number and plural forms and Unicode fonts with licensed fallback. Never concatenate translated fragments or bake words into art. Include boss names, move labels, tutorial text, seal prompts, export messages, achievements and accessibility text. Storefront localization is separate. 
   
Resolve saved locale → supported system locale → en. A missing entry falls back to English and logs once. Missing English is a CI error. Refresh open overlays, choices and prompt glyphs on locale or input change without reopening or rerolling. Allow independent scale 100–175%, adjustable background, reflow, controller scrolling and line height. Test pseudo-locales with +50% expansion, combining accents, CJK glyphs and RTL layout with correctly shaped text before enabling any new locale. No flags as language identifiers. Provide translator context for names and variables. Keep user art free of localized UI. Give exports locale-neutral stable filenames.
 
## Between two places
Black and white ink is poured over the screen until nothing else is left, and then clears. It never slides across like a curtain: it wells out of a few spouts beyond one side and spreads, fast at first and then slower, and each new pool pushes the older ones outwards, as in marbled paper. It clears like ink on water: clear spots open in many places, first near the middle, and push it aside into veins that thin out. The user's pictures for it are in `Share/Art/Ink`; each became one of three ways to pour: a tide with frayed edges and grey veils, round white fingers with cells in the black, a bloom that opens out of a corner. Every time it comes from another side than the last time, the way, the first ink and the eddies change too, so it is never the same twice.

It is the one transition between playing and anything else: from guardian to guardian, from a guardian to the wheel, from the wheel or the scroll to the next map, and in the prologue from the deer to the empty page. It covers in 1.05 s, stays 0.12 s and clears in 1.2 s, and she can move again while the last third still runs. What was open stays as it is until it is covered, and no button does anything meanwhile. The next place is loaded while nothing can be seen. Its sound is `pour`. Without flashes (settings) a plain sheet of paper does the same. `Veil.cs`, `Pour.hlsl`.

## Flow and focus
| Surface | Presentation and first focus | Exit |
|---|---|---|
| Title | Continue if there is a saved run. The journey, The colour wheel, Free painting, Gallery, Settings, Quit | Nothing |
| The journey | One long painted scroll with every chapter. What was played is painted, guardians in the colour of their last stroke; the rest is bare paper. Opens after the prologue and after a finished run, and paints the new part first | Title |
| Tabi's cards | One short line and the button, at the moment it is needed (`Tabi.md`). Lessons stop the world until the button is pressed, never during a boss fight | Pause menu, "I know this already" |
| Prologue | No interface but a few words, and a button when nothing happens for a while. First black, then the forest, then the empty page, where life, ink and the health of the doll are shown. Ends with the first painting, the name of the game, a first visit to the colour wheel and the journey | Pause menu, skip |
| Colour wheel | Twelve colours, white, black and Sumi. On the right what can be bought, in groups: moves, its strokes, its ink. In the middle a clip of the chosen one with its buttons (`Run.md`) | Back to results or title |
| Workshop | Brush rack, gallery, sketchbook, seal, scroll. List equivalent to walking | Back to title |
| Field | Top left a plum blossom, with a gold ring that closes when five buffs are at work (only once the Goddess has been met), life as a brushstroke, buffs as pots of ink. Top right the combo. Bottom left three pots of ink with their buttons and the strokes of the current phrase. Ink only when it changes | Menu pauses, View opens map |
| Guardian | Name, life as a brushstroke, a gold line for its poise, what fits as pots of ink | The last stroke: three scrolls, one for each attack button (`Guardians.md`) |
| Results | Full artwork first. Watch, save PNG, export video, continue | Back to gallery or return to route |
| Gallery | Chronological thumbnails, filter unfinished, pan and zoom scroll, replay, cancel export | Restore focus to selected work |
| Settings | Controls, language, mix, assists, motion, contrast and text | Apply, cancel and reset with confirmation |
 
South confirms and East cancels in UI, D-pad navigates. Keep a focus stack for nested modals, block gameplay on UI frames. On disconnect auto-pause and show reconnect or keyboard. Provide remapping, invert Y, hold alternative, vibration scale, camera shake zero, high contrast, no flashes, reduced particles and optional fixed framing. Friendly text cannot obscure enemy tells. 
   
Dialogue priority story > tutorial > chatter. Pin lines to a safe margin with speaker name and symbol, two lines at normal scale, wrap to pages by measured width. Ambient duration max(3 s, graphemes/14 + 1 s), postpone during hard tells. No mandatory input during battle. Critical text pauses in safe scenes and awaits confirmation by default. Allow instant whole lines, history, adjustable auto advance. Cancel cosmetic chatter at transitions, queue important entries. Never time a critical choice against reading speed. The last stroke waits for the player for as long as it takes.
 
## Nonverbal score
**The taiko.** A short note about what she did ("60 beaten in one ride") comes with one low stroke of a taiko, a new personal best with two (`taiko`, `taiko_double`, computed by `Share/Tools/taiko.py`). Bests are kept in the profile: most beaten with one stroke, longest chain.

**The koto.** In a fight, "that was right" is one short chord (`right_1` to `right_3`) or one stroke of the taiko, never a tune: the user's decision. There is no harp anywhere in the game, and never will be: the user's decision too. Outside of fights everything that is won is answered by a koto: a pigment, a lantern, a restored well or tree, the Goddess, the question when a guardian kneels, the answer, and a long arpeggio when it falls. `Share/Tools/koto.py` computes these sounds string by string, all in F, and the game tunes them to the song that plays (`key` in `Music.json`, semitones from F). The bell voices of the first builds are gone.

**How often.** Good sounds wear out, so `React.cs` counts for all of them together. Two sounds of the koto are never closer than a second.
| Sound | File | When | At most |
|---|---|---|---|
| `right` | koto chord | a good piece of the shell goes | once in 5 s, a taiko in between |
| `taiko` | one blow | a small step, a perfect colour, a feat | once in 1.6 s |
| `sparkle` | Koto-Sparkle | the shell bursts: the riddle is solved | rare by itself |
| `wrong` | Koto-Bend | the wrong colour, or something that feeds the Blight | once in 7 s |
| `grudge` | Koto-Depth | the guardian is about to strike back | rare by itself |
| `roll` | Taiko-Roll | a fight with a guardian begins, and it roars on the last blow | |
| `find`, `flow` | Koto-Ripple, Koto-Warm | a shrine is found; something is bought, Sumi has been painted | |
| `pop` | one bubble | beaten soldiers | three in a row, then 1.5 s of silence |
| `pour` | Ink_Swish and Ink_Splat, slowed down | ink covers the screen on the way to another place, and clears | |

Original instrumental layers only. Workshop dry brush and sparse plucked notes. Valley bed is bamboo wind and water, add low drums at first well, string tremolo as river rises and wide resonant percussion at eclipse. Crossfade layers at phrase boundaries without scheduling combat to music. R wood impact, G reed crack, B water sweep, M echo, Y bell, C whirl, K brief silence, W breath of air. Prioritise threats over score, duck music 4 dB for major attacks. Aggregate fodder impacts per 60 ms window. Separate master, music, environment, combat, narrative cue and UI buses. Provide optional visual sound-direction markers. No vocal stems or music in default share exports.

## Music in the game now
Every song is the user's, delivered as stems: plucked strings, strings, winds, brass, bass, drums and voice. `Score.cs` plays them out of `Resources/Data/Music.json`, where a song is cut into parts counted in bars.
- A part repeats until the game wants another, and changes at the end of a bar. Parts are entries, loops and endings.
- **Each chapter grows.** It begins with a few instruments. Every cleared place adds more, and a fight nearby brings in the drums and bass that belong to its heat. The guardian has a song of its own, and an ending when it falls.
- **The prologue** plays *First Stroke* (the song `stroke`, 78 BPM, B flat minor), which is on trial. To hear the old one, *Awakening of the Goddess* a tenth slower and without its voice, write `dawn` instead of `stroke` in `World.json`. Each pigment brings its own instruments; all three together play the full theme. The voice of the Goddess is first heard at the lake. Sumi is painted on the beats of this song before it begins, and her steps on the black water are two for every beat.
- **The title and the wheel** play *Origami Fox's Journey*.
- `Share/Tools/mix.sh` prepares new stems; `mix.sh dawn` makes the slower ones of `dawn` from `goddess`, and its last number is the speed. After changing it, `first` and `bar` of `dawn` in `Music.json` are those of `goddess` divided by that speed. A new song is its files in `Share/Audio/Music` and an entry in `Music.json`.

## The look
After the user's mockup `Share/Art/BetterUx.png`: everything is made of the same few things. Paper scrolls between wooden rollers with gold ends, black brushstrokes that paint themselves in, red for what is selected, plum blossoms, gold only for what is special.

| Font | For |
|---|---|
| Moonfold | names of places and guardians, titles, menu rows |
| Inkstorm | the combo and what is shouted in battle |
| Reed | short labels: buttons, HITS |
| Alegreya Sans | everything longer than a few words, and every language the three above cannot write |

The pieces are drawn by `ArtSource/textures.py` and moved by `Shaders/UiInk.shader`. `Ui.cs` has the parts to build a screen from: `Inked` (a stroke that paints itself), `Hanging` (a scroll), `Pot` (ink in a black rim); `KeyRow.cs` shows buttons and the line of hints at the foot of a screen.

## In the game now
- No arrows or distances to a goal. The aim is one line, what to look for a smaller one below it, shown for nine seconds when it changes.
- Lesson cards stop the game, show a clip and wait (`Tabi.md`). Everything is readable at 1280x800 and works with a controller.
