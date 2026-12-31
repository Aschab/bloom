using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>Brush strokes in the air, and the same strokes drying on the ground. A second picture holds the blight: where foes took the colour out of the land, until a stroke of hers wipes it away.</summary>
    public sealed class StrokeView
    {
        sealed class Stroke
        {
            public readonly Mesh Mesh = new() { name = "Stroke" }; public readonly MaterialPropertyBlock Block = new(); public readonly List<Vector3> Spine = new();
            public float Born, Dur, Fade, Painted, Paint; public Pigment Pigment; public bool Live, Foul;
        }

        const int Size = 4096, Coarse = 1024; const float Wet = 9, Ashen = 150;      // seconds until ooze has dried, and until land that nobody paints comes back by itself
        readonly Stroke[] pool = new Stroke[40]; readonly Material mat; readonly RenderTexture paint, blight; readonly CommandBuffer cmd = new() { name = "Bloom paint" }; readonly FloraView flora;
        readonly List<Vector3> v = new(); readonly List<Vector2> uv = new(), data = new(); readonly List<Color> col = new(); readonly List<int> tri = new();
        sealed class Blots
        {
            readonly List<Vector3> v = new(); readonly List<Vector2> u = new(), d = new(); readonly List<Color> c = new(); readonly List<int> t = new(); readonly Mesh mesh = new() { name = "Blots" }; public bool Any => v.Count > 0;
            public void Add(Vector3 at, Color color, float size, Vector2 seed)
            {
                int i = v.Count; for (int k = 0; k < 4; k++) { var q = new Vector2(k is 0 or 3 ? -1 : 1, k < 2 ? -1 : 1); v.Add(new Vector3(at.x + q.x * size, 0, at.z + q.y * size)); u.Add(q); d.Add(seed); c.Add(color); } t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
            }
            public Mesh Take() { mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetUVs(1, d); mesh.SetColors(c); mesh.SetTriangles(t, 0); v.Clear(); u.Clear(); d.Clear(); c.Clear(); t.Clear(); return mesh; }
        }
        readonly Blots blots = new(), foul = new(), clean = new(); float fouled, wet, ash, last, heal = -1; Vector3 healAt; Color healTint;      // fouled: how much longer there can be any blight
        Rng rng = new(99); Stroke cur; bool clear = true;
        public Texture Painting => paint;

        public StrokeView(ArtCatalog art, FloraView f)
        {
            mat = art.stroke; flora = f; for (int k = 0; k < pool.Length; k++) { pool[k] = new Stroke(); pool[k].Mesh.MarkDynamic(); }
            paint = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Ground painting", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; paint.Create();
            Shader.SetGlobalTexture("_BloomPaint", paint); blight = new RenderTexture(Coarse, Coarse, 0, RenderTextureFormat.RG16, RenderTextureReadWrite.Linear) { name = "Blight", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; blight.Create(); Shader.SetGlobalTexture("_BloomBlight", blight);
        }

        public void Dispose() { paint.Release(); blight.Release(); cmd.Release(); }
        public void Clear() { clear = true; flora.Clear(); }
        /// <summary>Stretches the picture over the whole map.</summary>
        public void Cover(ChapterDef d) => Shader.SetGlobalVector("_BloomPaintArea", new Vector4(Mathf.Max(d.halfX, d.halfZ) + 10, 1f / Size, 0, 0));

        // ------------------------------------------------------------ shapes
        Stroke Open(Pigment p, float born, float dur, float fade, float paintAmount)
        {
            Stroke s = null; foreach (var x in pool) if (!x.Live) { s = x; break; } else if (s == null || x.Born < s.Born) s = x;
            s.Live = true; s.Foul = false; s.Pigment = p; s.Born = born; s.Dur = dur; s.Fade = fade; s.Painted = 0; s.Paint = paintAmount; s.Spine.Clear(); v.Clear(); uv.Clear(); data.Clear(); col.Clear(); tri.Clear(); return cur = s;
        }

        void Close()
        {
            var m = cur.Mesh; m.Clear(); m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, data); m.SetColors(col); m.SetTriangles(tri, 0); m.RecalculateBounds(); var b = m.bounds; b.Expand(2); m.bounds = b;
        }

        delegate (Vector3 at, Vector3 side) Path(float u);

        void Ribbon(int n, float len, Path path, float alpha = 1, bool spine = true)
        {
            int i0 = v.Count; float seed = rng.Range(0f, 50f);
            for (int k = 0; k <= n; k++)
            {
                float u = (float)k / n; var (at, side) = path(u);
                v.Add(at - side); v.Add(at + side); uv.Add(new Vector2(u, 0)); uv.Add(new Vector2(u, 1)); data.Add(new Vector2(len, seed)); data.Add(new Vector2(len, seed)); col.Add(new Color(1, 1, 1, alpha)); col.Add(new Color(1, 1, 1, alpha));
                if (spine && k % 2 == 1) cur.Spine.Add(new Vector3(at.x, u, at.z));
                if (k < n) { int i = i0 + k * 2; tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i + 3); }
            }
        }

        static float Swell(float u) => .30f + .70f * Mathf.Sin(Mathf.Pow(Mathf.Clamp01(u), .8f) * Mathf.PI * .86f + .12f);
        static Vector3 Around(Vector3 c, float yaw, float r, float y) => c + Hero.Dir(yaw) * r + Vector3.up * y;

        void Arc(Vector3 c, float yaw, float reach, float angle, float sweep, float wide, float y0, float y1, float lift)
        {
            Ribbon(Mathf.CeilToInt(angle / 7), reach * .75f * angle * Mathf.Deg2Rad, u =>
            {
                float a = yaw + sweep * (angle * .5f - angle * u), w = reach * wide * Swell(u), mid = reach - w * 1.02f - .1f; var d = Hero.Dir(a);
                return (Around(c, a, mid, Mathf.Lerp(y0, y1, u) + Mathf.Sin(u * Mathf.PI) * .25f), d * w + Vector3.up * (w * lift));
            });
        }

        void Ray(Vector3 c, float yaw, float from, float to, float w, float wiggle, float y)
        {
            float ph = rng.Range(0f, 6f);
            Ribbon(12, to - from, u => { float r = Mathf.Lerp(from, to, u), a = yaw + Mathf.Sin(u * 5 + ph) * wiggle; return (Around(c, a, r, y + Mathf.Sin(u * Mathf.PI) * .35f), Hero.Dir(a + 90) * (w * (1 - u * .75f)) + Vector3.up * .05f); });
        }

        void Spiral(Vector3 c, float yaw, float from, float to, float turn, float w, float y0, float y1)
        {
            Ribbon(26, Mathf.Abs(turn) * Mathf.Deg2Rad * (from + to) * .5f, u => { float r = Mathf.Lerp(from, to, u), a = yaw + turn * u; return (Around(c, a, r, Mathf.Lerp(y0, y1, u)), Hero.Dir(a) * (w * Swell(u)) + Vector3.up * (w * .25f)); });
        }

        void Wave(Vector3 c, float yaw, float len, float w, float amp, float phase, float y, float roll)
        {
            var f = Hero.Dir(yaw); var s = Hero.Dir(yaw + 90);
            Ribbon(26, len, u =>
            {
                float q = u * len * .55f + phase, r = Mathf.Sin(q * 1.2f) * roll; var side = Quaternion.AngleAxis(r, f) * s;
                return (c + f * (u * (len + 1) - .8f) + s * (Mathf.Sin(q) * amp) + Vector3.up * (y + Mathf.Abs(Mathf.Sin(q * .9f)) * amp * .9f), side * (w * Swell(u)));
            });
        }

        /// <summary>A zigzag of lightning.</summary>
        void Bolt(Vector3 c, float yaw, float from, float to, float w, float jag, float y)
        {
            float flip = rng.Value < .5f ? 1 : -1; var f = Hero.Dir(yaw); var s = Hero.Dir(yaw + 90);
            Ribbon(11, to - from, u => { int k = Mathf.RoundToInt(u * 11); float off = k is 0 or 11 ? 0 : (k % 2 == 0 ? 1 : -1) * flip * jag; return (c + f * Mathf.Lerp(from, to, u) + s * off + Vector3.up * (y + (k % 3) * .16f), (s + Vector3.up * .5f) * (w * (1.05f - u * .75f))); });
        }

        /// <summary>A petal or a flame: pointed at both ends, turning and rising outwards.</summary>
        void Petal(Vector3 c, float yaw, float from, float to, float w, float turn, float rise, float y)
        {
            Ribbon(12, to - from, u => { float a = yaw + turn * u; return (Around(c, a, Mathf.Lerp(from, to, u), y + rise * u * u), Hero.Dir(a + 90) * (w * Mathf.Sin(Mathf.Clamp01(u * .97f + .015f) * Mathf.PI)) + Vector3.up * (w * .2f)); });
        }

        /// <summary>A crest that leaps forward and lands.</summary>
        void Arch(Vector3 c, float yaw, float from, float to, float w, float high, float y)
        {
            var f = Hero.Dir(yaw); var s = Hero.Dir(yaw + 90); Ribbon(18, (to - from) * 1.4f, u => (c + f * Mathf.Lerp(from, to, u) + Vector3.up * (y + high * Mathf.Sin(u * Mathf.PI)), s * (w * Swell(u))));
        }

        /// <summary>A ring that stands upright, painted from its foot around to its foot.</summary>
        void Hoop(Vector3 c, float yaw, float r, float w, float y)
        {
            var s = Hero.Dir(yaw + 90); Ribbon(48, r * 6.28f, u => { float a = u * 6.1f - Mathf.PI * .5f + .1f; var d = s * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); return (c + Vector3.up * (y + r) + d * r, d * (w * Swell(u))); });
        }

        /// <summary>A stroke that comes down from the sky. Jag: how far it breaks to the side on the way.</summary>
        void Fall(Vector3 c, float yaw, float high, float w, float jag)
        {
            var s = Hero.Dir(yaw + 90); float flip = rng.Value < .5f ? 1 : -1, lean = rng.Range(-.9f, .9f); Ribbon(jag > 0 ? 9 : 14, high, u => { int k = Mathf.RoundToInt(u * 9); return (c + Vector3.up * (high * (1 - u) + .05f) + s * (lean * (1 - u) + (jag > 0 && k is not 0 and not 9 ? (k % 2 == 0 ? jag : -jag) * flip : 0)), s * (w * (jag > 0 ? 1.1f - u * .6f : Swell(u)))); });
        }

        /// <summary>Draws one brush shape of a strike, as often as it asks for.</summary>
        void Draw(DrawDef s, Vector3 c, float yaw, float reach, float sweep)
        {
            c += Hero.Dir(yaw) * (s.ahead * reach); yaw += s.turn; float y2 = s.y2 < 0 ? s.y : s.y2, from = s.from * reach, to = s.r * reach; bool round = s.shape is "arc" or "spiral" || s.angle >= 360;
            for (int k = 0; k < s.n; k++)
            {
                float a = yaw + (round ? 360f * k / s.n : s.n > 1 ? s.angle * (k / (s.n - 1f) - .5f) : 0), near = round && s.n > 6 ? rng.Range(.86f, 1.02f) : 1;
                switch (s.shape)
                {
                    case "arc": Arc(c, a, to, s.angle, sweep * s.dir, s.w, s.y, y2, s.lift); break;
                    case "spiral": Spiral(c, a, from, to, s.angle * s.dir, s.w, s.y, y2); break;
                    case "ray": Ray(c, a, from < 0 ? from : Mathf.Max(from, .5f), to * near, s.w, s.bend, s.y); break;
                    case "wave": Wave(c, a, to, s.w, s.bend, k * 3.3f, s.y, s.lift * 90); break;
                    case "bolt": Bolt(c, a, from < 0 ? from : Mathf.Max(from, .4f), to * near, s.w, s.bend, s.y); break;
                    case "petal": Petal(c, a, from, to * near, s.w * reach, s.bend, s.lift * reach, s.y); break;
                    case "arch": Arch(c, a, from, to, s.w, s.lift * reach, s.y); break;
                    case "hoop": Hoop(c, yaw, to, s.w * reach, s.y); break;
                    case "fall": Fall(s.n > 1 ? c + Hero.Dir(rng.Range(0f, 360f)) * (to * Mathf.Sqrt(rng.Value)) : c, yaw, s.y, s.w, s.bend); break;
                }
            }
        }

        /// <summary>Builds the visible stroke for a strike. Its reach matches the real hit area.</summary>
        public void Strike(in SimEvent e, float now)
        {
            var d = e.Strike; float reach = e.Size, yaw = e.Yaw, act = d.A / 60f; var c = e.Pos; var p = e.Pigment; bool dry = p == Pigment.None, k = p == Pigment.K, w = p == Pigment.W; float fade = w ? .75f : k ? .55f : dry ? .22f : .42f;
            for (int n = 0; n < e.Pulses; n++)
            {
                float dur = act / e.Pulses, born = now + dur * n, sw = n % 2 == 0 ? d.sweep : -d.sweep;
                Open(dry ? Pigment.K : p, born, dur * (w ? .7f : 1), fade, dry ? 0 : k ? .75f : 1);
                foreach (var x in d.draw) Draw(x, c, yaw, reach, sw);
                Close(); Plant(p, w ? 34 : k || dry ? 0 : d.Shape == Shape.Disc ? 16 : 11, born, dur);
            }
        }

        void Plant(Pigment p, int n, float born, float dur)
        {
            if (cur.Spine.Count == 0) return;
            for (int k = 0; k < n; k++) { var q = cur.Spine[rng.Range(0, cur.Spine.Count)]; flora.Grow(p, q, born + q.y * dur + rng.Range(0f, .12f), ref rng); }
        }

        public void Burst(in SimEvent e, float now)
        {
            Open(e.Pigment, now, .16f, .35f, .9f); float yaw = rng.Range(0f, 360f);
            if (e.Dir != Vector3.zero) Wave(e.Pos, Hero.YawOf(e.Dir), e.Size, 1.4f, .4f, 0, .5f, 30);
            else { Arc(e.Pos, yaw, e.Size, 350, 1, .18f, .3f, .5f, .3f); for (int q = 0; q < 6; q++) Ray(e.Pos, yaw + q * 60, .3f, e.Size, .4f, 6, .2f); }
            Close(); Plant(e.Pigment, 7, now, .16f);
        }

        /// <summary>The ooze a boss leaves where its attack lands: the whole place loses its colour. Count is the zone shape. Power: how corrupted it still is.</summary>
        public void Slash(in SimEvent e, float now, float power)
        {
            if ((Zone)e.Count == Zone.Wave) return; float yaw = Hero.YawOf(e.Dir), wide = Mathf.Lerp(.55f, 1, power), size = e.Size; var at = e.Pos; void Spot(float turn, float far, float r) => Foul(at + Hero.Dir(yaw + turn) * far, r * wide, 1, .5f * power);
            switch ((Zone)e.Count) { case Zone.Lane: for (float d = 1; d < size; d += 2.4f) Spot(0, d, 3.4f); break; case Zone.Fan: Spot(0, size * .3f, size * .45f); for (int k = -2; k < 3; k++) Spot(k * 30, size * .68f, size * .42f); break; case Zone.Ring: for (int k = 0; k < 12; k++) Spot(k * 30, size, 2.6f); break; default: Foul(at, size * 1.35f * wide, 1, .8f * power); break; }
            Open(Pigment.K, now, .22f, .6f, .8f); cur.Foul = true;
            switch ((Zone)e.Count)
            {
                case Zone.Lane: Wave(e.Pos, yaw, e.Size, 2.1f, .5f, 0, .6f, 30); Wave(e.Pos, yaw, e.Size, .7f, 1.7f, 2, 1.1f, 60); break;
                case Zone.Fan: Arc(e.Pos, yaw, e.Size, 160, 1, .2f, .5f, .9f, .3f); Arc(e.Pos, yaw, e.Size * .7f, 140, 1, .08f, .9f, .6f, .2f); break;
                case Zone.Ring: Arc(e.Pos, yaw, e.Size, 355, 1, .10f, .3f, .4f, .3f); break;
                default: Arc(e.Pos, yaw, e.Size, 352, 1, .15f, .2f, .5f, .4f); for (int q = 0; q < 8; q++) Ray(e.Pos, yaw + q * 45 + rng.Range(-8f, 8f), .6f, e.Size * rng.Range(.8f, 1.05f), .55f, 6, .2f); break;
            }
            Close();
        }

        /// <summary>What a last stroke paints when it lands: the shapes of its way, as large as the guardian, one after the other.</summary>
        public void Last(FinaleDef way, Vector3 at, float yaw, float size, Pigment p, float now)
        {
            float t = now; foreach (var d in way.draw) { Open(p, t, .34f, 1.5f, 1); Draw(d, at, yaw, size, 1); Close(); Plant(p, 50, t, .34f); t += .13f; }
            Blot(at, Look.Of(p), size * 1.5f, .9f); Heal(at, Look.Of(p)); for (int k = 0; k < 16; k++) Blot(at + Hero.Dir(rng.Range(0f, 360f)) * (size * rng.Range(.9f, 2.4f)), Look.Of(p), rng.Range(1f, 3.4f));
        }

        /// <summary>The wake behind the brush while surfing.</summary>
        public void Wake(Vector3 a, Vector3 b, Pigment p, float now, float width = 1.15f)
        {
            if (p == Pigment.None) p = Pigment.K; var f = b - a; f.y = 0; float len = f.magnitude; if (len < .05f) return; f /= len; var s = new Vector3(f.z, 0, -f.x);
            Open(p, now, .05f, .55f, .9f); Ribbon(4, len + 1.2f, u => (a + f * (u * (len + 1.2f) - .6f) + Vector3.up * .12f, s * width)); Close();
            if (rng.Value < .55f) flora.Grow(p, a + s * (rng.Value < .5f ? width : -width), now + .1f, ref rng);
        }

        /// <summary>A stream of colour that joins two banks.</summary>
        public void Current(Vector3 a, Vector3 b, float now)
        {
            var d = b - a; d.y = 0; float yaw = Hero.YawOf(d), len = d.magnitude; for (int n = 0; n < 4; n++) { Open(Pigment.B, now + n * .12f, .7f, 3.2f, 1); Wave(a + Hero.Dir(yaw + 90) * ((n - 1.5f) * .9f), yaw, len, .95f, .35f, n * 1.7f, .10f + n * .04f, 14); Close(); }
        }

        /// <summary>Colour on the ground. It drives out the blight beneath it.</summary>
        public void Blot(Vector3 at, Color c, float size, float alpha = .85f) { c = c.linear; c.a = alpha; blots.Add(at, c, size, Seed()); Cleanse(at, size * .8f); }
        Vector2 Seed() => new(rng.Range(0f, 90f), rng.Range(0f, 90f));

        /// <summary>Takes the colour out of the land (ash) and leaves ooze on it (ooze), both from 0 to 1. Size: the outer radius, a ragged edge included.</summary>
        public void Foul(Vector3 at, float size, float ash, float ooze) { if (heal >= 0) return; foul.Add(at, new Color(ash, ooze, 0, 1), size, Seed()); fouled = Ashen; }
        /// <summary>Gives a place its colour back.</summary>
        public void Cleanse(Vector3 at, float size) { if (fouled > 0) clean.Add(at, Color.white, size, Seed()); }
        /// <summary>A guardian is itself again: the land gets back everything it lost, in a wave that starts here.</summary>
        public void Heal(Vector3 at, Color c) { if (fouled <= 0) return; heal = 0; healAt = at; healTint = c.linear; }

        // ------------------------------------------------------------ per frame
        public void Draw(float now)
        {
            cmd.Clear(); cmd.SetRenderTarget(paint);
            if (clear) { var p = Look.Paper.linear; p.a = 0; cmd.ClearRenderTarget(false, true, p); clear = false; Purge(); }
            if (blots.Any) cmd.DrawMesh(blots.Take(), Matrix4x4.identity, mat, 0, 2); bool any = fouled > 0; if (any) Decay(now - last); last = now;
            foreach (var s in pool)
            {
                if (!s.Live || now < s.Born) continue;
                float t = now - s.Born, reveal = Mathf.Clamp01(t / s.Dur), erode = Mathf.Clamp01((t - s.Dur * .8f) / s.Fade); reveal = 1 - (1 - reveal) * (1 - reveal);
                var b = s.Block; b.SetFloat("_Pig", (float)s.Pigment); b.SetFloat("_Reveal", reveal);
                if (s.Painted < 1 && reveal > s.Painted)
                {
                    b.SetFloat("_From", s.Painted <= 0 ? -1 : s.Painted); b.SetFloat("_Alpha", s.Paint); if (any && s.Paint > 0) wipes.Add(s); if (!s.Foul) cmd.DrawMesh(s.Mesh, Matrix4x4.identity, mat, 0, 1, b); s.Painted = reveal;
                }
                if (erode >= 1) { s.Live = false; continue; }
                b.SetFloat("_Erode", erode); b.SetFloat("_Alpha", 1 - erode * erode);
                Graphics.RenderMesh(new RenderParams(mat) { matProps = b, worldBounds = s.Mesh.bounds }, s.Mesh, 0, Matrix4x4.identity);
            }
            if (any) { cmd.SetRenderTarget(blight); if (foul.Any) cmd.DrawMesh(foul.Take(), Matrix4x4.identity, mat, 0, 4); foreach (var s in wipes) cmd.DrawMesh(s.Mesh, Matrix4x4.identity, mat, 0, s.Foul ? 3 : 5, s.Block); if (clean.Any) cmd.DrawMesh(clean.Take(), Matrix4x4.identity, mat, 0, 6); wipes.Clear(); }
            Graphics.ExecuteCommandBuffer(cmd);
        }
        readonly List<Stroke> wipes = new();

        /// <summary>Ooze dries, ash slowly takes on colour again, and the wave of a freed guardian runs over everything.</summary>
        void Decay(float dt)
        {
            dt = Mathf.Clamp(dt, 0, .1f); fouled -= dt; if (heal >= 0) heal += dt * (9 + heal * .9f); if (heal > 170 || fouled <= 0) { Purge(); return; }
            wet += dt * 255 / Wet; ash += dt * 255 / Ashen; int w = (int)wet, a = (int)ash; if (w > 1) { wet -= w; ash -= a; cmd.SetRenderTarget(blight); cmd.SetGlobalVector("_Dry", new Vector4(a / 255f, w / 255f)); cmd.DrawProcedural(Matrix4x4.identity, mat, 7, MeshTopology.Triangles, 3); cmd.SetRenderTarget(paint); }
            Shader.SetGlobalVector("_BloomHeal", new Vector4(healAt.x, healAt.z, heal < 0 ? -20 : heal, 1)); Shader.SetGlobalVector("_BloomHealTint", healTint * (heal < 0 ? 0 : 1.1f * Mathf.Clamp01(1 - heal / 150)));
        }

        /// <summary>No blight anywhere.</summary>
        void Purge() { heal = -1; fouled = 0; cmd.SetRenderTarget(blight); cmd.ClearRenderTarget(false, true, Color.clear); cmd.SetRenderTarget(paint); Shader.SetGlobalVector("_BloomHeal", new Vector4(0, 0, -20, 0)); Shader.SetGlobalVector("_BloomHealTint", Vector4.zero); if (foul.Any) foul.Take(); if (clean.Any) clean.Take(); }
    }
}
