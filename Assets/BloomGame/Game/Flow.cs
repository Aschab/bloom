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
        Mode mode; RunSave run; float introT, rewardT, endT; Action afterPainting; float banked;

        static Row Do(string key, Action go) => new() { Label = () => Loc.Get(key), Go = go };
        static Row Toggle(string key, Func<bool> get, Action<bool> set) => new() { Label = () => Loc.Get(key), Value = () => Loc.Get(get() ? "common.on" : "common.off"), Adjust = _ => { set(!get()); Store.SaveSettings(); } };
        static Row Slide(string key, Func<float> get, Action<float> set, float max = 1) => new() { Label = () => Loc.Get(key), Value = () => $"{get() * 100:0}%", Adjust = d => { set(Mathf.Clamp(Mathf.Round((get() + d * .1f) * 10) / 10, 0, max)); Store.SaveSettings(); } };

        Plan Place(int at, uint s) => plan is { } p && p.Def.Index == at && p.Seed == s ? p : new Plan(world[at], s, rules);

        void Fresh(Mode m, uint s, Plan at = null)
        {
            Bank(); banked = 0; var use = rules.With(Store.Profile.InUse); at ??= Place(0, 7); if (use != data || at != plan) { data = use; plan = at; recorder = new Recorder(data, plan); valley.Build(plan); strokes.Cover(plan.Def); } recorder.Cut(); mode = m; battle = new Battle(data, s) { Population = 0 }; plan.Shape(battle); battle.Hero.Pos = new Vector3(plan.Def.startX, 0, plan.Def.startZ); battle.Hero.Yaw = 0; log = new Chronicle(); log.Stats["hour"] = bot != null ? 12 : DateTime.Now.Hour; log.Stats["month"] = bot != null ? 6 : DateTime.Now.Month; chapter = null; teacher = null; story = null; voids.Off(); scene.Reset(null); deer.Reset(); ink.Clear(); caption.Clear(); hero.Armed = true; hero.Act(null); hud.Dress(true, 7, true); strokes.Clear(); signs.Clear(); flock.Clear(); gifts.Clear(); valley.Reset(null);
            focusT = focus = impact = 0; popT = -9; acc = freeze = slowT = introT = rewardT = endT = 0; slow = 1; from = wake = battle.Hero.Pos; screens.Clear(); hud.Show(m != Mode.Title); rig.Cut(battle.Hero.Pos + Vector3.up * 1.25f, 0, 18, 7.5f); tabi.Reset();
        }

        /// <summary>Moves the ink won in this fight into the profile. It stays the player's whatever happens next.</summary>
        void Bank() { if (chapter == null || replay != null || battle.Harvest <= banked) return; Store.Profile.ink += battle.Harvest - banked; banked = battle.Harvest; Store.SaveProfile(); }
        public void Wheel(Action after) { Bank(); wheel.Show(rules, Store.Profile, after); }

        // ------------------------------------------------------------ title
        void Title()
        {
            Fresh(Mode.Title, 5); battle.Hero.Pos = from = new Vector3(2.5f, 0, -67); battle.Peaceful = true; battle.SpawnBlock(new Vector3(0, 0, -26), 180, "Ashigaru 150", 1, true, 15); rig.Cut(battle.Hero.Pos + new Vector3(-2.6f, 1.9f, 3), 4, 5, 8.5f); var saved = Store.Run; var p = new Page { Title = Loc.Get("title.game"), Bare = true };
            if (saved != null) p.Rows.Add(Do("title.continue", () => veil.Through(() => Chapter_(saved))));
            p.Rows.Add(Do("title.new", () => { if (saved != null) Again(); else Begin(); })); p.Rows.Add(Do("wheel.title", () => Wheel(null))); p.Rows.Add(Do("title.free", () => veil.Through(Free))); p.Rows.Add(Do("title.prologue", () => { veil.Tone(Color.black); veil.Through(() => Dream(Store.Profile.intro >= Done)); })); p.Rows.Add(Do("work.gallery", () => Gallery())); p.Rows.Add(Do("title.settings", Options)); p.Rows.Add(Do("title.quit", Application.Quit)); screens.Push(p);
        }

        void Again() => screens.Push(new Page { Title = Loc.Get("new.title"), Text = Loc.Get("new.text"), Back = screens.Pop, Rows = { Do("new.no", screens.Pop), Do("new.yes", Begin) } });
        void Begin() => veil.Through(() => { Store.DropRun(); Chapter_(new RunSave { seed = NextSeed() }); });
        uint NextSeed() => seed = seed * 1664525 + 1013904223;

        void Options()
        {
            var s = Store.Settings; screens.Push(new Page
            {
                Title = Loc.Get("title.settings"), Back = screens.Pop, Rows = { Slide("settings.sound", () => s.sound, v => s.sound = v), Slide("settings.music", () => s.music, v => s.music = v), Slide("settings.text", () => s.text, v => s.text = Mathf.Max(.5f, v), 2), Slide("settings.look", () => s.look, v => s.look = Mathf.Max(.1f, v), 2), Toggle("settings.invert", () => s.invert, v => s.invert = v), Slide("settings.shake", () => s.shake, v => s.shake = v), Toggle("settings.flashes", () => s.flashes, v => s.flashes = v), Toggle("settings.hints", () => s.hints, v => s.hints = v), Toggle("settings.teach", () => s.teach, v => { s.teach = v; if (v) { Store.Profile.known.Clear(); Store.SaveProfile(); } }), Toggle("settings.rumble", () => s.rumble, v => s.rumble = v), Do("common.back", screens.Pop) }
            });
        }

        void Gallery() => screens.Browse(Store.Gallery(), w => { if (Store.Load(w) is not { } p) return; painting.Again = false; painting.Show(p, w.title); hud.Show(false); afterPainting = null; }, () => { });

        void Pause()
        {
            var p = new Page { Title = Loc.Get("pause.title"), Text = chapter is { Finished: false } ? $"{Loc.Get("chapter." + plan.Def.id)}\n{Hud.Aim(chapter)}   {Hud.Clue(chapter)}" : "", Back = screens.Pop, Rows = { Do("pause.resume", screens.Pop) } }; if (teacher is { } t && (t.Now != null || t.Tip != null)) p.Rows.Add(Do("pause.skip", () => { screens.Pop(); t.Skip(); })); if (mode == Mode.Free) p.Rows.Add(Do("pause.finish", () => { screens.Clear(); FinishFree(); }));
            if (story != null) { if (story.Busy) p.Rows.Add(Do("pause.scene", () => { screens.Pop(); SkipScene(); })); p.Rows.Add(Do("pause.prologue", () => { screens.Clear(); Leave(); })); }
            if (chapter != null) p.Rows.Add(Do("pause.painting", () => Show(null))); p.Rows.Add(Do("pause.controls", () => screens.Push(new Page { Title = Loc.Get("pause.controls"), Text = controls.Fill(Loc.Get("help.text")), Big = true, Back = screens.Pop, Rows = { Do("common.back", screens.Pop) } }))); p.Rows.Add(Do("title.settings", Options)); if (story == null) p.Rows.Add(Do("report.save", Complain)); p.Rows.Add(Do("common.title", () => veil.Through(Title))); screens.Push(p); sfx.Play("ui_back");
        }

        // ------------------------------------------------------------ modes
        public void Free() { Fresh(Mode.Free, NextSeed()); battle.Weights = null; battle.Hero.Pos = from = wake = new Vector3(0, 0, -26); battle.Population = 150; rig.Cut(from + Vector3.up * 1.25f, 0, 20, 8.5f); }

        /// <summary>A single guardian in its own place, for captures and tests.</summary>
        public void Arena(string who, int phase, uint s)
        {
            int n = Array.FindIndex(world.chapters, c => c.gate.kind == who); Fresh(Mode.Free, s, Place(n, s)); battle.Hero.Tier = n + 1; battle.Boss = Boss.Make(Array.Find(data.Bosses, x => x.id == who), plan.Def.gate.Pos, s); battle.Boss.Phase = phase; battle.Hero.Pos = from = wake = plan.Def.gate.Pos + Vector3.back * 14; rig.Cut(from + Vector3.up * 1.25f, 0, 20, 8.5f);
        }

        void FinishFree() { painting.Again = true; Show(null); }

        /// <summary>Starts or continues a run. Cards are taken again in order, which rebuilds the same build.</summary>
        public void Chapter_(RunSave r)
        {
            Fresh(Mode.Chapter, r.seed + (uint)(r.cleared.Count * 97 + r.chapter * 1013), Place(r.chapter, r.seed)); run = r; foreach (var c in r.cards) battle.Hero.Take(c); chapter = new Chapter(plan); chapter.Load(r.cleared); if (Store.Settings.teach && bot is not { Alone: true }) teacher = new Teacher(Store.Profile.known, Store.Profile.falls); battle.Kills = r.kills; if (r.chronicle != "") log = Chronicle.FromJson(r.chronicle); else log.Count("chapter");
            battle.Hero.Hp = Mathf.Min(r.hp, battle.Hero.MaxHp); battle.Hero.White = r.white; chapter.Enter(battle); if (r.reward != "") { chapter.Rewards.Enqueue(chapter[r.reward]); rewardT = .8f; } if (chapter.Finished) endT = 1; from = wake = battle.Hero.Pos; valley.Reset(chapter); rig.Cut(from + Vector3.up * 1.25f, 0, 18, 7.5f); if (r.cleared.Count == 0) { hud.Banner("chapter." + plan.Def.id, Look.Ink); hud.Line("story." + plan.Def.id); Save(""); }
        }

        void Save(string reward)
        {
            run.cards = new List<string>(battle.Build.Taken); run.cleared = new List<string>(chapter.Cleared); run.hp = battle.Hero.Hp; run.white = battle.Hero.White; run.kills = battle.Kills; run.chronicle = log.ToJson(); run.reward = reward; Store.SaveRun(run); Bank();
        }

        // ------------------------------------------------------------ chapter
        void Hear(in News n)
        {
            switch (n.Kind)
            {
                case NewsKind.Boss: introT = 2.6f; hud.Banner("name." + n.Site.Def.kind, Look.Ink, true); hud.Line(n.Site.Def.kind == "general" ? "story.return" : n.Site.Def.kind == "wolf" ? "story.wolf" : "boss.serpent"); sfx.Play(n.Site.Def.kind == "wolf" ? "howl" : "roar_" + n.Site.Def.kind); break;
                case NewsKind.Opened: if (n.Site != chapter.Gate) break; hud.Line("open." + n.Site.Def.kind); sfx.Play(n.Site.Def.kind == "wolf" ? "howl" : "roar_" + n.Site.Def.kind, .55f); rig.Shake(.25f); break;
                case NewsKind.Wave: if (n.Site != null) { sfx.Play("fallen", .35f, 1.4f); hud.Note($"{Loc.Get("aim.waves")}  {n.Site.Wave} / {chapter.Def.waves.Length}"); } break;
                case NewsKind.Done: if (n.Site.Def.kind == "well") { log.Do("well", n.Site.Pigment, n.Site.Pos, 10); hud.Banner("banner.well", Look.Of(n.Site.Pigment)); sfx.Play("ascend", .7f); rig.Kick(1); rig.Shake(.3f); fx.Petals(n.Site.Pos, 5, n.Site.Pigment, 120); } else if (n.Site.Def.kind == "serpent") hud.Line("story.after"); else if (n.Site.Find) Found(n.Site); else if (n.Site.Canvas) Blossomed(n.Site); rewardT = 1.4f; break;
                case NewsKind.Painted: Painted(n); break;
                case NewsKind.Reward: Save(chapter.Reward(n.Site) == "" ? "" : n.Site.Def.id); hud.Note(Loc.Get("note.saved")); break;
                case NewsKind.Finished: endT = 2.6f; if (Last) hud.Line("story.end"); break;
                case NewsKind.Lost: endT = 1.5f; if (battle.Boss is { Dead: false } by) { Store.Profile.falls.Add(by.Id); Store.SaveProfile(); } break;
            }
        }

        void Painted(in News n)
        {
            var at = n.Site.Pos + Vector3.up * (n.Site.Def.kind == "banner" ? 4.5f : n.Site.Def.kind == "tree" ? 3 : 1.2f); if (n.Site.Find) { fx.Splash(at, Vector3.up, n.Pigment, 16, 1); sfx.Play("splat"); return; } fx.Splash(at + Vector3.up * .1f, Vector3.up, n.Pigment, 2, 1); fx.Splash(at, Vector3.up, n.Pigment, n.Site.Right ? 40 : 14, n.Site.Right ? 1.7f : 1); signs.Splat(at, Look.Of(n.Pigment), n.Site.Right ? 3.4f : 1.6f, clock, .35f); sfx.Play("splat"); if (!n.Site.Right) return;
            sfx.Play("water", .8f); sfx.Play("pop", 1, 1 + n.Site.Hold * .7f); rig.Shake(.18f); rig.Kick(.35f);
        }

        /// <summary>A side quest is finished: the banner turns into ink, or the tree wakes.</summary>
        void Blossomed(Site s)
        {
            bool tree = s.Def.kind == "tree"; var top = s.Pos + Vector3.up * (tree ? 4 : 6.5f); hud.Banner(tree ? "banner.tree" : "banner.flag", Look.Of(s.Pigment)); sfx.Play(tree ? "flow" : "blast"); sfx.Play("ascend", .5f); rig.Kick(1); rig.Shake(.3f); fx.Petals(top, 3.5f, s.Pigment, 110); fx.Splash(top, Vector3.up, s.Pigment, 50, 1.8f); flock.Butterflies(top, s.Pigment, 14, clock); ink.Fly(top, 14, clock, s.Pigment, .11f, 1.1f, 1.2f, 1, 1.4f); strokes.Blot(s.Pos, Look.Of(s.Pigment), 6, .8f);
        }

        /// <summary>Something hidden was found: ink out of a jar, rest at a shrine, a card in a scroll.</summary>
        void Found(Site s)
        {
            var at = s.Pos + Vector3.up; log.Count("finds"); rig.Kick(.5f); hud.Note(Loc.Get("find." + s.Def.kind));
            if (s.Def.kind == "jar") { sfx.Play("jar"); sfx.Play("splat"); fx.Splash(at, Vector3.up, Pigment.K, 70, 1.6f); ink.Fly(at, 16, clock, Pigment.K, .11f, 1, 1.1f, .8f, .5f); strokes.Blot(s.Pos, Look.Ink, 3.4f, .9f); for (int k = 0; k < 7; k++) strokes.Blot(s.Pos + Hero.Dir(k * 51) * rng.Range(2.4f, 4.6f), Look.Ink, rng.Range(.4f, 1.1f)); return; }
            sfx.Play("find"); fx.Petals(at, 1.6f, Pigment.W, 50); flock.Butterflies(at, s.Def.kind == "shrine" ? Pigment.W : Pigment.Y, 9, clock); if (s.Def.kind == "shrine") { hud.Mend(); hero.Flash(.6f); ink.Fly(at, 12, clock); }
        }

        bool Last => plan.Def.Index == world.chapters.Length - 1;

        /// <summary>The way on: first the colour wheel, then the next map. The run is saved in between.</summary>
        void Onward()
        {
            Save(""); run.chapter++; run.cleared.Clear(); run.hp = Mathf.Max(run.hp, battle.Hero.MaxHp * .8f); Store.SaveRun(run); var r = run; if (bot != null) Chapter_(r); else Wheel(() => veil.Through(() => Chapter_(r)));
        }

        /// <summary>Things that wait a moment after the event that caused them.</summary>
        void Follow(float dt)
        {
            if (chapter == null) return; run.seconds += dt; run.best = Mathf.Max(run.best, battle.Combo);
            if (chapter.Rewards.Count > 0 && (rewardT -= dt) <= 0) { var s = chapter.Rewards.Dequeue(); screens.Choose(battle.Build.Offer(chapter.Reward(s), chapter.RewardSeed(s)), Describe, id => { battle.Hero.Take(id); recorder.Cut(); Save(""); hud.Note(Describe(id).Item3); }); return; }
            if (endT <= 0 || (endT -= dt) > 0) return; if (chapter.Finished && !Last) { Onward(); return; } painting.Again = false; log.Stats[chapter.Finished ? "won" : "lost"] = 1; if (chapter.Finished) { var final = run; Store.Profile.chapters++; Show(() => Wheel(() => Finished(final))); painting.Hang(); Store.DropRun(); } else Show(Lost);
        }

        (Pigment, string, string, string) Describe(string id)
        {
            string Name(string key) => Loc.Get(key); if (id.StartsWith("keep.")) return (Pigments.Parse(id[5..]), Name("kind.keep"), Name(id), Name("effect.keep"));
            if (id.StartsWith("evo.")) { var e = data.Evo(id[4..]); return (e.Pigment, $"{Name("kind.evo")}: {Name("colour." + e.Pigment)}", Name(id), Name("effect." + id)); }
            var c = data.Cards.First(x => x.id == id); var p = c.effect.StartsWith("mixed") ? Pigment.P : c.effect.StartsWith("Y_") ? Pigment.Y : c.effect.StartsWith("B_") ? Pigment.B : c.effect.StartsWith("garden") ? Pigment.G : c.effect.StartsWith("surf") ? Pigment.B : c.effect is "white_pct" or "pure_count" ? Pigment.W : c.pool == "masterpiece" ? Pigment.Y : Pigment.None; return (p, Name(c.pool == "masterpiece" ? "kind.masterpiece" : c.rarity == "rare" ? "kind.rare" : "kind.regular"), Name("upgrade." + id), Name("effect." + id));
        }

        void Lost() => screens.Push(new Page { Title = Loc.Get("lost.title"), Text = Stats(), Rows = { Do("lost.retry", () => veil.Through(() => { if (Store.Run is { } r) Chapter_(r); else Chapter_(new RunSave { seed = NextSeed() }); })), Do("wheel.title", () => Wheel(null)), Do("lost.new", Begin), Do("common.title", () => veil.Through(Title)) } });
        void Finished(RunSave r) => screens.Push(new Page { Title = Loc.Get("done.title"), Text = Stats(), Rows = { Do("done.again", Begin), Do("wheel.title", () => Wheel(null)), Do("common.title", () => veil.Through(Title)) } });
        string Stats() => $"{Loc.Get("done.time")}  <b>{(int)run.seconds / 60}:{(int)run.seconds % 60:00}</b>\n{Loc.Get("done.ko")}  <b>{battle.Kills}</b>\n{Loc.Get("done.best")}  <b>{run.best}</b>\n{Loc.Get("done.cards")}  <b>{string.Join(", ", battle.Build.Taken.Select(c => Describe(c).Item3))}</b>";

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
        /// <summary>An empty stage for a lesson: a map with one place to visit, or a guardian that keeps doing the same moves.</summary>
        public void Stage(int map, string site, string boss, string moves, int phase, float near)
        {
            if (boss != "") { Arena(boss, phase, 7); var d = battle.Boss.Def; d.patterns = new[] { moves, moves, moves }; if (battle.Boss is General g && moves.StartsWith("chest")) { d.patterns = new[] { "slash" }; for (int k = 0; k < 3; k++) g.Crack[k] = 1; } if (battle.Boss is Wolf w && phase < 0) { w.Phase = 0; for (int k = 0; k < Wolf.Parts; k++) { w.Soak[k] = k == 0 ? .75f : 1; w.Dye[k] = Pigments.Primaries[k % 3]; } } }
            else if (site == "") { Fresh(Mode.Free, 7, Place(map, 7)); battle.Rank = 0; }
            else { var r = new RunSave { seed = 7, chapter = map }; var free = Place(map, 7); r.cleared.Add(Array.Find(free.Sites, s => s.kind == free.Def.quest && s.id != site).id); Chapter_(r); battle.Count = 0; chapter.Shield = 99999; if (moves.Contains("empty")) chapter.Disband(); if (moves.Contains("full")) chapter[site].State = SiteState.Waiting; }
            battle.Population = 0; rig.Close = near;
        }
        public void Aim(Vector3 at, float yaw, float tilt, bool shown) { from = wake = at; rig.Cut(at + Vector3.up * 1.25f, yaw, 18, 7.5f, tilt); hud.Show(shown); }

        public void ShowTitle() => Title();
        public bool Over => bot != null && chapter is { Finished: true } && painting.Open; public int At => plan.Def.Index;
        int asked;

        /// <summary>Chooses cards for the automated player after leaving them on screen for a moment.</summary>
        public void Assist(int frame) { if (!screens.Choosing) { asked = frame; return; } if (frame - asked == 60) screens.Point(2); if (frame - asked > 130) screens.Take(2); }
    }
}
