using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Flat brush marks that speak to the player: who attacks and when, where the counter will go, and the splat of every hit. Everything is one mesh, rebuilt each frame.</summary>
    public sealed class SignView
    {
        enum Kind { Who, When, Aim, Over, Glint, Splat, Puff, Cut, Guard }
        struct Dab { public Kind Kind; public Vector3 Pos, Along; public float Born, Dur, W, L, Seed; public Color Color; }

        public static readonly Color Danger = new(.80f, .05f, .04f), Leap = new(.93f, .45f, .04f), Mirror = new(.14f, .16f, .66f), Gold = new(1, .74f, .28f);
        readonly Material mat; readonly Mesh mesh = new() { name = "Signs" }; readonly Dab[] dabs = new Dab[192]; int next; Rng rng = new(21); float aim, aimIn;
        readonly List<Vector3> v = new(1024); readonly List<Vector4> uv = new(1024), ex = new(1024); readonly List<Color> col = new(1024); readonly List<int> tri = new(1536); readonly List<(float yaw, Threat t)> around = new(8);

        public SignView(ArtCatalog art) { mat = art.sign; mesh.MarkDynamic(); }

        void Add(Kind k, Vector3 at, float now, float dur, float w, float l, Color c, Vector3 along = default) { dabs[next] = new Dab { Kind = k, Pos = at, Along = along, Born = now, Dur = dur, W = w, L = l, Color = c, Seed = rng.Range(0f, 9f) }; next = (next + 1) % dabs.Length; }

        public void Clear() => System.Array.Clear(dabs, 0, dabs.Length);
        /// <summary>A star on a weapon.</summary>
        public void Glint(Vector3 at, float size, float now) => Add(Kind.Glint, at, now, .26f, size, size, Gold);
        public void Splat(Vector3 at, Color c, float size, float now, float dur = .24f) => Add(Kind.Splat, at, now, dur, size, size, c);
        public void Puff(Vector3 at, Color c, float size, float now, float dur = .34f) => Add(Kind.Puff, at, now, dur, size, size, c);
        /// <summary>A straight cut through the air.</summary>
        public void Cut(Vector3 a, Vector3 b, float width, Color c, float now, float dur) => Add(Kind.Cut, (a + b) * .5f, now, dur, width, (b - a).magnitude * .5f, c, (b - a).normalized);

        public void Draw(Battle b, Camera cam, Vector3 hero, float now, float ahead, float dt)
        {
            v.Clear(); uv.Clear(); ex.Clear(); col.Clear(); tri.Clear(); var eye = cam.transform; if (b.Hero.Mode != HeroMode.Dead) { Guard(b, hero, ahead); Threats(b, eye, hero, ahead); Aim(b, hero, dt); }
            foreach (var d in dabs)
            {
                float p = (now - d.Born) / Mathf.Max(d.Dur, .001f); if (d.Dur <= 0 || p < 0 || p >= 1) continue;
                if (d.Kind == Kind.Cut) { var side = Vector3.Cross(d.Along, d.Pos - eye.position).normalized; Quad(d.Kind, d.Pos, side, d.Along, d.W, d.L, p, d.Seed, 0, d.Color); }
                else Quad(d.Kind, d.Pos, eye.right, eye.up, d.W, d.L, p, d.Seed, 0, d.Color);
            }
            mesh.Clear(); if (v.Count == 0) return; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, ex); mesh.SetColors(col); mesh.SetTriangles(tri, 0);
            Graphics.RenderMesh(new RenderParams(mat) { worldBounds = new Bounds(hero, Vector3.one * 300) }, mesh, 0, Matrix4x4.identity);
        }

        /// <summary>A paper ring that runs out: until it is gone nothing can hurt her.</summary>
        void Guard(Battle b, Vector3 hero, float ahead)
        {
            int left = b.Hero.Mercy; if (left <= 0) return; float u = Mathf.Clamp01((left - ahead * 60) / GameData.Ticks(b.Data.Hero.mercyMs)); var c = Color.white; c.a = Mathf.Clamp01(left / 8f); Quad(Kind.Guard, new Vector3(hero.x, .08f, hero.z), Vector3.right, Vector3.forward, 1.5f, 1.5f, u, 2, 0, c);
        }

        /// <summary>A crescent for every direction an attack comes from, a dab over each attacker, and one ring that closes as the first blow arrives.</summary>
        void Threats(Battle b, Transform eye, Vector3 hero, float ahead)
        {
            around.Clear(); Threat first = default; bool any = false;
            foreach (var t in b.Threats)
            {
                if (!t.Sure || t.Left > 66) continue; float yaw = Hero.YawOf(t.From - hero); if (!any || t.Left < first.Left) { first = t; any = true; }
                if (t.Agent >= 0 && t.Agent < b.Count) { ref var a = ref b.Agents[t.Agent]; var d = b.Data.Enemies[a.Type]; float grow = Mathf.Lerp(.30f, .52f, t.Progress) * Mathf.Sqrt(d.Scale) * Mathf.Clamp01((t.Windup - t.Left) / 6f); Quad(Kind.Over, a.Pos + Vector3.up * (2.35f * d.Scale + .35f), eye.right, eye.up, grow, grow, t.Progress, a.Phase * 9, Heat(t), Of(t)); }
                int same = -1; for (int k = 0; k < around.Count; k++) if (Mathf.Abs(Mathf.DeltaAngle(around[k].yaw, yaw)) < 26) same = k; if (same < 0) { if (around.Count < 8) around.Add((yaw, t)); } else if (t.Left < around[same].t.Left) around[same] = (yaw, t);
            }
            var at = new Vector3(hero.x, .08f, hero.z); foreach (var (yaw, t) in around) { var f = Hero.Dir(yaw); var c = Of(t); c.a = Mathf.Clamp01((t.Windup - t.Left) / 8f); Quad(Kind.Who, at, new Vector3(f.z, 0, -f.x), f, 2.3f, 2.3f, Mathf.Clamp01(1 - (t.Left - ahead * 60) / 46), yaw * .1f, Heat(t), c); }
            if (any && first.Left <= 34) { var c = Of(first); c.a = Mathf.Clamp01((34 - first.Left) / 5f) * .95f; Quad(Kind.When, at, Vector3.right, Vector3.forward, 3.2f, 3.2f, 1 - (first.Left - ahead * 60) / 34, 1, Heat(first), c); }
        }

        static float Heat(in Threat t) => t.Left <= Battle.CueTicks ? 1 : .6f * t.Progress;
        static Color Of(in Threat t) => t.Low ? Leap : t.Mirror ? Mirror : Danger;

        /// <summary>While the brush holds black ink an arrow shows who the counter will reach.</summary>
        void Aim(Battle b, Vector3 hero, float dt)
        {
            var h = b.Hero; bool on = h.Ink > 0 && h.Mode is HeroMode.Free or HeroMode.Dodge or HeroMode.Surf && h.Ink > 0; if (on && aimIn <= 0) aim = h.CounterYaw; aimIn = Mathf.MoveTowards(aimIn, on ? 1 : 0, dt * 9); if (aimIn <= 0) return;
            aim = Mathf.LerpAngle(aim, h.CounterYaw, 1 - Mathf.Exp(-dt * 22)); var f = Hero.Dir(aim); const float half = 3.1f; var c = Look.Of(Pigment.K); c.a = h.Ink < 50 ? .45f + .5f * Mathf.Abs(Mathf.Sin(h.Ink * .35f)) : 1; Quad(Kind.Aim, new Vector3(hero.x, .08f, hero.z) + f * (half + .25f), new Vector3(f.z, 0, -f.x), f, .95f, half, aimIn, 3, 0, c);
        }

        void Quad(Kind kind, Vector3 c, Vector3 side, Vector3 up, float w, float l, float progress, float seed, float heat, Color tint)
        {
            int i = v.Count; float a = tint.a; tint = tint.linear; tint.a = a;
            for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -1 : 1, y = k < 2 ? -1 : 1; v.Add(c + side * (x * w) + up * (y * l)); uv.Add(new Vector4(x, y, progress, (float)kind)); ex.Add(new Vector4(w, l, seed, heat)); col.Add(tint); }
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
        }
    }
}
