using System;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>Ink that comes to the brush: every drop she wins flies there as a stroke of its own, winds once around the handle and sinks into the bristles.</summary>
    public sealed class InkView
    {
        struct Flight { public Vector3 From, Push; public float Born, Dur, Wide, Seed, Loops, Swirl; public Pigment P; public bool Live, Pour; }
        const int Max = 140, Cuts = 40, Row = (Cuts + 1) * 2; const float Tail = .36f; public const float Time = .85f;      // Time: from leaving to arriving
        readonly Flight[] all = new Flight[Max]; readonly Vector3[] v = new Vector3[Max * Row]; readonly Vector4[] uv = new Vector4[Max * Row]; readonly Vector2[] ex = new Vector2[Max * Row]; readonly Mesh mesh = new() { name = "Ink" }; readonly Material mat; int next; Rng rng = new(31);
        /// <summary>A stroke has reached the brush.</summary>
        public Action<Pigment> Landed;

        public InkView(ArtCatalog a)
        {
            mat = a.ribbon; mesh.MarkDynamic(); var tri = new int[Max * Cuts * 6]; for (int n = 0, t = 0; n < Max; n++) for (int k = 0; k < Cuts; k++) { int i = n * Row + k * 2; tri[t++] = i; tri[t++] = i + 2; tri[t++] = i + 1; tri[t++] = i + 1; tri[t++] = i + 2; tri[t++] = i + 3; }
            mesh.indexFormat = IndexFormat.UInt32; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, ex); mesh.SetTriangles(tri, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 900);
        }

        public void Clear() { Array.Clear(all, 0, Max); }

        /// <summary>Sends strokes from a place to the brush. Wide: half their width in metres. Loops: how often they turn on the way.</summary>
        public void Fly(Vector3 at, int n, float now, Pigment p = Pigment.W, float wide = .075f, float dur = Time, float loops = .6f, float swirl = .55f, float spread = .3f)
        {
            for (int k = 0; k < n; k++)
            {
                float a = rng.Range(0f, 6.283f), r = Mathf.Sqrt(rng.Value) * spread; var side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); if (all[next].Live && now < all[next].Born + all[next].Dur) Landed?.Invoke(all[next].P);
                all[next] = new Flight { From = at + side * r, Push = side * rng.Range(1.2f, 3.2f) + Vector3.up * rng.Range(1.4f, 3.4f), Born = now + k * dur * .07f, Dur = dur * rng.Range(.88f, 1.05f), Wide = wide * rng.Range(.65f, 1.3f), Seed = rng.Range(0f, 40f), Loops = loops * rng.Range(.8f, 1.3f) * (rng.Value < .5f ? -1 : 1), Swirl = swirl * rng.Range(.6f, 1.3f), P = p, Live = true }; next = (next + 1) % Max;
            }
        }

        /// <summary>A whole pigment climbs into the brush: one broad stroke with a few thin ones beside it, wound around her body.</summary>
        public void Pour(Vector3 at, Vector3 body, float now, Pigment p, float dur = 2.2f)
        {
            for (int k = 0; k < 5; k++) { all[next] = new Flight { From = at, Push = body, Born = now + (k == 0 ? 0 : .10f * k), Dur = dur, Wide = k == 0 ? .15f : rng.Range(.022f, .05f), Seed = rng.Range(0f, 40f), Loops = 2.1f, Swirl = k == 0 ? 0 : rng.Range(-.22f, .30f), P = p, Live = true, Pour = true }; next = (next + 1) % Max; }
        }

        static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (2.2f - 1.2f * u); }

        /// <summary>Tip: the end of the bristles. Along: from there up the handle.</summary>
        public void Draw(Vector3 tip, Vector3 along, Camera cam, float now)
        {
            var eye = cam.transform.position; var a1 = Vector3.Cross(along, Mathf.Abs(along.y) > .9f ? Vector3.right : Vector3.up).normalized; var a2 = Vector3.Cross(along, a1); int live = 0;
            for (int n = 0; n < Max; n++)
            {
                ref var f = ref all[n]; if (!f.Live) continue; float u = (now - f.Born) / f.Dur, tailed = f.Pour ? .55f : Tail; if (u < 0) continue; if (u >= 1 + tailed) { f.Live = false; continue; } float before = u - UnityEngine.Time.deltaTime / f.Dur; if (u >= 1 && before < 1) Landed?.Invoke(f.P);
                float head = Ease(u), tail = Ease(u - tailed), len = f.Pour ? 1 + 7 * (head - tail) : (Vector3.Lerp(f.From, tip, head) - Vector3.Lerp(f.From, tip, tail)).magnitude * 1.25f + .25f; int i = live * Row; live++; Vector3 last = default;
                for (int k = 0; k <= Cuts; k++)
                {
                    float q = k / (float)Cuts, s = Mathf.Lerp(tail, head, q); var p = Path(f, s); var dir = k == 0 ? Path(f, Mathf.Lerp(tail, head, .06f)) - p : p - last; last = p; var side = Vector3.Cross(dir, p - eye); float m = side.magnitude; side = m > 1e-6f ? side / m : Vector3.up;
                    float w = f.Wide * Mathf.Pow(Mathf.Sin(Mathf.PI * (.06f + .90f * Mathf.Pow(q, .72f))), .7f) * Mathf.Lerp(1, .55f, Mathf.InverseLerp(.7f, 1, s)); v[i + k * 2] = p - side * w; v[i + k * 2 + 1] = p + side * w; uv[i + k * 2] = new Vector4(q, 0, len, f.Seed); uv[i + k * 2 + 1] = new Vector4(q, 1, len, f.Seed); ex[i + k * 2] = ex[i + k * 2 + 1] = new Vector2((float)f.P, Mathf.Clamp01(u * 8));
                }
            }
            if (live == 0) return; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, ex); mesh.SetSubMesh(0, new SubMeshDescriptor(0, live * Cuts * 6), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); Graphics.RenderMesh(new RenderParams(mat) { worldBounds = mesh.bounds, shadowCastingMode = ShadowCastingMode.Off }, mesh, 0, Matrix4x4.identity);

            Vector3 Path(in Flight f, float s)
            {
                if (f.Pour) { var c = Vector3.Lerp(Vector3.Lerp(f.From, f.Push, s), Vector3.Lerp(f.Push, tip, s), s); float w = f.Loops * 6.283f * s, wide = (1.15f + f.Swirl) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(s, .85f)), .8f); var home = f.From - f.Push; w += Mathf.Atan2(home.z, home.x); return c + new Vector3(Mathf.Cos(w) * wide, .18f * Mathf.Sin(w * 1.5f + 1) * wide + f.Swirl * .4f * Mathf.Sin(s * 9), Mathf.Sin(w) * wide); }
                var mid = Vector3.Lerp(f.From, tip, .35f) + f.Push; var p = Vector3.Lerp(Vector3.Lerp(f.From, mid, s), Vector3.Lerp(mid, tip, s), s); float near = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, 1, s)), a = f.Seed + f.Loops * 6.283f * s + near * 7, r = f.Swirl * Mathf.Sin(s * Mathf.PI) * (1 - near) + .17f * near * (1 - near * near * .9f) * 1.6f;
                return p + (a1 * Mathf.Cos(a) + a2 * Mathf.Sin(a)) * r + along * (.75f * Mathf.Sin(near * Mathf.PI));
            }
        }
    }
}
