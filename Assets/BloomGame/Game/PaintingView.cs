using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>Renders a composed painting at any size and any moment of its timelapse.</summary>
    public sealed class PaintingView
    {
        readonly ArtCatalog art; readonly Mesh mesh = new() { name = "Painting", indexFormat = IndexFormat.UInt32 }; readonly CommandBuffer cmd = new() { name = "Bloom painting" }; readonly Brushwork brush = new(); readonly MaterialPropertyBlock block = new();
        readonly List<Vector3> v = new(); readonly List<Vector4> uv = new(), time = new(); readonly List<Color> col = new(); readonly List<int> tri = new(); readonly List<(int start, Texture image, int group)> batches = new();
        const int Sheet = 0, Picture = 1, Shape = 2, Paint = 3; Painting painting; Texture sheet; readonly HashSet<Texture2D> held = new(); RenderTexture picture, hold;

        public PaintingView(ArtCatalog a) { art = a; }
        public float Aspect => painting.aspect;
        public void Dispose() { Release(); cmd.Release(); Object.Destroy(mesh); }

        public void Build(Painting p)
        {
            var before = new List<Texture2D>(held); held.Clear(); painting = p; stale = true; sheet = Hold(p.paper); v.Clear(); uv.Clear(); time.Clear(); col.Clear(); tri.Clear(); batches.Clear();
            batches.Add((0, null, Sheet)); Quad(6, Vector2.zero, new Vector2(p.aspect, 1), false, Vector4.zero, Color.white, 0); batches.Add((tri.Count, null, Picture));
            foreach (var o in p.ops) if (o.stage == Stage.Picture) Place(o, Picture);
            bool behind = false; foreach (var o in p.ops) { behind |= o.part > 0; if (o.stage == Stage.Picture && (o.part > 0 || behind && o.art != "")) Place(o, Shape); }      // pictures in front of a hard part cut their shape out of it
            batches.Add((tri.Count, null, Paint)); foreach (var o in p.ops) if (o.stage != Stage.Picture) Place(o, Paint);
            mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, time); mesh.SetColors(col); mesh.subMeshCount = batches.Count;
            for (int k = 0; k < batches.Count; k++) { int a = batches[k].start, b = k + 1 < batches.Count ? batches[k + 1].start : tri.Count; mesh.SetTriangles(tri, a, b - a, k, false); }
            foreach (var t in before) if (!held.Contains(t)) Resources.UnloadAsset(t);
        }

        Texture2D Hold(string n) { var t = art.Image(n); if (t) held.Add(t); return t; }

        /// <summary>Lets the pictures go. Build brings them back.</summary>
        public void Clear() { batches.Clear(); foreach (var t in held) Resources.UnloadAsset(t); held.Clear(); Release(); }

        void Place(in PaintOp o, int group)
        {
            var when = o.stage == Stage.Picture ? new Vector4(-1, 0, 0, 0) : new Vector4(o.at, o.at + o.span, 0, 0);
            if (o.art != "")
            {
                var image = Hold(o.art); if (!image) { Debug.LogWarning("Painting image missing: " + o.art); return; }
                batches.Add((tri.Count, image, group)); var c = o.tint == Pigment.None ? Color.white : Look.Of(o.tint).linear; c.a = o.alpha; when.z = o.tint == Pigment.None ? 0 : 1; if (group == Shape) c = new Color(o.part == 1 ? 1 : 0, o.part == 2 ? 1 : 0, o.part == 3 ? 1 : 0, 1);
                Quad(group == Shape ? 9 : 5, o.pos - new Vector2(o.size.x * .5f, 0), o.pos + new Vector2(o.size.x * .5f, o.size.y), o.flip, when, c, o.seed % 1000); batches.Add((tri.Count, null, group)); return;
            }
            brush.Draw(o); foreach (var s in brush.Out) Add(s, o, when);
        }

        static Color Ink(in Stroke s)
        {
            var c = s.Pigment == Pigment.None ? Look.Paper : Look.Of(s.Pigment); c = s.Shade >= 0 ? Color.Lerp(c, new Color(1, .98f, .93f), s.Shade) : Color.Lerp(c, Look.Ink, -s.Shade); c = c.linear; c.a = s.Alpha; return c;
        }

        void Add(in Stroke s, in PaintOp o, Vector4 when)
        {
            float t0 = Mathf.Lerp(when.x, when.y, s.T0), t1 = Mathf.Lerp(when.x, when.y, s.T1), open = o.part; var c = Ink(s); var p = s.Points; if (s.Kind is Wet.Disc or Wet.Splash) { var r = Vector2.one * p[0].z; Quad((int)s.Kind, (Vector2)p[0] - r, (Vector2)p[0] + r, false, new Vector4(t0, t1, open, p[0].z), c, s.Seed); return; }
            float wide = 0; foreach (var q in p) wide = Mathf.Max(wide, q.z); float ratio = Mathf.Max(1.5f, s.Length / Mathf.Max(wide * 2, 1e-4f)), run = 0; int i0 = v.Count;
            for (int k = 0; k < p.Length; k++)
            {
                if (k > 0) run += ((Vector2)p[k] - (Vector2)p[k - 1]).magnitude; var d = ((Vector2)p[Mathf.Min(k + 1, p.Length - 1)] - (Vector2)p[Mathf.Max(k - 1, 0)]).normalized; var n = new Vector2(-d.y, d.x) * p[k].z; float u = run / Mathf.Max(s.Length, 1e-5f);
                v.Add(new Vector3(p[k].x - n.x, p[k].y - n.y, (float)s.Kind)); v.Add(new Vector3(p[k].x + n.x, p[k].y + n.y, (float)s.Kind)); uv.Add(new Vector4(u, 0, ratio, s.Seed)); uv.Add(new Vector4(u, 1, ratio, s.Seed)); var t = new Vector4(t0, t1, open, wide); time.Add(t); time.Add(t); col.Add(c); col.Add(c);
                if (k > 0) { int i = i0 + k * 2; tri.Add(i - 2); tri.Add(i); tri.Add(i - 1); tri.Add(i - 1); tri.Add(i); tri.Add(i + 1); }
            }
        }

        void Quad(int kind, Vector2 a, Vector2 b, bool flip, Vector4 t, Color c, float seed)
        {
            int i = v.Count; for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? 0 : 1, y = k < 2 ? 0 : 1; v.Add(new Vector3(Mathf.Lerp(a.x, b.x, x), Mathf.Lerp(a.y, b.y, y), kind)); uv.Add(new Vector4(flip ? 1 - x : x, y, 1, seed)); time.Add(t); col.Add(c); }
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
        }

        /// <summary>A long scroll gets more width for the same number of pixels.</summary>
        public static int Wide(int width, float aspect) => Mathf.RoundToInt(width * Mathf.Sqrt(Mathf.Max(1, aspect / 1.7778f)));
        public static RenderTexture Canvas(int width, float aspect) => new(width, Mathf.RoundToInt(width / aspect), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, name = "Painting" };

        void Release() { if (picture) { picture.Release(); hold.Release(); Object.Destroy(picture); Object.Destroy(hold); picture = hold = null; } }

        void Draw(RenderTexture target, Color clear, float now, System.Func<int, bool> groups)
        {
            cmd.SetRenderTarget(target); cmd.ClearRenderTarget(false, true, clear); var r = new Rng(painting.seed); cmd.SetGlobalVector("_PaintCanvas", new Vector4(painting.aspect, now, r.Value, r.Value)); cmd.SetGlobalFloat("_PaintHorizon", painting.horizon);
            for (int k = 0; k < batches.Count; k++) { if (!groups(batches[k].group) || mesh.GetIndexCount(k) == 0) continue; block.Clear(); block.SetTexture("_Sheet", sheet); block.SetTexture("_Art", batches[k].image ? batches[k].image : Texture2D.whiteTexture); cmd.DrawMesh(mesh, Matrix4x4.identity, art.painting, k, 0, block); }
        }

        /// <param name="now">0 is blank paper, 1 is finished.</param>
        public void Render(RenderTexture target, float now)
        {
            cmd.Clear();
            if (!picture || picture.width != target.width || stale) { Release(); picture = Canvas(target.width, painting.aspect); hold = Canvas(target.width, painting.aspect); Draw(picture, Color.clear, 2, g => g == Picture); Draw(hold, Color.clear, 2, g => g == Shape); stale = false; }
            cmd.SetGlobalTexture("_PaintPicture", picture); cmd.SetGlobalTexture("_PaintHold", hold); Draw(target, Look.Paper, now, g => g is Sheet or Paint); Graphics.ExecuteCommandBuffer(cmd);
        }
        bool stale;

        public Texture2D Capture(int width, float now = 1.01f)
        {
            var rt = Canvas(width, painting.aspect); Render(rt, now); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = old; rt.Release(); return t;
        }
    }
}
