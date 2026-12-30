using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>Ink drops, petals, enemy warnings and arrows.</summary>
    public sealed class FxView
    {
        readonly ParticleSystem drops, petals; readonly Material warn, ink; readonly Mesh warnings = new() { name = "Warnings" }, arrow; Rng rng = new(5);
        readonly List<Vector3> v = new(); readonly List<Vector4> uv = new(), ex = new(); readonly List<Color> col = new(); readonly List<int> tri = new();
        float sprayed; struct Shot { public Vector3 A, B; public float T0, Dur; } readonly List<Shot> shots = new();
        public float Amount = 1;

        public FxView(ArtCatalog art)
        {
            warn = art.warning; ink = art.ink; warnings.MarkDynamic(); drops = Make("Drops", art.drop, 1.5f, true); petals = Make("Petals", art.petal, .10f, false);
            arrow = new Mesh { name = "Arrow" }; var p = new[] { new Vector3(-.02f, 0, -.5f), new Vector3(.02f, 0, -.5f), new Vector3(0, .035f, -.5f), new Vector3(0, 0, .6f) }; arrow.vertices = p; arrow.triangles = new[] { 0, 1, 3, 1, 2, 3, 2, 0, 3, 0, 2, 1 }; arrow.colors = new[] { Color.black, Color.black, Color.black, Color.white }; arrow.RecalculateNormals();
        }

        static ParticleSystem Make(string name, Material mat, float gravity, bool stretch)
        {
            var ps = new GameObject(name).AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 2500; m.gravityModifier = gravity; m.playOnAwake = false; m.loop = true;
            var e = ps.emission; e.enabled = false; var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(.12f, 1), new Keyframe(1, 0)));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .028f; r.lengthScale = 1; }
            else { var n = ps.noise; n.enabled = true; n.strength = .9f; n.frequency = .5f; var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-4, 4); }
            ps.Play(); return ps;
        }

        public void Splash(Vector3 at, Vector3 dir, Pigment p, int n, float power)
        {
            var c = Look.Of(p == Pigment.None ? Pigment.K : p); n = Mathf.CeilToInt(n * Amount);
            for (int k = 0; k < n; k++)
            {
                var vel = dir * rng.Range(1f, 7f) * power + new Vector3(rng.Range(-3.2f, 3.2f), rng.Range(1.5f, 7.5f), rng.Range(-3.2f, 3.2f)) * power;
                drops.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(rng.Range(-.3f, .3f), rng.Range(.5f, 1.4f), rng.Range(-.3f, .3f)), velocity = vel, startSize = rng.Range(.05f, .17f), startLifetime = rng.Range(.35f, .8f), startColor = Color.Lerp(c, Look.Ink, rng.Value * .45f) }, 1);
            }
        }

        public void Petals(Vector3 at, float radius, Pigment p, int n)
        {
            var c = p == Pigment.W ? new Color(1, .93f, .78f) : Look.Of(p); n = Mathf.CeilToInt(n * Amount);
            for (int k = 0; k < n; k++)
            {
                float a = rng.Range(0, 6.28f), r = radius * Mathf.Sqrt(rng.Value); petals.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(Mathf.Cos(a) * r, rng.Range(.2f, 1.6f), Mathf.Sin(a) * r), velocity = new Vector3(Mathf.Cos(a) * 2.2f, rng.Range(1.2f, 4.2f), Mathf.Sin(a) * 2.2f), startSize = rng.Range(.09f, .19f), startLifetime = rng.Range(.9f, 2.2f), startColor = Color.Lerp(c, Color.white, rng.Value * .3f), rotation = rng.Range(0f, 360f) }, 1);
            }
        }

        public void Arrow(in SimEvent e, float now) => shots.Add(new Shot { A = e.Pos, B = e.Dir, T0 = now, Dur = e.Count / 60f });

        public void Draw(Battle b, Chapter chapter, Camera cam, float now, float ahead)
        {
            v.Clear(); uv.Clear(); ex.Clear(); col.Clear(); tri.Clear();
            for (int k = 0; k < b.Count; k++)
            {
                ref var a = ref b.Agents[k]; if (a.State != AgentState.Attack) continue; var d = b.Data.Enemies[a.Type]; float t = a.T + ahead * 60; if (t > d.Windup + d.Active + (d.Range > 10 ? 10 : 0)) continue;
                float p = Mathf.Clamp01(t / d.Windup), vis = Mathf.Clamp01(t / 10); var f = Hero.Dir(a.Yaw);
                if (d.Range > 10) Quad(a.Mark, Vector3.forward, 1.25f, 1.25f, p, 0, vis);
                else if (d.Cost > 1) Quad(a.Pos + f * 2.2f, f, d.Range, d.Range, p, 0, vis);
                else Quad(a.Pos + f * (d.Range * .5f + .3f), f, .62f, d.Range * .5f, p, 1, vis * .8f);
            }
            bool spray = now > sprayed + .033f; if (spray || now < sprayed) sprayed = now;
            foreach (var h in b.Hazards)
            {
                int first = col.Count; float t = h.T + ahead * 60; if (h.T < 0) continue; float p = Mathf.Clamp01(t / h.Windup), vis = Mathf.Clamp01(t / 12) * (!h.Live ? 1 : h.EndSize > 0 ? Mathf.Clamp01((1 - h.Strike) * 6) : 1 - .7f * h.Strike), flag = h.Mirror ? 2 : h.Low ? 1 : 0; var f = Hero.Dir(h.Yaw);
                switch (h.Shape)
                {
                    case Zone.Lane: Quad(h.Pos + f * (h.Size * .5f), f, h.Width, h.Size * .5f, p, 1, vis, flag); break;
                    case Zone.Fan: Quad(h.Pos, f, h.Size, h.Size, p, 2, vis, flag, h.Width * .5f * Mathf.Deg2Rad); break;
                    case Zone.Ring: float far = Mathf.Max(h.Size, h.EndSize) + h.Width; Quad(h.Pos, h.Gap > 0 ? Hero.Dir(h.GapYaw) : Vector3.forward, far, far, p, 3, vis, flag + h.Gap / 360 * .9f, h.Reach, h.Width); break;
                    default: Quad(h.Pos, Vector3.forward, h.Size, h.Size, p, 0, vis, flag); break;
                }
                if (spray && h.Live && h.Shape == Zone.Ring && h.EndSize > 0) for (int k = 0; k < 7; k++) { float turn = (h.Gap * .5f + Random.value * (360 - h.Gap)) + h.GapYaw; var way = Hero.Dir(turn); Splash(h.Pos + way * h.Reach + Vector3.up * .2f, way * (h.EndSize > h.Size ? .6f : -.6f), h.Tint == Pigment.None ? Pigment.B : h.Tint, 2, .9f); }      // the ring is a wave
                if (h.Tint != Pigment.None) { var c = Look.Of(h.Tint).linear; for (int k = first; k < col.Count; k++) { c.a = col[k].a; col[k] = c; } }
            }
            if (chapter != null) foreach (var s in chapter.Sites) Place(s, b, cam);
            warnings.Clear();
            if (v.Count > 0)
            {
                warnings.SetVertices(v); warnings.SetUVs(0, uv); warnings.SetUVs(1, ex); warnings.SetColors(col); warnings.SetTriangles(tri, 0);
                Graphics.RenderMesh(new RenderParams(warn) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 300) }, warnings, 0, Matrix4x4.identity);
            }
            for (int k = shots.Count - 1; k >= 0; k--)
            {
                var s = shots[k]; float u = (now - s.T0) / s.Dur; if (u > 2.4f) { shots.RemoveAt(k); continue; }
                Vector3 At(float x) => Vector3.Lerp(s.A, s.B, x) + Vector3.up * (Mathf.Sin(x * Mathf.PI) * .8f); float c = Mathf.Clamp(u, 0, 1); var at = At(c); var dir = At(Mathf.Min(c, .98f) + .02f) - At(Mathf.Min(c, .98f));
                Graphics.RenderMesh(new RenderParams(ink) { worldBounds = new Bounds(at, Vector3.one * 4) }, arrow, 0, Matrix4x4.TRS(at, Quaternion.LookRotation(dir), Vector3.one * 1.5f));
            }
        }

        public static Color Tint(Site s) => s.Pigment != Pigment.None ? Look.Of(s.Pigment) : s.Def.kind switch { "serpent" => Look.Of(Pigment.T), "wolf" => Look.Of(Pigment.Y), _ => Look.Ink };

        /// <summary>A ring on the ground and a tall brush stroke above every place that can be entered.</summary>
        void Place(Site s, Battle b, Camera cam)
        {
            if (b.Boss is { Dead: false } || s.State is SiteState.Hidden or SiteState.Done || s.State == SiteState.Fighting && s.Def.kind != "well") return; var c = Tint(s).linear; float r = s.Def.radius; bool open = s.State != SiteState.Fighting;
            c.a = open ? 1 : .45f; int from = col.Count; Quad(s.Pos, Vector3.forward, r, r, s.Hold, 4, 1); for (int k = from; k < col.Count; k++) col[k] = c; if (!open) return;
            var to = s.Pos - cam.transform.position; to.y = 0; float m = to.magnitude; if (m < 4) return; var side = new Vector3(to.z, 0, -to.x) / m * (2.2f + m * .012f); int i = v.Count; c.a = Mathf.Clamp01((m - 14) / 14) * .8f;
            for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -1 : 1, y = k < 2 ? -1 : 1; v.Add(s.Pos + side * x + Vector3.up * ((y + 1) * 21)); uv.Add(new Vector4(x, y, 0, 5)); ex.Add(new Vector4(0, 0, 0, s.Def.x * .37f + s.Def.z)); col.Add(c); }
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
        }

        void Quad(Vector3 c, Vector3 f, float w, float l, float progress, float shape, float vis, float flag = 0, float extra = 0, float band = 0)
        {
            c.y = .06f; var s = new Vector3(f.z, 0, -f.x); int i = v.Count;
            for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -1 : 1, y = k < 2 ? -1 : 1; v.Add(c + s * (x * w) + f * (y * l)); uv.Add(new Vector4(x, y, progress, shape)); ex.Add(new Vector4(w, band > 0 ? band : l, flag, extra)); col.Add(new Color(1, 1, 1, vis)); }
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
        }
    }
}
