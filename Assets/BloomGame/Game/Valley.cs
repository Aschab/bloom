using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>The scenery of a chapter: everything in its plan, a wild edge around it, its light, and the inkwells that colour the land again.</summary>
    public sealed class Valley
    {
        const int Small = 9, Tall = 10; const float Washed = 46;      // layers for things that need not be drawn far away: small ones, and trees where the forest is closed
        readonly ArtCatalog art; readonly FloraView flora; readonly Land land = new(); readonly Transform root = new GameObject("Scenery").transform; readonly Vector4[] wash = new Vector4[4], veins = new Vector4[4]; readonly MaterialPropertyBlock[] ink; readonly Mesh disc; readonly Material sky; readonly Light sun; readonly Camera view; readonly Color daylight; readonly float bright; Plan plan; readonly List<Site> wells = new(); float eclipse, calm, moonlit; Rng rng = new(77);

        bool dim; readonly Dictionary<Vector2Int, List<CombineInstance>> bunches = new(); readonly List<Mesh> tufts = new(); readonly Material grass;

        public Valley(ArtCatalog a, FloraView f, Camera cam)
        {
            grass = new Material(a.inkTwoSided); grass.SetFloat("_Sway", 1);
            art = a; flora = f; sky = new Material(a.sky); RenderSettings.skybox = sky; ink = System.Array.ConvertAll(wash, _ => new MaterialPropertyBlock()); disc = Disc(); foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) sun = l; daylight = sun.color; bright = sun.intensity;
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane); Object.Destroy(g.GetComponent<Collider>()); g.name = "Paper"; g.transform.localScale = Vector3.one * 84; g.GetComponent<Renderer>().sharedMaterial = a.ground; view = cam;
        }

        /// <summary>In the forgotten land nothing far away is seen, so nothing far away is drawn.</summary>
        public void Dim(bool on) { if (on == dim) return; dim = on; Sight(); }
        void Sight() { bool closed = plan.Def.Closed; var far = new float[32]; far[Small] = dim ? 48 : closed ? 80 : 125; far[Tall] = dim ? 60 : closed ? 112 : 0; view.layerCullDistances = far; }

        readonly List<GameObject> flags = new(); bool flying = true; float dusk; Vector4 paper;      // his flags only stand in the way when it is not the General who fights there

        /// <summary>Builds the place unless it stands already.</summary>
        public void Build(Plan p)
        {
            if (p == plan) return; plan = p; var d = p.Def; Sight(); for (int k = root.childCount - 1; k >= 0; k--) Object.Destroy(root.GetChild(k).gameObject); flora.Bare(); land.Draw(p); Look.Mood(d); paper = Shader.GetGlobalVector("_BloomPaper"); dusk = 0; flags.Clear(); flying = true; sky.SetColor("_Sun", Look.Hex(d.sun)); sky.SetFloat("_Night", d.night); sun.color = Color.Lerp(daylight, new Color(.62f, .70f, 1), d.night); sun.intensity = bright; var r = new Rng(p.Seed * 7919 + 41);
            foreach (var m in tufts) Object.Destroy(m); tufts.Clear(); foreach (var o in p.Props) if (Leafy(o.id)) Bunch(o); else Put(o.id, new Vector3(o.x, 0, o.z), o.yaw, Vector3.one * o.s); foreach (var s in p.Sites) if (s.kind == "well") Put("Well", s.Pos, s.x < 0 ? 180 : 0, Vector3.one * 1.15f); Plant();
            Vector3 Edge(float u, float outside)      // walks around the border of the map
            {
                float hx = d.halfX + outside, hz = d.halfZ + outside, t = Mathf.Repeat(u, 1) * 4; float v = (t % 1) * 2 - 1; return (int)t switch { 0 => new Vector3(v * hx, 0, hz), 1 => new Vector3(hx, 0, -v * hz), 2 => new Vector3(-v * hx, 0, -hz), _ => new Vector3(-hx, 0, v * hz) };
            }
            bool Clear(Vector3 at, float m) => p.Wet(new Vector2(at.x, at.z)) > m && p.Off(new Vector2(at.x, at.z)) > m; int trees = (int)((d.halfX + d.halfZ) * .74f), rows = 210; string other = d.edge == "Pine" ? "Cedar" : "Pine";
            for (int k = 0; k < trees && !d.Closed; k++) { var at = Edge(k / (float)trees + r.Range(-.002f, .002f), r.Range(5f, 13f)); if (!Clear(at, 3)) continue; float s = r.Range(1.3f, 2.3f); string n = (k % 7) switch { 0 or 3 => "RockA", 5 => "RockB", 1 => other, _ => d.edge }; Put(n, at, r.Range(0f, 360f), n[0] == 'R' ? new Vector3(s * 1.5f, s * r.Range(.9f, 1.6f), s * 1.5f) : Vector3.one * s * .85f); }
            for (int k = 0; k < 20 && d.id != "prologue"; k++) { float a0 = k * 18 + 6; Put(k % 2 == 0 ? "MountainA" : "MountainB", Hero.Dir(a0) * r.Range(d.halfX + 105, d.halfX + 150), a0 + 180, new Vector3(1.6f, r.Range(1.1f, 2.4f), 1.4f)); }
            for (int row = 0; row < 14 && d.ranks > 0; row++) for (int k = 0; k < rows; k++) { var at = Edge((k + .5f) / rows, 17 + row * 2.7f); if (Clear(at, 2) && r.Value < .96f * d.ranks) flora.PlaceRank(at + new Vector3(r.Range(-.3f, .3f), 0, r.Range(-.3f, .3f)), Hero.YawOf(-at), r.Range(.95f, 1.1f)); }
        }

        void Put(string n, Vector3 p, float yaw, Vector3 s)
        {
            var o = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); o.transform.SetParent(root); o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); o.transform.localScale = s; if (n is "WarFlag" or "WarPole") flags.Add(o); o.GetComponent<MeshFilter>().sharedMesh = art.Prop(n); var m = o.GetComponent<MeshRenderer>(); if (n is "Bamboo" or "Lantern" or "RockB" or "WarPole") o.layer = Small; else if (n is "Cedar" or "GreatCedar" or "Maple" or "RockA") o.layer = Tall;
            m.sharedMaterial = n.StartsWith("Mountain") || n is "Tent" or "WarFlag" or "Bamboo" or "Maple" or "GreatCedar" ? art.inkTwoSided : art.ink;
        }

        static bool Leafy(string n) => n is "Reeds" or "Grass" or "Lily" or "Susuki" or "Fern";
        void Bunch(PropDef o) { var cell = new Vector2Int(Mathf.FloorToInt(o.x / 26), Mathf.FloorToInt(o.z / 26)); if (!bunches.TryGetValue(cell, out var l)) bunches[cell] = l = new(); l.Add(new CombineInstance { mesh = art.Prop(o.id), transform = Matrix4x4.TRS(new Vector3(o.x, 0, o.z), Quaternion.Euler(0, o.id == "Susuki" ? -35 + (o.yaw - 180) * .22f : o.yaw, 0), Vector3.one * o.s) }); }

        /// <summary>Everything soft that grows close together becomes one mesh, which the wind moves.</summary>
        void Plant()
        {
            foreach (var l in bunches.Values) { var m = new Mesh { name = "Growth", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(l.ToArray()); tufts.Add(m); var o = new GameObject("Growth", typeof(MeshFilter), typeof(MeshRenderer)) { layer = Small }; o.transform.SetParent(root); o.GetComponent<MeshFilter>().sharedMesh = m; var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = grass; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            bunches.Clear();
        }

        static Mesh Disc()
        {
            const int n = 28; var v = new Vector3[n + 1]; var t = new int[n * 3]; var c = new Color[n + 1]; System.Array.Fill(c, new Color(1, 1, 1, 0)); for (int k = 0; k < n; k++) { float a = k * Mathf.PI * 2 / n; v[k + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); t[k * 3] = 0; t[k * 3 + 1] = (k + 1) % n + 1; t[k * 3 + 2] = k + 1; }
            var m = new Mesh { name = "Ink", vertices = v, colors = c, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// <summary>Puts the land back to how far a chapter has come.</summary>
        public void Reset(Chapter c)
        {
            wells.Clear(); System.Array.Clear(wash, 0, 4); System.Array.Clear(veins, 0, 4); eclipse = 0; if (c == null) return;
            foreach (var s in c.Sites) if (s.Def.kind == "well" && wells.Count < 4) { int n = wells.Count; bool done = s.State == SiteState.Done; float all = 0; var v = c.Plan.Veins[n]; for (int k = 1; k < v.Length; k++) all += (v[k] - v[k - 1]).magnitude; wash[n] = new Vector4(s.Def.x, s.Def.z, done ? Washed : 0, (int)s.Pigment); veins[n] = new Vector4(done ? 1.1f : 0, (int)s.Pigment, all, 0); wells.Add(s); }
        }

        public void Update(Chapter c, Boss boss, float now, float dt)
        {
            for (int n = 0; n < wells.Count; n++)
            {
                var s = wells[n]; var w = wash[n]; var p = s.Pigment; bool done = s.State == SiteState.Done;
                if (done && w.z < Washed) { float before = w.z; w.z = Mathf.MoveTowards(w.z, Washed, dt * Mathf.Lerp(26, 7, w.z / Washed)); wash[n] = w; for (int k = 0; k < 9 && before < 38; k++) { var at = s.Pos + Hero.Dir(rng.Range(0f, 360f)) * Mathf.Lerp(before, w.z, rng.Value) * rng.Range(.75f, 1f); if (w.z > 3) flora.Grow(p, at, now, ref rng); } }
                if (done) veins[n].x = Mathf.MoveTowards(veins[n].x, 1.1f, dt * 16 / Mathf.Max(8, veins[n].z)); float level = done ? 1 : s.State == SiteState.Waiting ? s.Hold : 0; var col = Color.Lerp(Look.Ink, Look.Of(p), level); ink[n].SetColor("_Tint", col.linear);
                Graphics.RenderMesh(new RenderParams(art.ink) { matProps = ink[n], receiveShadows = true }, disc, 0, Matrix4x4.TRS(s.Pos + Vector3.up * (.86f + level * .1f), Quaternion.identity, Vector3.one * 1.5f));
            }
            Shader.SetGlobalVectorArray("_BloomWash", wash); Shader.SetGlobalVectorArray("_BloomVeins", veins);
            eclipse = Mathf.MoveTowards(eclipse, boss is Wolf { Dead: false, Guise: "" } ? 1 : 0, dt * .5f); sky.SetFloat("_Eclipse", Mathf.SmoothStep(0, 1, eclipse)); calm = eclipse; bool up = boss is Wolf { Guise: "moon" }; if (moonlit > 0 || up) { moonlit = Mathf.MoveTowards(moonlit, up ? 1 : 0, dt * .8f); sky.SetFloat("_Night", Mathf.Max(plan.Def.night, moonlit)); } bool deep = boss is Lantern { Sealed: true, Dying: false, Dead: false }; if (deep || dusk > 0) { dusk = Mathf.MoveTowards(dusk, deep ? 1 : 0, dt * (deep ? .6f : 2.4f)); sky.SetFloat("_Night", Mathf.Max(plan.Def.night, dusk)); Shader.SetGlobalVector("_BloomPaper", Vector4.Lerp(paper, new Vector4(.022f, .030f, .070f, paper.w), .93f * dusk)); } bool war = boss is null or General; if (war != flying) { flying = war; foreach (var f in flags) f.SetActive(war); }
            sun.intensity = bright * (1 - .12f * calm) * (1 - .42f * moonlit) * (1 - .80f * dusk);      // the moon he swallowed is out: it turns to night
        }
    }
}
