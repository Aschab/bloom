using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>How Sumi comes into the world: a brush that nobody holds paints her onto the dark, stroke by stroke in the time of her song, and the last one is her red ribbon.</summary>
    public sealed class BirthView
    {
        /// <summary>One stroke, as seen from behind her in metres: begin, bend, end, half its width. At: on which beat it falls. Ink: a channel of the canvas, 3 is the red one.</summary>
        struct Stroke { public Vector2 A, B, C; public float Wide, At, Long; public int Ink; }
        const float Beat = 60 / 78f, First = 1.54f; const int Cuts = 28;
        static readonly Stroke[] all =
        {
            new() { A = new(-.34f, 1.30f), B = new(-.10f, 2.05f), C = new(.34f, 1.36f), Wide = .19f, At = 0, Long = .55f, Ink = 0 },      // her hair
            new() { A = new(.10f, 1.56f), B = new(.02f, 1.20f), C = new(-.05f, .74f), Wide = .25f, At = 1, Long = .45f, Ink = 1 },        // her back
            new() { A = new(-.06f, 1.40f), B = new(-.46f, 1.26f), C = new(-.38f, .66f), Wide = .16f, At = 2, Long = .32f, Ink = 2 },      // her sleeves
            new() { A = new(.06f, 1.40f), B = new(.46f, 1.26f), C = new(.38f, .66f), Wide = .16f, At = 2.5f, Long = .32f, Ink = 0 },
            new() { A = new(.02f, .92f), B = new(-.26f, .66f), C = new(-.15f, -.42f), Wide = .20f, At = 3, Long = .42f, Ink = 2 },        // her legs
            new() { A = new(.0f, .92f), B = new(.28f, .66f), C = new(.15f, -.42f), Wide = .20f, At = 3.5f, Long = .42f, Ink = 0 },
            new() { A = new(-.78f, .12f), B = new(-.05f, -.10f), C = new(.86f, .13f), Wide = .12f, At = 4, Long = .5f, Ink = 1 },         // the water she stands on
            new() { A = new(-.05f, 1.66f), B = new(.52f, 1.30f), C = new(-.46f, .52f), Wide = .15f, At = 5, Long = .42f, Ink = 3 },       // her ribbon
        };
        public static int Count => all.Length;
        /// <summary>The tick of the prologue in which a stroke falls.</summary>
        public static int Falls(int k) => Mathf.RoundToInt((First + all[k].At * Beat) * 60);
        public static bool Red(int k) => all[k].Ink == 3;
        /// <summary>Where the brush leaves the canvas.</summary>
        public static Vector3 Leaves(int k) => all[k].C;

        readonly Material mat, water; readonly RenderTexture canvas; readonly Mesh sheet; bool painted, on;

        public BirthView(ArtCatalog a)
        {
            mat = new Material(a.birth) { renderQueue = 1995 }; water = new Material(a.birth) { renderQueue = 1971 }; water.SetFloat("_Mirror", 1); water.SetFloat("_Test", 4);      // after the water and before her: whatever she covers lies behind her
            canvas = new RenderTexture(1024, 1024, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Birth", wrapMode = TextureWrapMode.Clamp };
            sheet = new Mesh { name = "Canvas", vertices = new Vector3[] { new(-1.2f, -.2f), new(1.2f, -.2f), new(1.2f, 2.2f), new(-1.2f, 2.2f) }, triangles = new[] { 0, 2, 1, 0, 3, 2 }, bounds = new Bounds(Vector3.zero, Vector3.one * 900) };
        }

        public void Dispose() => canvas.Release();

        /// <summary>T: seconds since it began, below 0 for never.</summary>
        public void Draw(float t, Vector3 at)
        {
            bool now = t >= 0 && t < Prologue.Born / 60f + 1.6f; if (now || on) Shader.SetGlobalVector("_BloomBirth", now ? new Vector4(at.x, at.z, t, Prologue.Born / 60f) : Vector4.zero); on = now; if (!now) { painted = false; return; } if (!painted || !canvas.IsCreated()) Paint();
            Graphics.RenderMesh(new RenderParams(mat) { worldBounds = sheet.bounds, shadowCastingMode = ShadowCastingMode.Off }, sheet, 0, Matrix4x4.identity); Graphics.RenderMesh(new RenderParams(water) { worldBounds = sheet.bounds, shadowCastingMode = ShadowCastingMode.Off }, sheet, 0, Matrix4x4.identity);
        }

        void Paint()
        {
            painted = true; var v = new List<Vector3>(); var uv = new List<Vector4>(); var ex = new List<Vector3>(); var tri = new List<int>();
            for (int n = 0; n < all.Length; n++)
            {
                var s = all[n]; Vector2 On(float u) => Vector2.Lerp(Vector2.Lerp(s.A, s.B, u), Vector2.Lerp(s.B, s.C, u), u); float len = 0; for (int k = 0; k < Cuts; k++) len += (On((k + 1f) / Cuts) - On((float)k / Cuts)).magnitude;
                for (int k = 0; k <= Cuts; k++)
                {
                    float u = (float)k / Cuts; var along = Vector2.Lerp(s.B - s.A, s.C - s.B, u).normalized; var side = new Vector2(-along.y, along.x) * (s.Wide * (.72f + .28f * Mathf.Sin(Mathf.PI * Mathf.Min(1, u * 1.15f)))); int i = v.Count;
                    for (int q = -1; q < 2; q += 2) { v.Add(On(u) + side * q); uv.Add(new Vector4(u, q * .5f + .5f, len, n * 7.3f + 2)); ex.Add(new Vector3(First + s.At * Beat, s.Long, s.Ink)); } if (k < Cuts) tri.AddRange(new[] { i, i + 1, i + 2, i + 2, i + 1, i + 3 });
                }
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, ex); mesh.SetTriangles(tri, 0); canvas.Create(); var cmd = new CommandBuffer { name = "Bloom birth" }; cmd.SetRenderTarget(canvas); cmd.ClearRenderTarget(false, true, Color.white * 99); cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0); Graphics.ExecuteCommandBuffer(cmd); cmd.Release(); Object.Destroy(mesh); Shader.SetGlobalTexture("_BloomBirthCanvas", canvas);
        }
    }
}
