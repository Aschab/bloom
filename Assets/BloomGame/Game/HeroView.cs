using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace BloomGame
{
    /// <summary>Poses the girl from simulation state. Attack clips are stretched so the swing always matches the real hit window.</summary>
    public sealed class HeroView
    {
        readonly Transform root, head, hips; readonly ArtCatalog art; readonly Dictionary<string, int> index = new();
        PlayableGraph graph; AnimationMixerPlayable mixer; readonly AnimationClipPlayable[] clips; readonly float[] weight;
        sealed class Ghost { public Mesh[] Meshes; public Matrix4x4[] At; public readonly MaterialPropertyBlock Block = new(); public Color Color; public float Born = -10, Dur; }
        readonly Ghost[] ghosts = new Ghost[10]; readonly Renderer[] body; readonly Material ghostMat; int nextGhost;
        readonly Material mat, cloth; readonly List<Strand> strands = new(); readonly GameObject halo;
        float loop, divine, flash, ground, lean, fade; int current = -1; string oneShot; float oneShotT;
        public Vector3 Position => root.position;
        public Transform Brush { get; }

        public HeroView(ArtCatalog a)
        {
            art = a; var go = Object.Instantiate(a.girl); go.name = "Girl"; root = go.transform;
            mat = new Material(a.inkGirl); cloth = new Material(a.inkTwoSided);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; }
            mat.SetFloat("_Keep", 1); cloth.SetFloat("_Keep", 1); body = go.GetComponentsInChildren<Renderer>(); ghostMat = new Material(a.inkGirl); ghostMat.SetFloat("_Keep", 1); ghostMat.SetShaderPassEnabled("SRPDefaultUnlit", false); ghostMat.SetShaderPassEnabled("ShadowCaster", false);
            for (int k = 0; k < ghosts.Length; k++) ghosts[k] = new Ghost { Meshes = System.Array.ConvertAll(body, r => r is SkinnedMeshRenderer ? new Mesh { name = "Ghost" } : r.GetComponent<MeshFilter>().sharedMesh), At = new Matrix4x4[body.Length] };
            head = Find("Head"); hips = Find("Hips"); Brush = Find("Weapon");
            var an = go.GetComponent<Animator>(); if (!an) an = go.AddComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Girl"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, a.girlClips.Length); clips = new AnimationClipPlayable[a.girlClips.Length]; weight = new float[clips.Length];
            for (int k = 0; k < clips.Length; k++) { clips[k] = AnimationClipPlayable.Create(graph, a.girlClips[k].clip); graph.Connect(clips[k], 0, mixer, k); index[a.girlClips[k].name] = k; }
            AnimationPlayableOutput.Create(graph, "out", an).SetSourcePlayable(mixer); graph.Play();
            Play("Idle", 0, 1000); graph.Evaluate();

            // the bones look along -Z: behind her is +Z here
            var red = new Color(.81f, .20f, .15f); var hair = new Color(.11f, .10f, .125f);
            foreach (float x in new[] { -.03f, .03f }) strands.Add(new Strand(head, new Vector3(x, .185f, .135f), 12, .115f, .055f, red, .35f, cloth, x * 40));
            foreach (float x in new[] { -.03f, 0, .03f }) strands.Add(new Strand(head, new Vector3(x, .20f, .125f), 7, .072f, .085f, hair, 1.1f, cloth, x * 60));
            foreach (float x in new[] { -.05f, .05f }) strands.Add(new Strand(hips, new Vector3(x, .19f, .095f), 6, .09f, .06f, red, .8f, cloth, x * 30));
            halo = new GameObject("Halo", typeof(MeshFilter), typeof(MeshRenderer)); halo.transform.SetParent(head, false); halo.transform.localPosition = new Vector3(0, .16f, .16f);
            halo.GetComponent<MeshFilter>().sharedMesh = Halo(); var hm = new Material(a.inkTwoSided); hm.SetColor("_Flash", new Color(1, .80f, .38f, .85f)); hm.SetFloat("_Outline", .004f); halo.GetComponent<MeshRenderer>().sharedMaterial = hm; halo.SetActive(false);

            Transform Find(string n) { foreach (var t in go.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return root; }
        }

        public void Dispose() { graph.Destroy(); foreach (var s in strands) s.Dispose(); }

        /// <summary>Leaves the girl's shape behind in ink. At: where, when that is not where she stands.</summary>
        public void Trace(Color c, float now, float dur, Vector3? at = null)
        {
            var g = ghosts[nextGhost]; nextGhost = (nextGhost + 1) % ghosts.Length; g.Color = c.linear; g.Born = now; g.Dur = dur; var shift = Matrix4x4.Translate((at ?? root.position) - root.position);
            for (int k = 0; k < body.Length; k++) { if (body[k] is SkinnedMeshRenderer s) s.BakeMesh(g.Meshes[k], true); g.At[k] = shift * body[k].transform.localToWorldMatrix; }
        }

        public void DrawGhosts(float now)
        {
            foreach (var g in ghosts)
            {
                float u = (now - g.Born) / Mathf.Max(g.Dur, .01f); if (u < 0 || u >= 1) continue; var c = g.Color; c.a = 1; g.Block.SetColor("_Wash", c); c.a = 0; g.Block.SetColor("_Flash", c); g.Block.SetFloat("_Dissolve", Mathf.Lerp(.30f, 1, u * u));
                for (int k = 0; k < g.At.Length; k++) Graphics.RenderMesh(new RenderParams(ghostMat) { matProps = g.Block, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, worldBounds = new Bounds(g.At[k].GetPosition(), Vector3.one * 6) }, g.Meshes[k], 0, g.At[k]);
            }
        }

        public void Flash(float f) => flash = Mathf.Max(flash, f);
        public void OneShot(string clip) { oneShot = clip; oneShotT = 0; }

        void Play(string clip, float seconds, float speed)
        {
            int k = index[clip]; current = k; clips[k].SetTime(seconds); fade = speed;
        }

        public void Update(Hero h, Vector3 pos, float dt)
        {
            var flat = new Vector3(h.Vel.x, 0, h.Vel.z); float v = flat.magnitude; loop += dt;
            if (oneShot != null)
            {
                var c = art.girlClips[index[oneShot]]; oneShotT += dt;
                if (oneShotT * 30 >= c.count || h.Mode is HeroMode.Strike or HeroMode.Dodge or HeroMode.Surf or HeroMode.Dead || (oneShot == "Land" && v > 3)) oneShot = null;
            }
            switch (h.Mode)
            {
                case HeroMode.Strike:
                    var d = h.Strike; var info = art.girlClips[index[d.clip]]; float t = h.StrikeT, f;
                    if (t <= d.S) f = info.marks[0] * t / d.S; else if (t <= d.S + d.A) f = Mathf.Lerp(info.marks[0], info.marks[1], (t - d.S) / d.A); else f = Mathf.Lerp(info.marks[1], info.marks[2], (t - d.S - d.A) / d.R);
                    Play(d.clip, f / 30, 22); break;
                case HeroMode.Dodge: Play("Dodge", h.ModeT / 60f, 30); break;
                case HeroMode.Surf: Play("Surf", loop, 12); break;
                case HeroMode.Hurt: Play("Hit", h.ModeT / 60f, 40); break;
                case HeroMode.Dead: Play("Death", Mathf.Min(h.ModeT / 60f, 1.5f), 14); break;
                default:
                    if (oneShot != null) Play(oneShot, oneShotT, 25);
                    else if (!h.Grounded) Play("Fall", loop, 8);
                    else if (v > 8.6f) { ground += v * dt / 5.4f; Play("Sprint", Mathf.Repeat(ground, 1) * .5f, 9); }
                    else if (v > .6f) { ground += v * dt / 4.2f; Play("Run", Mathf.Repeat(ground, 1) * .6f, 14); }
                    else Play("Idle", loop, 11);
                    break;
            }
            float sum = 0;
            for (int k = 0; k < weight.Length; k++) { weight[k] = Mathf.MoveTowards(weight[k], k == current ? 1 : 0, fade * dt); sum += weight[k]; }
            for (int k = 0; k < weight.Length; k++) mixer.SetInputWeight(k, weight[k] / Mathf.Max(sum, .001f));
            var clip = art.girlClips[current]; if (clip.loop) clips[current].SetTime(Mathf.Repeat((float)clips[current].GetTime(), clip.count / 30f));
            graph.Evaluate();

            float turn = Mathf.DeltaAngle(root.eulerAngles.y, h.Yaw); lean = Mathf.Lerp(lean, Mathf.Clamp(-turn * (h.Mode == HeroMode.Surf ? 2.2f : .5f), -26, 26), 1 - Mathf.Exp(-dt * 9));
            float yaw = Mathf.LerpAngle(root.eulerAngles.y, h.Yaw, 1 - Mathf.Exp(-dt * 32));
            float hover = Mathf.SmoothStep(0, .18f, divine) * (1 + .3f * Mathf.Sin(loop * 2.4f));
            root.SetPositionAndRotation(pos + Vector3.up * hover, Quaternion.Euler(0, yaw, lean));
            divine = Mathf.MoveTowards(divine, h.IsDivine ? 1 : 0, dt * 2.5f); flash = Mathf.Max(0, flash - dt * 6);
            mat.SetFloat("_Divine", divine); cloth.SetFloat("_Divine", divine); float blank = h.Mercy <= 0 || h.Mode == HeroMode.Dead ? 0 : Mathf.Clamp01(h.Mercy / 10f) * (Store.Settings.flashes ? Mathf.SmoothStep(.12f, .92f, .5f + .5f * Mathf.Sin(loop * 30)) : .6f); var white = new Color(1, 1, 1, Mathf.Max(flash, blank)); mat.SetColor("_Flash", white); cloth.SetColor("_Flash", white);      // after a hit her colours leave and only paper and ink remain
            halo.SetActive(divine > .05f); halo.transform.localScale = Vector3.one * Mathf.SmoothStep(0, 1, divine); halo.transform.rotation = Quaternion.Euler(0, yaw, loop * 18);
            foreach (var s in strands) s.Update(flat, dt, divine);
        }

        static Mesh Halo()
        {
            var v = new List<Vector3>(); var t = new List<int>(); const int n = 40;
            void Bar(Vector2 a, Vector2 b, float w) { var s = new Vector2(-(b - a).y, (b - a).x).normalized * w; int i = v.Count; v.Add(a - s); v.Add(a + s); v.Add(b + s * .4f); v.Add(b - s * .4f); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            for (int k = 0; k < n; k++) { float a = k * Mathf.PI * 2 / n, b = (k + 1) * Mathf.PI * 2 / n; Bar(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * .27f, new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * .27f, .008f); }
            for (int k = 0; k < 16; k++) { float a = k * Mathf.PI / 8; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Bar(d * .30f, d * (k % 2 == 0 ? .44f : .36f), .008f); }
            var m = new Mesh { name = "Halo" }; m.SetVertices(v); m.SetTriangles(t, 0); m.SetColors(v.ConvertAll(_ => new Color(.92f, .70f, .28f, .2f))); m.RecalculateNormals(); return m;
        }
    }

    /// <summary>A verlet ribbon: hair, headband or sash.</summary>
    public sealed class Strand
    {
        readonly Transform anchor; readonly Vector3 offset; readonly Vector3[] p, q, verts; readonly float seg, width, weight, phase; readonly Mesh mesh; readonly Material mat; bool init; float time;

        public Strand(Transform a, Vector3 o, int n, float segment, float w, Color c, float heavy, Material m, float ph)
        {
            anchor = a; offset = o; seg = segment; width = w; weight = heavy; mat = m; phase = ph; p = new Vector3[n]; q = new Vector3[n]; verts = new Vector3[n * 2];
            mesh = new Mesh { name = "Strand" }; mesh.MarkDynamic(); var cols = new Color[n * 2]; var tri = new int[(n - 1) * 6]; System.Array.Fill(cols, new Color(c.r, c.g, c.b, .5f));
            for (int k = 0; k < n - 1; k++) { int i = k * 2, t = k * 6; tri[t] = i; tri[t + 1] = i + 1; tri[t + 2] = i + 2; tri[t + 3] = i + 1; tri[t + 4] = i + 3; tri[t + 5] = i + 2; }
            mesh.vertices = verts; mesh.colors = cols; mesh.triangles = tri;
        }

        public void Dispose() => Object.Destroy(mesh);

        public void Update(Vector3 vel, float dt, float divine)
        {
            var a = anchor.TransformPoint(offset); time += dt;
            if (!init || (a - p[0]).magnitude > 3) { init = true; for (int k = 0; k < p.Length; k++) p[k] = q[k] = a + anchor.forward * (k * seg * .5f) + Vector3.down * (k * seg * .6f); }
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 90), 1, 4); float h = dt / steps;
            for (int s = 0; s < steps && dt > 0; s++)
            {
                p[0] = Vector3.Lerp(p[0], a, (s + 1f) / steps);
                for (int k = 1; k < p.Length; k++)
                {
                    float w = Mathf.Sin(time * 5.2f + k * .7f + phase) + .5f * Mathf.Sin(time * 9.1f + k * 1.1f);
                    var wind = -vel * .9f / weight + new Vector3(.8f, 0, .4f) * (w * 2.4f / weight) + Vector3.up * (w * .8f);
                    var acc = Vector3.down * (9f * weight * (1 - divine * .75f)) + wind; var v = (p[k] - q[k]) * .955f; q[k] = p[k]; p[k] += v + acc * (h * h * 1.6f);
                }
                for (int it = 0; it < 4; it++) for (int k = 1; k < p.Length; k++) { var d = p[k] - p[k - 1]; float m = d.magnitude; if (m < 1e-5f) continue; var c = d * ((m - seg) / m); if (k == 1) p[k] -= c; else { p[k] -= c * .5f; p[k - 1] += c * .5f; } }
            }
            for (int k = 0; k < p.Length; k++)
            {
                var dir = p[Mathf.Min(k + 1, p.Length - 1)] - p[Mathf.Max(k - 1, 0)]; var side = Vector3.Cross(dir, Vector3.up + anchor.right * .4f).normalized;
                float u = (float)k / (p.Length - 1), w = width * (weight > 1 ? Mathf.Sin((.18f + u * .82f) * Mathf.PI) + .05f : Mathf.Lerp(.7f, 1.2f, u));
                verts[k * 2] = p[k] - side * w; verts[k * 2 + 1] = p[k] + side * w;
            }
            mesh.vertices = verts; mesh.RecalculateNormals(); mesh.bounds = new Bounds(a, Vector3.one * 8);
            Graphics.RenderMesh(new RenderParams(mat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true, worldBounds = mesh.bounds }, mesh, 0, Matrix4x4.identity);
        }
    }
}
