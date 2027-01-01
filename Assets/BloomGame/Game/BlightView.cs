using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>What a guardian does with the Blight out in the field: the strands that feed the General, the Serpent's river, the drops between the dragons, the Moth's table, the Weaver's threads, the Monk's pearls.</summary>
    public sealed partial class BlightView
    {
        readonly ArtCatalog art; readonly GooView goo; readonly FxView fx; readonly Material flat, glow; readonly Mesh rope = Shapes.Limb("Rope", 1, 7), ball = Shapes.Ball(10, d => (1, new Color(.8f, .8f, .8f)), "Pearl"), lump = Shapes.Lump(), puddle = Shapes.Disc("Puddle", 0, .22f), ring = Shapes.Disc("Ring", .93f, 0, 60), halo = Shapes.Halo(); readonly List<MaterialPropertyBlock> blocks = new(), coats = new(); readonly float[] shown = new float[Serpent.Most]; int used, coated; float now, owed; Boss last; Rng rng = new(41); Camera cam;

        public BlightView(ArtCatalog a, GooView g, FxView f) { art = a; goo = g; fx = f; flat = new Material(a.ink); flat.SetFloat("_Cull", 0); flat.SetFloat("_Keep", 1); glow = new Material(a.light); glow.SetFloat("_Kind", 4); }

        static readonly Color black = new(.035f, .028f, .045f);
        void Piece(Mesh m, in Matrix4x4 at, Color c, float light = 0, bool shadow = true, Material mat = null)
        {
            if (used == blocks.Count) blocks.Add(new MaterialPropertyBlock()); var b = blocks[used++]; b.Clear(); var l = c.linear; b.SetVector("_Wash", Look.Wash(new Color(c.r, c.g, c.b, 1))); b.SetVector("_Flash", new Vector4(l.r, l.g, l.b, light)); Graphics.RenderMesh(new RenderParams(mat ? mat : flat) { matProps = b, shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true }, m, 0, at);
        }
        void Coat(Mesh m, in Matrix4x4 at, float amount, float seed, float size, int places = 5) { if (coated == coats.Count) coats.Add(new MaterialPropertyBlock()); var s = goo.Of(m, places); goo.Coat(s, at, amount, seed, .12f, default, coats[coated++]); for (int k = 0; k < s.At.Length; k++) goo.Sprout(s, k, at, amount, seed, size, .1f * size, .6f, Vector3.zero); }
        void Halo(Vector3 at, float size, Color c) { if (used == blocks.Count) blocks.Add(new MaterialPropertyBlock()); var b = blocks[used++]; b.Clear(); b.SetColor("_Tint", c); Graphics.RenderMesh(new RenderParams(glow) { matProps = b }, halo, 0, Matrix4x4.TRS(at, cam.transform.rotation, Vector3.one * size)); }

        /// <summary>A strand between two points that hangs down in the middle. Beads of Blight run along it towards its end.</summary>
        void Strand(Vector3 a, Vector3 b, float sag, float thick, Color c, float light, int n, float runs = 0)
        {
            Vector3 On(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (4 * u * (1 - u) * sag) + Vector3.up * (.06f * Mathf.Sin(u * 9 + now * 3)); for (int k = 0; k < n; k++) { var p = On(k / (float)n); var d = On((k + 1f) / n) - p; if (d.sqrMagnitude > .0001f) Piece(rope, Matrix4x4.TRS(p, Quaternion.LookRotation(d), new Vector3(thick, thick, d.magnitude * 1.03f)), k % 2 == 0 ? c : Color.Lerp(c, black, .55f), light); }
            for (int k = 0; k < runs; k++) Piece(ball, Matrix4x4.TRS(On(Mathf.Repeat(now * .5f + k / runs, 1)), Quaternion.identity, Vector3.one * (thick * 2.3f)), black);
        }

        public void Draw(Battle battle, Camera c, float time, float dt)
        {
            var b = battle.Boss; used = coated = 0; now = time; cam = c; if (b != last) { last = b; System.Array.Clear(shown, 0, shown.Length); } if (b == null || b.Dead) return; Bind(battle);
            switch (b) { case General g: Feed(g); break; case Serpent s: River(s, dt); break; case Jade j: Stream(j); break; case Moth m: Table(m, battle); break; case Weaver w: Web(w, battle.Hero); break; case Monk m: Pearls(m, dt); break; case Warden w: Field(w, battle, dt); break; case Mountain m when m.Sunk > .45f: Piece(lump, Matrix4x4.TRS(m.Pos, Quaternion.Euler(0, time * 60, 0), new Vector3(3.6f, .8f + .2f * Mathf.Sin(time * 17), 3.6f)), new Color(.20f, .16f, .15f)); break; case Eraser e when e.Doing == "inhale" && e.Beat is >= 1 and < 2: if ((owed += dt * 70) > 1) { int n = Mathf.Min(6, (int)owed); owed = 0; for (int k = 0; k < n; k++) { var from = Hero.Dir(rng.Range(0f, 360f)) * rng.Range(7f, 16f); fx.Splash(e.Pos + from + Vector3.up * rng.Range(.3f, 3f), -from.normalized, Pigment.K, 1, 2.6f); } } break; }
        }

        readonly int[] many = new int[100]; readonly Vector3[] middle = new Vector3[100];
        /// <summary>Every soldier who matters for the shell hangs on it by a thread of ink. Small groups have one each, a company has one in its middle.</summary>
        void Bind(Battle b)
        {
            if (b.Boss is not { Sealed: true, Away: false } o) return; System.Array.Clear(many, 0, 100); System.Array.Clear(middle, 0, 100); bool Own(in Agent a) => a.Group is > Battle.Guards and < 200 && !a.Ally && Battle.Hittable(a); var heart = o.Body.Count > 0 ? (Vector3)o.Body[0] + Vector3.up * .6f : o.Pos + Vector3.up * 2;
            for (int k = 0; k < b.Count; k++) { ref var a = ref b.Agents[k]; if (!Own(a)) continue; many[a.Group - 100]++; middle[a.Group - 100] += a.Pos; } for (int k = 0; k < b.Count; k++) { ref var a = ref b.Agents[k]; if (Own(a) && many[a.Group - 100] <= SignView.Few) Strand(a.Pos + Vector3.up * (1.5f * b.Data.Enemies[a.Type].Scale), heart, .5f, .045f, black, 0, 5, 1); }
            if (o is not General) for (int g = 0; g < 100; g++) if (many[g] > SignView.Few) Strand(middle[g] / many[g] + Vector3.up * 1.7f, heart, -.8f, .10f, black, 0, 7, 3);
        }

        void Feed(General g) { if (!g.Sealed) return; for (int k = 0; k < General.Companies; k++) if (g.Men[k] > 0) Strand(g.Stand[k] + Vector3.up * 1.5f, g.Pos + Vector3.up * 2.3f, g.Phase == 1 ? -.6f : -1.6f, .07f + .07f * g.Men[k] / General.Strong, black, 0, 7, 3); }

        void River(Serpent s, float dt)
        {
            for (int k = 0; k < Serpent.Most; k++)
            {
                ref var r = ref s.River[k]; shown[k] = r.Ink > 0 ? Mathf.MoveTowards(shown[k], .55f + .45f * r.Ink, dt * 1.8f) : Mathf.MoveTowards(shown[k], 0, dt * 3); if (shown[k] <= 0) continue; float big = Serpent2(k) * Mathf.SmoothStep(0, 1, shown[k]); var turn = Quaternion.Euler(0, k * 77 + Mathf.Sin(now + k) * 6, 0);
                if (r.Tone != Pigment.None) Piece(puddle, Matrix4x4.TRS(r.At + Vector3.up * .035f, turn, Vector3.one * (big * 1.17f)), Look.Of(r.Tone), .55f + .2f * Mathf.Sin(now * 5 - k * .6f), false); Piece(puddle, Matrix4x4.TRS(r.At + Vector3.up * (.055f + .004f * (k % 5)), turn, Vector3.one * big), black, 0, false); if (r.Ink > 0 && k % 2 == 0) Coat(lump, Matrix4x4.TRS(r.At + Vector3.up * .02f, turn, new Vector3(big * .72f, .16f + .05f * Mathf.Sin(now * 3 - k), big * .72f)), 1, k * 1.3f, .7f, 3);
            }
        }
        static float Serpent2(int k) => 2.15f + .25f * Mathf.Sin(k * 2.7f);

        void Stream(Jade j) { foreach (var d in j.Stream) { if (!d.On || d.U <= 0) continue; int giver = d.Back ? 1 - j.Holder : j.Holder; var c = d.Tone != Pigment.None ? Look.Of(d.Tone) : new Color(.60f, .55f, .70f); var m = Matrix4x4.TRS(d.Pos, Quaternion.Euler(now * 90, now * 140 + d.U * 300, 0), Vector3.one * .62f); Piece(ball, m, c, .5f); Coat(ball, m, d.Tone == Pigment.None ? .9f : .62f, d.U * 9 + giver, .8f, 4); if (d.Tone != Pigment.None) Halo(d.Pos, 3, new Color(c.r, c.g, c.b, .5f)); } }

        void Table(Moth m, Battle b)
        {
            foreach (var t in m.Meals) { if (!t.Set) continue; float part = Mathf.Clamp01(t.Painted / (t.Total * Moth.Enough)), beat = .5f + .5f * Mathf.Sin(now * 6); var c = part >= 1 ? Look.Of(b.Hero.LastPigment == Pigment.None ? Pigment.Y : b.Hero.LastPigment) : new Color(1, .86f, .52f); Piece(ring, Matrix4x4.TRS(t.At + Vector3.up * .07f, Quaternion.identity, Vector3.one * (4.6f + .15f * beat)), c, .8f, false); if (part > 0) Piece(ring, Matrix4x4.TRS(t.At + Vector3.up * .06f, Quaternion.identity, new Vector3(4.2f * part, 1, 4.2f * part)), c, .6f, false); Halo(t.At + Vector3.up * 3, 11 + beat, new Color(c.r, c.g, c.b, .55f)); }
        }

        void Web(Weaver w, Hero h)
        {
            var mid = w.Middle; if (w.Phase == 2) { if (!w.Tied) { return; } Strand(mid, h.Pos + Vector3.up * 1.1f, .5f, .09f, Color.Lerp(black, Look.Of(Pigment.Y), .4f + .6f * w.Winds), .3f + .5f * w.Winds, 8, 3); int loops = Mathf.CeilToInt(w.Winds * 6); for (int k = 0; k < loops; k++) for (int q = 0; q < 10; q++) { Vector3 On(int x) => mid + new Vector3(Mathf.Sin(x * .628f) * 2.1f, -.5f + k * .28f + .16f * Mathf.Sin(x * .628f + k), Mathf.Cos(x * .628f) * 2.1f); var d = On(q + 1) - On(q); Piece(rope, Matrix4x4.TRS(On(q), Quaternion.LookRotation(d), new Vector3(.08f, .08f, d.magnitude * 1.05f)), Look.Of(Pigment.Y), .5f); } return; }
            int n = w.Phase == 1 ? 4 : Weaver.Most; for (int k = 0; k < n; k++)
            {
                ref var t = ref w.Web[k]; if (w.Phase == 0) Piece(rope, Matrix4x4.TRS(new Vector3(t.End.x, 0, t.End.z), Quaternion.Euler(-90, 0, 0), new Vector3(.17f, .17f, 2.7f)), new Color(.30f, .20f, .16f)); if (t.Life <= 0) continue; var tone = w.Phase == 1 ? black : Color.Lerp(black, Look.Of(t.Tone), .88f); Strand(mid, t.End, .8f, .06f + .09f * t.Life, tone, w.Phase == 1 ? 0 : .42f, 9, 3);
                ref var u = ref w.Web[(k + 1) % n]; if (u.Life > 0) for (int q = 1; q < 3; q++) Strand(w.Knot(k, q * .3f) + Vector3.down * .5f, w.Knot((k + 1) % n, q * .3f) + Vector3.down * .5f, .3f, .035f, black, 0, 3);
            }
        }

        void Pearls(Monk m, float dt)
        {
            foreach (var p in m.Pearls)
            {
                var c = Look.Of(p.Tone); float big = p.Way == 0 ? .42f : .74f + .05f * p.Pierced; var at = Matrix4x4.TRS(p.Pos, Quaternion.Euler(p.T * 9, Hero.YawOf(p.Dir), 0), Vector3.one * big); Piece(ball, at, c, p.Way == 2 ? .9f : .6f); if (p.Way < 2) Coat(ball, at, p.Way == 0 ? .5f : .56f, p.T * .01f + 3, .8f, 4); Halo(p.Pos, (p.Way == 2 ? 6 : 3.6f) * big / .74f, new Color(c.r, c.g, c.b, .75f)); if (p.Way == 1) Piece(ring, Matrix4x4.TRS(new Vector3(p.Pos.x, .08f, p.Pos.z), Quaternion.identity, new Vector3(1.3f, 1, 1.3f)), c, .8f, false); if (p.Way == 2 && dt > 0) fx.Splash(p.Pos, -p.Dir, p.Tone, 2, .9f);
            }
        }
    }
}
