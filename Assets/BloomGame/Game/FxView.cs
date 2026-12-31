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
            var m = ps.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 3200; m.gravityModifier = gravity; m.playOnAwake = false; m.loop = true;
            var e = ps.emission; e.enabled = false; var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(.12f, 1), new Keyframe(1, 0)));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.maxParticleSize = .07f;      // nothing that drifts past the camera may hide the fight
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

        /// <summary>One heavy drop of ooze.</summary>
        public void Drop(Vector3 at, Vector3 vel, float size, float fall) => drops.Emit(new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size * 1.6f, startLifetime = fall * 1.5f, startColor = new Color(.055f, .045f, .07f) }, 1);

        public void Petals(Vector3 at, float radius, Pigment p, int n)
        {
            var c = p == Pigment.W ? new Color(1, .93f, .78f) : Look.Of(p); n = Mathf.CeilToInt(n * Amount);
            for (int k = 0; k < n; k++)
            {
                float a = rng.Range(0, 6.28f), r = radius * Mathf.Sqrt(rng.Value); petals.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(Mathf.Cos(a) * r, rng.Range(.2f, 1.6f), Mathf.Sin(a) * r), velocity = new Vector3(Mathf.Cos(a) * 2.2f, rng.Range(1.2f, 4.2f), Mathf.Sin(a) * 2.2f), startSize = rng.Range(.09f, .19f), startLifetime = rng.Range(.9f, 2.2f), startColor = Color.Lerp(c, Color.white, rng.Value * .3f), rotation = rng.Range(0f, 360f) }, 1);
            }
        }

        /// <summary>One petal on the wind.</summary>
        public void Blow(Vector3 at, Vector3 wind, Pigment p) => petals.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(rng.Range(-1.5f, 1.5f), rng.Range(-.6f, .9f), rng.Range(-1.5f, 1.5f)), velocity = wind * rng.Range(.7f, 1.3f) + Vector3.up * rng.Range(-.2f, .7f), startSize = rng.Range(.24f, .44f), startLifetime = rng.Range(2.4f, 4f), startColor = Color.Lerp(Look.Of(p), Color.white, rng.Value * .25f), rotation = rng.Range(0f, 360f) }, 1);

        public void Arrow(in SimEvent e, float now) => shots.Add(new Shot { A = e.Pos, B = e.Dir, T0 = now, Dur = e.Count / 60f });

        public void Draw(Battle b, Chapter chapter, Camera cam, float now, float ahead)
        {
            v.Clear(); uv.Clear(); ex.Clear(); col.Clear(); tri.Clear();
            for (int k = 0; k < b.Count; k++)
            {
                ref var a = ref b.Agents[k]; if (a.State != AgentState.Attack) continue; var d = b.Data.Enemies[a.Type]; float t = a.T + ahead * 60; if (d.Style == Style.Drum) continue; var r = b.Reach(a); bool runs = d.Style is Style.Pounce or Style.Roll; if (t > (runs ? d.Windup + d.Active : r.Lands + 8)) continue;
                float p = Mathf.Clamp01(t / (runs ? d.Windup : r.Lands)), vis = Mathf.Clamp01(t / 10), ask = (float)(d.Blow == Core.Blow.Plain ? Ask.Meet : d.Blow == Core.Blow.Heavy ? Ask.Dodge : Ask.Leave); var f = Hero.Dir(r.Yaw);
                if (r.Shape == Zone.Disc) Quad(r.Pos, f, r.Size, r.Size, p, 0, vis, ask); else Quad(r.Pos + f * (r.Size * .5f + .2f), f, runs ? r.Width : r.Width * .73f, r.Size * .5f, p, 1, vis * .8f, ask);
            }
            bool spray = now > sprayed + .033f; if (spray || now < sprayed) sprayed = now;
            foreach (var h in b.Hazards)
            {
                int first = col.Count; float t = h.T + ahead * 60; if (h.T < 0) continue; float p = Mathf.Clamp01(t / h.Windup), vis = Mathf.Clamp01(t / 12) * (!h.Live ? 1 : h.EndSize > 0 ? Mathf.Clamp01((1 - h.Strike) * 6) : 1 - .7f * h.Strike), flag = (float)h.Ask; var f = Hero.Dir(h.Yaw);
                switch (h.Shape)
                {
                    case Zone.Wave: if (h.Live) Quad(h.Pos + f * (h.Size * h.Strike + 1.2f), f, h.Width, 1.3f, 1, 1, vis * .7f, flag); else Quad(h.Pos + f * (h.Size * .25f), f, h.Width, h.Size * .25f, p, 1, vis * .55f, flag); break;      // where it rises, then its edge
                    case Zone.Lane: Quad(h.Pos + f * (h.Size * .5f), f, h.Width, h.Size * .5f, p, 1, vis, flag); break;
                    case Zone.Fan: Quad(h.Pos, f, h.Size, h.Size, p, 2, vis, flag, h.Width * .5f * Mathf.Deg2Rad); break;
                    case Zone.Ring: float far = Mathf.Max(h.Size, h.EndSize) + h.Width; Quad(h.Pos, h.Gap > 0 ? Hero.Dir(h.GapYaw) : Vector3.forward, far, far, p, 3, vis, flag + h.Gap / 360 * .9f, h.Reach, h.Width); break;
                    default: Quad(h.Pos, Vector3.forward, h.Size, h.Size, p, 0, vis, flag); break;
                }
                if (spray && h.Live && h.Shape == Zone.Wave) for (int k = 0; k < 9; k++) Splash(h.Pos + f * (h.Size * h.Strike + .6f) + Hero.Dir(h.Yaw + 90) * (Random.Range(-1f, 1f) * h.Width) + Vector3.up * 1.3f, f, rng.Value < .5f ? Pigment.W : h.Tint == Pigment.None ? Pigment.K : h.Tint, 1, .8f);
                if (spray && h.Live && h.Shape == Zone.Ring && h.EndSize > 0) for (int k = 0; k < 7; k++) { float turn = (h.Gap * .5f + Random.value * (360 - h.Gap)) + h.GapYaw; var way = Hero.Dir(turn); Splash(h.Pos + way * h.Reach + Vector3.up * .2f, way * (h.EndSize > h.Size ? .6f : -.6f), h.Tint == Pigment.None ? Pigment.K : h.Tint, 2, .9f); }      // the ring is a wave
                if (h.Tint != Pigment.None) { var c = Look.Of(h.Tint).linear; for (int k = first; k < col.Count; k++) { c.a = col[k].a; col[k] = c; } }
            }
            if (chapter != null && b.Boss is not { Dead: false }) foreach (var s in chapter.Sites) Sign(s, cam, now);
            warnings.Clear();
            if (v.Count > 0)
            {
                warnings.SetVertices(v); warnings.SetUVs(0, uv); warnings.SetUVs(1, ex); warnings.SetColors(col); warnings.SetTriangles(tri, 0);
                Graphics.RenderMesh(new RenderParams(warn) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 900) }, warnings, 0, Matrix4x4.identity);
            }
            for (int k = shots.Count - 1; k >= 0; k--)
            {
                var s = shots[k]; float u = (now - s.T0) / s.Dur; if (u > 2.4f) { shots.RemoveAt(k); continue; }
                Vector3 At(float x) => Vector3.Lerp(s.A, s.B, x) + Vector3.up * (Mathf.Sin(x * Mathf.PI) * .8f); float c = Mathf.Clamp(u, 0, 1); var at = At(c); var dir = At(Mathf.Min(c, .98f) + .02f) - At(Mathf.Min(c, .98f));
                Graphics.RenderMesh(new RenderParams(ink) { worldBounds = new Bounds(at, Vector3.one * 4) }, arrow, 0, Matrix4x4.TRS(at, Quaternion.LookRotation(dir), Vector3.one * 1.5f));
            }
        }

        public static Color Tint(Site s) => s.Pigment != Pigment.None ? Look.Of(s.Pigment) : s.Def.kind switch { "serpent" => Look.Of(Pigment.T), "wolf" => Look.Of(Pigment.Y), _ => Look.Ink };

        /// <summary>What can be seen from far away: the signal fires beside the war banners and at the General's gate, mist over the Serpent's basin, moonlight where the Wolf waits. Only a well that is being fought for has a ring, because standing in it matters.</summary>
        void Sign(Site s, Camera cam, float now)
        {
            if (s.State is SiteState.Hidden or SiteState.Done) return; var c = Tint(s).linear; if (s.Def.kind == "well" && s.State != SiteState.Open) { c.a = s.State == SiteState.Waiting ? 1 : .45f; int from = col.Count; Quad(s.Pos, Vector3.forward, s.Def.radius, s.Def.radius, s.Hold, 4, 1); for (int k = from; k < col.Count; k++) col[k] = c; return; }
            switch (s.Def.kind)
            {
                case "banner": c.a = .95f; Smoke(s.Pos + Fire, c, 46, 3.4f, cam); break;
                case "general": for (int k = -1; k < 2; k += 2) { c = Look.Of(Pigment.R).linear * .55f; c.a = 1; Smoke(s.Pos + new Vector3(k * 11, 1.4f, 12), c, 60, 4.6f, cam); } break;
                case "serpent": c = Look.Of(Pigment.W).linear; c.a = .85f; for (int k = 0; k < 3; k++) Smoke(s.Pos + Hero.Dir(k * 120 + 20) * 13, c, 40, 8, cam); break;
                case "wolf": c = Look.Of(Pigment.Y).linear; c.a = .6f; Smoke(s.Pos + Vector3.forward * 6, c, 70, 7, cam); break;
            }
        }

        public static readonly Vector3 Fire = new(-3.4f, 1.3f, 1.6f);      // where the brazier stands beside a banner

        void Smoke(Vector3 at, Color c, float high, float wide, Camera cam)
        {
            var to = at - cam.transform.position; to.y = 0; float m = to.magnitude; if (m < 3) return; c.a *= Mathf.Clamp01((m - 3) / 9); var side = new Vector3(to.z, 0, -to.x) / m * (wide * (1 + m * .004f)); var lean = new Vector3(.22f, 0, .10f) * high; int i = v.Count;
            for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -1 : 1, y = k < 2 ? 0 : 1; v.Add(at + side * x + (Vector3.up * high + lean) * y); uv.Add(new Vector4(x, y * 2 - 1, 0, 5)); ex.Add(new Vector4(high, wide, 0, at.x * .37f + at.z)); col.Add(c); }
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
