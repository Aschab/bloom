using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>What only stands in the prologue: the waiting brush, three stone lanterns, black roots, red leaves, fireflies, the streams of light that lead to the colours, and painted mountains far away.</summary>
    public sealed class PrologueView
    {
        struct Spark { public Vector3 At, Vel, Home; public float Seed, With; }      // With: how far it has joined the dance around her
        const float Gap = 1.1f, Speed = 5.5f;      // of the lights that lead to a colour
        readonly ArtCatalog art; readonly Material petal; readonly Mesh glow = new() { name = "Lights" }, leaf = Leaf(), sheet = Sheet(); readonly List<Vector3> v = new(4096); readonly List<Vector4> uv = new(4096), ex = new(4096); readonly List<Color> col = new(4096); readonly List<int> tri = new(6144);
        readonly Spark[] sparks = new Spark[230], leaves = new Spark[270]; readonly Leaves crown; readonly List<Vector3> lamps = new(); readonly float[] gone = new float[Prologue.Roots]; readonly MaterialPropertyBlock block = new(); readonly List<(Material m, Matrix4x4 at)> far = new(); Rng rng = new(8); float scared, fall, rush; Vector3 leafAt, was, flow; Quaternion leafTurn; float[] grown = System.Array.Empty<float>();
        /// <summary>Name, degrees from north, distance, width, height of its foot: pictures that stand behind the trees.</summary>
        static readonly (string name, float yaw, float far, float wide, float foot)[] views = { ("Peaks", -34, 310, 380, -12), ("Peaks3_3", -82, 300, 360, -16), ("Peaks_Waterfall_2", -130, 300, 340, -16), ("Peaks2", 178, 310, 420, -12), ("Peaks3", 118, 300, 370, -16), ("Peaks_Waterfall_3", 66, 280, 340, -16), ("Peaks_Waterfall", 13, 262, 320, -16), ("Temple_Ink1", 26.5f, 258, 34, 84), ("Temple_Tall", -52, 250, 15, 14) };

        public PrologueView(ArtCatalog a) { art = a; petal = new Material(a.inkTwoSided); petal.SetFloat("_Keep", 2); petal.SetFloat("_Outline", .006f); glow.MarkDynamic(); glow.indexFormat = IndexFormat.UInt32; crown = new Leaves(leaf, 420); }

        public void Reset(Prologue s)
        {
            foreach (var (m, _) in far) Object.Destroy(m); far.Clear(); lamps.Clear(); scared = fall = rush = 0; flow = default; if (s == null) return; for (int k = 0; k < gone.Length; k++) gone[k] = s.Cut[k] >= 1 ? 1 : 0; grown = s.Gates.ConvertAll(g => s.Open(g.When) ? 0f : 1f).ToArray();
            foreach (var w in views) { var t = art.Image(w.name); if (!t) continue; var m = new Material(art.backdrop); m.SetTexture("_Paint", t); m.SetVector("_Mist", w.wide < 50 ? new Vector4(.22f, -1, 0, 0) : new Vector4(w.far > 290 ? .42f : .24f, .16f, 0, 0)); float h = w.wide * t.height / t.width; far.Add((m, Matrix4x4.TRS(Hero.Dir(w.yaw) * w.far + Vector3.up * (w.foot + h * .5f), Quaternion.Euler(0, w.yaw, 0), new Vector3(w.wide, h, 1)))); }
            var fire = s["fire"]; for (int k = 0; k < sparks.Length; k++) { var home = fire + Hero.Dir(rng.Range(0f, 360f)) * Mathf.Sqrt(rng.Range(2f, 270f)) + Vector3.up * rng.Range(.4f, 3.4f); sparks[k] = new Spark { At = home, Home = home, Seed = rng.Range(0f, 60f) }; }
            for (int k = 0; k < leaves.Length; k++) { var home = (k % 5 < 3 ? s["maple"] + Hero.Dir(rng.Range(0f, 360f)) * Mathf.Sqrt(rng.Range(1f, 110f)) : s["grove"] + Hero.Dir(rng.Range(0f, 360f)) * Mathf.Sqrt(rng.Range(1f, 420f))) + Vector3.up * rng.Range(4.5f, 8.5f); leaves[k] = new Spark { At = home, Home = home, Seed = rng.Range(0f, 60f) }; }
            foreach (var o in s.Plan.Def.props) if (o.id == "Lantern") lamps.Add(new Vector3(o.x, 1.62f * o.s, o.z));
        }

        /// <summary>The fireflies are startled and circle wider for a moment.</summary>
        public void Scatter() => scared = 1.2f;

        public void Draw(Prologue s, HeroView girl, VoidView voids, Vector3 hero, Camera cam, float now, float dt)
        {
            if (dt > 0) { var step = (hero - was) / dt; if (step.sqrMagnitude < 900) flow = Vector3.Lerp(flow, step, 1 - Mathf.Exp(-dt * 6)); was = hero; rush = Mathf.Clamp01(new Vector2(flow.x, flow.z).magnitude / 8); } crown.Begin(); var eye = cam.transform.position;
            foreach (var (m, at) in far) Graphics.RenderMesh(new RenderParams(m) { worldBounds = new Bounds(at.GetPosition(), Vector3.one * 260) }, sheet, 0, at); v.Clear(); uv.Clear(); ex.Clear(); col.Clear(); tri.Clear(); var right = cam.transform.right; var up = cam.transform.up;
            if (!s.Armed) girl.Stand(s["brush"] + Vector3.down * .16f, 35); bool open = s.Beat >= Beat.Paths; float flick = .85f + .15f * Mathf.PerlinNoise(now * 5, 1);
            for (int k = 0; k < Prologue.Lanterns; k++)
            {
                var at = s["lantern" + k]; float left = s.Steady ? 1 : Mathf.Clamp01(s.Light[k] / 60f), pulse = flick * left; Put("Lantern", art.ink, at, k * 40, 1.15f, 0, default, s.Light[k] > 0 ? pulse : 0); if (s.Light[k] <= 0) continue; Light(at + Vector3.up * 1.42f, 1.5f * pulse, new Color(1, .74f, .26f, .95f * left)); Light(at + Vector3.up * 1.42f, 4.6f * pulse, new Color(1, .70f, .22f, .30f * left));
            }
            foreach (var at in lamps) { float lit = voids.Lamp(at); if (lit <= 0 || (at - eye).sqrMagnitude > 14000) continue; lit *= flick; Light(at, 1.3f * lit, new Color(1, .74f, .26f, .95f)); Light(at, 4.2f * lit, new Color(1, .70f, .22f, .28f)); }
            for (int k = 0; k < Prologue.Roots; k++) { float cut = s.Cut[k]; if (cut >= 1) gone[k] = Mathf.MoveTowards(gone[k], 1, dt * 1.1f); if (gone[k] >= 1) continue; float breathe = 1 + .02f * Mathf.Sin(now * 1.4f + k); Put("Roots", art.ink, s["root" + k], k * 77, (1.35f - .30f * cut) * breathe, gone[k] > 0 ? .25f + .75f * gone[k] : cut * .22f, Look.Of(Pigment.R)); }

            for (int k = 0; k < grown.Length; k++)      // trees stand across a road that is shut, and melt away when it opens
            {
                var g = s.Gates[k]; bool opens = s.Open(g.When); if (opens || !s.Busy || s.SceneT > Prologue.Turns || g.When == "trail") grown[k] = Mathf.MoveTowards(grown[k], opens ? 0 : 1, dt * .55f); if (grown[k] <= 0) continue; float melt = 1 - grown[k]; var side = Hero.Dir(g.Way + 90); var into = !opens ? Look.Ink : Look.Of(Prologue.Leads(g.When)); var on = Hero.Dir(g.Way);
                for (int n = 0; n < 4; n++) Put("GreatCedar", art.inkTwoSided, g.Pos + side * (-4.7f + 3.1f * n) + on * (1 + n * 7 % 4 * .7f), k * 50 + n * 97, .74f + .1f * (n * 3 % 4), melt, into); for (int n = 0; n < 3; n++) Put("Cedar", art.ink, g.Pos + side * (-3.2f + 3.1f * n) + on * (3.6f + n % 2), n * 130, 1.5f + .2f * n, melt, into); for (int n = 0; n < 6; n++) Put(n % 3 == 0 ? "RockB" : "Fern", n % 3 == 0 ? art.ink : art.inkTwoSided, g.Pos + side * (-4.4f + 1.75f * n) + on * (.2f * (n % 2)), n * 71, 1.3f, melt, into);
            }

            if (open)
            {
                if (!s.Has(Pigment.B) || s.Task == Pigment.B) Drops(s, now);
                foreach (var p in Pigments.Primaries)
                {
                    int r = Prologue.Road(p); if (!s.Has(p)) { if (s.Open(s.Plan.Def.roads[r].when)) Stream(r, s["brush"], p, now); } else if (s.Knows(p)) { float far = s.Along(r + 1, hero, out float off); if (off < 15 && far < s.Length(r + 1) - 6) Stream(r + 1, s.On(r + 1, 0), p, now); }
                }
                if (!s.Has(Pigment.R)) Leafs(s, now, dt); Crown(s, now, dt);
                Fireflies(s, now, dt);
                if (s.Task != Pigment.None && !(s.Busy && s.SceneT < Prologue.Turns)) for (int k = 0; k < 3; k++) if (s.Target(k, out var goal)) Mark(goal, s.Task, k, now);
            }
            crown.Draw(petal); glow.Clear(); if (v.Count == 0) return; glow.SetVertices(v); glow.SetUVs(0, uv); glow.SetUVs(1, ex); glow.SetColors(col); glow.SetTriangles(tri, 0); Graphics.RenderMesh(new RenderParams(art.light) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 900) }, glow, 0, Matrix4x4.identity);

            void Light(Vector3 at, float size, Color c) { int i = v.Count; for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -1 : 1, y = k < 2 ? -1 : 1; v.Add(at + (right * x + up * y) * size); uv.Add(new Vector4(x, y, 0, 0)); ex.Add(default); col.Add(c.linear); } tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2); }

            // what waits to be painted breathes in the colour she holds, and lets sparks go up
            void Mark(Vector3 at, Pigment hue, int k, float t)
            {
                var c = Tone(hue); float beat = .5f + .5f * Mathf.Sin(t * 3.4f + k * 1.3f), high = hue == Pigment.Y ? 1.42f : .7f; at += (cam.transform.position - at).normalized * .8f; Light(at + Vector3.up * high, 1.7f + .6f * beat, new Color(c.r, c.g, c.b, .55f + .4f * beat));
                for (int n = 0; n < 7; n++) { float u = Mathf.Repeat(t * .45f + n / 7f + k * .3f, 1), a = n * 2.4f + t * .6f; Light(at + new Vector3(Mathf.Cos(a) * .7f, high + u * 3.2f, Mathf.Sin(a) * .7f), .5f * (1 - u * .6f), new Color(c.r, c.g, c.b, .95f * Mathf.Sin(u * Mathf.PI))); }
            }
            static Color Tone(Pigment hue) => hue == Pigment.B ? new Color(.18f, .44f, .95f, .75f) : hue == Pigment.Y ? new Color(1, .80f, .28f, .9f) : new Color(.95f, .26f, .18f, .8f);

            // One unbroken stream of lights. It wells up in the pool, or wherever she is to go home from, and runs along the whole road to its end
            void Stream(int road, Vector3 from, Pigment hue, float t)
            {
                float lit = s.Lights / 60f, since = from == s["brush"] ? lit - .6f : 1e6f; if (since <= 0) return;      // they set out faster than she runs, and each one takes two seconds to light up
                var c = Tone(hue); var first = s.On(road, 0); var lead = first - from; lead.y = 0; float before = lead.magnitude, all = before + s.Length(road), gone = t * Speed / Gap, part = gone - Mathf.Floor(gone); int n = (int)(all / Gap), slot = hue == Pigment.B ? 0 : hue == Pigment.Y ? 1 : 2;
                for (int k = 0; k <= n; k++)
                {
                    float far = (k + part) * Gap; if (far > all || far > since * 13) break; var at = far < before ? from + lead * (far / before) : s.On(road, far - before); float gap = (at - hero).sqrMagnitude; if (gap > 8100) continue; float seed = (k - Mathf.Floor(gone)) * 2.399f; bool leafy = hue == Pigment.R && k % 2 == 0;
                    at += new Vector3(Mathf.Sin(t * 1.3f + seed) * .85f, .12f + .95f * Mathf.Clamp01(far / 5) + .34f * Mathf.Sin(t * 2.1f + seed * 3), Mathf.Cos(t * 1.1f + seed * 1.7f) * .85f); float shine = Mathf.SmoothStep(0, 1, (since - far / 13) / 2.2f) * Mathf.Clamp01(far / 2) * Mathf.Clamp01((all - far) / 3) * Mathf.Clamp01((8100 - gap) / 3500) * (.72f + .28f * Mathf.Sin(t * 5 + seed * 4)), size = (.30f + .12f * Mathf.Sin(seed * 9)) * Mathf.Max(1, (at - eye).magnitude / 13);
                    if (leafy && gap < 2500) crown.Add(at, Quaternion.Euler(50 + 40 * Mathf.Sin(t * 2 + seed), t * 90 + seed * 60, 30 * Mathf.Sin(t * 1.7f + seed * 2)), .22f * Mathf.Clamp01(far / 2) * Close(at)); var hot = Color.Lerp(c, Color.white, .25f); hot.a = shine; Light(at, size * Close(at), hot); if (k % 4 == 0) Light(at, size * 3.4f * Close(at), new Color(c.r, c.g, c.b, .30f * shine)); if (gap > 3000) continue;      // the nearer ones draw a tail behind them
                    for (int q = 1; q < 4; q++) { float back = Mathf.Max(0, far - q * .26f); var past = back < before ? from + lead * (back / before) : s.On(road, back - before); float ago = t - q * .26f / Speed; past += new Vector3(Mathf.Sin(ago * 1.3f + seed) * .85f, at.y, Mathf.Cos(ago * 1.1f + seed * 1.7f) * .85f); Light(past, size * (1 - q * .22f) * Close(past), new Color(c.r, c.g, c.b, c.a * shine * (.62f - q * .15f))); }
                }
                if (from != s["brush"]) return; for (int k = 0; k < 12; k++) { float u = Mathf.Repeat(t * .16f + k / 12f + slot * .11f, 1), a = t * 1.1f + k * .5236f * 5 + slot * 2.1f; Light(from + new Vector3(Mathf.Cos(a) * (3.4f - 2.2f * u), .1f + u * 2.6f, Mathf.Sin(a) * (3.4f - 2.2f * u)), .34f, new Color(c.r, c.g, c.b, c.a * Mathf.Sin(u * Mathf.PI) * Mathf.SmoothStep(0, 1, lit / 5))); }
            }

            // nothing may cover the lens
            float Close(Vector3 at) => Mathf.Clamp01(((at - eye).magnitude - .9f) / 2.4f);
            // a place in the dance around her: tight when she stands, wide and trailing when she runs
            Vector3 Around(int k, float seed, float t, float wide) { float a = t * (1.0f + .22f * (k % 4)) * (1 + rush * .5f) + seed, r = (1.45f + k % 8 * .24f) * (1 + .55f * rush) * wide; return hero + flow * .22f + new Vector3(Mathf.Cos(a) * r, .30f + k % 9 * .27f + .22f * Mathf.Sin(a * 1.7f + seed), Mathf.Sin(a) * r); }
            void Follow(ref Spark f, Vector3 goal, float pull, float most, float d) { f.Vel = Vector3.Lerp(f.Vel, Vector3.ClampMagnitude((goal - f.At) * pull, most), 1 - Mathf.Exp(-d * 5)); f.At += f.Vel * d; }

            void Drops(Prologue p, float t)
            {
                var river = p["ripple"]; bool near = (river - hero).magnitude < 13; var c = new Color(.20f, .46f, 1, .85f);
                for (int k = 0; k < 40; k++) { float a = t * (.4f + .05f * (k % 7)) + k * 2.1f, down = Mathf.Repeat(k * 3.7f + t * 1.7f, 34) - 17, u = Mathf.Repeat(t * .35f + k * .618f, 1); Light(new Vector3(river.x + Mathf.Sin(a) * 3.9f, .1f + u * (k % 4 == 0 ? 2.4f : .6f), river.z + down), (.22f + .6f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 2.2f + k * 1.7f)), 4)) * 1.1f, new Color(c.r, c.g, c.b, c.a * Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01((17 - Mathf.Abs(down)) / 4))); }
                if (near) for (int k = 0; k < 26; k++) { var at = Around(k, k * 2.4f, t, 1); Light(at, .24f * Close(at), new Color(c.r, c.g, c.b, .55f + .4f * Mathf.Sin(t * 3 + k * 2))); }
            }

            void Fireflies(Prologue p, float t, float d)
            {
                var fire = p["fire"]; if ((fire - hero).sqrMagnitude > 9000) return; scared = Mathf.Max(0, scared - d); bool taking = p.Scene == "yellow", near = (fire - hero).magnitude < 18;
                for (int k = 0; k < sparks.Length; k++)
                {
                    ref var f = ref sparks[k]; bool joins = taking || near && k % 5 < 3; f.With = Mathf.MoveTowards(f.With, joins ? 1 : 0, d * (joins ? 1.2f : .5f)); var goal = f.Home + new Vector3(Mathf.Sin(t * .7f + f.Seed) * 1.6f, Mathf.Sin(t * 1.1f + f.Seed * 2) * .5f, Mathf.Cos(t * .6f + f.Seed * 3) * 1.6f);
                    if (taking) { float u = Mathf.SmoothStep(0, 1, (p.SceneT - Prologue.Flows - k * 97 % 130) / 120f), a = t * (1.6f + .4f * (k % 3)) + f.Seed, r = .25f + k % 6 * .13f; goal = Vector3.Lerp(p.Source + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a * 1.7f + k) * r, Mathf.Sin(a) * r), Around(k, f.Seed, t, .8f), u); }
                    else if (f.With > 0) goal = Vector3.Lerp(goal, Around(k, f.Seed, t, 1 + scared * 1.1f), Mathf.SmoothStep(0, 1, f.With));
                    Follow(ref f, goal, 2 + 2.5f * f.With, 6 + 7 * f.With, d); float shine = .35f + .65f * Mathf.Pow(.5f + .5f * Mathf.Sin(t * 2.6f + f.Seed * 5), 2); Light(f.At, .29f * Close(f.At), new Color(1, .82f, .30f, shine)); if (k % 9 == 0) Light(f.At, 1.1f * Close(f.At), new Color(1, .76f, .24f, shine * .22f));
                }
            }

            // red leaves fall without end around the maples, lie a while, and rise again where she walks
            void Crown(Prologue p, float t, float d)
            {
                var mid = (p["maple"] + p["grove"]) * .5f; mid.y = 0; if ((mid - hero).sqrMagnitude > 9000) return; bool taking = p.Scene == "red", near = (mid - hero).magnitude < 21;
                for (int k = 0; k < leaves.Length; k++)
                {
                    ref var f = ref leaves[k]; bool joins = taking || near && k % 5 < 3; f.With = Mathf.MoveTowards(f.With, joins ? 1 : 0, d * (joins ? .9f : .45f)); float u = Mathf.Repeat(t * .085f + f.Seed, 1), down = Mathf.Min(1, u / .72f), sway = t * 1.1f + f.Seed * 7, lies = Mathf.Clamp01((u - .70f) * 40);
                    var at = new Vector3(f.Home.x + Mathf.Sin(sway) * 1.3f * (1 - lies) + 2.2f * down, Mathf.Lerp(f.Home.y, .06f, down), f.Home.z + Mathf.Cos(sway * .8f) * 1.1f * (1 - lies)); float size = Mathf.Clamp01(u * 14) * Mathf.Clamp01((1 - u) * 14);
                    if (f.With > 0) { float w = Mathf.SmoothStep(0, 1, f.With); Follow(ref f, Vector3.Lerp(at, Around(k, f.Seed, t, taking ? .75f : 1.15f), w), 2 + 2 * w, 12, d); size = Mathf.Lerp(size, 1, w); lies *= 1 - w; } else { f.At = at; f.Vel = default; }
                    crown.Add(f.At, Quaternion.Slerp(Quaternion.Euler(50 + 40 * Mathf.Sin(sway * 1.9f), t * 80 + f.Seed * 60, 35 * Mathf.Sin(sway * 1.3f)), Quaternion.Euler(4, f.Seed * 60, 0), lies), (.17f + k % 6 * .022f) * size * Close(f.At));
                }
            }

            void Leafs(Prologue p, float t, float d)
            {
                var under = p["maple"] - p.Shade; under.y = 0; var home = p.Shade + under.normalized * 1.7f; bool caught = p.Scene == "red"; if (!caught) fall = Mathf.Repeat(fall + d * .16f, 1); float u = fall, sway = Mathf.Sin(u * 15); var goal = home + new Vector3(sway * 1.1f, Mathf.Lerp(4.8f, .25f, u), Mathf.Cos(u * 11) * .6f); if (caught) goal = p.SceneT < Prologue.Call ? Vector3.Lerp(leafAt, home + new Vector3(sway * .5f, 2.5f, 0), 1 - Mathf.Exp(-d * 1.4f)) : Vector3.Lerp(leafAt, girl.Tip + Vector3.up * .1f, 1 - Mathf.Exp(-d * 2.6f)); if (caught) fall += d * .16f; leafAt = goal; leafTurn = Quaternion.Euler(60 + sway * 35, t * 60, sway * 40);
                if (!caught || p.SceneT < Prologue.Flows + 40) { block.Clear(); Graphics.RenderMesh(new RenderParams(petal) { worldBounds = new Bounds(leafAt, Vector3.one * 2), shadowCastingMode = ShadowCastingMode.On }, leaf, 0, Matrix4x4.TRS(leafAt, leafTurn, Vector3.one * .34f)); Light(leafAt, .8f, new Color(.95f, .22f, .16f, .35f)); }
            }
        }

        void Put(string mesh, Material m, Vector3 at, float yaw, float size, float dissolve, Color into = default, float lamp = -1) { block.Clear(); block.SetFloat("_Dissolve", dissolve); block.SetFloat("_Lamp", lamp); if (dissolve > 0) block.SetColor("_Flash", new Color(into.r, into.g, into.b, 0)); Graphics.RenderMesh(new RenderParams(m) { matProps = block, worldBounds = new Bounds(at + Vector3.up * 8, new Vector3(12, 24, 12)), receiveShadows = true, shadowCastingMode = ShadowCastingMode.On }, art.Prop(mesh), 0, Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one * size)); }

        /// <summary>Many leaves in one mesh, placed again on every frame.</summary>
        sealed class Leaves
        {
            readonly Mesh mesh = new() { name = "Leaves" }; readonly Vector3[] shape, at, normal; readonly int most; int n;
            public Leaves(Mesh one, int max)
            {
                most = max; shape = one.vertices; int size = shape.Length; at = new Vector3[max * size]; normal = new Vector3[max * size]; var tri = one.triangles; var all = new int[max * tri.Length]; var col = new Color[max * size]; var hues = new[] { new Color(.80f, .16f, .15f, .4f), new Color(.88f, .25f, .13f, .4f), new Color(.67f, .10f, .12f, .4f), new Color(.92f, .36f, .15f, .4f) };
                for (int k = 0; k < max; k++) { for (int i = 0; i < tri.Length; i++) all[k * tri.Length + i] = tri[i] + k * size; for (int i = 0; i < size; i++) col[k * size + i] = hues[k % 4]; } mesh.MarkDynamic(); mesh.SetVertices(at); mesh.SetNormals(normal); mesh.SetColors(col); mesh.SetTriangles(all, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 900);
            }
            public void Begin() => n = 0;
            public void Add(Vector3 p, Quaternion turn, float size) { if (n >= most || size <= .001f) return; int o = n++ * shape.Length; var up = turn * Vector3.up; for (int i = 0; i < shape.Length; i++) { at[o + i] = p + turn * (shape[i] * size); normal[o + i] = up; } }
            public void Draw(Material m) { if (n == 0) return; System.Array.Clear(at, n * shape.Length, (most - n) * shape.Length); mesh.SetVertices(at); mesh.SetNormals(normal); Graphics.RenderMesh(new RenderParams(m) { worldBounds = mesh.bounds, shadowCastingMode = ShadowCastingMode.On }, mesh, 0, Matrix4x4.identity); }
        }

        /// <summary>A maple leaf with five points.</summary>
        static Mesh Leaf()
        {
            var p = new List<Vector3> { Vector3.zero }; var t = new List<int>(); for (int k = 0; k < 11; k++) { float a = (k - 5) * 28 * Mathf.Deg2Rad, r = k % 2 == 1 ? k == 5 ? 1 : k is 3 or 7 ? .92f : .62f : .36f; p.Add(new Vector3(Mathf.Sin(a) * r, .06f * r, Mathf.Cos(a) * r)); if (k > 0) { t.Add(0); t.Add(k); t.Add(k + 1); } } int i = p.Count; p.Add(new Vector3(-.03f, 0, 0)); p.Add(new Vector3(.03f, 0, 0)); p.Add(new Vector3(.02f, .05f, -.6f)); t.AddRange(new[] { i, i + 1, i + 2 });
            var m = new Mesh { name = "Leaf" }; m.SetVertices(p); m.SetTriangles(t, 0); m.SetColors(p.ConvertAll(_ => new Color(.80f, .16f, .15f, .5f))); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static Mesh Sheet() { var m = new Mesh { name = "Sheet", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }
    }
}
