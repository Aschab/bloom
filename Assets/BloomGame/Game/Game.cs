using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Runs the game: fixed 60 Hz rules in, pictures and sound out. Flow.cs moves between title, chapter and free fights; React.cs answers events.</summary>
    public sealed partial class Game : MonoBehaviour
    {
        const float Dt = 1 / 60f;
        ArtCatalog art; Battle battle; Controls controls; CameraRig rig; HeroView hero; CrowdView crowd; FloraView flora; StrokeView strokes; FxView fx; SignView signs; FlockView flock; BossView bossView; GuiseView guise; BlightView blight; GooView goo; Valley valley; QuestView quests; Tabi tabi; Sfx sfx; Score score; Hud hud; Screens screens; WheelScreen wheel; ChapterScroll journey; LastCard choice; LastView last; Veil veil; AutoPlay bot; GameData rules, data; WorldDef world; Plan plan; Chronicle log; PaintingScreen painting; uint seed;
        Chapter chapter; Teacher teacher; float landT, acc, freeze, freezeSpent, slow = 1, slowT, clock, rumble, rumbleT, combat, breath, fps = 60, wakeT, readT; int strikeStop, wounds; Vector3 from, wake; Rng rng = new(3);
        public Battle Battle => battle;
        public Chapter Chapter => chapter;
        public Teacher Teacher => teacher;
        public Camera Cam { get; private set; }
        public Hud Hud => hud;
        public Tabi Tabi => tabi;
        public Chronicle Log => log;
        public PaintingScreen Painting => painting;

        void Awake()
        {
            Store.Open(); QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; art = ArtCatalog.Load(); Look.Apply(); Cam = Camera.main; string Text(string n) => Resources.Load<TextAsset>("Data/" + n).text;
            data = rules = GameData.Parse(Text("Combat"), Text("Enemies"), Text("Bosses"), Text("Wheel")); world = WorldDef.Parse(Text("World")); Store.Profile.Tidy(rules.Nodes); plan = Place(0, 7); seed = (uint)System.DateTime.Now.Ticks | 1;
            controls = new Controls(); rig = new CameraRig(Cam); hero = new HeroView(art); flora = new FloraView(art); strokes = new StrokeView(art, flora); fx = new FxView(art); goo = new GooView(art, strokes, fx); crowd = new CrowdView(art, goo); signs = new SignView(art); flock = new FlockView(art); bossView = new BossView(art, goo); guise = new GuiseView(art, goo, fx); blight = new BlightView(art, goo, fx); sfx = new Sfx(art); score = new Score(art, ScoreDef.Parse(Text("Music"))); hud = new Hud(art); voids = new VoidView(art, Cam); birth = new BirthView(art); scene = new PrologueView(art); deer = new DeerView(art, goo); caption = new Caption(art); ink = new InkView(art); ink.Landed = p => { if (landT < clock) { landT = clock + .04f; fx.Splash(hero.Tip + Vector3.down * .9f, Vector3.up, p, 2, .3f); } }; screens = new Screens(art, sfx); wheel = new WheelScreen(art, sfx); painting = new PaintingScreen(art, sfx); journey = new ChapterScroll(art, sfx, world.stops); choice = new LastCard(art); last = new LastView(art); veil = new Veil(art); veil.Moves = Pour; valley = new Valley(art, flora, Cam); valley.Build(plan); strokes.Cover(plan.Def); quests = new QuestView(art, fx); tabi = new Tabi(art, sfx, fx, signs); Listen();
            wheel.Leave = veil.Behind; bot = AutoPlay.FromCommandLine(this); if (bot != null) { seed = 20261228; hud.CaptureWith(Cam); screens.CaptureWith(Cam); wheel.CaptureWith(Cam); painting.CaptureWith(Cam); veil.CaptureWith(Cam); caption.CaptureWith(Cam); journey.CaptureWith(Cam); choice.CaptureWith(Cam); }
            if (bot != null) bot.Start(); else if (Store.Profile.intro < Done && !Store.Profile.free) Dream(false); else Title();
        }

        void OnDestroy() { Application.logMessageReceived -= Hear; Controls.Rumble(0, 0); controls.Dispose(); hero.Dispose(); hud.Dispose(); voids.Dispose(); birth.Dispose(); crowd.Dispose(); flora.Dispose(); flock.Dispose(); strokes.Dispose(); goo.Dispose(); painting.Dispose(); wheel.Dispose(); journey.Dispose(); choice.Dispose(); Bank(); }
        void OnApplicationFocus(bool on) { if (on || veil == null) return; Controls.Rumble(0, 0); if (bot == null && Playing) Pause(); }

        bool Playing => mode != Mode.Title && !screens.Open && !wheel.Open && !journey.Open && !painting.Open && !veil.Busy && introT <= 0;

        void Update()
        {
            float real = bot != null ? Dt : Mathf.Min(Time.unscaledDeltaTime, .05f); fps = Mathf.Lerp(fps, 1 / Mathf.Max(Time.unscaledDeltaTime, .0001f), .05f); veil.Update(real);
            bool busy = !Playing;      // the press that closes a menu must not also swing the brush
            if (veil.Covers) { } else if (painting.Open) Paint(real); else if (wheel.Open) { wheel.Update(controls, real); if (bot != null && chapter != null && wheel.Shown > 1.5f) wheel.Close(); } else if (journey.Open) journey.Update(controls, real); else if (screens.Open) screens.Update(controls, real); else if (Playing) { if (controls.Pause.WasPressedThisFrame()) Pause(); else if (mode == Mode.Free) { if (controls.Finish.WasPressedThisFrame()) FinishFree(); Tools(); } }
            bool still = busy || !Playing; if (bot == null) { bool menu = screens.Open || wheel.Open || journey.Open || painting.Open; Cursor.lockState = menu ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = menu && !controls.Gamepad; }
            bossView.Roar = introT > 0 ? Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((2.3f - introT) / 1.9f) * Mathf.PI) * 1.6f) : 0;
            if (controls.Report.WasPressedThisFrame() && mode is Mode.Chapter or Mode.Free && controls.Report.WasPressedThisFrame() && Report("saved by the player", "player") != null) hud.Note(Loc.Get("report.key")); Watch();
            if (introT > 0) { recorder.Cut(); battle.Boss?.Parade(battle); introT -= real; if (introT <= 1.6f && (controls.Confirm.WasPressedThisFrame() || controls.Click.WasPressedThisFrame())) introT = 0; }
            controls.Poll(rig.Yaw); if (still) controls.Take(); bool scene = mode == Mode.Title || introT > 0;

            float dt = still && !scene ? 0 : real; freezeSpent = Mathf.Max(0, freezeSpent - dt * .24f); slowT -= dt; slow = Mathf.MoveTowards(slow, slowT > 0 ? .28f : 1, dt * (slowT > 0 ? 30 : 4));
            if (freeze > 0) { float f = Mathf.Min(freeze, dt); freeze -= f; dt -= f; } dt *= slow;
            if (!still && teacher is { Reading: true }) { bool read = hud.Lecture(teacher, controls, real); readT += real; controls.Take(); if (bot != null ? readT > 2.6f : read) { readT = 0; teacher.Read(); slowT = .45f; sfx.Play("ui_go", .6f); if (teacher.News) { teacher.News = false; Store.SaveProfile(); } } dt = 0; }
            else if (!still && teacher is { Holding: true }) { var i = bot != null ? bot.Next(battle, rig.Yaw) : controls.Take(); if (teacher.Offer(i)) Step(i); else dt = 0; }
            else if (!still && story is { Waits: true }) { var i = bot != null ? bot.Next(battle, rig.Yaw) : controls.Take(); if (story.Offer(i)) Step(i); else dt = 0; }
            clock += dt; Receive(); if (!still)
            {
                acc += dt;
                while (acc >= Dt)
                {
                    acc -= Dt; var i = bot != null ? bot.Next(battle, rig.Yaw) : controls.Take(); if (bot != null && (teacher != null || replay != null || bot.Turns)) rig.Turn(i.CameraYaw); Step(i);
                    if (teacher is { Frozen: true } || story is { Waits: true }) { controls.Take(); acc = 0; } if (freeze > 0 || acc == 0) break;
                }
                Follow(real);
            }
            Draw(real, dt, still);
        }

        void Step(in InputFrame i)
        {
            if (story != null) { Dreaming(i); return; } if (blank != null) { Turning(i); return; } from = battle.Hero.Pos; battle.Events.Clear(); recorder.Before(battle, chapter, i); battle.Step(i); log.Observe(battle); touches = 0; foreach (var e in battle.Events) React(e); Surfing(); Trails(); trial?.Note(battle);
            if (chapter != null) { int told = battle.Events.Count; chapter.Step(battle); for (int k = told; k < battle.Events.Count; k++) React(battle.Events[k]); foreach (var n in chapter.News) { if (sfx.Diary != null) sfx.Why = "News/" + n.Kind; Hear(n); } sfx.Why = ""; } if (teacher != null) Teach(); odd ??= recorder.After(battle);
        }

        string spoken;
        void Teach()
        {
            if (teacher.Step(battle, chapter)) recorder.Cut(); if (teacher.News) { teacher.News = false; if (teacher.Learned != null) sfx.Play("learned"); Store.SaveProfile(); }
            string now = teacher.Now?.Id; if (now != null && now != spoken) { sfx.Play("tabi_warn", .5f, 1.3f); readT = 0; } spoken = now;
        }

        void Draw(float real, float dt, bool still)
        {
            float u = Mathf.Clamp01(acc / Dt), ahead = (u - 1) * Dt; var pos = Vector3.Lerp(from, battle.Hero.Pos, u); if (still) { pos = battle.Hero.Pos; ahead = 0; } Shader.SetGlobalFloat("_BloomTime", clock); Shader.SetGlobalVector("_BloomHero", battle.Boss is { Dying: true, Dead: false } fallen ? new Vector4(fallen.Pos.x, 2.5f, fallen.Pos.z, 2.6f) : new Vector4(pos.x, pos.y + 1.1f, pos.z, mode != Mode.Title && introT <= 0 && story?.Scene != "hand" ? 1 : 0));
            focusT -= still ? 0 : real; focus = Mathf.MoveTowards(focus, still ? 0 : focusT > 0 ? 1 : battle.Hero.Ink > 0 ? .34f : 0, real * (focusT > 0 ? 12 : 2.6f)); impact -= real; Shader.SetGlobalVector("_BloomFocus", new Vector4(focus, impact > 0 ? 1 : 0, 0, 0)); rig.Tense = Mathf.SmoothStep(0, 1, (focus - .34f) / .66f); hud.Focus(rig.Tense);
            goo.Begin(clock, dt); DrawDream(pos, real, dt, still); hero.Update(battle.Hero, pos, dt); if (story != null && !still) Wade(); hero.DrawGhosts(clock); Film(pos, real, dt, still); ink.Draw(hero.Tip, hero.Shaft, Cam, clock); crowd.Draw(battle, clock, ahead); bossView.Draw(battle, clock, dt); guise.Draw(battle.Boss, battle, Cam, clock, dt); blight.Draw(battle, Cam, clock, dt); goo.Tread(battle); goo.End(); valley.Update(chapter, battle.Boss, clock, dt); quests.Draw(chapter, battle.Hero.Pos, clock, dt); flora.Draw(); strokes.Draw(clock); fx.Draw(battle, chapter, Cam, clock, ahead); signs.Draw(battle, Cam, pos, clock, ahead, real); flock.Draw(clock);
            if (still) dt = 0; tabi.Update(battle, introT > 0 ? null : chapter, pos, Cam, mode == Mode.Title ? real : dt); hud.Update(battle, controls, mode == Mode.Free && bot is not { Posing: true } ? $"{fps:0} fps   {battle.Count} / {battle.Population}" : "", still ? 0 : real); hud.Purse(chapter == null && blank == null ? -1 : Store.Profile.ink + battle.Harvest - banked, Store.Profile.free, real); hud.Prompt(battle, controls, Cam, pos, Playing && story is not { Beat: < Beat.Fight } && teacher is not { Frozen: true }, real);
            hud.Guide(introT > 0 ? null : chapter, battle, still ? 0 : real); if (tabi.Calls) hud.Line("tabi.lead"); hud.Guardian(introT > 0 ? null : battle.Boss, Cam, clock, dt); bool staged = battle.Offers != null; hud.Quiet = staged; if (staged && battle.Chosen < 0 && !choice.Open) choice.Offer(battle.Offers, battle.Data, battle.Boss.Id, (uint)battle.Tick); choice.Update(controls, battle.Choosing, still ? 0 : real); last.Update(dt, !staged); if (!staged) hud.Teach(Playing ? teacher : null, controls, Cam.WorldToViewportPoint(tabi.Position), real);
            Music(real); rumbleT -= real; if (rumbleT <= 0 && rumble > 0) { rumble = 0; Controls.Rumble(0, 0); }
        }

        /// <summary>Chooses who holds the camera: the title, a boss entrance, the last stroke, or the player.</summary>
        void Film(Vector3 pos, float real, float dt, bool still)
        {
            if (mode == Mode.Title) { rig.Cinema(pos + new Vector3(-2.6f, 1.9f, 3), 8 + Mathf.Sin(clock * .13f) * 7, 5, 8.5f, 3, real); return; }
            if (last.On && battle.Offers != null) { if (!still) last.Film(rig, pos, dt); return; }
            if (story != null && Shoot(pos, real) || blank != null && Frame(pos, real)) return;
            // while a last stroke is chosen she stands a tenth into the picture and the guardian a fifth, however far apart they are, and the scrolls hang at the right
            if (battle.Boss is { } b && (introT > 0 || b.Dying && !b.Dead)) { var at = new Vector3(b.Pos.x, b is Deer ? 1.8f : b.Def.high * .5f, b.Pos.z); float face = Hero.YawOf(at - pos), far = b.Def.far; if (b.Dying) { if (side == 0) side = Mathf.Sign(Open(pos, b.Pos, 24, far)); float d = new Vector2(at.x - pos.x, at.z - pos.z).magnitude, wide = Mathf.Max(far * .85f, d * 1.6f), yaw = face + 36.5f - Mathf.Asin(Mathf.Min(1, .177f * wide / Mathf.Max(d, 1))) * Mathf.Rad2Deg; rig.Cinema(at + Hero.Dir(yaw + 90) * (wide * .52f), yaw, 6, wide, 2.6f, real); } else rig.Cinema(at + Hero.Dir(b.Yaw) * (b is Serpent ? 2 : 0), b.Yaw + 152 + (2.6f - introT) * 11, b.Def.high > 6 ? 2 : 6, far - (2.6f - introT) * 1.2f, 5, real); return; }
            if (swoopT > 0 && battle.Boss is { Dying: false } open && !still) { swoopT -= real; float u = 1 - Mathf.Clamp01(swoopT / swoopLong); bool bare = open.Bare > 0; rig.Cinema(new Vector3(open.Pos.x, open.Def.high * .42f, open.Pos.z), swoopYaw + (bare ? 150 * u * u : -18 * u), bare ? 7 + 8 * u : 3, open.Def.far * (bare ? .74f : .66f), bare ? 9 : 7, real); return; }
            rig.Update(pos, battle, bot != null || still ? Vector2.zero : controls.Look(real), still && !painting.Open ? 0 : real);
        }

        float swoopT, swoopLong, swoopYaw;
        /// <summary>The camera flies around a guardian for a moment: when its shell bursts, and when it closes again.</summary>
        void Swoop(float seconds) { swoopT = swoopLong = seconds; swoopYaw = rig.Yaw; }

        float side;      // from where a last stroke is filmed: 1 or -1, 0 while there is none

        void LateUpdate() => bot?.AfterFrame();
        /// <summary>Starts to write down every sound, or ends it. First: the frame that counts as zero.</summary>
        public void Listen(string file = null, int first = 0) { if (file == null) sfx.Diary = new System.Collections.Generic.List<string>(); else System.IO.File.WriteAllLines(file, sfx.Diary.ConvertAll(l => { int k = l.IndexOf(';'); return int.Parse(l[..k]) - first + l[k..]; })); }

        /// <summary>Test controls for tuning sessions, in free fights only.</summary>
        void Tools()
        {
            if (controls.More.WasPressedThisFrame() || controls.Less.WasPressedThisFrame() || controls.Oni.WasPressedThisFrame()) recorder.Cut(); if (controls.More.WasPressedThisFrame()) Set(battle.Population + 50); if (controls.Less.WasPressedThisFrame()) Set(battle.Population - 50);
            if (controls.Oni.WasPressedThisFrame()) { battle.SpawnFile(battle.Hero.Pos + Quaternion.Euler(0, rig.Yaw, 0) * Vector3.forward * 14, 3, 1); hud.Note(Loc.Get("note.oni")); }
            if (controls.Clear.WasPressedThisFrame()) { strokes.Clear(); hud.Note(Loc.Get("note.clear")); }
            void Set(int n) { battle.Population = Mathf.Clamp(n, 0, 460); hud.Note(Loc.Get("note.army") + " " + battle.Population); }
        }

        void Stop(float ms, float cap = .13f) { float s = Mathf.Min(ms / 1000, Mathf.Max(0, cap - freezeSpent)); freeze = Mathf.Max(freeze, s); freezeSpent += s; }
        void Rumble(float low, float high, float t) { if (bot != null) return; if (rumbleT > 0 && low + high < rumble) return; rumble = low + high; rumbleT = t; Controls.Rumble(low, high); }

        void Surfing()
        {
            var h = battle.Hero; bool on = h.Mode == HeroMode.Surf; sfx.Loop("surf", on ? 1 : 0); if (!on) { wake = h.Pos; return; }
            wakeT += Dt; if (wakeT < .085f) return; wakeT = 0; strokes.Wake(wake, h.Pos, h.LastPigment, clock); wake = h.Pos; var p = h.LastPigment == Pigment.None ? Pigment.K : h.LastPigment; fx.Splash(h.Pos - h.Forward * .8f + Vector3.down * .5f, -h.Forward, p, 4, .55f);
        }

        /// <summary>Ink shapes of the girl stay behind a dodge and the dash of a counter.</summary>
        void Trails()
        {
            var h = battle.Hero; if (h.Mode == HeroMode.Dodge && h.ModeT is 2 or 6 or 10 && h.Mode == HeroMode.Dodge) hero.Trace(h.Ink > 0 ? Look.Of(Pigment.K) : Color.Lerp(Look.Of(h.LastPigment == Pigment.None ? Pigment.K : h.LastPigment), Look.Paper, .25f), clock, .26f); else if (h.Countering && h.StrikeT <= h.Strike.S && h.StrikeT % 2 == 0) hero.Trace(Look.Of(Pigment.K), clock, .30f); else if (h.Mode == HeroMode.Strike && h.Strike.id[0] == 'D' && h.StrikeT < h.S + h.Strike.A && h.StrikeT % 4 == 0) hero.Trace(Color.Lerp(Look.Of(h.Base), Look.Paper, .2f), clock, .30f);
        }

        /// <summary>Which part of which song belongs to this moment. A chapter's song goes on as its quests are done, and its missing instruments come in while she fights.</summary>
        void Music(float dt)
        {
            int near = 0; for (int k = 0; k < battle.Count; k++) if (!battle.Agents[k].Asleep && (battle.Agents[k].Pos - battle.Hero.Pos).sqrMagnitude < 200) near++; bool rest = painting.Open || wheel.Open || mode == Mode.Title;
            combat = Mathf.MoveTowards(combat, near > 8 && !rest ? 1 : 0, dt * .4f); breath = battle.Hero.Mode == HeroMode.Free && battle.Hero.Grounded && battle.Hero.Vel.sqrMagnitude > 30 && Playing ? breath + dt : 0; sfx.Master = Store.Settings.sound; sfx.Key = score.Key; sfx.Loop("river", plan.Banks == null || voids.Dark || rest ? 0 : Mathf.Clamp01(1.05f - plan.Banks.Shore(battle.Hero.Pos) / 11)); sfx.Loop("wind", voids.Dark && !(story?.Armed ?? false) ? 0 : 1); sfx.Loop("voice_run", breath > 1 ? battle.Hero.Vel.sqrMagnitude > 85 ? 1 : .6f : 0); sfx.Update(Mathf.Max(dt, Time.unscaledDeltaTime));
            if (story != null || blank != null) { hush = Mathf.MoveTowards(hush, battle.Boss is { Dying: true, Dead: false } ? .3f : 1, dt * 1.5f); if (story != null) Sing(); else Hum(); }
            else if (battle.Boss is { } b && !rest) { bool last = b.Dying && !b.Dead; hush = Mathf.MoveTowards(hush, last ? .3f : 1, dt * (last ? 1.5f : 4)); bool open = b.Bare > 0; if (open) score.Blaze(); score.Play(b.Def.song == "" ? b.Id : b.Def.song, b.Dead ? "end" : !b.Shelled ? b.Phase.ToString() : open || b.Dying ? b.Def.climax : b.Def.calm, true); }
            else
            {
                hush = Mathf.MoveTowards(hush, 1, dt); if (!score.Silent && score.Now.EndsWith(" end")) { }      // an ending is always heard out
                else if (painting.Open) score.Play("fox", "scroll"); else if (mode == Mode.Title) score.Play("fox", wheel.Open ? "wheel" : "title"); else if (wheel.Open) score.Play("fox", "wheel");
                else if (chapter is { Finished: false }) { var song = plan.Def.music.Split(' '); int level = Mathf.Min(2, chapter.Done); if (chapter.Done > 2 || chapter.Ready && (chapter.Gate.Pos - battle.Hero.Pos).magnitude < 50) level = 3; score.Play(song[0], (song.Length > 1 ? song[1] : "") + level); } else if (mode == Mode.Free) { var song = plan.Def.music.Split(' '); score.Play(song[0], (song.Length > 1 ? song[1] : "") + Mathf.Min(3, battle.Stage)); }
            }
            score.Heat = battle.Boss is { Shelled: true, Dead: false } g ? .15f + .5f * (1 - g.Shell) : combat; score.Volume = Store.Settings.music * hush * (screens.Open && !rest ? .45f : 1); score.Update(Mathf.Max(dt, bot == null ? Time.unscaledDeltaTime : Dt));
        }
        float hush = 1;
    }
}
