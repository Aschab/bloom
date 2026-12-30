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
        readonly Spark[] sparks = new Spark[64]; readonly float[] gone = new float[Prologue.Roots]; readonly MaterialPropertyBlock block = new(); readonly List<(Material m, Matrix4x4 at)> far = new(); Rng rng = new(8); float scared, fall; Vector3 leafAt; Quaternion leafTurn;
        /// <summary>Name, degrees from north, distance, width, height of its foot: pictures that stand behind the trees.</summary>
        static readonly (string name, float yaw, float far, float wide, float foot)[] views = { ("Peaks", -34, 310, 380, -12), ("Peaks3_3", -82, 300, 360, -16), ("Peaks_Waterfall_2", -130, 300, 340, -16), ("Peaks2", 178, 310, 420, -12), ("Peaks3", 118, 300, 370, -16), ("Peaks_Waterfall_3", 66, 280, 340, -16), ("Peaks_Waterfall", 13, 262, 320, -16), ("Temple_Ink1", 26.5f, 258, 34, 84), ("Temple_Tall", -52, 250, 15, 14) };

        public PrologueView(ArtCatalog a) { art = a; petal = new Material(a.inkTwoSided); petal.SetFloat("_Keep", 2); petal.SetFloat("_Outline", .006f); glow.MarkDynamic(); }

        public void Reset(Prologue s)
        {
            foreach (var (m, _) in far) Object.Destroy(m); far.Clear(); scared = fall = 0; if (s == null) return; for (int k = 0; k < gone.Length; k++) gone[k] = s.Cut[k] >= 1 ? 1 : 0;
            foreach (var w in views) { var t = art.Image(w.name); if (!t) continue; var m = new Material(art.backdrop); m.SetTexture("_Paint", t); m.SetVector("_Mist", w.wide < 50 ? new Vector4(.22f, -1, 0, 0) : new Vector4(w.far > 290 ? .42f : .24f, .16f, 0, 0)); float h = w.wide * t.height / t.width; far.Add((m, Matrix4x4.TRS(Hero.Dir(w.yaw) * w.far + Vector3.up * (w.foot + h * .5f), Quaternion.Euler(0, w.yaw, 0), new Vector3(w.wide, h, 1)))); }
            var fire = s["fire"]; for (int k = 0; k < sparks.Length; k++) { var home = fire + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(1.5f, 9f) + Vector3.up * rng.Range(.5f, 2.4f); sparks[k] = new Spark { At = home, Home = home, Seed = rng.Range(0f, 60f) }; }
        }

        /// <summary>The fireflies flee and need a moment to come back.</summary>
        public void Scatter() => scared = 1.6f;
        /// <summary>Where the leaf is now.</summary>
        public Vector3 LeafAt => leafAt;

        public void Draw(Prologue s, HeroView girl, Vector3 hero, Camera cam, float now, float dt)
        {
            foreach (var (m, at) in far) Graphics.RenderMesh(new RenderParams(m) { worldBounds = new Bounds(at.GetPosition(), Vector3.one * 260) }, sheet, 0, at); v.Clear(); uv.Clear(); ex.Clear(); col.Clear(); tri.Clear(); var right = cam.transform.right; var up = cam.transform.up;
            if (!s.Armed) girl.Stand(s["brush"] + Vector3.down * .16f, 35); bool open = s.Beat >= Beat.Paths; float flick = .85f + .15f * Mathf.PerlinNoise(now * 5, 1);
            for (int k = 0; k < Prologue.Lanterns; k++)
            {
                var at = s["lantern" + k]; Put("Lantern", art.ink, at, k * 40, 1.15f, 0); if (s.Light[k] <= 0) continue; float left = s.Steady ? 1 : Mathf.Clamp01(s.Light[k] / 60f), pulse = flick * left; Light(at + Vector3.up * 1.42f, 1.5f * pulse, new Color(1, .74f, .26f, .95f * left)); Light(at + Vector3.up * 1.42f, 4.6f * pulse, new Color(1, .70f, .22f, .30f * left));
            }
            for (int k = 0; k < Prologue.Roots; k++) { float cut = s.Cut[k]; if (cut >= 1) gone[k] = Mathf.MoveTowards(gone[k], 1, dt * 1.1f); if (gone[k] >= 1) continue; float breathe = 1 + .02f * Mathf.Sin(now * 1.4f + k); Put("Roots", art.ink, s["root" + k], k * 77, (1.35f - .30f * cut) * breathe, gone[k] > 0 ? .25f + .75f * gone[k] : cut * .22f); }

            if (open)
            {
                if (!s.Has(Pigment.B)) { var river = s["ripple"]; for (int k = 0; k < 9; k++) { float a = now * (.5f + .06f * k) + k * 2.1f; Light(river + new Vector3(Mathf.Sin(a) * 2.6f, .10f + .05f * k % .3f, Mathf.Cos(a * .8f + k) * 3.4f), (.35f + .55f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * 2.2f + k * 1.7f)), 4)) * 1.2f, new Color(.16f, .42f, .95f, .8f)); } Invite(new Vector3(-15, .7f, 39), new Vector3(-30, .5f, 44), new Color(.18f, .44f, .95f, .75f), now); }
                if (!s.Has(Pigment.Y)) Invite(new Vector3(1.5f, 1, 57), new Vector3(8, 1.2f, 80), new Color(1, .80f, .28f, .9f), now + 9); if (!s.Has(Pigment.R)) { Leafs(s, now, dt); }
                Fireflies(s, hero, now, dt);
            }
            glow.Clear(); if (v.Count == 0) return; glow.SetVertices(v); glow.SetUVs(0, uv); glow.SetUVs(1, ex); glow.SetColors(col); glow.SetTriangles(tri, 0); Graphics.RenderMesh(new RenderParams(art.light) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 900) }, glow, 0, Matrix4x4.identity);

            void Light(Vector3 at, float size, Color c) { int i = v.Count; for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -1 : 1, y = k < 2 ? -1 : 1; v.Add(at + (right * x + up * y) * size); uv.Add(new Vector4(x, y, 0, 0)); ex.Add(default); col.Add(c.linear); } tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2); }

            // a few lights that wander from the clearing towards a path and invite her to follow
            void Invite(Vector3 a, Vector3 b, Color c, float t) { for (int k = 0; k < 6; k++) { float u = Mathf.Repeat(t * .10f + k / 6f, 1); var p = Vector3.Lerp(a, b, u) + new Vector3(Mathf.Sin(t * 1.3f + k * 2.2f) * .9f, .35f * Mathf.Sin(t * 2.1f + k), Mathf.Cos(t * 1.1f + k * 1.7f) * .9f); var q = c; q.a *= Mathf.Sin(u * Mathf.PI) * (.55f + .45f * Mathf.Sin(t * 6 + k * 3)); Light(p, .34f, q); } }

            void Fireflies(Prologue p, Vector3 her, float t, float d)
            {
                scared = Mathf.Max(0, scared - d); bool have = p.Has(Pigment.Y), taking = p.Scene == "yellow", calm = p.Hint == "" && !have && (p["fire"] - her).magnitude < 7.5f; int n = have ? sparks.Length / 2 : sparks.Length;
                for (int k = 0; k < n; k++)
                {
                    ref var f = ref sparks[k]; var goal = f.Home + new Vector3(Mathf.Sin(t * .7f + f.Seed) * 1.4f, Mathf.Sin(t * 1.1f + f.Seed * 2) * .5f, Mathf.Cos(t * .6f + f.Seed * 3) * 1.4f); float pull = 1.6f;
                    if (scared > 0) { var away = f.At - her; away.y = 0; goal = f.At + away.normalized * 5 + Vector3.up * 1.2f; pull = 2.6f; } else if (taking || calm && k % 2 == 0) { float a = t * (.9f + .3f * (k % 3)) + f.Seed, r = 1.1f + k % 5 * .28f; goal = her + new Vector3(Mathf.Cos(a) * r, .5f + k % 7 * .27f, Mathf.Sin(a) * r); pull = 1.9f; }
                    f.Vel = Vector3.Lerp(f.Vel, Vector3.ClampMagnitude((goal - f.At) * pull, 7), 1 - Mathf.Exp(-d * 3)); f.At += f.Vel * d; float shine = .35f + .65f * Mathf.Pow(.5f + .5f * Mathf.Sin(t * 2.6f + f.Seed * 5), 2); Light(f.At, .30f, new Color(1, .82f, .30f, shine));
                }
            }

            void Leafs(Prologue p, float t, float d)
            {
                var home = p["leaf"]; bool caught = p.Scene == "red"; if (!caught) fall = Mathf.Repeat(fall + d * .16f, 1); float u = fall, sway = Mathf.Sin(u * 15); var goal = home + new Vector3(sway * 1.1f, Mathf.Lerp(4.8f, .25f, u), Mathf.Cos(u * 11) * .6f); if (caught) goal = Vector3.Lerp(leafAt, girl.Tip + Vector3.up * .1f, 1 - Mathf.Exp(-d * 2.2f)); leafAt = goal; leafTurn = Quaternion.Euler(60 + sway * 35, t * 60, sway * 40);
                if (!caught || p.SceneT < 200) { block.Clear(); Graphics.RenderMesh(new RenderParams(petal) { worldBounds = new Bounds(leafAt, Vector3.one * 2), shadowCastingMode = ShadowCastingMode.On }, leaf, 0, Matrix4x4.TRS(leafAt, leafTurn, Vector3.one * .34f)); Light(leafAt, .8f, new Color(.95f, .22f, .16f, .35f)); }
                for (int k = 0; k < 4; k++) { float q = Mathf.Repeat(t * .11f + k * .25f, 1); var at = new Vector3(16 + k * 8 + Mathf.Sin(q * 9 + k) * .8f, 4.6f * (1 - q), 39 - k * 2.4f + Mathf.Cos(q * 7) * .6f); Graphics.RenderMesh(new RenderParams(petal) { worldBounds = new Bounds(at, Vector3.one * 2) }, leaf, 0, Matrix4x4.TRS(at, Quaternion.Euler(50 + 40 * Mathf.Sin(q * 13 + k), t * 70 + k * 90, 0), Vector3.one * .26f)); }
            }
        }

        void Put(string mesh, Material m, Vector3 at, float yaw, float size, float dissolve) { block.Clear(); block.SetFloat("_Dissolve", dissolve); Graphics.RenderMesh(new RenderParams(m) { matProps = block, worldBounds = new Bounds(at, Vector3.one * 9), receiveShadows = true, shadowCastingMode = ShadowCastingMode.On }, art.Prop(mesh), 0, Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one * size)); }

        /// <summary>A maple leaf with five points.</summary>
        static Mesh Leaf()
        {
            var p = new List<Vector3> { Vector3.zero }; var t = new List<int>(); for (int k = 0; k < 11; k++) { float a = (k - 5) * 28 * Mathf.Deg2Rad, r = k % 2 == 1 ? k == 5 ? 1 : k is 3 or 7 ? .92f : .62f : .36f; p.Add(new Vector3(Mathf.Sin(a) * r, .06f * r, Mathf.Cos(a) * r)); if (k > 0) { t.Add(0); t.Add(k); t.Add(k + 1); } } int i = p.Count; p.Add(new Vector3(-.03f, 0, 0)); p.Add(new Vector3(.03f, 0, 0)); p.Add(new Vector3(.02f, .05f, -.6f)); t.AddRange(new[] { i, i + 1, i + 2 });
            var m = new Mesh { name = "Leaf" }; m.SetVertices(p); m.SetTriangles(t, 0); m.SetColors(p.ConvertAll(_ => new Color(.80f, .16f, .15f, .5f))); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static Mesh Sheet() { var m = new Mesh { name = "Sheet", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }
    }
}
