using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BloomGame.Core;
using UnityEditor;
using UnityEngine;

namespace BloomGame.EditorTools
{
    /// <summary>
    /// Turns pictures on white from Share/Art/Painting into ink with transparency. The file name decides what a picture is:
    /// Peaks_Snow.png is one more look for the subject "Peaks" in Data/Painting.json.
    /// </summary>
    public static class PaintingImport
    {
        public const string Source = "Share/Art/Painting/", Folder = "Assets/BloomGame/Resources/Painting/", Kit = "Assets/BloomGame/Resources/Data/Painting.json"; const string Done = "Library/BloomPainting.txt";

        public static void Run()
        {
            if (!Directory.Exists(Source)) return; Directory.CreateDirectory(Folder); var kit = PaintingKit.Parse(File.ReadAllText(Kit)); var done = (File.Exists(Done) ? File.ReadAllLines(Done) : new string[0]).Select(l => l.Split(' ')).ToDictionary(l => l[0], l => l[1]);      // how each picture was cut last time, so that other changes to the kit do not cut them all again
            foreach (var f in Directory.GetFiles(Source, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(f), to = Folder + name + ".png"; var s = kit.Owner(name); if (s == null) { Debug.LogError($"BLOOM painting image {name} matches no subject in Painting.json"); continue; }
                string how = $"2/{s.body}/{s.close}/{s.detail}" + (s.hole > 0 ? "/" + s.hole : ""); bool same = done.TryGetValue(name, out var last) && last == how; done[name] = how;
                if (same && File.Exists(to) && File.GetLastWriteTimeUtc(to) > File.GetLastWriteTimeUtc(f)) continue;
                if (s.id == "Paper") File.Copy(f, to, true); else Convert(f, to, s); File.SetLastWriteTimeUtc(to, DateTime.UtcNow);
            }
            foreach (var f in Directory.GetFiles(Folder, "*.png")) if (!File.Exists(Source + Path.GetFileName(f))) AssetDatabase.DeleteAsset(f); File.WriteAllLines(Done, done.Select(d => d.Key + " " + d.Value));
        }

        static void Convert(string from, string to, PaintingKit.Subject s)
        {
            bool body = s.body; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(from)); int w = t.width, h = t.height; var src = t.GetPixels32(); var lin = Enumerable.Range(0, 256).Select(v => Mathf.GammaToLinearSpace(Mathf.Clamp01(v / 255f / .985f))).ToArray();
            float[] inside = body ? Inside(src, w, h, s.close, s.hole) : null; const int Q = 4; int cw = w / Q; var o = new Color32[w * h];
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    var p = src[y * w + x]; float r = lin[p.r], g = lin[p.g], b = lin[p.b], a = 1 - Mathf.Min(r, Mathf.Min(g, b));      // how much ink it takes to get this colour on white
                    if (body) a = Mathf.Max(a, Bilinear(inside, cw, h / Q, (x + .5f) / Q - .5f, (y + .5f) / Q - .5f)); if (a < .004f) { o[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    byte C(float v) => (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(Mathf.Clamp01((v - (1 - a)) / a)) * 255); o[y * w + x] = new Color32(C(r), C(g), C(b), (byte)Mathf.RoundToInt(a * 255));
                }
            });
            int x0 = w, x1 = 0, y0 = h, y1 = 0; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (o[y * w + x].a > 14) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            int iw = x1 - x0 + 1, ih = y1 - y0 + 1; var cut = new Texture2D(iw, ih, TextureFormat.RGBA32, true); var part = new Color32[iw * ih]; for (int y = 0; y < ih; y++) Array.Copy(o, (y0 + y) * w + x0, part, y * iw, iw); cut.SetPixels32(part); cut.Apply(true);
            float fit = Mathf.Min(1, s.detail / (float)Mathf.Max(iw, ih)); int ow = Mathf.Max(4, (int)(iw * fit) / 4 * 4), oh = Mathf.Max(4, (int)(ih * fit) / 4 * 4); var rt = new RenderTexture(ow, oh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default); cut.filterMode = FilterMode.Trilinear; Graphics.Blit(cut, rt);
            var old = RenderTexture.active; RenderTexture.active = rt; var final = new Texture2D(ow, oh, TextureFormat.RGBA32, false); final.ReadPixels(new Rect(0, 0, ow, oh), 0, 0); RenderTexture.active = old; File.WriteAllBytes(to, final.EncodeToPNG()); foreach (var x in new UnityEngine.Object[] { t, cut, final, rt }) UnityEngine.Object.DestroyImmediate(x);
        }

        /// <summary>1 inside the drawing, 0 outside: white that cannot be reached from the border once small gaps in the outline are closed.</summary>
        static float[] Inside(Color32[] src, int w, int h, int close, float hole)
        {
            const int Q = 4; int W = w / Q, H = h / Q; var ink = new bool[W * H];
            for (int y = 0; y < H * Q; y++) for (int x = 0; x < W * Q; x++) { var p = src[y * w + x]; if (Mathf.Min(p.r, Mathf.Min(p.g, p.b)) < 222) ink[y / Q * W + x / Q] = true; }
            var wall = Grow(ink, W, H, close); var outside = new bool[W * H]; var todo = new System.Collections.Generic.Stack<int>(); void Try(int x, int y) { int k = y * W + x; if (x < 0 || y < 0 || x >= W || y >= H || wall[k] || outside[k]) return; outside[k] = true; todo.Push(k); }
            for (int x = 0; x < W; x++) { Try(x, 0); Try(x, H - 1); } for (int y = 0; y < H; y++) { Try(0, y); Try(W - 1, y); }
            void Flood() { while (todo.Count > 0) { int k = todo.Pop(), x = k % W, y = k / W; Try(x + 1, y); Try(x - 1, y); Try(x, y + 1); Try(x, y - 1); } }
            Flood(); if (hole > 0) { var deep = Grow(wall, W, H, Mathf.RoundToInt(Mathf.Max(W, H) * hole)); for (int k = 0; k < W * H; k++) if (!deep[k]) { Try(k % W, k / W); Flood(); } }
            var far = Grow(outside, W, H, close + 3); var f = far.Select(b => b ? 0f : 1f).ToArray(); for (int pass = 0; pass < 2; pass++) { var g = (float[])f.Clone(); for (int y = 1; y < H - 1; y++) for (int x = 1; x < W - 1; x++) { float s = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) s += g[(y + j) * W + x + i]; f[y * W + x] = s / 9; } } return f;
        }

        static bool[] Grow(bool[] a, int w, int h, int r)
        {
            var o = new bool[a.Length]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (a[y * w + x]) for (int j = Mathf.Max(0, y - r); j <= Mathf.Min(h - 1, y + r); j++) for (int i = Mathf.Max(0, x - r); i <= Mathf.Min(w - 1, x + r); i++) if ((i - x) * (i - x) + (j - y) * (j - y) <= r * r) o[j * w + i] = true; return o;
        }

        static float Bilinear(float[] f, int w, int h, float x, float y)
        {
            int i = Mathf.Clamp((int)x, 0, w - 2), j = Mathf.Clamp((int)y, 0, h - 2); float u = Mathf.Clamp01(x - i), v = Mathf.Clamp01(y - j); return Mathf.Lerp(Mathf.Lerp(f[j * w + i], f[j * w + i + 1], u), Mathf.Lerp(f[(j + 1) * w + i], f[(j + 1) * w + i + 1], u), v);
        }
    }
}
