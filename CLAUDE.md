# Inkfinity

A working name. The project, the code (`BloomGame`) and the folder of the save files still say Bloom, on purpose: renaming them would lose the player's saves.

Third-person ink-painting action game with some musou in it. Sumi fights crowds and guardians with a giant brush; what the player does in battle becomes a unique painting and timelapse. Goal: a polished, replayable commercial release on Steam for Windows, macOS and Steam Deck.

**Team.** Claude writes all code and most assets. The user owns design direction, taste and playtesting.

## Sources of truth
1. The user's latest direction. 2. This file and `PROGRESS.md`. 3. `Share/` (design bible, concept art, data).

`Share/` is a guide, not a contract. Change it when something plays better, and edit the affected doc so it never contradicts the game. Its process rules (test-first on every task, Windows only, seven modules) are replaced by this file.
Read only what the task needs: `Share/Design/Combat.md` (controls, combat), `Colour.md` (colours, phrases, buffs), `Bosses.md` (the ideas for thirty guardians, all playable in a rough version), `Tabi.md` (the companion and how it folds), `Valley.md` (the first three maps), `Guardians.md` (bosses), `Prologue/` (the playable beginning), `Run.md` (a run, ink, the colour wheel), `World.md` (story, later maps), `Presentation.md` (UI, text, audio), `Share/Engineering/Painting.md` (painting), `Share/Art/` (look, palette).

Start each session with `PROGRESS.md`. Update it when a milestone, decision or open risk changes. Keep it under a page.

## How we work
- Fun first: playable and good-feeling beats complete. Get it on screen early, then iterate.
- Decide technical matters alone. Ask only about taste, scope, money or anything irreversible.
- For feel questions, give the user a short test: what to open, what to press, what to judge (3 steps at most, one question each).
- Push back when a design idea hurts the game, and offer an alternative.
- Report honestly: say what was run, what was not, and what only the user can judge.

