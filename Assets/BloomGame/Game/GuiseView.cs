using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>The shapes guardians take as paint (Core/Guises.cs): a moon over the field, a brush of living ink that writes on it, and the waves of a flood.</summary>
    public sealed class GuiseView
    {
        const float High = 6.9f, Large = 3.3f; readonly ArtCatalog art; readonly Material sheet, bright, glow; readonly GooView goo; readonly FxView fx; readonly Mesh moon = Moon(), lump = Shapes.Lump(), wave = Wave(false), foam = Wave(true), halo = Shapes.Halo(); readonly MaterialPropertyBlock moonBlock = new(), moonGoo = new(), penBlock = new(), penGoo = new(), foamBlock = new(); readonly List<MaterialPropertyBlock> waves = new();
        float up, fall, shown, hurt, owed, inked; Vector3 at, was, drag; Boss last; Rng rng = new(83);

        public GuiseView(ArtCatalog a, GooView g, FxView f) { art = a; goo = g; fx = f; sheet = new Material(a.ink); sheet.SetFloat("_Cull", 0); bright = new Material(a.ink); bright.SetFloat("_Keep", 2); glow = new Material(a.light); glow.SetFloat("_Kind", 4); foamBlock.SetVector("_Flash", new Vector4(1, 1, 1, .5f)); }
        /// <summary>The player has worn the shape out a little more.</summary>
        public void Hurt() => hurt = 1;
        public Vector3 Middle(Boss b) => b switch { Wolf => new Vector3(at.x, up, at.z), General g => g.Tip, _ => b.Pos + Vector3.up };

        public void Draw(Boss b, Battle battle, Camera cam, float time, float dt)
        {
            if (b != last) { last = b; up = shown = fall = hurt = inked = 0; if (b != null) at = was = b.Pos; } hurt = Mathf.MoveTowards(hurt, 0, dt * 2.5f); if (b == null) return;
            if (b.Melt is > 0 and < 1 && !b.Dead && (owed += dt * 90) > 1) { int n = (int)owed; owed -= n; for (int k = 0; k < n && k < 8; k++) { var from = b.Pos + new Vector3(rng.Range(-1.6f, 1.6f), rng.Range(.4f, 3.2f), rng.Range(-1.6f, 1.6f)); fx.Splash(from, (Middle(b) + Vector3.up - from).normalized, rng.Value < .6f ? Pigment.K : b.Tint, 1, 1.1f); } }
            if (b is Wolf w) Rise(w, cam, time, dt); else if (b is General g) Pen(g, time, dt); if (b is Serpent s && s.Guise != "" && (owed += dt * 24) > 1) { owed = 0; fx.Splash(s.Pos + Vector3.up * .1f, Vector3.up * .3f, Pigment.B, 3, .6f); } Roll(battle, time);
        }

        void Rise(Wolf w, Camera cam, float time, float dt)
        {
            if (w.Doing == "moon" && w.T < Wolf.Gulp)      // it still hangs in the sky, clean and small, and goes down its throat
            {
                float come = Mathf.SmoothStep(0, 1, w.T / 30f), gone = Mathf.InverseLerp(Wolf.Gulp, Wolf.Gulp - 7, w.T), wide = 1.9f * come * Mathf.Lerp(.25f, 1, gone); var sky = new Vector3(w.Sky.x, 11.2f, w.Sky.z) + Hero.Dir(w.Yaw) * 2.2f; moonBlock.SetVector("_Flash", new Vector4(1, .93f, .70f, .55f)); moonBlock.SetFloat("_Dissolve", 1 - come); moonBlock.SetColor("_Wash", new Color(1, .90f, .62f, .5f));
                Graphics.RenderMesh(new RenderParams(glow), halo, 0, Matrix4x4.TRS(sky + cam.transform.forward * wide, cam.transform.rotation, Vector3.one * (wide * 7))); Graphics.RenderMesh(new RenderParams(bright) { matProps = moonBlock, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, moon, 0, Matrix4x4.TRS(sky, Quaternion.Euler(0, time * 5, 9), Vector3.one * wide)); return;
            }
            bool on = w.Guise != "" && w.Melt > .45f; if (!on && up <= 0) { shown = 0; return; } int left = w.Move is { guise: true } ? w.Move.W + w.Move.A - w.T : 0;
            if (on) { at = Vector3.Lerp(at, w.Pos, shown <= 0 ? 1 : 1 - Mathf.Exp(-dt * 5)); fall = 0; shown = Mathf.MoveTowards(shown, 1, dt * 1.6f); up = left < 60 ? Mathf.Lerp(High, Large * .3f, Mathf.Pow(1 - left / 60f, 2.2f)) : Mathf.Lerp(up <= 0 ? 2.5f : up, High + Mathf.Sin(time * .9f) * .35f, 1 - Mathf.Exp(-dt * 2.4f)); }
            else { at = Vector3.Lerp(at, w.Pos, 1 - Mathf.Exp(-dt * 12)); fall += dt * 60; up -= fall * dt; shown = Mathf.MoveTowards(shown, 0, dt * (up < 1.5f ? 4 : 0)); if (up <= .3f && shown <= 0) { up = 0; return; } up = Mathf.Max(up, .3f); }
            var c = Color.Lerp(new Color(1, .86f, .50f), Color.white, hurt); moonBlock.SetVector("_Flash", new Vector4(c.r, c.g, c.b, .30f + .05f * Mathf.Sin(time * 2.3f) + .5f * hurt)); moonBlock.SetFloat("_Dissolve", 1 - Mathf.SmoothStep(0, 1, shown)); moonBlock.SetColor("_Wash", new Color(1, .80f, .42f, .45f));
            var m = Matrix4x4.TRS(new Vector3(at.x, up, at.z), Quaternion.Euler(12 * Mathf.Sin(time * .4f), w.Yaw + time * 5, 9), Vector3.one * (Large * (1 + .05f * hurt))); Graphics.RenderMesh(new RenderParams(glow), halo, 0, Matrix4x4.TRS(new Vector3(at.x, up, at.z) + cam.transform.forward * Large, cam.transform.rotation, Vector3.one * (Large * (6.4f + .3f * Mathf.Sin(time * 1.3f) + 2 * hurt) * shown))); Graphics.RenderMesh(new RenderParams(bright) { matProps = moonBlock, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, moon, 0, m);
            float foul = shown * Mathf.Clamp(w.Foul * .5f, .16f, .34f) * (1 - .5f * w.Strain); var s = goo.Of(moon, 14); goo.Coat(s, m, foul, 3.3f, .10f, new Color(1, 1, 1, hurt), moonGoo); for (int k = 0; k < s.At.Length; k++) goo.Sprout(s, k, m, foul, 3.3f, 1.7f, .12f, .7f, Vector3.zero, k % 3 == 0);
        }

        /// <summary>He is the brush: a lump of ink with hairs that trail behind it.</summary>
        void Pen(General g, float time, float dt)
        {
            if (g.Guise == "" || g.Melt < .4f) { was = g.Pos + Vector3.up * 1.4f; drag = Vector3.zero; inked = 0; return; } if (dt > 0) drag = Vector3.Lerp(drag, Vector3.ClampMagnitude((g.Tip - was) / dt, 34), 1 - Mathf.Exp(-dt * 14)); was = g.Tip; inked = Mathf.MoveTowards(inked, 1, dt * 3);
            float fast = Mathf.Clamp01(drag.magnitude / 26); var way = drag.sqrMagnitude > .5f ? Quaternion.LookRotation(drag) : Quaternion.Euler(0, time * 80, 0); var m = Matrix4x4.TRS(g.Tip + Vector3.up * .5f, way, new Vector3(1 - .25f * fast, 1 - .25f * fast, 1 + 1.1f * fast) * (1.15f * inked * (1 + .06f * Mathf.Sin(time * 9))));
            penBlock.SetColor("_Wash", new Color(.02f, .015f, .03f, 1)); penBlock.SetVector("_Flash", new Vector4(1, .3f, .2f, .8f * hurt)); penBlock.SetFloat("_Dissolve", 0); Graphics.RenderMesh(new RenderParams(art.ink) { matProps = penBlock, shadowCastingMode = ShadowCastingMode.On }, lump, 0, m);
            var s = goo.Of(lump, 16); goo.Coat(s, m, 1, 5.1f, .12f, new Color(1, 1, 1, hurt), penGoo); for (int k = 0; k < s.At.Length; k++) goo.Sprout(s, k, m, 1, 5.1f, 1.5f, .11f, 1, drag, k % 4 == 1);
        }

        void Roll(Battle b, float time)
        {
            int n = 0; if (b.Boss is Warden sea) foreach (var t in sea.Things) if (t is { Is: Kind.Surge, Gone: false })      // one that was struck and rolls back
            {
                if (waves.Count <= n) waves.Add(new MaterialPropertyBlock()); var p = waves[n++]; var tone = Look.Of(t.Tone); var c = tone.linear; tone.a = .9f; p.SetVector("_Wash", Look.Wash(tone)); p.SetVector("_Flash", new Vector4(c.r, c.g, c.b, .6f)); p.SetFloat("_Dissolve", 0); var m = Matrix4x4.TRS(new Vector3(t.At.x, 0, t.At.z), Quaternion.Euler(0, t.Yaw, 0), new Vector3(t.Size, 1.25f, 1.2f));
                Graphics.RenderMesh(new RenderParams(sheet) { matProps = p, shadowCastingMode = ShadowCastingMode.On, receiveShadows = false }, wave, 0, m); foamBlock.SetFloat("_Dissolve", 0); Graphics.RenderMesh(new RenderParams(sheet) { matProps = foamBlock, receiveShadows = false }, foam, 0, m);
            }
            foreach (var h in b.Hazards)
            {
                if (h.Shape != Zone.Wave) continue; if (waves.Count <= n) waves.Add(new MaterialPropertyBlock()); var p = waves[n++]; float rise = h.Live ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(h.Windup - 46, h.Windup, h.T)), sink = h.Live ? Mathf.Clamp01((1 - h.Strike) * 7) : 1; if (rise <= 0) continue; var tone = h.Tint == Pigment.None ? Look.Ink : Look.Of(h.Tint); var c = tone.linear; tone.a = .9f;
                p.SetVector("_Wash", Look.Wash(tone)); p.SetVector("_Flash", new Vector4(c.r, c.g, c.b, .42f)); p.SetFloat("_Dissolve", 1 - sink); var f = Hero.Dir(h.Yaw); var o = h.Pos + f * (h.Size * h.Strike - .4f); o.y = 0;
                var where = Matrix4x4.TRS(o, Quaternion.Euler(0, h.Yaw, 0), new Vector3(h.Width, (rise * .92f + .08f * Mathf.Sin(time * 5 + n)) * Mathf.Lerp(.25f, 1, sink), 1)); Graphics.RenderMesh(new RenderParams(sheet) { matProps = p, shadowCastingMode = ShadowCastingMode.On, receiveShadows = false }, wave, 0, where); foamBlock.SetFloat("_Dissolve", 1 - sink); Graphics.RenderMesh(new RenderParams(sheet) { matProps = foamBlock, receiveShadows = false }, foam, 0, where);
            }
        }

        // ------------------------------------------------------------ models
        static Mesh Moon()
        {
            var g = new Rng(12); var pits = new (Vector3 at, float wide)[26]; for (int k = 0; k < pits.Length; k++) pits[k] = (new Vector3(g.Range(-1f, 1f), g.Range(-1f, 1f), g.Range(-1f, 1f)).normalized, k < 5 ? g.Range(.30f, .46f) : g.Range(.08f, .22f));
            return Shapes.Ball(40, d => { float r = 1 + .02f * Mathf.PerlinNoise(d.x * 3 + 9, d.y * 3 + d.z * 2 + 9), dark = .10f * Mathf.PerlinNoise(d.x * 2 + 5, d.z * 2 + d.y + 5); foreach (var (at, wide) in pits) { float m = (d - at).magnitude / wide; if (m < 1) { r -= .10f * wide * (1 - m * m) * 2; dark += .34f * Mathf.SmoothStep(1, 0, m); } else if (m < 1.25f) { r += .05f * wide * (1.25f - m) * 4; dark -= .06f; } } float l = Mathf.Clamp(.92f - dark, .3f, 1); return (r, new Color(l, l * .97f, l * .88f)); }, "Moon");
        }

        /// <summary>A breaking wave, one half wide unit to each side: a long back, a crest that leans over, a hollow front. It points forward. Foam: only the white water on it, hanging down in tongues.</summary>
        static Mesh Wave(bool foam)
        {
            const int Columns = 120; var line = new[] { new Vector2(-3.4f, 0), new Vector2(-2.2f, .45f), new Vector2(-1.2f, 1.15f), new Vector2(-.45f, 1.85f), new Vector2(.15f, 2.2f), new Vector2(.75f, 2.15f), new Vector2(1.05f, 1.78f), new Vector2(.72f, 1.72f), new Vector2(.36f, 1.25f), new Vector2(.25f, .6f), new Vector2(.5f, 0) };
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); int R = foam ? 9 : line.Length; Vector2 On(float k) { k = Mathf.Clamp(k, 0, line.Length - 1.001f); int n = (int)k; return Vector2.Lerp(line[n], line[n + 1], k - n); }
            for (int x = 0; x <= Columns; x++)
            {
                float u = x / (float)Columns * 2 - 1, high = (.76f + .5f * Mathf.PerlinNoise(x * .16f, 2) + .05f * (x % 2)) * Mathf.Clamp01((1 - Mathf.Abs(u)) * 7), lean = (Mathf.PerlinNoise(x * .12f, 9) - .5f) * 1.6f, streak = Mathf.PerlinNoise(x * .73f, 5), up = 3.6f - 1.9f * Mathf.PerlinNoise(x * .45f, 21), down = 6.3f + 3.4f * Mathf.Pow(Mathf.PerlinNoise(x * .52f, 33), 1.5f);
                for (int y = 0; y < R; y++) { float k = foam ? Mathf.Lerp(up, down, y / (R - 1f)) : y; var p = On(k); if (foam) p += new Vector2(k > 5.5f ? .10f : -.04f, k < 5.5f ? .07f : 0); float h = p.y / 2.2f; v.Add(new Vector3(u, p.y * high, p.x * Mathf.Lerp(1, .8f + .4f * high, h) + lean * (.4f + .6f * h))); float l = foam ? 1 : .34f + .42f * streak * streak + .20f * h; c.Add(new Color(l, l, l)); if (x == Columns || y == R - 1) continue; int i = x * R + y; t.Add(i); t.Add(i + 1); t.Add(i + R); t.Add(i + 1); t.Add(i + R + 1); t.Add(i + R); }
            }
            var m = new Mesh { name = "Wave" }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
    }
}
