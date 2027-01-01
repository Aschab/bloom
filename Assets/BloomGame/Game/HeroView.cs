using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace BloomGame
{
    /// <summary>Poses Sumi from simulation state. Attack clips are stretched so the swing always matches the real hit window.</summary>
    public sealed class HeroView
    {
        readonly Transform root, head, hips; readonly ArtCatalog art; readonly Dictionary<string, int> index = new();
        PlayableGraph graph; AnimationMixerPlayable mixer; readonly AnimationClipPlayable[] clips; readonly float[] weight;
        sealed class Ghost { public Mesh[] Meshes; public Matrix4x4[] At; public readonly MaterialPropertyBlock Block = new(); public Color Color; public float Born = -10, Dur; }
        readonly Ghost[] ghosts = new Ghost[10]; readonly Renderer[] body; readonly Material ghostMat; int nextGhost;
        readonly Material mat, cloth, ribbon, glass, glassCloth; readonly List<Strand> strands = new(); readonly GameObject halo; readonly List<SkinnedMeshRenderer> twins = new(); Mesh brush; Vector3 tip, up; string acting; float acted;
        float loop, divine, flash, ground, lean, fade; int current = -1; string oneShot; float oneShotT;
        public Vector3 Position => root.position;
        public Transform Brush { get; }
        /// <summary>Whether she carries her brush, and whether water below her shows her.</summary>
        public bool Armed = true, Mirror;
        /// <summary>Feet put down so far. Even: the left one.</summary>
        public int Steps => Mathf.FloorToInt(ground * 2);
        /// <summary>Seconds until the next foot comes down, and from one foot to the other. Infinite while she does not walk.</summary>
        public float Due { get; private set; } public float Stride { get; private set; }
        const float Pace = 1.3846f;      // metres she covers in one turn of the walk. In the dark that makes 156 steps a minute, two for every beat of her song
        public Material Skin => mat; public Material Glass => glass;
        public Vector3 Tip => Armed ? Brush.TransformPoint(tip) : root.position + Vector3.up * 1.1f;
        /// <summary>From the bristles up the handle.</summary>
        public Vector3 Shaft => Armed ? Brush.TransformDirection(-up).normalized : Vector3.up;
        public Vector3 Hand(bool right) => (right ? rightHand : leftHand).position; readonly Transform rightHand, leftHand;
        /// <summary>Holds a pose of a scene until it is let go with null.</summary>
        public void Act(string clip) { if (clip == acting) return; acting = clip; acted = 0; }

        public HeroView(ArtCatalog a)
        {
            art = a; var go = Object.Instantiate(a.girl); go.name = "Girl"; root = go.transform;
            mat = new Material(a.inkGirl); cloth = new Material(a.inkTwoSided);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; }
            mat.SetFloat("_Keep", 1); cloth.SetFloat("_Keep", 1); ribbon = new Material(cloth); ribbon.SetFloat("_Keep", 2); glass = Reflect(mat); glassCloth = Reflect(ribbon); body = go.GetComponentsInChildren<Renderer>(); ghostMat = new Material(a.inkGirl); ghostMat.SetFloat("_Keep", 1); ghostMat.SetShaderPassEnabled("SRPDefaultUnlit", false); ghostMat.SetShaderPassEnabled("ShadowCaster", false);
            for (int k = 0; k < ghosts.Length; k++) ghosts[k] = new Ghost { Meshes = System.Array.ConvertAll(body, r => r is SkinnedMeshRenderer ? new Mesh { name = "Ghost" } : r.GetComponent<MeshFilter>().sharedMesh), At = new Matrix4x4[body.Length] };
            head = Find("Head"); hips = Find("Hips"); Brush = Find("Weapon"); rightHand = Find("RightHand"); leftHand = Find("LeftHand");
            foreach (var r in body) if (r is SkinnedMeshRenderer s) { var t = new GameObject("Reflection").AddComponent<SkinnedMeshRenderer>(); t.transform.SetParent(s.transform, false); t.sharedMesh = s.sharedMesh; t.bones = s.bones; t.rootBone = s.rootBone; t.sharedMaterial = glass; t.updateWhenOffscreen = true; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.enabled = false; twins.Add(t); brush ??= Cut(s); }
            var an = go.GetComponent<Animator>(); if (!an) an = go.AddComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Girl"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, a.girlClips.Length); clips = new AnimationClipPlayable[a.girlClips.Length]; weight = new float[clips.Length];
            for (int k = 0; k < clips.Length; k++) { clips[k] = AnimationClipPlayable.Create(graph, a.girlClips[k].clip); graph.Connect(clips[k], 0, mixer, k); index[a.girlClips[k].name] = k; }
            AnimationPlayableOutput.Create(graph, "out", an).SetSourcePlayable(mixer); graph.Play();
            Play("Idle", 0, 1000); graph.Evaluate();

            // the bones look along -Z: behind her is +Z here
            var red = new Color(.81f, .20f, .15f); var hair = new Color(.11f, .10f, .125f);
            foreach (float x in new[] { -.03f, .03f }) strands.Add(new Strand(head, new Vector3(x, .185f, .135f), 12, .115f, .055f, red, .35f, ribbon, x * 40));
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
            float gait = 0; foreach (var t in twins) t.enabled = Mirror; acted += dt; if (acting != null) Play(acting, Mathf.Min(acted, (art.girlClips[index[acting]].count - 1) / 30f), 7);
            else switch (h.Mode)
            {
                case HeroMode.Strike:
                    var d = h.Strike; var info = art.girlClips[index[d.clip]]; float t = h.StrikeT, f;
                    if (t <= h.S) f = info.marks[0] * t / h.S; else if (t <= h.S + d.A) f = Mathf.Lerp(info.marks[0], info.marks[1], (t - h.S) / d.A); else f = Mathf.Lerp(info.marks[1], info.marks[2], (t - h.S - d.A) / h.R);
                    Play(d.clip, f / 30, 22); break;
                case HeroMode.Dodge: Play("Dodge", h.ModeT / 60f, 30); break;
                case HeroMode.Surf: Play("Surf", loop, 12); break;
                case HeroMode.Hurt: Play("Hit", h.ModeT / 60f, 40); break;
                case HeroMode.Dead: Play("Death", Mathf.Min(h.ModeT / 60f, 1.5f), 14); break;
                default:
                    if (oneShot != null) Play(oneShot, oneShotT, 25);
                    else if (!h.Grounded) Play("Fall", loop, 8);
                    else if (v > 8.6f) { ground += v * dt / (gait = 5.4f); Play("Sprint", Mathf.Repeat(ground, 1) * .5f, 9); }
                    else if (v > (Armed ? .6f : 3.4f)) { ground += v * dt / (gait = 4.2f); Play("Run", Mathf.Repeat(ground, 1) * .6f, 14); }
                    else if (v > .3f) { ground += v * dt / (gait = Pace); Play("Walk", Mathf.Repeat(ground, 1), 7); }
                    else if (Armed) Play("Idle", loop, 11); else Play("Calm", loop, 5);
                    break;
            }
            Stride = gait > 0 ? gait * .5f / v : float.PositiveInfinity; Due = gait > 0 ? (1 - Mathf.Repeat(ground * 2, 1)) * Stride : Stride; float sum = 0;
            for (int k = 0; k < weight.Length; k++) { weight[k] = Mathf.MoveTowards(weight[k], k == current ? 1 : 0, fade * dt); sum += weight[k]; }
            for (int k = 0; k < weight.Length; k++) mixer.SetInputWeight(k, weight[k] / Mathf.Max(sum, .001f));
            var clip = art.girlClips[current]; if (clip.loop) clips[current].SetTime(Mathf.Repeat((float)clips[current].GetTime(), clip.count / 30f));
            graph.Evaluate(); Brush.localScale = Vector3.one * (Armed ? 1 : 1e-4f);

            float turn = Mathf.DeltaAngle(root.eulerAngles.y, h.Yaw); lean = Mathf.Lerp(lean, Mathf.Clamp(-turn * (h.Mode == HeroMode.Surf ? 2.2f : .5f), -26, 26), 1 - Mathf.Exp(-dt * 9));
            float yaw = Mathf.LerpAngle(root.eulerAngles.y, h.Yaw, 1 - Mathf.Exp(-dt * 32));
            float hover = Mathf.SmoothStep(0, .18f, divine) * (1 + .3f * Mathf.Sin(loop * 2.4f));
            root.SetPositionAndRotation(pos + Vector3.up * hover, Quaternion.Euler(0, yaw, lean));
            divine = Mathf.MoveTowards(divine, h.IsDivine ? 1 : 0, dt * 2.5f); flash = Mathf.Max(0, flash - dt * 6);
            mat.SetFloat("_Divine", divine); cloth.SetFloat("_Divine", divine); float blank = h.Mercy <= 0 || h.Mode == HeroMode.Dead ? 0 : Mathf.Clamp01(h.Mercy / 10f) * (Store.Settings.flashes ? Mathf.SmoothStep(.12f, .92f, .5f + .5f * Mathf.Sin(loop * 30)) : .6f); var white = new Color(1, 1, 1, Mathf.Max(flash, blank)); mat.SetColor("_Flash", white); cloth.SetColor("_Flash", white);      // after a hit her colours leave and only paper and ink remain
            halo.SetActive(divine > .05f); halo.transform.localScale = Vector3.one * Mathf.SmoothStep(0, 1, divine); halo.transform.rotation = Quaternion.Euler(0, yaw, loop * 18);
            foreach (var s in strands) s.Update(flat, dt, divine, Mirror ? glassCloth : null);
        }

        /// <summary>The same material as it looks from under the water: upside down, drawn before the ground, without outline or shadow.</summary>
        public static Material Reflect(Material m)
        {
            var g = new Material(m) { renderQueue = 1970 }; g.SetFloat("_Mirror", 1); g.SetFloat("_Cull", m.HasFloat("_Cull") && m.GetFloat("_Cull") < .5f ? 0 : 1); foreach (var pass in new[] { "SRPDefaultUnlit", "ShadowCaster", "DepthOnly" }) g.SetShaderPassEnabled(pass, false); return g;
        }

        /// <summary>Takes the brush alone out of the model, as it lies in the bone that carries it.</summary>
        Mesh Cut(SkinnedMeshRenderer s)
        {
            int bone = System.Array.IndexOf(s.bones, Brush); if (bone < 0) return null; var w = s.sharedMesh.boneWeights; var tris = s.sharedMesh.triangles; var keep = new List<int>(); var move = s.sharedMesh.bindposes[bone]; for (int k = 0; k < tris.Length; k += 3) if (On(tris[k]) && On(tris[k + 1]) && On(tris[k + 2])) { keep.Add(tris[k]); keep.Add(tris[k + 1]); keep.Add(tris[k + 2]); }
            if (keep.Count == 0) return null; bool On(int i) => w[i].boneIndex0 == bone && w[i].weight0 > .9f; var v = s.sharedMesh.vertices; var n = s.sharedMesh.normals; var c = s.sharedMesh.colors; var u = s.sharedMesh.uv; var map = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nc = new List<Color>(); var nu = new List<Vector2>();
            for (int k = 0; k < keep.Count; k++) { int i = keep[k]; if (!map.TryGetValue(i, out int j)) { map[i] = j = nv.Count; nv.Add(move.MultiplyPoint3x4(v[i])); nn.Add(move.MultiplyVector(n[i]).normalized); nc.Add(c[i]); nu.Add(u[i]); } keep[k] = j; }
            var m = new Mesh { name = "Brush alone" }; m.SetVertices(nv); m.SetNormals(nn); m.SetColors(nc); m.SetUVs(0, nu); m.SetTriangles(keep, 0); m.RecalculateBounds(); var b = m.bounds; var e = b.extents; int axis = e.x > e.y && e.x > e.z ? 0 : e.y > e.z ? 1 : 2; tip = Vector3.zero; tip[axis] = Mathf.Abs(b.max[axis]) > Mathf.Abs(b.min[axis]) ? b.max[axis] : b.min[axis]; up = tip.normalized; return m;
        }

        /// <summary>Her brush without her, bristles down in the water at this place.</summary>
        public void Stand(Vector3 at, float turn)
        {
            float size = Brush.parent ? Brush.parent.lossyScale.x : 1; var m = Matrix4x4.TRS(at, Quaternion.Euler(0, turn, 0) * Quaternion.FromToRotation(up, Vector3.down), Vector3.one * size) * Matrix4x4.Translate(-tip); var where = new Bounds(at + Vector3.up, Vector3.one * 6);
            Graphics.RenderMesh(new RenderParams(mat) { worldBounds = where, receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On }, brush, 0, m); if (Mirror) Graphics.RenderMesh(new RenderParams(glass) { worldBounds = where }, brush, 0, m);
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

        public void Update(Vector3 vel, float dt, float divine, Material below = null)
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
            Graphics.RenderMesh(new RenderParams(mat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true, worldBounds = mesh.bounds }, mesh, 0, Matrix4x4.identity); if (below) Graphics.RenderMesh(new RenderParams(below) { worldBounds = mesh.bounds }, mesh, 0, Matrix4x4.identity);
        }
    }
}
