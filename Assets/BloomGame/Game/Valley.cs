using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>The Valley of a Thousand Moons: scenery from Valley.json, a wild edge around it, and the inkwells that colour the land again.</summary>
    public sealed class Valley
    {
        readonly ArtCatalog art; readonly FloraView flora; readonly Transform root = new GameObject("Scenery").transform; readonly ChapterDef def; readonly Vector4[] wash = new Vector4[4]; readonly MaterialPropertyBlock[] ink; readonly Mesh disc; readonly Material sky; float eclipse; Rng rng = new(77);

        /// <summary>Middle of the river at x. The same curve is in Ground.shader.</summary>
        public static float River(float x) => -50 - 10 * Mathf.Sin(x * .03f);
        static float Stream(float z) => 30 * Mathf.Sin((z - 6) * .055f);

        public Valley(ArtCatalog a, FloraView f, ChapterDef d)
        {
            art = a; flora = f; def = d; sky = new Material(a.sky); RenderSettings.skybox = sky; ink = System.Array.ConvertAll(wash, _ => new MaterialPropertyBlock()); disc = Disc(); var r = new Rng(41);
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane); Object.Destroy(g.GetComponent<Collider>()); g.name = "Paper"; g.transform.localScale = Vector3.one * 80; g.GetComponent<Renderer>().sharedMaterial = a.ground;
            foreach (var p in d.props) Put(p.id, new Vector3(p.x, 0, p.z), p.yaw, Vector3.one * p.s);
            Vector3 Edge(float u, float outside)      // walks around the border of the map
            {
                float hx = d.halfX + outside, hz = d.halfZ + outside, t = Mathf.Repeat(u, 1) * 4; float v = (t % 1) * 2 - 1; return (int)t switch { 0 => new Vector3(v * hx, 0, hz), 1 => new Vector3(hx, 0, -v * hz), 2 => new Vector3(-v * hx, 0, -hz), _ => new Vector3(-hx, 0, v * hz) };
            }
            for (int k = 0; k < 150; k++) { var at = Edge(k / 150f + r.Range(-.002f, .002f), r.Range(5f, 13f)); if (Wet(at, 3)) continue; float s = r.Range(1.3f, 2.3f); string n = (k % 7) switch { 0 or 3 => "RockA", 5 => "RockB", 1 or 4 => "Pine", _ => "Cedar" }; Put(n, at, r.Range(0f, 360f), n[0] == 'R' ? new Vector3(s * 1.5f, s * r.Range(.9f, 1.6f), s * 1.5f) : Vector3.one * s * .85f); }
            for (int k = 0; k < 18; k++) { float a0 = k * 20 + 6; Put(k % 2 == 0 ? "MountainA" : "MountainB", Hero.Dir(a0) * r.Range(205f, 250f), a0 + 180, new Vector3(1.5f, r.Range(1.1f, 2.3f), 1.3f)); }
            for (int k = 0; k < 230; k++) { float x = r.Range(-104f, 104f); int side = r.Value < .5f ? 1 : -1; if (Mathf.Abs(x) > 7) Put("Reeds", new Vector3(x, 0, River(x) + side * r.Range(6.4f, 8.6f)), r.Range(0f, 360f), Vector3.one * r.Range(.8f, 1.4f)); }
            for (int k = 0; k < 60; k++) { float a0 = r.Range(0f, 6.283f); Put("Reeds", new Vector3(Mathf.Cos(a0) * r.Range(30f, 32.5f), 0, 62 + Mathf.Sin(a0) * r.Range(25f, 27f)), r.Range(0f, 360f), Vector3.one * r.Range(.9f, 1.5f)); }
            for (int row = 0; row < 14; row++) for (int k = 0; k < 210; k++) { var at = Edge((k + .5f) / 210, 17 + row * 2.7f); if (!Wet(at, 2) && r.Value < .96f) flora.PlaceRank(at + new Vector3(r.Range(-.3f, .3f), 0, r.Range(-.3f, .3f)), Hero.YawOf(-at), r.Range(.95f, 1.1f)); }
            Shader.SetGlobalFloat("_BloomWorld", 1); Reset(null);
        }

        static bool Wet(Vector3 p, float m) => Mathf.Abs(p.z - River(p.x)) < 6.5f + m || p.z > -50 && p.z < 60 && Mathf.Abs(p.x - Stream(p.z)) < 4 + m;

        void Put(string n, Vector3 p, float yaw, Vector3 s)
        {
            var o = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); o.transform.SetParent(root); o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); o.transform.localScale = s; o.GetComponent<MeshFilter>().sharedMesh = art.Prop(n); var m = o.GetComponent<MeshRenderer>(); m.sharedMaterial = n.StartsWith("Mountain") || n == "Reeds" ? art.inkTwoSided : art.ink; if (n == "Reeds") m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Mesh Disc()
        {
            const int n = 28; var v = new Vector3[n + 1]; var t = new int[n * 3]; var c = new Color[n + 1]; System.Array.Fill(c, new Color(1, 1, 1, 0)); for (int k = 0; k < n; k++) { float a = k * Mathf.PI * 2 / n; v[k + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); t[k * 3] = 0; t[k * 3 + 1] = (k + 1) % n + 1; t[k * 3 + 2] = k + 1; }
            var m = new Mesh { name = "Ink", vertices = v, colors = c, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// <summary>Puts the land back to how far a chapter has come.</summary>
        public void Reset(Chapter c) { int n = 0; foreach (var s in def.sites) if (s.kind == "well") { bool done = c != null && c[s.id].State == SiteState.Done; wash[n++] = new Vector4(s.x, s.z, done ? 46 : 0, (int)Pigments.Parse(s.pigment)); } eclipse = 0; }

        public void Update(Chapter c, Boss boss, float now, float dt)
        {
            int n = 0;
            foreach (var s in def.sites)
            {
                if (s.kind != "well") continue; var state = c?[s.id].State ?? SiteState.Hidden; var w = wash[n]; var p = (Pigment)(int)w.w;
                if (state == SiteState.Done && w.z < 46) { float before = w.z; w.z = Mathf.MoveTowards(w.z, 46, dt * Mathf.Lerp(26, 7, w.z / 46)); wash[n] = w; for (int k = 0; k < 9 && before < 38; k++) { var at = s.Pos + Hero.Dir(rng.Range(0f, 360f)) * Mathf.Lerp(before, w.z, rng.Value) * rng.Range(.75f, 1f); if (w.z > 3) flora.Grow(p, at, now, ref rng); } }
                float level = state == SiteState.Done ? 1 : c != null && state == SiteState.Waiting ? c[s.id].Hold : 0; var col = Color.Lerp(Look.Ink, Look.Of(p), level); ink[n].SetColor("_Tint", col.linear);
                Graphics.RenderMesh(new RenderParams(art.ink) { matProps = ink[n], receiveShadows = true }, disc, 0, Matrix4x4.TRS(s.Pos + Vector3.up * (.86f + level * .1f), Quaternion.identity, Vector3.one * 1.5f)); n++;
            }
            Shader.SetGlobalVectorArray("_BloomWash", wash);
            eclipse = Mathf.MoveTowards(eclipse, boss is Wolf { Dead: false } ? 1 : 0, dt * .5f); sky.SetFloat("_Eclipse", Mathf.SmoothStep(0, 1, eclipse));
        }
    }
}
