using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>What only stands in the prologue: the waiting brush, three stone lanterns, black roots, one red leaf, fireflies, light on the river, and painted mountains far away.</summary>
    public sealed class PrologueView
    {
        struct Spark { public Vector3 At, Vel, Home; public float Seed; }
        readonly ArtCatalog art; readonly Material petal; readonly Mesh glow = new() { name = "Lights" }, leaf = Leaf(), sheet = Sheet(); readonly List<Vector3> v = new(512); readonly List<Vector4> uv = new(512), ex = new(512); readonly List<Color> col = new(512); readonly List<int> tri = new(768);
        readonly Spark[] sparks = new Spark[64]; readonly float[] gone = new float[Prologue.Roots]; readonly MaterialPropertyBlock block = new(); readonly List<(Material m, Matrix4x4 at)> far = new(); Rng rng = new(8); float scared, fall; Vector3 leafAt; Quaternion leafTurn; float[] grown = System.Array.Empty<float>();
        /// <summary>Name, degrees from north, distance, width, height of its foot: pictures that stand behind the trees.</summary>
        static readonly (string name, float yaw, float far, float wide, float foot)[] views = { ("Peaks", -34, 310, 380, -12), ("Peaks3_3", -82, 300, 360, -16), ("Peaks_Waterfall_2", -130, 300, 340, -16), ("Peaks2", 178, 310, 420, -12), ("Peaks3", 118, 300, 370, -16), ("Peaks_Waterfall_3", 66, 280, 340, -16), ("Peaks_Waterfall", 13, 262, 320, -16), ("Temple_Ink1", 26.5f, 258, 34, 84), ("Temple_Tall", -52, 250, 15, 14) };

        public PrologueView(ArtCatalog a) { art = a; petal = new Material(a.inkTwoSided); petal.SetFloat("_Keep", 2); petal.SetFloat("_Outline", .006f); glow.MarkDynamic(); }

        public void Reset(Prologue s)
        {
            foreach (var (m, _) in far) Object.Destroy(m); far.Clear(); scared = fall = 0; if (s == null) return; for (int k = 0; k < gone.Length; k++) gone[k] = s.Cut[k] >= 1 ? 1 : 0; grown = s.Gates.ConvertAll(g => s.Open(g.When) ? 0f : 1f).ToArray();
            foreach (var w in views) { var t = art.Image(w.name); if (!t) continue; var m = new Material(art.backdrop); m.SetTexture("_Paint", t); m.SetVector("_Mist", w.wide < 50 ? new Vector4(.22f, -1, 0, 0) : new Vector4(w.far > 290 ? .42f : .24f, .16f, 0, 0)); float h = w.wide * t.height / t.width; far.Add((m, Matrix4x4.TRS(Hero.Dir(w.yaw) * w.far + Vector3.up * (w.foot + h * .5f), Quaternion.Euler(0, w.yaw, 0), new Vector3(w.wide, h, 1)))); }
            var fire = s["fire"]; for (int k = 0; k < sparks.Length; k++) { var home = fire + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(1.5f, 9f) + Vector3.up * rng.Range(.5f, 2.4f); sparks[k] = new Spark { At = home, Home = home, Seed = rng.Range(0f, 60f) }; }
        }

        /// <summary>The fireflies flee and need a moment to come back.</summary>
        public void Scatter() => scared = 1.6f;

        public void Draw(Prologue s, HeroView girl, Vector3 hero, Camera cam, float now, float dt)
        {
            foreach (var (m, at) in far) Graphics.RenderMesh(new RenderParams(m) { worldBounds = new Bounds(at.GetPosition(), Vector3.one * 260) }, sheet, 0, at); v.Clear(); uv.Clear(); ex.Clear(); col.Clear(); tri.Clear(); var right = cam.transform.right; var up = cam.transform.up;
            if (!s.Armed) girl.Stand(s["brush"] + Vector3.down * .16f, 35); bool open = s.Beat >= Beat.Paths; float flick = .85f + .15f * Mathf.PerlinNoise(now * 5, 1);
            for (int k = 0; k < Prologue.Lanterns; k++)
            {
                var at = s["lantern" + k]; Put("Lantern", art.ink, at, k * 40, 1.15f, 0); if (s.Light[k] <= 0) continue; float left = s.Steady ? 1 : Mathf.Clamp01(s.Light[k] / 60f), pulse = flick * left; Light(at + Vector3.up * 1.42f, 1.5f * pulse, new Color(1, .74f, .26f, .95f * left)); Light(at + Vector3.up * 1.42f, 4.6f * pulse, new Color(1, .70f, .22f, .30f * left));
            }
            for (int k = 0; k < Prologue.Roots; k++) { float cut = s.Cut[k]; if (cut >= 1) gone[k] = Mathf.MoveTowards(gone[k], 1, dt * 1.1f); if (gone[k] >= 1) continue; float breathe = 1 + .02f * Mathf.Sin(now * 1.4f + k); Put("Roots", art.ink, s["root" + k], k * 77, (1.35f - .30f * cut) * breathe, gone[k] > 0 ? .25f + .75f * gone[k] : cut * .22f, Look.Of(Pigment.R)); }

            for (int k = 0; k < grown.Length; k++)      // trees stand across a road that is shut, and melt away when it opens
            {
                var g = s.Gates[k]; bool opens = s.Open(g.When); if (opens || !s.Busy || s.SceneT > Prologue.Turns || g.When == "trail") grown[k] = Mathf.MoveTowards(grown[k], opens ? 0 : 1, dt * .55f); if (grown[k] <= 0) continue; float melt = 1 - grown[k]; var side = Hero.Dir(g.Way + 90); var into = !opens ? Look.Ink : Look.Of(Prologue.Leads(g.When)); var on = Hero.Dir(g.Way);
                for (int n = 0; n < 4; n++) Put("GreatCedar", art.inkTwoSided, g.Pos + side * (-4.7f + 3.1f * n) + on * (1 + n * 7 % 4 * .7f), k * 50 + n * 97, .74f + .1f * (n * 3 % 4), melt, into); for (int n = 0; n < 3; n++) Put("Cedar", art.ink, g.Pos + side * (-3.2f + 3.1f * n) + on * (3.6f + n % 2), n * 130, 1.5f + .2f * n, melt, into); for (int n = 0; n < 6; n++) Put(n % 3 == 0 ? "RockB" : "Fern", n % 3 == 0 ? art.ink : art.inkTwoSided, g.Pos + side * (-4.4f + 1.75f * n) + on * (.2f * (n % 2)), n * 71, 1.3f, melt, into);
            }

            if (open)
            {
                if (!s.Has(Pigment.B)) { var river = s["ripple"]; for (int k = 0; k < 9; k++) { float a = now * (.5f + .06f * k) + k * 2.1f; Light(river + new Vector3(Mathf.Sin(a) * 2.6f, .10f + .05f * k % .3f, Mathf.Cos(a * .8f + k) * 3.4f), (.35f + .55f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * 2.2f + k * 1.7f)), 4)) * 1.2f, new Color(.16f, .42f, .95f, .8f)); } }
                foreach (var p in Pigments.Primaries)
                {
                    int r = Prologue.Road(p); float far = s.Along(r, hero, out float off); if (!s.Has(p)) { if (off > 6 || far < s.Length(r) - 20) Invite(r, off > 6 ? 2 : far + 3, p, now); }
                    else if (s.Knows(p)) { far = s.Along(r + 1, hero, out off); if (off < 15 && far < s.Length(r + 1) - 6) Invite(r + 1, far + 3, p, now); }
                }
                if (!s.Has(Pigment.R)) Leafs(s, now, dt);
                Fireflies(s, hero, now, dt);
                if (s.Task != Pigment.None && !(s.Busy && s.SceneT < Prologue.Turns)) for (int k = 0; k < 3; k++) if (s.Target(k, out var goal)) Mark(goal, s.Task, k, now);
            }
            glow.Clear(); if (v.Count == 0) return; glow.SetVertices(v); glow.SetUVs(0, uv); glow.SetUVs(1, ex); glow.SetColors(col); glow.SetTriangles(tri, 0); Graphics.RenderMesh(new RenderParams(art.light) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 900) }, glow, 0, Matrix4x4.identity);

            void Light(Vector3 at, float size, Color c) { int i = v.Count; for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -1 : 1, y = k < 2 ? -1 : 1; v.Add(at + (right * x + up * y) * size); uv.Add(new Vector4(x, y, 0, 0)); ex.Add(default); col.Add(c.linear); } tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2); }

            // what waits to be painted breathes in the colour she holds, and lets sparks go up
            void Mark(Vector3 at, Pigment hue, int k, float t)
            {
                var c = Tone(hue); float beat = .5f + .5f * Mathf.Sin(t * 3.4f + k * 1.3f), high = hue == Pigment.Y ? 1.42f : .7f; at += (cam.transform.position - at).normalized * .8f; Light(at + Vector3.up * high, 1.7f + .6f * beat, new Color(c.r, c.g, c.b, .55f + .4f * beat));
                for (int n = 0; n < 7; n++) { float u = Mathf.Repeat(t * .45f + n / 7f + k * .3f, 1), a = n * 2.4f + t * .6f; Light(at + new Vector3(Mathf.Cos(a) * .7f, high + u * 3.2f, Mathf.Sin(a) * .7f), .5f * (1 - u * .6f), new Color(c.r, c.g, c.b, .95f * Mathf.Sin(u * Mathf.PI))); }
            }
            static Color Tone(Pigment hue) => hue == Pigment.B ? new Color(.18f, .44f, .95f, .75f) : hue == Pigment.Y ? new Color(1, .80f, .28f, .9f) : new Color(.95f, .26f, .18f, .8f);

            // lights that wander along a road ahead of her and invite her to follow
            void Invite(int road, float start, Pigment hue, float t) { var c = Tone(hue); for (int k = 0; k < 7; k++) { float u = Mathf.Repeat(t * .12f + k / 7f, 1); var p = s.On(road, start + u * 24) + Vector3.up + new Vector3(Mathf.Sin(t * 1.3f + k * 2.2f) * .9f, .35f * Mathf.Sin(t * 2.1f + k), Mathf.Cos(t * 1.1f + k * 1.7f) * .9f); var q = c; q.a *= Mathf.Sin(u * Mathf.PI) * (.55f + .45f * Mathf.Sin(t * 6 + k * 3)); Light(p, .34f, q); } }

            void Fireflies(Prologue p, Vector3 her, float t, float d)
            {
                scared = Mathf.Max(0, scared - d); bool have = p.Has(Pigment.Y), taking = p.Scene == "yellow", calm = p.Hint == "" && !have && (p["fire"] - her).magnitude < 7.5f; int n = have ? sparks.Length / 2 : sparks.Length;
                for (int k = 0; k < n; k++)
                {
                    ref var f = ref sparks[k]; var goal = f.Home + new Vector3(Mathf.Sin(t * .7f + f.Seed) * 1.4f, Mathf.Sin(t * 1.1f + f.Seed * 2) * .5f, Mathf.Cos(t * .6f + f.Seed * 3) * 1.4f); float pull = 1.6f;
                    if (taking) { float u = Mathf.SmoothStep(0, 1, (p.SceneT - Prologue.Flows - k * 3) / 120f), a = t * (1.6f + .4f * (k % 3)) + f.Seed, r = Mathf.Lerp(.25f + k % 6 * .11f, 1.1f + k % 5 * .28f, u); goal = Vector3.Lerp(p.Source, her + Vector3.up * (.5f + k % 7 * .27f), u) + new Vector3(Mathf.Cos(a) * r, (1 - u) * Mathf.Sin(a * 1.7f + k) * r, Mathf.Sin(a) * r); pull = 3; }
                    else if (scared > 0) { var away = f.At - her; away.y = 0; goal = f.At + away.normalized * 5 + Vector3.up * 1.2f; pull = 2.6f; } else if (calm && k % 2 == 0) { float a = t * (.9f + .3f * (k % 3)) + f.Seed, r = 1.1f + k % 5 * .28f; goal = her + new Vector3(Mathf.Cos(a) * r, .5f + k % 7 * .27f, Mathf.Sin(a) * r); pull = 1.9f; }
                    f.Vel = Vector3.Lerp(f.Vel, Vector3.ClampMagnitude((goal - f.At) * pull, 7), 1 - Mathf.Exp(-d * 3)); f.At += f.Vel * d; float shine = .35f + .65f * Mathf.Pow(.5f + .5f * Mathf.Sin(t * 2.6f + f.Seed * 5), 2); Light(f.At, .30f, new Color(1, .82f, .30f, shine));
                }
            }

            void Leafs(Prologue p, float t, float d)
            {
                var under = p["maple"] - p.Shade; under.y = 0; var home = p.Shade + under.normalized * 1.7f; bool caught = p.Scene == "red"; if (!caught) fall = Mathf.Repeat(fall + d * .16f, 1); float u = fall, sway = Mathf.Sin(u * 15); var goal = home + new Vector3(sway * 1.1f, Mathf.Lerp(4.8f, .25f, u), Mathf.Cos(u * 11) * .6f); if (caught) goal = p.SceneT < Prologue.Call ? Vector3.Lerp(leafAt, home + new Vector3(sway * .5f, 2.5f, 0), 1 - Mathf.Exp(-d * 1.4f)) : Vector3.Lerp(leafAt, girl.Tip + Vector3.up * .1f, 1 - Mathf.Exp(-d * 2.6f)); if (caught) fall += d * .16f; leafAt = goal; leafTurn = Quaternion.Euler(60 + sway * 35, t * 60, sway * 40);
                if (!caught || p.SceneT < Prologue.Flows + 40) { block.Clear(); Graphics.RenderMesh(new RenderParams(petal) { worldBounds = new Bounds(leafAt, Vector3.one * 2), shadowCastingMode = ShadowCastingMode.On }, leaf, 0, Matrix4x4.TRS(leafAt, leafTurn, Vector3.one * .34f)); Light(leafAt, .8f, new Color(.95f, .22f, .16f, .35f)); }
                int road = Prologue.Road(Pigment.R); float walked = p.Along(road, hero, out float beside), first = beside < 9 ? walked + 3 : 5; for (int k = 0; k < 7; k++) { float q = Mathf.Repeat(t * .11f + k * .143f, 1); var at = p.On(road, Mathf.Round((first + k * 5) / 5) * 5) + new Vector3(Mathf.Sin(q * 9 + k) * 1.6f, 5 * (1 - q), Mathf.Cos(q * 7 + k) * 1.6f); Graphics.RenderMesh(new RenderParams(petal) { worldBounds = new Bounds(at, Vector3.one * 2) }, leaf, 0, Matrix4x4.TRS(at, Quaternion.Euler(50 + 40 * Mathf.Sin(q * 13 + k), t * 70 + k * 90, 0), Vector3.one * .26f)); }
            }
        }

        void Put(string mesh, Material m, Vector3 at, float yaw, float size, float dissolve, Color into = default) { block.Clear(); block.SetFloat("_Dissolve", dissolve); if (dissolve > 0) block.SetColor("_Flash", new Color(into.r, into.g, into.b, 0)); Graphics.RenderMesh(new RenderParams(m) { matProps = block, worldBounds = new Bounds(at + Vector3.up * 8, new Vector3(12, 24, 12)), receiveShadows = true, shadowCastingMode = ShadowCastingMode.On }, art.Prop(mesh), 0, Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one * size)); }

        /// <summary>A maple leaf with five points.</summary>
        static Mesh Leaf()
        {
            var p = new List<Vector3> { Vector3.zero }; var t = new List<int>(); for (int k = 0; k < 11; k++) { float a = (k - 5) * 28 * Mathf.Deg2Rad, r = k % 2 == 1 ? k == 5 ? 1 : k is 3 or 7 ? .92f : .62f : .36f; p.Add(new Vector3(Mathf.Sin(a) * r, .06f * r, Mathf.Cos(a) * r)); if (k > 0) { t.Add(0); t.Add(k); t.Add(k + 1); } } int i = p.Count; p.Add(new Vector3(-.03f, 0, 0)); p.Add(new Vector3(.03f, 0, 0)); p.Add(new Vector3(.02f, .05f, -.6f)); t.AddRange(new[] { i, i + 1, i + 2 });
            var m = new Mesh { name = "Leaf" }; m.SetVertices(p); m.SetTriangles(t, 0); m.SetColors(p.ConvertAll(_ => new Color(.80f, .16f, .15f, .5f))); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static Mesh Sheet() { var m = new Mesh { name = "Sheet", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }
    }
}