## Code
- Unity 6000.3.9f1, URP, Input System. Do not upgrade the editor or packages without a reason.
- Root namespace is `BloomGame`, never `Bloom` (it collides with URP's `Bloom` effect).
- Our files live in `Assets/BloomGame/`; imported packs in `Assets/ThirdParty/`. Never edit third-party code: wrap it.
- Assemblies: `Core` (plain C# rules: combat, crowd, rewards, painting layout; no scene access), `Game` (MonoBehaviours, rendering, UI, audio, saves), `Editor`, `Tests`. Core never references Game.
- Rules run at a fixed 60 Hz tick and emit events. Visuals, audio, UI and the painting only listen. Animation never decides damage timing.
- Tuning lives in data files, not in code. New techniques, enemies and upgrades should be mostly data plus small reusable effects.
- Crowds are arrays drawn with GPU instancing, never one GameObject with an Animator per soldier. No per-frame allocations in combat; pool everything spawned.
- Seeded random for anything that affects a run or a painting.
- All player-facing text goes through localization keys. All input goes through actions with rebindable glyphs.
- Small files, clear names, no speculative abstractions. Add a system when a second use appears. Delete dead code.
- Comments only for a non-obvious *why*.
- Tests only for rules that break silently: combo and mixture logic, rewards, save/load, painting determinism. No tests for visuals, wiring or tuning values.

## Polish bar
A feature is done when it has anticipation, impact, sound, camera and controller response, and reads clearly in a full crowd. Telegraphs always win over effects. Every shake, flash and rumble respects its accessibility setting. UI must be readable at 1280x800 and fully usable with a controller.

## Performance
Target 60 fps at 1080p on a mid-range PC and at 1280x800 on Steam Deck. Steam Deck runs the Windows build through Proton. Test with a full crowd, and measure before claiming a number.

## Assets
- Library: `/Volumes/Arturonchis/superserious/PurePackages/Assets` (read only). Copy only what is used, always with its `.meta` file so references survive. Skip demo folders. Never copy whole audio packs.
- New models, rigs and animations: Blender through MCP. Keep sources in `ArtSource/` (outside Assets), export FBX, 1 unit = 1 m.
- Concept images in `Share/Art` are references, never shipped as game art.
- Log each imported or generated pack in `Assets/ThirdParty/SOURCES.md` with source and license. Never make the repo public: it holds licensed files.

## Git and checks
- Work on `master` in small working commits, and push after each one. Binary files go through LFS (10 GB free quota: do not commit large files that will churn).
- Never commit a project that does not compile.
- Editor: `/Volumes/Arturonchis/Unity/Hub/Editor/6000.3.9f1/Unity.app/Contents/MacOS/Unity`. Batch mode fails while the user has the project open; never close their editor.
- After changing `Share/Data`, run `python3 Share/Tools/validate.py`. After changing `Share/Design/Bosses.md`, the table in `Guardians.md`, or the name or order of a guardian, run `python3 Share/Tools/bosses.py`: it writes `Share/Design/Bosses.html`, where the user notes what they think of each guardian and copies it into the conversation (pictures: `Share/Design/Guardians/<id>.jpg`, 640x360, cut from a film).

## Where things are
- Live tuning: `Assets/BloomGame/Resources/Data/` (`Combat.json`, `Enemies.csv`, `Bosses.json`, `World.json` for the three maps, `Wheel.json` for the colour wheel, `Painting.json`, `Music.json`, `English.csv`). `Share/Data` is only the original proposal.
- Models and animations: `ArtSource/build.sh` regenerates every FBX from scripts. Sumi's clips are in `moves.py`, some posed and some from sword recordings sampled by `mocap.py`; `dummy.py` previews them quickly on a mannequin. The interface is drawn by `textures.py`, stand-ins for missing paintings by `portrait.py`. To change only her, run `girl.py` in Blender: the whole build rewrites every FBX for nothing. The small enemies are in `minions.py`, single props come from `props.py -- --only Maple,Roots`, the deer of the prologue from `deer.py`. Then run the menu Bloom > Rebuild art and arena, which bakes crowd animation, materials, `ArtCatalog` and the Arena scene. Never edit `Art/Generated` by hand.
- Sounds: `Assets/BloomGame/Editor/Sounds.csv` lists every slot. A file in `Share/Audio/` named after a slot (`hit.wav` or `hit_1.wav`) replaces its placeholder on the next rebuild. After changing either, run `python3 Share/Tools/sounds.py` to refresh the user's review page `Share/Audio/Review.html` (its layout is `Share/Tools/sounds.html`). `Share/Tools/listen.sh [id...]` films fights from the built game for that page with a log of every sound (`-bloomsound yes`, `Sfx.Diary`; `-bloomperson .45,.35,.03` plays with the mistakes of a person, `Person.cs`); run it after changing when or how sounds are played. Its films stay out of git in `Share/Audio/Review/`. `Limiter.cs` keeps the sum of all sounds under full scale. `Share/Tools/mix.sh` mixes the user's own recordings (`Share/Audio/New`) into those files and into the stems in `Share/Audio/Music`. `Share/Tools/koto.py`, run in Blender's Python, computes the koto chords and arpeggios, `taiko.py` the drum for notes; in the game they are played with `Koto()` in the key of the song. `Score.cs` plays the songs from their stems; `Music.json` cuts each song into parts counted in bars and says which instruments play when (`Presentation.md`).
- The user makes 3D models with Tripo (`Share/Models/`, prompts in its README), paintings (`Share/Art/Painting/`, prompts in `Share/Art/PROMPTS.md`), and all music and sounds.
- A guardian is one class in `Core/Guardians/` with its riddle: `Probe` answers a stroke on the shell, `Felled`, `Blasted`, `Joined` and `Landed` hear what happens to soldiers, `Help` tells the automated player what to do. `Blight.cs` (Core) has the shell, the eight seconds it is open and how it grows back; `Army.cs` (Core) lets a guardian call, send, turn and throw soldiers. `BlightView.cs` draws what it leaves in the field (strands, river, drops, threads, pearls), `Puppets.cs` the temporary bodies out of `Shapes.cs`, `React.cs` (`Shell`, `Rain`) what the player sees and hears. `Trials.cs` is the menu of single guardians by world and its log. 24 of them are a `Warden` (`Core/Guardians/Warden.cs`): their attacks are `acts` in `Bosses.json`, their things in the field are `Things` drawn in `FieldView.cs`, their bodies are in `Troupe.cs`, and `blow` on a move (or `=` `!` `~` before an act) says whether it can be dodged, `patience`, `might` and `yields` how unforgiving, hard and quick a guardian is, every name they `Say` needs a row in `Answers.cs` and, if it is shown, a text `part.<name>`.
- `Guises.cs` (Core) turns guardians into shapes of paint that cannot be hurt, `GuiseView.cs` draws them; difficulties are `washes` in `Bosses.json`, and `2:move` in a pattern means from the second one on. `GooView.cs` draws the black ooze on guardians and big enemies (the Blight; how much: `Boss.Foul`, column `foul` in `Enemies.csv`), `StrokeView.cs` what they take from the land (`Foul`, `Cleanse`, `Heal`). `SignView.cs` draws warnings and hit marks around the girl, `FlockView.cs` the ink and creatures beaten soldiers turn into, `QuestView.cs` banners, wells and trees, `CageView.cs` the General's prison. `Tabi.cs` decides what the companion does and `PaperView.cs` folds it; `Teacher.cs` (Core) decides what it explains and `LessonCard.cs` draws the card. `Plan.cs` (Core) lays a map out from its seed, `Foes.cs` (Core) moves the minions, `Land.cs` draws the map of roads and rivers that the ground shader reads, and which way the water runs. Rivers can only be crossed on the brush: `Banks.cs` (Core) knows how deep the water is, `Ford.cs` what happens there.
- The prologue: `Prologue.cs` (Core) has its rules, `Dream.cs` leads through its scenes, `PrologueView.cs`, `VoidView.cs` and `DeerView.cs` draw it, `Caption.cs` writes the words (also Tabi's hints in boss fights), `InkView.cs` the strokes of ink that fly to her brush, `BirthView.cs` the strokes that paint her at the start (one canvas holds when the brush passes each spot; `Birth.hlsl` lets her body, reflection and the spare ink read it). Its map is closed: in `World.json` `glades` are the round places she can walk in, `verge` the ground beside a road, `when` on a road names what opens it (`"B"`: once blue has been used, `"!B"`: closed while blue is held but not yet used), and scatter with `"where": "edge"` plants the walls along all of it.
- The last stroke: `Finale.cs` (Core) offers three and lets the guardian fall, `finales` and `scenes` in `Bosses.json` say how each of the eight looks, `LastCard.cs` shows the choice, `LastView.cs` the sky, weather and camera, `Vignette.cs` (Core) composes the little pictures. The journey between chapters is `ChapterScroll.cs`; its places are `stops` in `World.json`.
- Interface: `Ui.cs` has the parts every screen is made of (strokes, scrolls, pots of ink), `KeyRow.cs` the buttons and the line of hints. Fonts and rules in `Presentation.md`.
- What can be bought is a row in `Wheel.json`: `group` "ink" or "style" means one in use per colour, `change` says what it does, `after` which guardian opens it, `grow` how much each purchase raises the next price. Rules read it through `Gifts` (`Wheel.cs`), strikes and styles are in `Combat.json`.
- `Game.cs` is the loop, `Flow.cs` moves between title, chapter and free fight, `React.cs` answers battle events, `Store.cs` keeps settings, run, profile (ink, wheel, what Tabi has explained) and gallery (the settings menu has two debug rows: `Profile.free` unlocks everything without touching what was earned, `Store.Reset` moves all saved files to `Before reset/`), `Screens.cs` draws menus and `WheelScreen.cs` the colour wheel. Automated runs save nothing unless given `-bloomdata <folder>`.
- `AutoPlay.cs` films and times the game without a player: `Bloom -batchmode -bloomcapture <folder> [-bloomscript RRYB] [-bloomarmy 300] [-bloomticks 900] [-bloomevery 40]`. Look at frames after every visual change. `-bloomevery 6000` renders every frame for timing. Add `-bloommode title|prologue|chapter|lessons|free|wheel|tabi|boss|trial|last|journey|menu`: `lessons` is a chapter with Tabi's explanations, `wheel` takes `-bloomcleared <colour>,<line>`, `boss` needs `-bloomcleared` with the id of a guardian (`+` after it starts in the second form, `++` in the third, `:.3` with that share of its strength, `-bloomwash 1|2` for a harder one), `trial` the same id for a fight as from the menu with the page after it, `last` the same names and `-bloomlast <way>,<colour>`, `journey` takes what is remembered (`general:P:dusk,serpent:O:tide`), `menu` is `settings`, `wash`, `pause`, `lost` or `guardians`. For a chapter, `-bloomchapter 0|1|2` chooses the map and `-bloomcleared banner0,banner1` (`well0`, `tree0`) starts further in. `-bloomwheel wings,R.sun` owns those upgrades.
- `Share/Tools/shots.sh [id...]` takes pictures of the fullest moments of fights into `Share/Screenshots/` (out of git): the fight is played once to find them (`-bloombusy yes` writes `busy.csv`) and once to draw them (`-bloomframes 310,522`). `-bloommode boss` takes a crowd with `-bloomarmy`.
- `Share/Tools/clips.sh [id...]` films the clips for the lesson cards and the colour wheel from the built game; the scenes are the rows of `ArtSource/clips.csv`, acted out by `Rehearsal.cs`, where the letters of a script are explained. `Clip.cs` plays them with their buttons. Film a clip again when what it shows looks different, not for every change: together they are 16 MB.
- Bug reports: the pause menu, F8, or by itself when something impossible happens. They land in `~/Library/Application Support/Bloom/Bloom/Reports/` (from the editor: `DefaultCompany/Bloom`), beside the player's run, profile and gallery, with `info.txt`, `trace.csv` (one line per tick) and `state.bin`. `-bloomreport <folder>` replays one exactly, but only in the version that wrote it: check out the commit from that time. After changing a battle from outside its rules, call `recorder.Cut()`.
- While the user's editor is open, compile, test and build in a synced copy of the project outside this folder.
