using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Runs the arena: fixed 60 Hz rules in, pictures and sound out.</summary>
    public sealed class Game : MonoBehaviour
    {
        const float Dt = 1 / 60f;
        ArtCatalog art; Battle battle; Controls controls; CameraRig rig; HeroView hero; CrowdView crowd; FloraView flora; StrokeView strokes; FxView fx; Sfx sfx; Hud hud; AutoPlay bot; GameData data; Chronicle log; PaintingScreen painting; uint seed = 20261228;
        float acc, freeze, freezeSpent, slow = 1, slowT, clock, rumble, rumbleT, combat, fps = 60, wakeT; int strikeStop, wounds; Vector3 from, wake; Rng rng = new(3);
        public Battle Battle => battle;
        public Camera Cam { get; private set; }
        public Hud Hud => hud;
        public Chronicle Log => log;
        public PaintingScreen Painting => painting;

        void Awake()
        {
            QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; art = ArtCatalog.Load(); Look.Apply(); Cam = Camera.main;
            data = GameData.Parse(Resources.Load<TextAsset>("Data/Combat").text, Resources.Load<TextAsset>("Data/Enemies").text, Resources.Load<TextAsset>("Data/Bosses").text); battle = new Battle(data, seed); log = new Chronicle();
            controls = new Controls(); rig = new CameraRig(Cam); hero = new HeroView(art); crowd = new CrowdView(art); flora = new FloraView(art); strokes = new StrokeView(art, flora); fx = new FxView(art); sfx = new Sfx(art); hud = new Hud(art); painting = new PaintingScreen(art, sfx);
            Arena.Build(art, flora); bot = AutoPlay.FromCommandLine(this); hud.HelpOpen = bot == null; from = battle.Hero.Pos;
            if (bot == null) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        void OnDestroy() { Controls.Rumble(0, 0); controls.Dispose(); hero.Dispose(); crowd.Dispose(); flora.Dispose(); strokes.Dispose(); painting.Dispose(); }
        void OnApplicationFocus(bool on) { if (!on) { Controls.Rumble(0, 0); if (bot == null && hud != null) hud.HelpOpen = true; } }

        void Update()
        {
            float real = bot != null ? Dt : Mathf.Min(Time.unscaledDeltaTime, .05f); fps = Mathf.Lerp(fps, 1 / Mathf.Max(Time.unscaledDeltaTime, .0001f), .05f);
            bool viewing = painting.Open;      // the press that closes a painting must not also swing the brush
            if (viewing) Paint(real); else if (controls.Finish.WasPressedThisFrame()) { painting.Show(log, seed); hud.Show(false); } else if (controls.Pause.WasPressedThisFrame()) hud.HelpOpen = !hud.HelpOpen;
            bool paused = hud.HelpOpen || viewing || painting.Open; if (bot == null) { Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = paused; }
            if (!painting.Open) Tools();
            controls.Poll(rig.Yaw);
            if (paused) { controls.Take(); real = 0; }

            freezeSpent = Mathf.Max(0, freezeSpent - real * .24f); slowT -= real; slow = Mathf.MoveTowards(slow, slowT > 0 ? .28f : 1, real * (slowT > 0 ? 30 : 4));
            float dt = real; if (freeze > 0) { float f = Mathf.Min(freeze, dt); freeze -= f; dt -= f; } dt *= slow;
            acc += dt; clock += dt;
            while (acc >= Dt)
            {
                acc -= Dt; from = battle.Hero.Pos; battle.Events.Clear();
                battle.Step(bot != null ? bot.Next(battle, rig.Yaw) : controls.Take());
                log.Observe(battle); foreach (var e in battle.Events) React(e);
                Surfing();
                if (freeze > 0) break;
            }
            float u = Mathf.Clamp01(acc / Dt), ahead = (u - 1) * Dt; var pos = Vector3.Lerp(from, battle.Hero.Pos, u); Shader.SetGlobalFloat("_BloomTime", clock);
            hero.Update(battle.Hero, pos, dt); rig.Update(pos, battle, bot != null ? bot.Look() : paused ? Vector2.zero : controls.Look(real), real);
            crowd.Draw(battle, clock, ahead); flora.Draw(); strokes.Draw(clock); fx.Draw(battle, clock, ahead);
            hud.WhiteHeld = battle.Hero.White > 0 && (bot == null && UnityEngine.InputSystem.Gamepad.current?.leftShoulder.isPressed == true);
            hud.Update(battle, controls.Gamepad || bot != null, $"{fps:0} fps   {battle.Count} / {battle.Population}", real);
            Music(real); rumbleT -= real; if (rumbleT <= 0 && rumble > 0) { rumble = 0; Controls.Rumble(0, 0); }
        }

        void LateUpdate() => bot?.AfterFrame();

        void Paint(float dt)
        {
            painting.Update(controls, dt); bool fresh = controls.Fresh.WasPressedThisFrame(); if (!fresh && !controls.Back.WasPressedThisFrame() && !controls.Finish.WasPressedThisFrame()) return;
            painting.Hide(); hud.Show(true); if (!fresh) return;
            int army = battle.Population; battle = new Battle(data, ++seed) { Population = army }; log = new Chronicle(); strokes.Clear(); from = battle.Hero.Pos;
        }

        /// <summary>Test controls for tuning sessions.</summary>
        void Tools()
        {
            if (controls.More.WasPressedThisFrame()) Set(battle.Population + 50); if (controls.Less.WasPressedThisFrame()) Set(battle.Population - 50);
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

        void React(in SimEvent e)
        {
            var h = battle.Hero; float pan = Mathf.Clamp(Vector3.Dot(e.Pos - h.Pos, Cam.transform.right) / 14, -.7f, .7f), far = 1 / (1 + (e.Pos - h.Pos).magnitude * .09f);
            switch (e.Kind)
            {
                case EventKind.StrikeStart: strikeStop = 0; hud.OrbPop(h.Base); sfx.Play(e.Pigment is Pigment.W or Pigment.K ? "swing_big" : h.Base == Pigment.R ? "swing_red" : h.Base == Pigment.G ? "swing_green" : "swing_blue", 1, h.Base == Pigment.R ? .92f : 1); break;
                case EventKind.StrikeActive:
                    strokes.Strike(e, clock); fx.Petals(e.Pos + e.Dir * (e.Size * .5f), e.Size * .55f, e.Pigment == Pigment.K ? Pigment.K : e.Pigment, e.Pigment == Pigment.W ? 60 : 9);
                    if (h.Base == Pigment.B || e.Pigment is Pigment.B or Pigment.C) sfx.Play("water", .8f); if (e.Pigment == Pigment.W) { sfx.Play("white"); rig.Kick(1); rig.Shake(.35f); } if (e.Strike.id is "AirR" or "R3" or "G3" or "WR") rig.Shake(e.Strike.shake); if (e.Strike.id == "AirR") sfx.Play("slam"); break;
                case EventKind.StrikeHit:
                    bool big = e.Strike.stop >= 65; if (strikeStop < 3) { Stop(e.Strike.stop * (strikeStop == 0 ? .6f : .2f)); strikeStop++; }
                    sfx.Play(big ? "hit_big" : "hit", .75f + Mathf.Min(e.Count, 10) * .03f, 1, .055f); sfx.Play("splat", .5f, 1, .07f); rig.Shake(e.Strike.shake * (big ? .9f : .5f)); if (big) rig.Kick(.6f);
                    Rumble(big ? .8f : .3f, big ? .7f : .35f, big ? .18f : .08f); fx.Splash(e.Pos, e.Dir, e.Pigment, Mathf.Min(6 + e.Count * 3, 42), big ? 1.25f : .9f); break;
                case EventKind.Kill:
                    fx.Splash(e.Pos, e.Dir, e.Pigment, 5, 1); strokes.Blot(e.Pos + e.Dir * rng.Range(.4f, 1.8f), Color.Lerp(Look.Of(e.Pigment), Look.Ink, rng.Value < .35f ? .75f : .1f), rng.Range(.55f, 1.35f)); if (e.Count == 3) { sfx.Play("slam"); rig.Shake(.5f); Stop(90); strokes.Blot(e.Pos, Look.Of(e.Pigment), 3.4f); fx.Petals(e.Pos, 2, e.Pigment, 40); } break;
                case EventKind.BodyHit: sfx.Play("body", .6f * far, 1, .07f, pan); fx.Splash(e.Pos, Vector3.zero, e.Pigment, 3, .6f); break;
                case EventKind.GuardBlock: sfx.Play("block", .8f * far, 1, .07f, pan); break;
                case EventKind.Blast: strokes.Burst(e, clock); fx.Petals(e.Pos, 2.5f, e.Pigment, 14); fx.Splash(e.Pos, e.Dir, e.Pigment, 18, 1.1f); sfx.Play("blast", .8f, 1, .08f); rig.Shake(.22f); break;
                case EventKind.HeroHurt: hud.Hurt(); hero.Flash(1); sfx.Play("hurt"); rig.Shake(e.Size > 90 ? .8f : .4f); Stop(e.Size > 90 ? 90 : 40); Rumble(.9f, .4f, .2f); fx.Splash(e.Pos, e.Dir, Pigment.R, 10, .8f); wounds++; break;
                case EventKind.HeroDead: slowT = .6f; hud.Banner("banner.fallen", Look.Ink); sfx.Play("fallen"); break;
                case EventKind.HeroRevive: hud.Banner("banner.again", Look.Of(Pigment.R)); hero.Flash(1); fx.Petals(e.Pos, 2, Pigment.R, 50); break;
                case EventKind.Dodge: sfx.Play("dodge", .8f); fx.Splash(e.Pos, -e.Dir, e.Pigment, 6, .5f); break;
                case EventKind.PerfectDodge: slowT = .38f; hud.Banner("banner.perfect", Look.Ink); sfx.Play("perfect"); hero.Flash(.8f); rig.Kick(.8f); Rumble(.2f, .9f, .15f); strokes.Blot(e.Pos, Look.Of(Pigment.K), 2.2f, .7f); break;
                case EventKind.Jump: hero.OneShot("Jump"); sfx.Play("jump", .7f); break;
                case EventKind.Land: if (h.Mode != HeroMode.Strike) hero.OneShot("Land"); sfx.Play("land", .6f); break;
                case EventKind.SurfStart: rig.Kick(.7f); sfx.Play("water"); wake = h.Pos; break;
                case EventKind.SurfHit: sfx.Play("hit", .6f, 1.1f, .05f); sfx.Play("water", .5f, 1.1f, .1f); rig.Shake(.16f); Rumble(.25f, .3f, .07f); fx.Splash(e.Pos + e.Dir, e.Dir, e.Pigment, 10, 1); break;
                case EventKind.WhiteGained: sfx.Play("charge"); hud.Note(Loc.Get(h.White >= 3 ? "note.goddess" : "note.white")); hero.Flash(.5f); fx.Petals(e.Pos, 1, Pigment.W, 14); break;
                case EventKind.Ascend: slowT = .45f; hud.Banner("banner.goddess", new Color(.62f, .42f, .10f)); sfx.Play("ascend"); rig.Kick(1.3f); fx.Petals(e.Pos, 3, Pigment.W, 90); break;
                case EventKind.Descend: hero.Flash(1); fx.Petals(e.Pos, 2.5f, Pigment.W, 60); sfx.Play("charge", .8f, .7f); break;
                case EventKind.EnemyStrike: if (e.Size > 2) { sfx.Play("slam", far); rig.Shake(.35f * far); fx.Splash(e.Pos, Vector3.zero, Pigment.K, 26, 1.1f); strokes.Blot(e.Pos, Look.Ink, 2.6f, .5f); } else sfx.Play("enemy", .5f * far, 1, .08f, pan); break;
                case EventKind.Arrow: fx.Arrow(e, clock); sfx.Play("arrow", .7f * far, 1, .05f, pan); break;
            }
        }

        void Music(float dt) { int near = 0; for (int k = 0; k < battle.Count; k++) if ((battle.Agents[k].Pos - battle.Hero.Pos).sqrMagnitude < 200) near++; combat = Mathf.MoveTowards(combat, near > 8 ? 1 : 0, dt * .4f); sfx.Loop("wind", 1); sfx.Loop("drums", combat * (hud.HelpOpen || painting.Open ? .3f : 1)); sfx.Update(Mathf.Max(dt, Time.unscaledDeltaTime)); }
    }

    /// <summary>Scenery for the test arena.</summary>
    public static class Arena
    {
        public static void Build(ArtCatalog art, FloraView flora)
        {
            var r = new Rng(41); var root = new GameObject("Scenery").transform; RenderSettings.skybox = art.sky;
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane); Object.Destroy(g.GetComponent<Collider>()); g.name = "Paper"; g.transform.localScale = Vector3.one * 60; g.GetComponent<Renderer>().sharedMaterial = art.ground;
            void Put(string n, Vector3 p, float yaw, Vector3 s) { var o = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); o.transform.SetParent(root); o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); o.transform.localScale = s; o.GetComponent<MeshFilter>().sharedMesh = art.Prop(n); o.GetComponent<MeshRenderer>().sharedMaterial = n.StartsWith("Mountain") ? art.inkTwoSided : art.ink; }
            Vector3 At(float yaw, float d) => Hero.Dir(yaw) * d;
            Put("Torii", At(0, 50), 0, Vector3.one * 1.7f); foreach (int x in new[] { -1, 1 }) { Put("Lantern", new Vector3(x * 8, 0, 47), 0, Vector3.one * 1.3f); Put("Lantern", new Vector3(x * 9, 0, -47), 0, Vector3.one * 1.3f); }
            for (int k = 0; k < 22; k++) { float a = k * 360f / 22 + r.Range(-5f, 5f); if (Mathf.Abs(Mathf.DeltaAngle(a, 0)) < 12) continue; float d = r.Range(49f, 56f), s = r.Range(1.2f, 3.6f); Put(k % 2 == 0 ? "RockA" : "RockB", At(a, d), r.Range(0f, 360f), new Vector3(s, s * r.Range(.7f, 1.3f), s)); }
            for (int k = 0; k < 13; k++) { float a = 24 + k * 312f / 12; Put("Pine", At(a, r.Range(50f, 62f)), r.Range(0f, 360f), Vector3.one * r.Range(1.2f, 2.1f)); }
            for (int k = 0; k < 18; k++) { float a = k * 20 + 9; Put("Banner", At(a, 48.5f), a + 180, Vector3.one * r.Range(.95f, 1.2f)); }
            for (int k = 0; k < 14; k++) Put(k % 2 == 0 ? "MountainA" : "MountainB", At(k * 360f / 14 + 6, r.Range(150f, 185f)), k * 360f / 14 + 186, new Vector3(1.15f, r.Range(.8f, 1.7f), 1));
            for (int row = 0; row < 22; row++) for (int k = 0; k < 130; k++) { float a = (k - 64.5f) * 1.05f + r.Range(-.2f, .2f), d = 60 + row * 2.7f; if (Mathf.Abs(a) * d < 160 && row < 2) continue; flora.PlaceRank(At(a, d) + new Vector3(r.Range(-.3f, .3f), 0, r.Range(-.3f, .3f)), a + 180, r.Range(.95f, 1.1f)); }
        }
    }
}
