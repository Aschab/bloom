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
        readonly List<Vector3> v = new(); readonly List<Vector4> uv = new(), time = new(); readonly List<Color> col = new(); readonly List<int> tri = new(); readonly List<(int start, Texture image)> batches = new();
        Painting painting; Texture sheet;

        public PaintingView(ArtCatalog a) { art = a; }
        public void Dispose() { cmd.Release(); Object.Destroy(mesh); }

        public void Build(Painting p)
        {
            painting = p; sheet = art.Image(p.paper); v.Clear(); uv.Clear(); time.Clear(); col.Clear(); tri.Clear(); batches.Clear();
            batches.Add((0, null)); Quad(6, Vector2.zero, new Vector2(p.aspect, 1), false, Vector4.zero, Color.white, 0);
            foreach (var o in p.ops)
            {
                if (o.art != "")
                {
                    if (!art.Image(o.art)) { Debug.LogWarning("Painting image missing: " + o.art); continue; }
                    batches.Add((tri.Count, art.Image(o.art))); var c = o.tint == Pigment.None ? Color.white : Look.Of(o.tint).linear; c.a = o.alpha;
                    Quad(5, o.pos - new Vector2(o.size.x * .5f, 0), o.pos + new Vector2(o.size.x * .5f, o.size.y), o.flip, new Vector4(o.at, o.at + o.span, o.tint == Pigment.None ? 0 : 1, 0), c, o.seed % 1000); batches.Add((tri.Count, null)); continue;
                }
                brush.Draw(o); foreach (var s in brush.Out) Add(s, o);
            }
            mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, time); mesh.SetColors(col); mesh.subMeshCount = batches.Count;
            for (int k = 0; k < batches.Count; k++) { int a = batches[k].start, b = k + 1 < batches.Count ? batches[k + 1].start : tri.Count; mesh.SetTriangles(tri, a, b - a, k, false); }
        }

        static Color Ink(in Stroke s)
        {
            var c = s.Pigment == Pigment.None ? Look.Paper : Look.Of(s.Pigment); c = s.Shade >= 0 ? Color.Lerp(c, new Color(1, .98f, .93f), s.Shade) : Color.Lerp(c, Look.Ink, -s.Shade); c = c.linear; c.a = s.Alpha; return c;
        }

        void Add(in Stroke s, in PaintOp o)
        {
            float t0 = o.at + o.span * s.T0, t1 = o.at + o.span * s.T1; var c = Ink(s); var p = s.Points; if (s.Kind == Wet.Disc) { var r = new Vector2(1, s.Flat) * p[0].z; Quad(4, (Vector2)p[0] - r, (Vector2)p[0] + r, false, new Vector4(t0, t1, 0, p[0].z), c, s.Seed); return; }
            float wide = 0; foreach (var q in p) wide = Mathf.Max(wide, q.z); float ratio = Mathf.Max(1.5f, s.Length / Mathf.Max(wide * 2, 1e-4f)), run = 0; int i0 = v.Count;
            for (int k = 0; k < p.Length; k++)
            {
                if (k > 0) run += ((Vector2)p[k] - (Vector2)p[k - 1]).magnitude; var d = ((Vector2)p[Mathf.Min(k + 1, p.Length - 1)] - (Vector2)p[Mathf.Max(k - 1, 0)]).normalized; var n = new Vector2(-d.y, d.x) * p[k].z; n.y *= s.Flat; float u = run / Mathf.Max(s.Length, 1e-5f);
                v.Add(new Vector3(p[k].x - n.x, p[k].y - n.y, (float)s.Kind)); v.Add(new Vector3(p[k].x + n.x, p[k].y + n.y, (float)s.Kind)); uv.Add(new Vector4(u, 0, ratio, s.Seed)); uv.Add(new Vector4(u, 1, ratio, s.Seed)); var t = new Vector4(t0, t1, 0, wide); time.Add(t); time.Add(t); col.Add(c); col.Add(c);
                if (k > 0) { int i = i0 + k * 2; tri.Add(i - 2); tri.Add(i); tri.Add(i - 1); tri.Add(i - 1); tri.Add(i); tri.Add(i + 1); }
            }
        }

        void Quad(int kind, Vector2 a, Vector2 b, bool flip, Vector4 t, Color c, float seed)
        {
            int i = v.Count; for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? 0 : 1, y = k < 2 ? 0 : 1; v.Add(new Vector3(Mathf.Lerp(a.x, b.x, x), Mathf.Lerp(a.y, b.y, y), kind)); uv.Add(new Vector4(flip ? 1 - x : x, y, 1, seed)); time.Add(t); col.Add(c); }
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
        }

        public static RenderTexture Canvas(int width, float aspect) => new(width, Mathf.RoundToInt(width / aspect), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, name = "Painting" };

        /// <param name="now">0 is blank paper, 1 is finished.</param>
        public void Render(RenderTexture target, float now)
        {
            cmd.Clear(); cmd.SetRenderTarget(target); cmd.ClearRenderTarget(false, true, Look.Paper); block.Clear(); block.SetTexture("_Sheet", sheet); var r = new Rng(painting.seed); cmd.SetGlobalVector("_PaintCanvas", new Vector4(painting.aspect, now, r.Value, r.Value));
            for (int k = 0; k < batches.Count; k++) { if (mesh.GetIndexCount(k) == 0) continue; block.SetTexture("_Art", batches[k].image ? batches[k].image : Texture2D.whiteTexture); cmd.DrawMesh(mesh, Matrix4x4.identity, art.painting, k, 0, block); }
            Graphics.ExecuteCommandBuffer(cmd);
        }

        public Texture2D Capture(int width, float now = 1.01f)
        {
            var rt = Canvas(width, painting.aspect); Render(rt, now); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = old; rt.Release(); return t;
        }
    }
}
