using System;
using System.Collections.Generic;
using System.Linq;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Moves between title, chapter and free fights, and keeps the run saved.</summary>
    public sealed partial class Game
    {
        enum Mode { Title, Chapter, Free, Prologue }
        Mode mode; RunSave run; float introT, endT; Action afterPainting; float banked;

        static Row Do(string key, Action go) => new() { Label = () => Loc.Get(key), Go = go };
        static Row Toggle(string key, Func<bool> get, Action<bool> set) => new() { Label = () => Loc.Get(key), Value = () => Loc.Get(get() ? "common.on" : "common.off"), Adjust = _ => { set(!get()); Store.SaveSettings(); } };
        static Row Slide(string key, Func<float> get, Action<float> set, float max = 1) => new() { Label = () => Loc.Get(key), Value = () => $"{get() * 100:0}%", Level = () => get() / max, Adjust = d => { set(Mathf.Clamp(Mathf.Round((get() + d * .1f) * 10) / 10, 0, max)); Store.SaveSettings(); } };

        Plan Place(int at, uint s) => plan is { } p && p.Def.Index == at && p.Seed == s ? p : new Plan(world[at], s, rules);

        void Fresh(Mode m, uint s, Plan at = null)
        {
            Bank(); banked = 0; var use = rules.With(Store.Profile.InUse); at ??= Place(0, 7); if (use != data || at != plan) { data = use; plan = at; recorder = new Recorder(data, plan); valley.Build(plan); strokes.Cover(plan.Def); } recorder.Cut(); mode = m; battle = new Battle(data, s) { Population = 0 }; battle.Hero.Blessed = m == Mode.Free || Store.Profile.free && m == Mode.Chapter; battle.Past.AddRange(Store.Profile.past); battle.Hour = bot != null ? 12 : DateTime.Now.Hour; last.Clear(); choice.Hide(); journey.Close(); side = 0; plan.Shape(battle); battle.Hero.Pos = new Vector3(plan.Def.startX, 0, plan.Def.startZ); battle.Hero.Yaw = 0; log = new Chronicle(); log.Stats["hour"] = bot != null ? 12 : DateTime.Now.Hour; log.Stats["month"] = bot != null ? 6 : DateTime.Now.Month; chapter = null; teacher = null; story = null; blank = null; trial = null; swoopT = 0; voids.Off(); scene.Reset(null); deer.Reset(); ink.Clear(); caption.Clear(); hero.Armed = true; hero.Act(null); hud.Dress(true, 7, true); strokes.Clear(); signs.Clear(); flock.Clear(); gifts.Clear(); valley.Reset(null);
            focusT = focus = impact = 0; popT = pluckT = -9; acc = freeze = slowT = introT = endT = 0; slow = 1; from = wake = battle.Hero.Pos; screens.Clear(); hud.Show(m != Mode.Title); rig.Cut(battle.Hero.Pos + Vector3.up * 1.25f, 0, 18, 7.5f); var here = plan; rig.Room = here.Def.glades.Length > 0 ? p => here.Room(p) : null; tabi.Reset();
        }

        /// <summary>Moves the ink won in this fight into the profile. It stays the player's whatever happens next.</summary>
        void Bank() { if (chapter == null && (blank == null || again) || replay != null || battle.Harvest <= banked) return; float won = (battle.Harvest - banked) * (chapter == null ? 1 : rules.Washes[run.wash].ink); Store.Profile.ink += won; if (chapter != null) run.ink += won; banked = battle.Harvest; Store.SaveProfile(); }
        public void Wheel(Action after, int spot = 4, int line = -1) { Bank(); wheel.Show(rules, Store.Profile, after); wheel.Point(spot, line); }

        // ------------------------------------------------------------ title
        void Title()
        {
            Fresh(Mode.Title, 5); battle.Hero.Pos = from = new Vector3(2.5f, 0, -67); battle.Peaceful = true; battle.SpawnBlock(new Vector3(0, 0, -26), 180, "Ashigaru 150", 1, true, 15); rig.Cut(battle.Hero.Pos + new Vector3(-2.6f, 1.9f, 3), 4, 5, 8.5f); var saved = Store.Run; var p = new Page { Title = Loc.Get("title.game"), Bare = true };
            if (saved != null) p.Rows.Add(Do("title.continue", () => veil.Through(() => Chapter_(saved))));
            p.Rows.Add(Do("title.journey", () => Journey(false))); p.Rows.Add(Do("wheel.title", () => Wheel(null))); p.Rows.Add(Do("trial.title", Guardians)); p.Rows.Add(Do("title.free", () => veil.Through(Free))); p.Rows.Add(Do("work.gallery", () => Gallery())); p.Rows.Add(Do("title.settings", Options)); p.Rows.Add(Do("title.quit", Application.Quit)); screens.Push(p);
        }

        /// <summary>The scroll with all chapters. Fresh: the last of them was finished just now.</summary>
        public void Journey(bool fresh) { var p = Store.Profile; int done = p.intro < Done ? 0 : p.chapters > 0 ? 2 : 1; if (p.free) done = Mathf.Max(done, Array.FindLastIndex(world.stops, s => s.built)); journey.Show(p, done, Store.Run != null, fresh, Travel); }
        void Onto(bool fresh) => veil.Through(() => { Title(); Journey(fresh); });
        void Travel(string id, bool anew)
        {
            if (id == "prologue") { veil.Tone(Color.black); veil.Through(() => Dream(Store.Profile.intro >= Done)); } else if (Store.Profile.free) { journey.Close(); Choose(); } else if (Store.Run is not { } r) { if (Store.Profile.wash > 0) journey.Close(); Begin(); } else if (anew) { journey.Close(); Again(); } else veil.Through(() => Chapter_(r));
        }

        void Again() => screens.Push(new Page { Title = Loc.Get("new.title"), Text = Loc.Get("new.text"), Back = screens.Pop, Rows = { Do("new.no", screens.Pop), Do("new.yes", Begin) } });
        void Begin() => Begin(-1);
        /// <summary>Whoever has painted the valley can choose how dark the wash is: the guardians are stronger and know more, and there is more ink.</summary>
        /// <summary>Map: begin there, for testing, and go on as they are written.</summary>
        void Begin(int map)
        {
            int open = Store.Profile.free ? 2 : Store.Profile.wash; void Go(int wash) => veil.Through(() => { Store.DropRun(); var r = new RunSave { seed = NextSeed(), chapter = map, wash = wash }; if (map < 0) { r.route.AddRange(world.Route(r.seed)); r.chapter = r.route[0]; } Chapter_(r); }); if (open == 0) { Go(0); return; }
            var p = new Page { Title = Loc.Get("wash.title"), Text = Loc.Get("wash.text"), Back = screens.Pop, At = open }; for (int k = 0; k <= open; k++) { int wash = k; p.Rows.Add(Do("wash." + (k + 1), () => Go(wash))); } p.Rows.Add(Do("common.back", screens.Pop)); screens.Push(p);
        }
        uint NextSeed() => seed = seed * 1664525 + 1013904223;

        /// <summary>Debug: with everything unlocked a run can begin on any map.</summary>
        void Choose()
        {
            var saved = Store.Run; var p = new Page { Title = Loc.Get("debug.where"), Text = saved != null ? Loc.Get("debug.where.text") : "", Back = screens.Pop }; if (saved != null) p.Rows.Add(Do("title.continue", () => veil.Through(() => Chapter_(saved)))); foreach (var c in world.chapters) p.Rows.Add(Do("chapter." + c.id, () => Begin(c.Index))); p.Rows.Add(Do("common.back", screens.Pop)); screens.Push(p);
        }

        /// <summary>Debug: asks first, then the game starts like on its first day.</summary>
        void StartOver() => screens.Push(new Page { Title = Loc.Get("debug.reset.title"), Text = Loc.Get("debug.reset.text"), Back = screens.Pop, Rows = { Do("debug.reset.no", screens.Pop), Do("debug.reset.yes", () => { veil.Tone(Color.black); veil.Through(() => { if (!Store.Reset()) { Title(); return; } chapter = null; Dream(false); }); }) } });

        void Options()
        {
            var s = Store.Settings; screens.Push(new Page
            {
                Title = Loc.Get("title.settings"), Back = screens.Pop, Rows = { Slide("settings.sound", () => s.sound, v => s.sound = v), Slide("settings.music", () => s.music, v => s.music = v), Slide("settings.text", () => s.text, v => s.text = Mathf.Max(.5f, v), 2), Slide("settings.look", () => s.look, v => s.look = Mathf.Max(.1f, v), 2), Toggle("settings.invert", () => s.invert, v => s.invert = v), Slide("settings.shake", () => s.shake, v => s.shake = v), Toggle("settings.flashes", () => s.flashes, v => s.flashes = v), Toggle("settings.hints", () => s.hints, v => s.hints = v), Toggle("settings.teach", () => s.teach, v => { s.teach = v; if (v) { Store.Profile.known.Clear(); Store.SaveProfile(); } }), Toggle("settings.rumble", () => s.rumble, v => s.rumble = v), Toggle("debug.unlock", () => Store.Profile.free, v => { Store.Profile.free = v; Store.SaveProfile(); }), Do("debug.reset", StartOver), Do("common.back", screens.Pop) }
            });
        }

        void Gallery() => screens.Browse(Store.Gallery(), w => { if (Store.Load(w) is not { } p) return; painting.Again = false; painting.Show(p, w.title); hud.Show(false); afterPainting = null; }, () => { });

        void Pause()
        {
            var p = new Page { Title = Loc.Get("pause.title"), Text = chapter is { Finished: false } ? $"{Loc.Get("chapter." + plan.Def.id)}\n{Hud.Aim(chapter)}   {Hud.Clue(chapter)}" : "", Back = screens.Pop, Rows = { Do("pause.resume", screens.Pop) } }; if (trial != null) { p.Rows.Add(Do("trial.again", () => Meet(trial.Foe))); p.Rows.Add(Do("trial.choose", Guardians)); } if (teacher is { Now: not null } t) p.Rows.Add(Do("pause.skip", () => { screens.Pop(); t.Skip(); })); if (mode == Mode.Free && trial == null) p.Rows.Add(Do("pause.finish", () => { screens.Clear(); FinishFree(); }));
            if (story != null || blank != null) { if (story is { Busy: true } || blank is { Busy: true }) p.Rows.Add(Do("pause.scene", () => { screens.Pop(); if (blank != null) SkipPage(); else SkipScene(); })); p.Rows.Add(Do("pause.anew", () => { screens.Clear(); veil.Tone(Color.black); veil.Through(() => Dream(true)); })); p.Rows.Add(Do("pause.prologue", () => { screens.Clear(); Leave(); })); }
            if (chapter != null) p.Rows.Add(Do("pause.painting", () => Show(null))); p.Rows.Add(Do("pause.controls", () => screens.Push(new Page { Title = Loc.Get("pause.controls"), Text = controls.Fill(Loc.Get("help.text")), Big = true, Back = screens.Pop, Rows = { Do("common.back", screens.Pop) } }))); p.Rows.Add(Do("title.settings", Options)); if (mode != Mode.Prologue) p.Rows.Add(Do("report.save", Complain)); p.Rows.Add(Do("common.title", () => veil.Through(Title))); screens.Push(p); sfx.Play("ui_back");
        }

        // ------------------------------------------------------------ modes
        public void Free() { Fresh(Mode.Free, NextSeed()); battle.Weights = null; battle.Hero.Pos = from = wake = new Vector3(0, 0, -26); battle.Population = 150; rig.Cut(from + Vector3.up * 1.25f, 0, 20, 8.5f); }

        /// <summary>A single guardian in its own place.</summary>
        public void Arena(string who, int phase, uint s, int wash = 0)
        {
            var foe = Array.Find(data.Bosses, x => x.id == who); int n = Array.FindIndex(world.chapters, c => c.id == foe.map); Fresh(Mode.Free, s, Place(n, s)); battle.Hero.Tier = 3; var home = plan.Def.gate.Pos; battle.Boss = Boss.Make(foe, home, s, wash); battle.Boss.Phase = phase; if (battle.Boss.Shelled) battle.Boss.Round = phase; battle.Hero.Pos = from = wake = home + Vector3.back * 14; rig.Cut(from + Vector3.up * 1.25f, 0, 20, 8.5f);
        }

        void FinishFree() { painting.Again = true; veil.Through(() => Show(null)); }

        /// <summary>Starts or continues a run.</summary>
        public void Chapter_(RunSave r)
        {
            Fresh(Mode.Chapter, r.seed + (uint)(r.cleared.Count * 97 + r.chapter * 1013), Place(r.chapter, r.seed)); run = r; chapter = new Chapter(plan); chapter.Load(r.cleared); if (Store.Settings.teach && bot is not { Alone: true }) teacher = new Teacher(Store.Profile.known, Store.Profile.falls); battle.Kills = r.kills; if (r.chronicle != "") log = Chronicle.FromJson(r.chronicle); else log.Count("chapter"); battle.Wash = r.wash;
            battle.Hero.Hp = Mathf.Min(r.hp, battle.Hero.MaxHp); chapter.Enter(battle, r.Stage); if (chapter.Finished) endT = 1; from = wake = battle.Hero.Pos; valley.Reset(chapter); rig.Cut(from + Vector3.up * 1.25f, 0, 18, 7.5f); if (r.cleared.Count == 0) { hud.Banner("chapter." + plan.Def.id, Look.Ink); hud.Line("story." + plan.Def.id); Save(); }
        }

        void Save()
        {
            Bank(); run.cleared = new List<string>(chapter.Cleared); run.hp = battle.Hero.Hp; run.kills = battle.Kills; run.chronicle = log.ToJson(); Store.SaveRun(run);
        }

        // ------------------------------------------------------------ chapter
        void Hear(in News n)
        {
            switch (n.Kind)
            {
                case NewsKind.Boss: introT = 2.6f; hud.Banner("name." + n.Site.Def.kind, Look.Ink, true); hud.Line(n.Site.Def.kind == "general" ? "story.return" : n.Site.Def.kind == "wolf" ? "story.wolf" : "boss.serpent"); Overture(n.Site.Def.kind == "wolf" ? "howl" : "roar_" + n.Site.Def.kind); break;
                case NewsKind.Opened: if (n.Site != chapter.Gate) break; hud.Line("open." + n.Site.Def.kind); sfx.Play(n.Site.Def.kind == "wolf" ? "howl" : "roar_" + n.Site.Def.kind, .55f); rig.Shake(.25f); break;
                case NewsKind.Wave: if (n.Site != null) { sfx.Play("fallen", .35f, 1.4f); hud.Note($"{Loc.Get("aim.waves")}  {n.Site.Wave} / {chapter.Def.waves.Length}"); } break;
                case NewsKind.Done: if (n.Site.Def.kind == "well") { strokes.Cleanse(n.Site.Pos, 44); log.Do("well", n.Site.Pigment, n.Site.Pos, 10); hud.Banner("banner.well", Look.Of(n.Site.Pigment)); Koto("restored", .9f); rig.Kick(1); rig.Shake(.3f); fx.Petals(n.Site.Pos, 5, n.Site.Pigment, 120); } else if (n.Site.Def.kind == "serpent") hud.Line("story.after"); else if (n.Site.Find) Found(n.Site); else if (n.Site.Canvas) Blossomed(n.Site); break;
                case NewsKind.Painted: Painted(n); break;
                case NewsKind.Saved: Save(); hud.Note(Loc.Get("note.saved")); break;
                case NewsKind.Finished: endT = 2.6f; if (Store.Profile.Beat(n.Site.Def.kind, run.wash, rules.Nodes) is > 0 and var more) hud.Later(Loc.Get("note.unlocked").Replace("{count}", more.ToString())); Store.SaveProfile(); if (n.Site.Def.kind == "serpent" && Store.Profile.Rank("wings") == 0) { Store.Profile.owned.Add("wings"); Store.SaveProfile(); hud.Banner("banner.wings", Look.Of(Pigment.T)); hud.Line("learn.wings"); endT = 5; } if (Last) hud.Line("story.end"); break;
                case NewsKind.Lost: endT = 1.5f; if (battle.Boss is { Dead: false } by) { Store.Profile.falls.Add(by.Id); Store.SaveProfile(); } break;
            }
        }

        void Painted(in News n)
        {
            var at = n.Site.Pos + Vector3.up * (n.Site.Def.kind == "banner" ? 4.5f : n.Site.Def.kind == "tree" ? 3 : 1.2f); if (n.Site.Find) { fx.Splash(at, Vector3.up, n.Pigment, 16, 1); sfx.Play("splat"); return; } fx.Splash(at + Vector3.up * .1f, Vector3.up, n.Pigment, 2, 1); fx.Splash(at, Vector3.up, n.Pigment, n.Site.Right ? 40 : 14, n.Site.Right ? 1.7f : 1); signs.Splat(at, Look.Of(n.Pigment), n.Site.Right ? 3.4f : 1.6f, clock, .35f); sfx.Play("splat"); if (!n.Site.Right) return;
            sfx.Play("water", .8f); Pop(1, 0); rig.Shake(.18f); rig.Kick(.35f);
        }

        /// <summary>A side quest is finished: the banner turns into ink, or the tree wakes.</summary>
        void Blossomed(Site s)
        {
            bool tree = s.Def.kind == "tree"; var top = s.Pos + Vector3.up * (tree ? 4 : 6.5f); hud.Banner(tree ? "banner.tree" : "banner.flag", Look.Of(s.Pigment)); if (!tree) sfx.Play("blast"); Koto("restored", .8f); rig.Kick(1); rig.Shake(.3f); fx.Petals(top, 3.5f, s.Pigment, 110); fx.Splash(top, Vector3.up, s.Pigment, 50, 1.8f); flock.Butterflies(top, s.Pigment, 14, clock); ink.Fly(top, 14, clock, s.Pigment, .11f, 1.1f, 1.2f, 1, 1.4f); strokes.Cleanse(s.Pos, 44); strokes.Blot(s.Pos, Look.Of(s.Pigment), 6, .8f);
        }

        /// <summary>Something hidden was found: ink out of a jar, rest at a shrine, a scroll that is still wet.</summary>
        void Found(Site s)
        {
            var at = s.Pos + Vector3.up; log.Count("finds"); rig.Kick(.5f); hud.Note(Loc.Get("find." + s.Def.kind));
            if (s.Def.kind == "jar") { sfx.Play("jar"); sfx.Play("splat"); fx.Splash(at, Vector3.up, Pigment.K, 70, 1.6f); ink.Fly(at, 16, clock, Pigment.K, .11f, 1, 1.1f, .8f, .5f); strokes.Blot(s.Pos, Look.Ink, 3.4f, .9f); for (int k = 0; k < 7; k++) strokes.Blot(s.Pos + Hero.Dir(k * 51) * rng.Range(2.4f, 4.6f), Look.Ink, rng.Range(.4f, 1.1f)); return; }
            Koto("find"); fx.Petals(at, 1.6f, Pigment.W, 50); flock.Butterflies(at, s.Def.kind == "shrine" ? Pigment.W : Pigment.Y, 9, clock); if (s.Def.kind == "shrine") { hud.Mend(); hero.Flash(.6f); ink.Fly(at, 12, clock); } else for (int k = 0; k < 3; k++) ink.Fly(at, 9, clock, Pigments.Primaries[k], .10f, 1.1f, 1.2f, 1, .8f);
        }

        bool Last => run.Stage == world.chapters.Length - 1;

        /// <summary>The way on: first the colour wheel, then the next map. The run is saved in between.</summary>
        void Onward()
        {
            Save(); int next = run.Stage + 1; run.chapter = run.route.Count == 0 ? next : run.route[next]; run.cleared.Clear(); run.hp = Mathf.Max(run.hp, battle.Hero.MaxHp * .8f); Store.SaveRun(run); var r = run; if (bot != null) Chapter_(r); else veil.Through(() => Wheel(() => veil.Through(() => Chapter_(r))));
        }

        /// <summary>Ink bubbles over the screen: water, and a few of them bursting.</summary>
        void Bubble(bool closes) { sfx.Play("water", closes ? .55f : .4f, closes ? .75f : .95f); for (int k = 0; k < 3; k++) sfx.Play("pop", .55f, (closes ? .7f : 1) + .12f * k, .05f, at: Sfx.In(.12f + .19f * k)); }

        /// <summary>Things that wait a moment after the event that caused them.</summary>
        void Follow(float dt)
        {
            if (trial != null) { Judge(dt); return; } if (chapter == null) return; run.seconds += dt; run.best = Mathf.Max(run.best, battle.Combo);
            if (endT <= 0 || (endT -= dt) > 0) return; if (chapter.Finished && !Last) { Onward(); return; } painting.Again = false; log.Stats[chapter.Finished ? "won" : "lost"] = 1; if (chapter.Finished) { bool first = Store.Profile.chapters++ == 0; if (run.wash == Store.Profile.wash && run.wash < 2) Store.Profile.wash++; Store.SaveProfile(); veil.Through(() => { Show(() => veil.Through(() => Wheel(() => Finished(first)))); painting.Hang(); Store.DropRun(); }); } else veil.Through(() => Show(Lost));
        }

        void Lost() => screens.Push(new Page { Title = Loc.Get("lost.title"), Text = Stats(), Rows = { Do("lost.retry", () => veil.Through(() => { if (Store.Run is { } r) Chapter_(r); else Chapter_(new RunSave { seed = NextSeed(), wash = run.wash }); })), Do("wheel.title", () => Wheel(null)), Do("lost.new", Begin), Do("common.title", () => veil.Through(Title)) } });
        void Finished(bool first) => screens.Push(new Page { Title = Loc.Get("done.title"), Text = Stats() + (run.wash + 1 == Store.Profile.wash ? "\n" + Loc.Get("wash.new." + (run.wash + 2)) : ""), Rows = { Do("done.on", () => Onto(first)), Do("wheel.title", () => Wheel(null)), Do("common.title", () => veil.Through(Title)) } });
        string Stats() => $"{Loc.Get("done.time")}  <b>{(int)run.seconds / 60}:{(int)run.seconds % 60:00}</b>\n{Loc.Get("done.ko")}  <b>{battle.Kills}</b>\n{Loc.Get("done.best")}  <b>{run.best}</b>\n{Loc.Get("done.ink")}  <b>{run.ink:0}</b>";

        // ------------------------------------------------------------ painting
        void Show(Action after) { afterPainting = after; painting.Show(log, run != null && mode == Mode.Chapter ? run.seed : seed, Loc.Get(mode == Mode.Prologue ? "gallery.first" : mode == Mode.Free ? "gallery.free" : chapter is { Finished: true } ? "gallery.valley" : "gallery.unfinished")); hud.Show(false); }

        float namedT;
        void Paint(float dt)
        {
            bool named = ending && mode == Mode.Prologue && painting.Done; caption.Title(named, dt); namedT = named ? namedT + dt : 0; bool on = namedT > 9 || namedT > 1.5f && controls.Confirm.WasPressedThisFrame();       // the name of the game leads to its title by itself
            if (!named) painting.Update(controls, dt); bool fresh = painting.Again && controls.Fresh.WasPressedThisFrame(); if (!on && !fresh && !controls.Back.WasPressedThisFrame() && !controls.Finish.WasPressedThisFrame()) return;
            painting.Hide(); hud.Show(mode != Mode.Title); var f = afterPainting; afterPainting = null; f?.Invoke(); if (fresh) { int army = battle.Population; Free(); battle.Population = army; }
        }

        // ------------------------------------------------------------ automated runs
        /// <summary>An empty stage for a lesson, with one place to visit or none.</summary>
        public void Stage(int map, string site, string state, float near)
        {
            if (site == "") { Fresh(Mode.Free, 7, Place(map, 7)); battle.Rank = 0; }
            else { var r = new RunSave { seed = 7, chapter = map }; var free = Place(map, 7); r.cleared.Add(Array.Find(free.Sites, s => s.kind == free.Def.quest && s.id != site).id); Chapter_(r); battle.Count = 0; chapter.Shield = 99999; if (state.Contains("empty")) chapter.Disband(); if (state.Contains("full")) chapter[site].State = SiteState.Waiting; }
            battle.Population = 0; rig.Close = near;
        }
        public void Aim(Vector3 at, float yaw, float tilt, bool shown) { from = wake = at; rig.Cut(at + Vector3.up * 1.25f, yaw, 18, 7.5f, tilt); hud.Show(shown); }

        public void ShowTitle() => Title();
        public void Menu(string which) { if (which == "settings") Options(); else if (which == "lost") Lost(); else if (which == "guardians") Guardians(); else if (which.StartsWith("world")) Guardians(which[^1] - '0'); else if (which == "wash") { Store.Profile.wash = 2; Begin(); } else Pause(); }
        public bool Over => bot != null && chapter is { Finished: true } && painting.Open; public int At => plan.Def.Index;
    }
}
