using System;
using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Simple bodies made in code. Guardians without a model of their own are put together from them, and so is what they leave in the field.</summary>
    public static class Shapes
    {
        public static Mesh Ball(int rings, Func<Vector3, (float r, Color c)> skin, string name)
        {
            int cols = rings * 2; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int y = 0; y <= rings; y++) for (int x = 0; x <= cols; x++) { float a = Mathf.PI * y / rings, b = Mathf.PI * 2 * (x % cols) / cols; var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)); var (r, col) = skin(d); v.Add(d * r); c.Add(col); if (y == rings || x == cols) continue; int i = y * (cols + 1) + x; if (y > 0) { t.Add(i); t.Add(i + 1); t.Add(i + cols + 1); } if (y < rings - 1) { t.Add(i + 1); t.Add(i + cols + 2); t.Add(i + cols + 1); } }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(t, 0); m.RecalculateNormals(); var n = m.normals; for (int y = 0; y <= rings; y++) { int i = y * (cols + 1); var seam = (n[i] + n[i + cols]).normalized; n[i] = n[i + cols] = seam; } for (int x = 0; x <= cols; x++) { n[x] = Vector3.up; n[rings * (cols + 1) + x] = Vector3.down; } m.normals = n; m.RecalculateBounds(); return m;
        }

        public static Mesh Lump() => Ball(14, d => { float r = .82f + .36f * Mathf.PerlinNoise(d.x * 1.7f + 7, d.y * 1.7f + d.z * 1.3f + 7); return (r, new Color(.05f, .04f, .06f)); }, "Lump");

        /// <summary>Turned around the y axis. Line: x is the radius, y the height, from bottom to top. Shade: how light it is at a height, 0 to 1.</summary>
        public static Mesh Turned(string name, Vector2[] line, int sides = 18, Func<float, float, float> shade = null)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); int R = line.Length; for (int x = 0; x <= sides; x++) { float a = Mathf.PI * 2 * (x % sides) / sides; for (int y = 0; y < R; y++) { v.Add(new Vector3(Mathf.Sin(a) * line[y].x, line[y].y, Mathf.Cos(a) * line[y].x)); float l = shade?.Invoke(y / (R - 1f), x / (float)sides) ?? .75f; c.Add(new Color(l, l, l)); if (x == sides || y == R - 1) continue; int i = x * R + y; t.Add(i); t.Add(i + 1); t.Add(i + R); t.Add(i + 1); t.Add(i + R + 1); t.Add(i + R); } }
            return Make(name, v, c, t);
        }

        /// <summary>Along z from 0 to 1, a little uneven. End: how thick it still is there.</summary>
        public static Mesh Limb(string name, float end, int sides = 10)
        {
            const int R = 9; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); for (int x = 0; x <= sides; x++) { float a = Mathf.PI * 2 * (x % sides) / sides; for (int y = 0; y <= R; y++) { float u = y / (float)R, r = y == 0 || y == R ? 0 : Mathf.Lerp(1, end, u) * (.88f + .24f * Mathf.PerlinNoise(u * 5 + 3, x % sides * .6f)), l = .55f + .35f * Mathf.PerlinNoise(x % sides * .9f, u * 6); v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, y == R ? 1 : u)); c.Add(new Color(l, l, l)); if (x == sides || y == R) continue; int i = x * (R + 1) + y; t.Add(i); t.Add(i + 1); t.Add(i + R + 1); t.Add(i + 1); t.Add(i + R + 2); t.Add(i + R + 1); } }
            return Make(name, v, c, t);
        }

        /// <summary>Lies on the ground. Inner: how much of its middle is missing, 0 for a puddle. Rough: how uneven its edge is.</summary>
        public static Mesh Disc(string name, float inner, float rough, int sides = 40)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); for (int x = 0; x <= sides; x++) { float a = Mathf.PI * 2 * (x % sides) / sides, r = 1 + rough * (Mathf.PerlinNoise(Mathf.Sin(a) * 1.6f + 7, Mathf.Cos(a) * 1.6f + 7) - .5f) * 2; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); v.Add(d * inner); v.Add(d * r); c.Add(Color.white); c.Add(Color.white); if (x == sides) continue; int i = x * 2; t.Add(i); t.Add(i + 1); t.Add(i + 3); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
            return Make(name, v, c, t);
        }

        /// <summary>A wing that reaches from the body at x 0 to its tip at x 1, with an eye on it.</summary>
        public static Mesh Wing()
        {
            const int N = 16; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); for (int x = 0; x <= N; x++) for (int y = 0; y <= N; y++) { float u = x / (float)N, w = y / (float)N * 2 - 1, wide = .16f + .62f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u * .92f + .04f) * Mathf.PI), .7f) + .05f * Mathf.Sin(u * 22) * u; var p = new Vector3(u, .05f * Mathf.Sin(u * 3), w * wide + u * .22f); v.Add(p); float eye = new Vector2(u - .64f, (w * wide) * 1.1f).magnitude, l = eye < .07f ? .12f : eye < .15f ? 1 : eye < .19f ? .2f : .52f + .30f * Mathf.Abs(Mathf.Sin(u * 17 + w * 2)) - .3f * Mathf.Clamp01(Mathf.Abs(w) * 8 - 7); c.Add(new Color(l, l, l)); if (x == N || y == N) continue; int i = x * (N + 1) + y; t.Add(i); t.Add(i + 1); t.Add(i + N + 1); t.Add(i + 1); t.Add(i + N + 2); t.Add(i + N + 1); }
            return Make("Wing", v, c, t);
        }

        /// <summary>A block of size 1 around its middle.</summary>
        public static Mesh Box()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); foreach (var n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) { var a = Mathf.Abs(n.y) > .5f ? Vector3.right : Vector3.up; var b = Vector3.Cross(n, a); int i = v.Count; for (int k = 0; k < 4; k++) { v.Add(n * .5f + a * (k is 0 or 3 ? -.5f : .5f) + b * (k < 2 ? -.5f : .5f)); float l = .62f + .16f * (k % 2) + .1f * n.y; c.Add(new Color(l, l, l)); } t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); } return Make("Box", v, c, t);
        }

        /// <summary>A leaf along z from 0 to 1 that bends upwards, seen from both sides.</summary>
        public static Mesh Petal(string name, float wide, float bend)
        {
            const int N = 10, M = 6; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); for (int y = 0; y <= N; y++) for (int x = 0; x <= M; x++) { float u = y / (float)N, s = x / (float)M * 2 - 1, r = wide * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u * .93f + .035f) * Mathf.PI), .75f); v.Add(new Vector3(s * r, bend * u * u + .22f * r * s * s, u)); float l = .55f + .35f * u - .16f * Mathf.Abs(Mathf.Sin(s * 7)); c.Add(new Color(l, l, l)); if (y == N || x == M) continue; int i = y * (M + 1) + x; t.Add(i); t.Add(i + M + 1); t.Add(i + 1); t.Add(i + 1); t.Add(i + M + 1); t.Add(i + M + 2); } return Make(name, v, c, t);
        }

        public static Mesh Halo()
        {
            var m = new Mesh { name = "Halo", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; var c = new Color(1, .84f, .50f, .85f); m.colors = new[] { c, c, c, c }; return m;
        }

        static Mesh Make(string name, List<Vector3> v, List<Color> c, List<int> t) { var m = new Mesh { name = name }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
    }
}
