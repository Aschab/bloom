using System.Collections.Generic;
using System.Runtime.InteropServices;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>
    /// The Blight, black ooze on every corrupted creature, whatever its model is: a wet skin, strands that writhe out of it, eyes that look out of it, and what drips from it and takes the colour out of the land.
    /// How much there is comes from the rules (Boss.Foul, Battle.Foul) and only ever gets less.
    /// </summary>
    public sealed class GooView
    {
        [StructLayout(LayoutKind.Sequential)] struct Strand { public Vector3 root; public float len; public Vector3 dir; public float wide, phase, lash, sag, seed; }

        /// <summary>What the ooze needs to know about a model: its surface in finer pieces without seams, and well spread places on it. Places come in the order in which the ooze lets go of them, last to first.</summary>
        public sealed class Skin { public Mesh Mesh; public Vector3[] At, Out; public int[] Bone; public bool[] Eye; public float Size; }

        const int Most = 1000, Stares = 128; readonly StrokeView strokes; readonly FxView fx; readonly Material skin, strand, eye; public readonly Material Crowd; readonly Mesh tube = Tube(), quad = Quad(); readonly GraphicsBuffer strandData, eyeData; readonly MaterialPropertyBlock strandBlock = new(), eyeBlock = new(); readonly Strand[] strands = new Strand[Most], eyes = new Strand[Stares]; int count, stares; static readonly Bounds everywhere = new(Vector3.zero, Vector3.one * 700);
        readonly Dictionary<Mesh, Skin> skins = new(); readonly List<(float at, Vector3 pos, float size)> falling = new(); Rng rng = new(31); float now, dt, tread; bool steps;

        /// <summary>How soon the shell of a guardian breaks. Set before its skins are drawn, and back to 0 afterwards.</summary>
        public float Cracks;

        public GooView(ArtCatalog art, StrokeView s, FxView f)
        {
            strokes = s; fx = f; skin = art.goo; Crowd = art.gooCrowd; strand = art.gooStrand; eye = art.gooEye; int size = Marshal.SizeOf<Strand>(); strandData = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Most, size); eyeData = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Stares, size); strandBlock.SetBuffer("_Strands", strandData); eyeBlock.SetBuffer("_Strands", eyeData);
        }

        public void Dispose() { strandData.Release(); eyeData.Release(); }
        public Material Body() => new(skin);

        // ------------------------------------------------------------ per frame
        public void Begin(float time, float delta)
        {
            now = time; dt = delta; count = stares = 0; tread += dt; steps = tread > .11f; if (steps) tread = 0;
            for (int k = falling.Count - 1; k >= 0; k--) if (falling[k].at <= now) { var d = falling[k]; strokes.Foul(d.pos, d.size * 4.5f, 0, .95f); falling.RemoveAt(k); }
        }

        /// <summary>Everything that stands in its own ooze and walks on, as often as there is a new footprint to leave.</summary>
        public void Tread(Battle b)
        {
            if (!steps) return; if (b.Boss is { Dead: false } o && o.Foul > .02f) { float f = o.Foul; foreach (var p in o.Body) if (p.y - p.w < 1.3f) strokes.Foul(new Vector3(p.x, 0, p.z), (p.w * 1.7f + 1.1f) * Mathf.Lerp(.5f, 1, f), 1, .35f + .55f * f); }
            for (int k = 0; k < b.Count; k++) { ref var a = ref b.Agents[k]; if (a.Pos.y > .3f || a.State is AgentState.Dead or AgentState.Float) continue; float f = b.Foul(a); if (f > .02f) strokes.Foul(a.Pos, (1.1f + b.Data.Enemies[a.Type].Radius * 1.6f) * Mathf.Lerp(.6f, 1, f), 1, .7f * f); }
        }

        public void End()
        {
            if (count > 0) { strandData.SetData(strands, 0, 0, count); Graphics.RenderMeshPrimitives(new RenderParams(strand) { matProps = strandBlock, worldBounds = everywhere, shadowCastingMode = ShadowCastingMode.On }, tube, 0, count); }
            if (stares > 0) { eyeData.SetData(eyes, 0, 0, stares); Graphics.RenderMeshPrimitives(new RenderParams(eye) { matProps = eyeBlock, worldBounds = everywhere, shadowCastingMode = ShadowCastingMode.Off }, quad, 0, stares); }
        }

        /// <summary>The skin of one rigid piece of a body.</summary>
        public void Coat(Skin s, in Matrix4x4 at, float amount, float seed, float thick, Color flash, MaterialPropertyBlock block)
        {
            if (amount <= .01f) return; block.SetFloat("_Amount", amount); block.SetFloat("_Seed", seed); block.SetFloat("_Thick", thick); block.SetFloat("_Grain", 2.6f / Mathf.Max(.8f, s.Size)); block.SetVector("_Flash", flash); block.SetFloat("_Crack", Cracks);
            Graphics.RenderMesh(new RenderParams(skin) { matProps = block, shadowCastingMode = ShadowCastingMode.On }, s.Mesh, 0, at);
        }

        /// <summary>What grows at one of the places of a skin. At: from the resting body into the world. Fury: 0 calm, 1 while it attacks. Drag: how fast it is carried along.</summary>
        public void Sprout(Skin s, int k, in Matrix4x4 at, float amount, float seed, float size, float thick, float fury, Vector3 drag, bool stare = false)
        {
            float order = (k + .35f) / s.At.Length, grown = Mathf.SmoothStep(0, 1, (amount * 1.12f - order) / .22f); if (grown <= 0) return; var root = at.MultiplyPoint3x4(s.At[k]); var way = at.MultiplyVector(s.Out[k]).normalized; root += way * (thick * .55f); float own = Mathf.Repeat(seed * 3.7f + k * .618f, 1);
            if (stare && s.Eye[k] && stares < Stares) eyes[stares++] = new Strand { root = root, dir = way, len = size * (.23f + .15f * own) * (.4f + .6f * grown), wide = thick * .9f + size * .06f, lash = Mathf.Clamp01(grown * 1.6f - .5f) * (.8f + .3f * fury), seed = own * 9 + k };
            else if (count < Most) strands[count++] = new Strand { root = root - way * (size * .06f), dir = (way + Vector3.up * .75f - Vector3.ClampMagnitude(drag * .11f, 1.5f)).normalized, len = size * (.75f + 1.25f * own * own) * grown * (1 + .55f * fury), wide = size * (.055f + .06f * Mathf.Repeat(own * 7.3f, 1)) * (.35f + .65f * grown), phase = own * 40, lash = fury, sag = .05f + .30f * Mathf.Repeat(own * 5.1f, 1), seed = own };
            if (dt > 0 && rng.Value < dt * .55f * grown) Drip(root, size * rng.Range(.05f, .12f));
        }

        /// <summary>A drop lets go and stains the ground where it lands.</summary>
        void Drip(Vector3 from, float size) { size = Mathf.Clamp(size, .05f, .16f); float fall = Mathf.Sqrt(Mathf.Max(.02f, from.y) / 7.4f); fx.Drop(from, Vector3.down * .3f, size, fall); if (falling.Count < 160) falling.Add((now + fall, new Vector3(from.x, 0, from.z), size)); }

        /// <summary>A stroke tears ooze off: lumps fly and burst on the ground. They dry there without taking any colour.</summary>
        public void Tear(Vector3 at, Vector3 way, int n, float power)
        {
            for (int k = 0; k < n; k++) { var v = (way * rng.Range(.5f, 3.4f) + new Vector3(rng.Range(-3f, 3f), rng.Range(1.6f, 6f), rng.Range(-3f, 3f))) * power; float g = 14.7f, time = (v.y + Mathf.Sqrt(v.y * v.y + 2 * g * Mathf.Max(.1f, at.y))) / g, size = rng.Range(.07f, .20f); fx.Drop(at, v, size, time); if (falling.Count < 160) falling.Add((now + time, new Vector3(at.x + v.x * time, 0, at.z + v.z * time), size)); }
        }

        // ------------------------------------------------------------ models
        /// <summary>Fewer places for small things. Sit: which bones ooze may grow from, all if there is none.</summary>
        public Skin Of(Mesh m, int places, System.Predicate<int> sit = null)
        {
            if (skins.TryGetValue(m, out var s)) return s; float size = m.bounds.extents.magnitude, edge = Mathf.Max(.06f, size * .085f); var v = new List<Vector3>(); var n = new List<Vector3>(); var bone = new List<int>(); var seam = new Dictionary<(Vector3Int, int), int>(); var p = m.vertices; var normal = m.normals; var weight = m.boneWeights; var uv = new List<Vector2>(); m.GetUVs(1, uv); var map = new int[p.Length];
            for (int k = 0; k < p.Length; k++) { int b = weight.Length > 0 ? weight[k].boneIndex0 : uv.Count > 0 ? (int)uv[k].x : 0; var key = (Vector3Int.RoundToInt(p[k] * 800), b); if (!seam.TryGetValue(key, out map[k])) { seam[key] = map[k] = v.Count; v.Add(p[k]); n.Add(Vector3.zero); bone.Add(b); } n[map[k]] += normal[k]; }
            var tri = new List<int>(); foreach (int t in m.triangles) tri.Add(map[t]); for (int pass = 0; pass < 3; pass++) if (!Finer(v, n, bone, ref tri, edge)) break; for (int k = 0; k < n.Count; k++) n[k] = n[k].sqrMagnitude > 1e-6f ? n[k].normalized : Vector3.up;
            var mesh = new Mesh { name = m.name + " ooze", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); var white = new Color[v.Count]; System.Array.Fill(white, Color.white); mesh.colors = white; mesh.SetUVs(1, bone.ConvertAll(b => new Vector2(b, 0))); mesh.SetTriangles(tri, 0); mesh.bounds = m.bounds; mesh.UploadMeshData(true);
            s = new Skin { Mesh = mesh, Size = size }; Spread(s, v, n, bone, places, sit); return skins[m] = s;
        }

        /// <summary>Cuts every edge that is too long in half.</summary>
        static bool Finer(List<Vector3> v, List<Vector3> n, List<int> bone, ref List<int> tri, float edge)
        {
            var half = new Dictionary<(int, int), int>(); var next = new List<int>(tri.Count * 2); bool any = false;
            int Middle(int a, int b) { if ((v[a] - v[b]).sqrMagnitude < edge * edge) return -1; var key = a < b ? (a, b) : (b, a); if (half.TryGetValue(key, out int m)) return m; m = v.Count; v.Add((v[a] + v[b]) * .5f); n.Add((n[a].normalized + n[b].normalized) * .5f); bone.Add(bone[a]); return half[key] = m; }
            void Add(int a, int b, int c) { next.Add(a); next.Add(b); next.Add(c); }
            for (int k = 0; k < tri.Count; k += 3)
            {
                int a = tri[k], b = tri[k + 1], c = tri[k + 2], x = Middle(a, b), y = Middle(b, c), z = Middle(c, a); if (x < 0 && y < 0 && z < 0) { Add(a, b, c); continue; } any = true;
                int cuts = (x < 0 ? 0 : 1) + (y < 0 ? 0 : 1) + (z < 0 ? 0 : 1); while (cuts == 1 && x < 0 || cuts == 2 && z >= 0) { (a, b, c) = (b, c, a); (x, y, z) = (y, z, x); }      // turned so that the first edge is cut, and the second too if two are
                if (y >= 0 && z >= 0) { Add(a, x, z); Add(x, b, y); Add(z, y, c); Add(x, y, z); } else if (y >= 0) { Add(x, b, y); Add(a, x, y); Add(a, y, c); } else { Add(a, x, c); Add(x, b, c); }
            }
            tri = next; return any;
        }

        /// <summary>Picks places as far from each other as possible, rather above and behind than in the face.</summary>
        static void Spread(Skin s, List<Vector3> v, List<Vector3> n, List<int> bone, int places, System.Predicate<int> sit)
        {
            var near = new float[v.Count]; for (int k = 0; k < near.Length; k++) near[k] = sit != null && !sit(bone[k]) ? 0 : 1e6f; var pick = new List<int>(); var mid = s.Mesh.bounds.center; int next = 0; float best = -1e9f; for (int k = 0; k < near.Length; k++) { float w = v[k].y - Mathf.Abs(v[k].z - mid.z); if (near[k] > 0 && w > best) { best = w; next = k; } }
            while (pick.Count < places) { pick.Add(next); var at = v[next]; best = 0; int from = next; for (int k = 0; k < near.Length; k++) { near[k] = Mathf.Min(near[k], (v[k] - at).sqrMagnitude); float w = near[k] * (1 + .6f * n[k].y - .5f * Mathf.Max(0, n[k].z)); if (w > best) { best = w; next = k; } } if (next == from) break; }
            s.At = pick.ConvertAll(k => v[k]).ToArray(); s.Out = pick.ConvertAll(k => n[k]).ToArray(); s.Bone = pick.ConvertAll(k => bone[k]).ToArray(); s.Eye = new bool[pick.Count]; int left = Mathf.Max(1, pick.Count / 5); float low = s.Mesh.bounds.center.y + s.Mesh.bounds.extents.y * .1f; for (int k = 1; k < pick.Count && left > 0; k++) if (s.At[k].y > low && s.Out[k].y is > -.3f and < .8f) { s.Eye[k] = true; left--; }
        }

        static Mesh Tube()
        {
            const int R = 16, S = 6; var v = new List<Vector3>(); var t = new List<int>(); for (int k = 0; k <= R; k++) for (int a = 0; a < S; a++) { float w = a * Mathf.PI * 2 / S; v.Add(new Vector3(Mathf.Cos(w), Mathf.Sin(w), k / (float)R)); if (k == R) continue; int i = k * S + a, j = k * S + (a + 1) % S; t.Add(i); t.Add(j); t.Add(i + S); t.Add(j); t.Add(j + S); t.Add(i + S); }
            var m = new Mesh { name = "Strand" }; m.SetVertices(v); m.SetTriangles(t, 0); return m;
        }

        static Mesh Quad() { var m = new Mesh { name = "Eye" }; m.vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) }; m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; return m; }
    }
}
