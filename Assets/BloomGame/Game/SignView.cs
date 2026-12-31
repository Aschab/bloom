using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Flat brush marks that speak to the player: who attacks and when, where the counter will go, and the splat of every hit. Everything is one mesh, rebuilt each frame.</summary>
    public sealed class SignView
    {
        enum Kind { Who, When, Aim, Over, Glint, Splat, Puff, Cut, Guard, Rage, Seal }
        struct Dab { public Kind Kind; public Vector3 Pos, Along; public float Born, Dur, W, L, Seed; public Color Color; }

        public static readonly Color Danger = new(.035f, .028f, .05f), Gold = new(1, .74f, .28f);
        readonly Material mat; readonly Mesh mesh = new() { name = "Signs" }; readonly Dab[] dabs = new Dab[192]; int next; Rng rng = new(21); float aim, aimIn;
        readonly List<Vector3> v = new(1024); readonly List<Vector4> uv = new(1024), ex = new(1024); readonly List<Color> col = new(1024); readonly List<int> tri = new(1536); readonly List<(float yaw, Threat t)> around = new(8);

        public SignView(ArtCatalog art) { mat = art.sign; mesh.MarkDynamic(); }

        void Add(Kind k, Vector3 at, float now, float dur, float w, float l, Color c, Vector3 along = default) { dabs[next] = new Dab { Kind = k, Pos = at, Along = along, Born = now, Dur = dur, W = w, L = l, Color = c, Seed = rng.Range(0f, 9f) }; next = (next + 1) % dabs.Length; }

        public void Clear() => System.Array.Clear(dabs, 0, dabs.Length);
        /// <summary>A star on a weapon.</summary>
        public void Glint(Vector3 at, float size, float now) => Add(Kind.Glint, at, now, .26f, size, size, Gold);
        public void Splat(Vector3 at, Color c, float size, float now, float dur = .24f) => Add(Kind.Splat, at, now, dur, size, size, c);
        public void Puff(Vector3 at, Color c, float size, float now, float dur = .34f) => Add(Kind.Puff, at, now, dur, size, size, c);
        /// <summary>The thorn star of a guardian who has had enough.</summary>
        public void Mark(Vector3 at, float size, float now, float dur) => Add(Kind.Rage, at, now, dur, size, size, Danger);
        /// <summary>A straight cut through the air.</summary>
        public void Cut(Vector3 a, Vector3 b, float width, Color c, float now, float dur) => Add(Kind.Cut, (a + b) * .5f, now, dur, width, (b - a).magnitude * .5f, c, (b - a).normalized);

        public void Draw(Battle b, Camera cam, Vector3 hero, float now, float ahead, float dt)
        {
            v.Clear(); uv.Clear(); ex.Clear(); col.Clear(); tri.Clear(); var eye = cam.transform; if (b.Hero.Mode != HeroMode.Dead) { Guard(b, hero, ahead); Seals(b, eye); Threats(b, eye, hero, ahead); Aim(b, hero, dt); }
            foreach (var d in dabs)
            {
                float p = (now - d.Born) / Mathf.Max(d.Dur, .001f); if (d.Dur <= 0 || p < 0 || p >= 1) continue;
                if (d.Kind == Kind.Cut) { var side = Vector3.Cross(d.Along, d.Pos - eye.position).normalized; Quad(d.Kind, d.Pos, side, d.Along, d.W, d.L, p, d.Seed, 0, d.Color); }
                else Quad(d.Kind, d.Pos, eye.right, eye.up, d.W, d.L, p, d.Seed, 0, d.Color);
            }
            mesh.Clear(); if (v.Count == 0) return; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, ex); mesh.SetColors(col); mesh.SetTriangles(tri, 0);
            Graphics.RenderMesh(new RenderParams(mat) { worldBounds = new Bounds(hero, Vector3.one * 300) }, mesh, 0, Matrix4x4.identity);
        }

        public const int Few = 6; readonly int[] many = new int[100]; readonly Vector3[] middle = new Vector3[100];
        /// <summary>A white paper seal over every soldier a guardian needs, or one large one over a whole company.</summary>
        void Seals(Battle b, Transform eye)
        {
            if (b.Boss is not { Sealed: true, Away: false }) return; System.Array.Clear(many, 0, 100); System.Array.Clear(middle, 0, 100); static bool Own(in Agent a) => a.Group is > Battle.Guards and < 200 && !a.Ally && Battle.Hittable(a);
            for (int k = 0; k < b.Count; k++) { ref var a = ref b.Agents[k]; if (!Own(a)) continue; many[a.Group - 100]++; middle[a.Group - 100] += a.Pos; } void Hang(Vector3 at, float size, float seed) { size *= Mathf.Clamp(Vector3.Distance(eye.position, at) / 15, .8f, 1.7f); Quad(Kind.Seal, at, eye.right, eye.up, size, size, 0, seed, 0, Danger); }
            for (int k = 0; k < b.Count; k++) { ref var a = ref b.Agents[k]; if (Own(a) && many[a.Group - 100] <= Few && a.State != AgentState.Attack) Hang(a.Pos + Vector3.up * (2.75f * b.Data.Enemies[a.Type].Scale + .35f), .42f, a.Phase * 9); } for (int g = 0; g < 100; g++) if (many[g] > Few) Hang(middle[g] / many[g] + Vector3.up * 4.1f, .85f, g);
        }

        /// <summary>A paper ring that runs out: until it is gone nothing can hurt her.</summary>
        void Guard(Battle b, Vector3 hero, float ahead)
        {
            int left = b.Hero.Mercy; if (left <= 0) return; float u = Mathf.Clamp01((left - ahead * 60) / GameData.Ticks(b.Data.Hero.mercyMs)); var c = Color.white; c.a = Mathf.Clamp01(left / 8f); Quad(Kind.Guard, new Vector3(hero.x, .08f, hero.z), Vector3.right, Vector3.forward, 1.5f, 1.5f, u, 2, 0, c);
        }

        /// <summary>A crescent for every direction an attack comes from, a mark over each attacker, and one ring that closes as the first blow arrives. All of it black on white, because the colours are hers. The shape says what to do: a drop, meet it. Thorns, only dodge. Arrows, leap. A crossed out seal, be somewhere else.</summary>
        void Threats(Battle b, Transform eye, Vector3 hero, float ahead)
        {
            around.Clear(); Threat first = default, main = default; bool any = false, his = false;
            foreach (var t in b.Threats)
            {
                if (!t.Sure || t.Left > 66) continue; float yaw = Hero.YawOf(t.From - hero); if (!any || t.Left < first.Left) { first = t; any = true; }
                if (t.Agent < 0 && (!his || t.Left < main.Left)) { main = t; his = true; } if (t.Agent >= 0 && t.Agent < b.Count) { ref var a = ref b.Agents[t.Agent]; var d = b.Data.Enemies[a.Type]; float grow = Mathf.Lerp(.30f, .52f, t.Progress) * Mathf.Sqrt(d.Scale) * Mathf.Clamp01((t.Windup - t.Left) / 6f); if (t.Ask != Ask.Meet) grow *= 1.35f; Quad(Kind.Over, a.Pos + Vector3.up * (2.35f * d.Scale + .35f), eye.right, eye.up, grow, grow, t.Progress, a.Phase * 9, Heat(t), Danger, t.Ask); }
                int same = -1; for (int k = 0; k < around.Count; k++) if (Mathf.Abs(Mathf.DeltaAngle(around[k].yaw, yaw)) < 26) same = k; if (same < 0) { if (around.Count < 8) around.Add((yaw, t)); } else if (t.Left < around[same].t.Left) around[same] = (yaw, t);
            }
            if (his && b.Boss is { Away: false, Dead: false } o) { var head = (o.Body.Count > 0 && o is Serpent or Dance ? (Vector3)o.Body[0] + Vector3.up * 2 : new Vector3(o.Pos.x, o.Def.high, o.Pos.z)) + Vector3.up * 1.1f; float far = Vector3.Distance(eye.position, head) / 16, grow = Mathf.Lerp(.55f, .95f, main.Progress) * Mathf.Clamp(far, .8f, 1.6f) * (Heat(main) == 1 ? 1.2f : 1); Quad(Kind.Over, head, eye.right, eye.up, grow, grow, main.Progress, 3, Heat(main), Danger, main.Ask); }
            var at = new Vector3(hero.x, .08f, hero.z); foreach (var (yaw, t) in around) { var f = Hero.Dir(yaw); var c = Danger; c.a = Mathf.Clamp01((t.Windup - t.Left) / 8f); Quad(Kind.Who, at, new Vector3(f.z, 0, -f.x), f, 2.3f, 2.3f, Mathf.Clamp01(1 - (t.Left - ahead * 60) / 46), yaw * .1f, Heat(t), c); }
            int soon = Battle.Cue(first.Ask) + 18; if (any && first.Left <= soon) { var c = Danger; c.a = Mathf.Clamp01((soon - first.Left) / 5f) * .95f; Quad(Kind.When, at, Vector3.right, Vector3.forward, 3.2f, 3.2f, 1 - (first.Left - ahead * 60) / soon, 1, Heat(first), c, first.Ask); }
        }

        static float Heat(in Threat t) => t.Left <= Battle.Cue(t.Ask) ? 1 : .6f * t.Progress;

        /// <summary>While the brush holds black ink an arrow shows who the counter will reach.</summary>
        void Aim(Battle b, Vector3 hero, float dt)
        {
            var h = b.Hero; bool on = h.Ink > 0 && h.Mode is HeroMode.Free or HeroMode.Dodge or HeroMode.Surf && h.Ink > 0; if (on && aimIn <= 0) aim = h.CounterYaw; aimIn = Mathf.MoveTowards(aimIn, on ? 1 : 0, dt * 9); if (aimIn <= 0) return;
            aim = Mathf.LerpAngle(aim, h.CounterYaw, 1 - Mathf.Exp(-dt * 22)); var f = Hero.Dir(aim); const float half = 3.1f; var c = Look.Of(Pigment.K); c.a = h.Ink < 50 ? .45f + .5f * Mathf.Abs(Mathf.Sin(h.Ink * .35f)) : 1; Quad(Kind.Aim, new Vector3(hero.x, .08f, hero.z) + f * (half + .25f), new Vector3(f.z, 0, -f.x), f, .95f, half, aimIn, 3, 0, c);
        }

        void Quad(Kind kind, Vector3 c, Vector3 side, Vector3 up, float w, float l, float progress, float seed, float heat, Color tint, Ask ask = Ask.Meet)
        {
            int i = v.Count; float a = tint.a; tint = tint.linear; tint.a = a;
            for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -1 : 1, y = k < 2 ? -1 : 1; v.Add(c + side * (x * w) + up * (y * l)); uv.Add(new Vector4(x, y, progress, (float)kind + .1f * (float)ask)); ex.Add(new Vector4(w, l, seed, heat)); col.Add(tint); }
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
        }
    }
}
