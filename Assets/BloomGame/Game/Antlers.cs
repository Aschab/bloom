using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>The crown of the great stag: two branches that grow out of its head and blossom in every colour. Made in code, because only this one deer ever wears it.</summary>
    public sealed class Antlers
    {
        static readonly Color bark = new(.16f, .11f, .12f), gold = new(.93f, .80f, .52f); static readonly Pigment[] tones = { Pigment.R, Pigment.O, Pigment.Y, Pigment.G, Pigment.B, Pigment.P };
        readonly Mesh wood; readonly Material mat; readonly List<(Vector3 at, Quaternion turn, float size, float when, Pigment tone)> blossoms = new(); readonly Mesh[] tinted = new Mesh[6];

        public Antlers(ArtCatalog a)
        {
            mat = new Material(a.inkTwoSided); mat.SetFloat("_Keep", 1); mat.SetFloat("_Outline", .010f); var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); var r = new Rng(31);
            for (int s = -1; s < 2; s += 2)      // from the brow: first a tine to the front, then up and out, and a fork at the top
            {
                Vector3 P(float x, float y, float z) => new(x * s, y, z); var beam = new[] { P(.045f, .08f, -.03f), P(.13f, .22f, -.13f), P(.28f, .40f, -.20f), P(.42f, .62f, -.17f), P(.47f, .86f, -.04f), P(.41f, 1.08f, .10f), P(.30f, 1.24f, .17f) };
                Tube(beam, .034f, .010f, 0, 1, v, c, t); Branch(P(.07f, .13f, -.06f), P(.11f, .22f, .10f), P(.12f, .37f, .24f), .022f); Branch(P(.20f, .31f, -.17f), P(.25f, .44f, -.02f), P(.24f, .62f, .08f), .020f); Branch(P(.38f, .55f, -.19f), P(.56f, .66f, -.26f), P(.68f, .84f, -.25f), .019f);
                Branch(P(.46f, .78f, -.09f), P(.62f, .92f, -.06f), P(.68f, 1.12f, .02f), .017f); Branch(P(.45f, .95f, .02f), P(.34f, 1.06f, -.10f), P(.30f, 1.26f, -.16f), .015f); Branch(P(.30f, .44f, -.20f), P(.33f, .52f, -.36f), P(.28f, .66f, -.46f), .016f);
                void Branch(Vector3 from, Vector3 by, Vector3 to, float thick) { Tube(new[] { from, Vector3.Lerp(from, by, .55f), by, Vector3.Lerp(by, to, .55f), to }, thick, .006f, .35f, 1, v, c, t); Bloom(to, 1.15f); Bloom(Vector3.Lerp(by, to, .5f), .8f); } Bloom(beam[^1], 1.2f); for (int k = 2; k < 6; k++) Bloom(beam[k], .85f);
            }
            wood = new Mesh { name = "Antlers" }; wood.SetVertices(v); wood.SetColors(c); wood.SetUVs(0, new Vector2[v.Count]); wood.SetTriangles(t, 0); wood.RecalculateNormals(); wood.RecalculateBounds(); for (int k = 0; k < 6; k++) tinted[k] = Flower(Look.Of(tones[k]));
            void Bloom(Vector3 at, float size) { for (int k = 0; k < 2; k++) blossoms.Add((at + new Vector3(r.Range(-.03f, .03f), r.Range(-.03f, .03f), r.Range(-.03f, .03f)), Quaternion.Euler(r.Range(-50f, 50f), r.Range(0f, 360f), r.Range(-50f, 50f)), size * r.Range(.055f, .085f), Mathf.Clamp01(at.y / 1.3f), tones[r.Range(0, 6)])); }
        }

        static void Tube(Vector3[] p, float from, float to, float shadeFrom, float shadeTo, List<Vector3> v, List<Color> c, List<int> t)
        {
            const int Sides = 7; int start = v.Count, n = (p.Length - 1) * 3 + 1; var side = Vector3.right; for (int k = 0; k < n; k++)
            {
                int i = Mathf.Min(k / 3, p.Length - 2); float u = k / 3f - i; Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Mathf.Min(p.Length - 1, i + 2)], at = .5f * (2 * b + (d - a) * u + (2 * a - 5 * b + 4 * d - e) * (u * u) + (3 * b - a - 3 * d + e) * (u * u * u)), way = (d - a + (e - b) * u).normalized; side = Vector3.Cross(way, Vector3.Cross(side, way)).normalized; var up = Vector3.Cross(way, side);
                float w = k / (n - 1f), r = Mathf.Lerp(from, to, w) * (k == n - 1 ? .2f : 1); var col = Color.Lerp(bark, gold, Mathf.Lerp(shadeFrom, shadeTo, w)); col.a = .5f; for (int s = 0; s < Sides; s++) { float q = s * Mathf.PI * 2 / Sides; v.Add(at + (side * Mathf.Cos(q) + up * Mathf.Sin(q)) * r); c.Add(col); }
                if (k > 0) for (int s = 0; s < Sides; s++) { int x = start + (k - 1) * Sides + s, y = start + (k - 1) * Sides + (s + 1) % Sides; t.Add(x); t.Add(x + Sides); t.Add(y); t.Add(y); t.Add(x + Sides); t.Add(y + Sides); }
            }
        }

        /// <summary>Five petals around a light heart.</summary>
        static Mesh Flower(Color tone)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); var heart = new Color(1, .93f, .70f, .3f); tone.a = .3f; var tip = Color.Lerp(tone, Color.white, .35f); tip.a = .3f;
            for (int k = 0; k < 5; k++) { Vector3 D(float a, float r, float y) { a *= Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); } float q = k * 72; int i = v.Count; v.Add(new Vector3(0, .05f, 0)); v.Add(D(q - 27, .55f, .16f)); v.Add(D(q - 15, .98f, .30f)); v.Add(D(q + 15, .98f, .30f)); v.Add(D(q + 27, .55f, .16f)); c.Add(heart); c.Add(tone); c.Add(tip); c.Add(tip); c.Add(tone); for (int j = 1; j < 4; j++) { t.Add(i); t.Add(i + j); t.Add(i + j + 1); } }
            var m = new Mesh { name = "Blossom" }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// <summary>Skull: where it grows and which way the head is turned. Grown: first the wood, then from the root to the tips the blossoms.</summary>
        public void Draw(Vector3 skull, Quaternion head, float size, float grown, float time)
        {
            if (grown <= 0) return; float tall = Mathf.SmoothStep(0, 1, grown / .6f); var at = Matrix4x4.TRS(skull, head, new Vector3(size * Mathf.Lerp(.4f, 1, tall), size * tall, size * Mathf.Lerp(.4f, 1, tall))); var rp = new RenderParams(mat) { worldBounds = new Bounds(skull, Vector3.one * 12), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true }; Graphics.RenderMesh(rp, wood, 0, at);
            foreach (var b in blossoms) { float open = Mathf.Clamp01((grown - .45f - .35f * b.when) / .2f); if (open <= 0) continue; open *= 1 + .5f * (1 - open); var spot = at.MultiplyPoint3x4(b.at); Graphics.RenderMesh(rp, tinted[System.Array.IndexOf(tones, b.tone)], 0, Matrix4x4.TRS(spot, head * b.turn * Quaternion.Euler(Mathf.Sin(time * 1.7f + b.at.x * 20) * 7, 0, 0), Vector3.one * (size * b.size * open))); }
        }
    }
}
