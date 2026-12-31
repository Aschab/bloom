using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>The things a guardian puts into the field (Warden.Things), drawn by their kind, and what else has to be seen on the ground to read a riddle: rings, shadows, beams, strings.</summary>
    public sealed partial class BlightView
    {
        readonly Mesh box = Shapes.Box(), leaf = Shapes.Petal("Leaf", .42f, .30f), horn = Shapes.Limb("Horn", .06f, 8), wheel = Shapes.Turned("Wheel", new[] { new Vector2(0, -.5f), new Vector2(1, -.5f), new Vector2(1, .5f), new Vector2(0, .5f) }, 24, (h, a) => .55f + .3f * h + .1f * Mathf.Sin(a * 50)), gem = Shapes.Turned("Gem", new[] { new Vector2(0, -1), new Vector2(.52f, -.35f), new Vector2(.60f, .15f), new Vector2(.34f, .62f), new Vector2(0, 1) }, 6, (h, a) => .6f + .4f * Mathf.Abs(Mathf.Sin(a * 9.42f))); Mesh rock; float puff;
        static readonly Color wood = new(.42f, .30f, .22f), gold = new(1, .80f, .36f), stoneGrey = new(.62f, .60f, .62f), ghostly = new(.93f, .92f, .88f);

        void Rod(Vector3 a, Vector3 b, float thick, Color c, float light = 0, Mesh m = null) { var d = b - a; if (d.sqrMagnitude > .0001f) Piece(m ? m : rope, Matrix4x4.TRS(a, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .95f ? Vector3.forward : Vector3.up), new Vector3(thick, thick, d.magnitude)), c, light); }
        void Ring(Vector3 at, float r, Color c, float light = .7f) => Piece(ring, Matrix4x4.TRS(new Vector3(at.x, .075f, at.z), Quaternion.identity, new Vector3(r, 1, r)), c, light, false);
        void Pool(Vector3 at, float r, Color c, float light, int seed, float high = .05f) => Piece(puddle, Matrix4x4.TRS(new Vector3(at.x, high + .003f * (seed % 7), at.z), Quaternion.Euler(0, seed * 77, 0), new Vector3(r, 1, r)), c, light, false);
        static Color Clear(Color c, float a) { c.a = a; return c; }

        void Field(Warden w, Battle b, float dt)
        {
            rock ??= art.Prop("RockA"); bool tick = dt > 0 && (puff += dt) > .05f; if (tick) puff = 0; if (w.Guise != "") { Swirl(w, b.Hero.Pos, tick); if (w.Away) { foreach (var t in w.Things) if (!t.Gone && t.Is == Kind.Shot) Thing(w, t, tick); return; } } foreach (var t in w.Things) if (!t.Gone) Thing(w, t, tick); if (!w.Sealed) return;
            switch (w)
            {
                case Bell x: { float near = Mathf.Clamp01(x.Nearing); if (near > 0) { Ring(x.Pos, Mathf.Lerp(9, 2.9f, near), near > .82f ? Look.Of(Pigment.R) : gold, .5f + .5f * near); Ring(x.Pos, 2.9f, gold, .5f); } break; }
                case Falcon x: Shadow(x); break;
                case Sundial x when x.Phase < 2: { var far = x.Home + Hero.Dir(x.Hand) * Sundial.Ring; for (int k = 0; k < 9; k++) Pool(Vector3.Lerp(x.Home, far, (k + .5f) / 9), 1.15f - .07f * k, black, 0, k); break; }
                case Peony x: { for (int k = 0; k < Peony.Petals; k++) if (x.Phase == 1 && x.Open_[k] <= 0) Pool(x.Pos + Hero.Dir(x.Turn + k * 60) * 4.6f, .9f, Look.Of(x.Tone[k]), .6f, k); break; }
                case Hand x: Strings(x, b); break;
                case Bride x when x.Phase == 1: Ring(x.Pos, 3.2f, Color.Lerp(Look.Of(Pigment.T), Look.Of(Pigment.O), x.Warm), .4f + .5f * x.Warm); break;
                case Brothers x when x.Phase < 2: Pool((x.Man[0] + x.Man[1]) * .5f, .55f, gold, .7f, 3); break;
                case Hill x when x.Phase == 2: Ring(x.Noise, 1.1f + .4f * Mathf.Repeat(now, 1), Look.Of(Pigment.Y), .8f); break;
                case Hill x when x.Phase == 0 && x.Inhales: { float u = x.Air / (float)Hill.In; Ring(x.Pos, Mathf.Lerp(8, 3.6f, u), Look.Of(Pigment.W), .9f); if (tick) { var from = Hero.Dir(rng.Range(0f, 360f)) * 7; fx.Splash(x.Pos + from + Vector3.up, -from.normalized, Pigment.W, 1, 1.6f); } break; }
                case Wind x: if (tick) for (int k = 0; k < 2; k++) { float a = rng.Range(0f, 360f), r = rng.Range(1f, 3.2f); fx.Splash(x.Pos + Hero.Dir(a) * r + Vector3.up * rng.Range(.2f, 3f), Hero.Dir(a + 100), k == 0 ? Pigment.G : Pigment.K, 1, 1.2f); } Ring(x.Pos, 2.3f + .2f * Mathf.Sin(now * 6), Color.Lerp(black, Look.Of(x.Dress), x.Seen), .25f + .4f * x.Seen); break;
                case Caravan x: for (int k = 1; k < Caravan.Wagons; k++) if (x.Life[k] > 0) Rod(x.At(k) + Hero.Dir(x.Way - k * Caravan.Gap + 90) * 1.4f + Vector3.up * .9f, x.At(k - 1) - Hero.Dir(x.Way - (k - 1) * Caravan.Gap + 90) * 1.3f + Vector3.up * .9f, .07f, wood); break;
                case Dance x when x.Phase == 2: Ring(x.Pos + Hero.Dir(x.Yaw) * 1.4f, 1.3f, Look.Of(Pigment.R), .5f); break;
                case Carp x when x.Phase == 0 && x.Speed > 4 && tick: fx.Splash(x.Pos - Hero.Dir(x.Yaw) * 1.8f + Vector3.up * .3f, -Hero.Dir(x.Yaw) + Vector3.up * .6f, Pigment.B, 3, 1.4f); break;
            }
        }

        /// <summary>A guardian that has become paint: two brushstrokes that wind around each other, and in them the pieces it is made of.</summary>
        void Swirl(Warden w, Vector3 her, bool tick)
        {
            float grown = Mathf.Clamp01(w.Melt) * Mathf.Lerp(.3f, 1, Flat(w.Pos - her).magnitude / 6), high = Mathf.Min(w.Def.high, 5.5f) + .6f; var c = Look.Of(w.Def.Pigment is Pigment.K or Pigment.None ? Pigment.P : w.Def.Pigment); const int n = 26;
            for (int k = 0; k < 2; k++)
            {
                Vector3 On(float u) => w.Pos + Hero.Dir(-now * 170 + u * 560 + k * 180) * ((.5f + 1.9f * Mathf.Sin(.35f + u * 2.6f)) * grown) + Vector3.up * (.15f + u * high * grown); var ink = k == 0 ? black : Color.Lerp(black, c, .85f); var from = On(0);
                for (int m = 1; m <= n; m++) { float u = m / (float)n; var to = On(u); Rod(from, to + (to - from) * .25f, (.10f + .42f * Mathf.Sin(u * 3.1f)) * grown, ink, k == 0 ? 0 : .45f); from = to; }
            }
            var (piece, size, light) = w switch { Peony or Empress => (leaf, new Vector3(1.1f, 1, 1.4f), .5f), Falcon or Wind => (leaf, new Vector3(.8f, 1, 1.7f), .4f), Prism or Bride => (gem, new Vector3(.42f, .75f, .42f), .8f), Gambler or Caravan => (box, new Vector3(.75f, 1.15f, .07f), .3f), Sundial or Bell => (wheel, new Vector3(.45f, .16f, .45f), .2f), Stag or Hill => (lump, new Vector3(.5f, .5f, .5f), .3f), Fox or Hand => (ball, new Vector3(.38f, .46f, .16f), .5f), _ => (horn, new Vector3(.32f, .32f, .9f), .4f) };
            for (int k = 0; k < 14; k++) { float u = Mathf.Repeat(k * .618f + now * .11f, 1), a = -now * (110 + 9 * (k % 5)) + k * 137.5f, r = (1.9f + .9f * Mathf.Sin(u * 3.1f)) * grown; var at = w.Pos + Hero.Dir(a) * r + Vector3.up * (.3f + u * high * grown); Piece(piece, Matrix4x4.TRS(at, Quaternion.Euler(now * 90 + k * 50, a + 90, k * 40), size * grown), k % 3 == 0 ? ghostly : c, light); }
            Pool(w.Pos, 3.4f * grown, black, 0, 2); if (tick) { fx.Splash(w.Pos + Vector3.up * rng.Range(.5f, high), Hero.Dir(rng.Range(0f, 360f)), odd ? Pigment.K : w.Def.Pigment, 3, 1.6f); odd = !odd; }
        }
        bool odd;

        void Shadow(Falcon f)
        {
            bool two = f.Phase == 2; for (int s = 0; s < (two ? 2 : 1); s++) for (int k = 0; k < Falcon.Cells; k++) { bool wet = f.Phase == 0 && f.Dry[k] > 0; var at = f.Cell(k) + (s == 1 ? f.False_ - f.Shade : Vector3.zero); if (wet) Pool(at, 1.5f, Look.Of(Pigments.Primaries[k % 3]), f.Paint[k] > 1 ? .75f : .35f, k, .07f); else Pool(at, k < 8 ? 1.75f - .14f * Mathf.Abs(k < 4 ? k - 3 : k - 4) : 1.35f, black, 0, k); }
        }

        void Strings(Hand h, Battle b)
        {
            if (h.Phase == 0) { foreach (var t in h.Things) { if (t.Is != Kind.Cord || t.Gone) continue; var c = Look.Of(t.Tone); Strand(t.At + Vector3.down * 1.7f, h.Palm + Hero.Dir(h.Yaw + 45 + t.Step * 90) * 1.1f, .1f, .13f, c, .75f, 6, 2); Halo(t.At, 2.4f, Clear(c, .6f)); } return; }
            if (h.Phase == 1) { for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == Battle.Guards + 1 && Battle.Hittable(a)) Strand(a.Pos + Vector3.up * 1.6f, h.Palm, -.3f, .045f, black, 0, 5); } return; }
            if (!h.Tied) return; bool taut = h.Taut > .8f; Strand(h.Palm, b.Hero.Pos + Vector3.up * 1.1f, 2.6f * (1 - h.Taut), taut ? .13f : .09f, taut ? gold : Color.Lerp(black, Look.Of(Pigment.W), h.Taut * .6f), taut ? .9f : .2f, 9, taut ? 0 : 3);
        }

        void Thing(Warden w, Thing t, bool tick)
        {
            var c = t.Tone is Pigment.None or Pigment.K ? black : Look.Of(t.Tone); var up = new Vector3(0, 1, 0); var ground = new Vector3(t.At.x, 0, t.At.z); var q = Quaternion.Euler(0, t.Yaw, 0); float s = t.Size, beat = .5f + .5f * Mathf.Sin(now * 6 + t.Step), pop = Mathf.Clamp01(t.T / 14f);
            switch (t.Is)
            {
                case Kind.Shot: Piece(ball, Matrix4x4.TRS(t.At, q, new Vector3(s * .7f, s * .7f, s)), c, .5f); Halo(t.At, s * 3.6f, Clear(c, .45f)); break;
                case Kind.Ball: { var m = Matrix4x4.TRS(t.At, Quaternion.Euler(t.T * 9, Hero.YawOf(t.Way), 0), Vector3.one * s); Piece(ball, m, c, t.On || t.Hot ? .9f : .6f); if (!(t.On || t.Hot)) Coat(ball, m, .5f, t.Step + 3, .8f, 4); Halo(t.At, s * (t.On || t.Hot ? 7 : 4.6f), Clear(t.Tone == Pigment.K ? ghostly : c, .7f)); Ring(ground, 1.35f, t.Tone == Pigment.K ? Look.Of(Pigment.R) : c, .7f); if ((t.On || t.Hot) && tick) fx.Splash(t.At, -t.Way.normalized, t.Tone, 3, .9f); break; }
                case Kind.Boulder: { var roll = Quaternion.AngleAxis(t.Yaw, t.Way.sqrMagnitude > .01f ? Vector3.Cross(Vector3.up, t.Way).normalized : Vector3.right); var m = Matrix4x4.TRS(t.At, roll, Vector3.one * s); bool burns = t.Tone != Pigment.K; Piece(lump, m, burns ? c : new Color(.24f, .17f, .13f), burns ? .7f : 0); Coat(lump, m, burns ? .35f : .8f, 5 + t.Step, .9f, 8); for (int k = 0; k < Mathf.Min(12, (int)t.Fill); k++) { var d = roll * (Quaternion.Euler(k * 67, k * 137, 0) * Vector3.forward); Piece(ball, Matrix4x4.TRS(t.At + d * s, roll, new Vector3(.24f, .24f, .24f)), k % 2 == 0 ? ghostly : Look.Of(Pigment.R)); } if (burns) { Halo(t.At, s * 5, Clear(c, .8f)); if (tick) fx.Splash(t.At + up * s, up, t.Tone, 3, 1.1f); } Ring(ground, s + .5f, burns ? Look.Of(t.Tone.Opposite()) : ghostly, .7f); break; }
                case Kind.Stone: { bool wanted = w is Sundial { Phase: < 2 } d && d.Hour == t.Step && !t.On; float h = 1.5f; Piece(box, Matrix4x4.TRS(ground + up * (h * .5f), q, new Vector3(.95f, h, .55f)), stoneGrey); Piece(box, Matrix4x4.TRS(ground + up * (h + .22f), q, new Vector3(1.05f, .44f, .65f)), Color.Lerp(c, stoneGrey, t.On ? 0 : .12f), t.On ? .95f : wanted ? .55f + .4f * beat : .35f); if (wanted) { Halo(ground + up * 1.8f, 4.5f + beat, Clear(c, .8f)); Ring(ground, 1.6f + .2f * beat, c, .9f); } else if (w is Sundial n && n.Phase < 2 && n.Next == t.Step) Ring(ground, 1.3f, c, .4f); if (t.Fill > 0) Halo(ground + up * 1.8f, 6 * t.Fill, Clear(c, .7f)); break; }
                case Kind.Lamp: { float big = s * t.Fill, left = Mathf.Clamp01((840 - t.T) / 120f); Pool(ground, big, Look.Of(Pigment.Y), .85f * left, t.Step); Ring(ground, big, gold, .8f * left); Piece(ball, Matrix4x4.TRS(ground + up * 1.6f, q, Vector3.one * .34f), gold, .95f); Halo(ground + up * 1.7f, big * 2.1f, Clear(gold, .75f * left)); break; }
                case Kind.Lure: Piece(ball, Matrix4x4.TRS(t.At + up * (.12f * Mathf.Sin(now * 2 + t.Step)), q, Vector3.one * (.38f * pop)), gold, .95f); Halo(t.At, 4.2f + .4f * beat, Clear(gold, .8f)); Pool(ground, 1.5f, Look.Of(Pigment.Y), .5f, t.Step); if (t.On) Pool(ground, 1.05f + .05f * beat, black, 0, 3, .085f); break;
                case Kind.Mirror: { Rod(ground, t.At, .13f, wood); Piece(wheel, Matrix4x4.TRS(t.At, q * Quaternion.Euler(90, 0, 0), new Vector3(1.05f, .14f, 1.05f)), t.On ? c : ghostly, t.On ? .8f : .35f); Rod(t.At, t.At + q * Vector3.forward * 1.3f, .10f, t.On ? c : gold, .5f, horn); if (!t.On) break; float left = Mathf.Clamp01((400 - t.T) / 60f), wide = .16f * left * (1 + .2f * beat); Rod(t.At, t.At + t.Way, wide, c, .95f); Rod(t.At, t.At + t.Way, wide * .5f, ghostly, 1); Halo(t.At + t.Way, 3.4f, Clear(c, .8f)); Halo(t.At, 3, Clear(c, .6f)); if (tick) fx.Splash(t.At + t.Way, -t.Way.normalized, t.Tone, 2, .9f); break; }
                case Kind.Gate: { var r = q * Vector3.right; if (w is Carp) { for (int k = -1; k < 2; k++) { if (t.Hot && k == 0) continue; Rod(ground + r * (k * 1.6f), ground + r * (k * 1.6f) + up * (t.Hot ? 1.1f : 2.5f), .26f, wood); } if (!t.Hot) { for (int k = 0; k < 3; k++) Rod(ground - r * 2.1f + up * (.6f + k * .75f), ground + r * 2.1f + up * (.6f + k * .75f), .15f, wood); Ring(ground, 2.4f, gold, .45f + .4f * beat); } break; } bool his = w is Fox { Phase: 2 } f && f.Door == t.Step; var paint = Color.Lerp(c, wood, .1f); foreach (int x in two) Rod(ground + r * (x * 1.15f), ground + r * (x * 1.05f) + up * 2.7f, .17f, paint, .35f); Rod(ground - r * 1.7f + up * 2.75f, ground + r * 1.7f + up * 2.75f, .20f, paint, .35f); Rod(ground - r * 1.3f + up * 2.2f, ground + r * 1.3f + up * 2.2f, .12f, paint, .35f); if (w is Fox { Phase: 2 }) { Ring(ground, his ? 2.0f + .2f * beat : 1.5f, his ? ghostly : c, his ? .9f : .5f); Halo(ground + up * 1.5f, 3.2f, Clear(c, .35f)); } break; }
                case Kind.Cannon: { bool taken = t.Step > 0, ready = t.On, open = w is Captain { Phase: 2 } && t.Fill < 1; var barrel = q * Quaternion.Euler(-14, 0, 0); foreach (int x in two) Piece(wheel, Matrix4x4.TRS(ground + q * new Vector3(x * .72f, .55f, -.1f), q * Quaternion.Euler(0, 0, 90), new Vector3(.55f, .18f, .55f)), wood); var root = ground + up * .95f - barrel * Vector3.forward * .8f; var m = Matrix4x4.TRS(root, barrel, new Vector3(.44f, .44f, 2.3f)); Piece(rope, m, taken ? black : ready ? c : new Color(.60f, .42f, .22f), ready ? .8f : .1f); if (taken) Coat(rope, m, 1, 4, .8f, 6); else if (!ready) Ring(ground, 1.7f, open ? Look.Of(Pigment.R) : gold, .4f + .4f * beat); if (ready) { Halo(root + barrel * Vector3.forward * 2.3f, 3 + beat, Clear(c, .8f)); if (tick) fx.Splash(root + up * .4f, up, Pigment.R, 2, .7f); } if (t.Fill >= 1 && !ready) Piece(ball, Matrix4x4.TRS(root + barrel * Vector3.forward * 2.4f, q, Vector3.one * .3f), ghostly, .4f); break; }
                case Kind.Card: { float y = 1.45f + .1f * Mathf.Sin(now * 2 + t.Step); var face = t.On ? new Color(.12f, .09f, .15f) : ghostly; var at = ground + up * (y * pop); Piece(box, Matrix4x4.TRS(at, q, new Vector3(1.35f, 2.1f, .08f)), face, .35f); Piece(box, Matrix4x4.TRS(at, q, new Vector3(1.05f, 1.75f, .11f)), t.On ? Look.Of(Pigment.P) : Color.Lerp(c, ghostly, t.Tone == Pigment.W ? .1f : .15f), .55f); if (!t.On) { Sign(t.Step, at, q); Sign(t.Step, at, q * Quaternion.Euler(0, 180, 0)); } Ring(ground, 1.1f, t.On ? Look.Of(Pigment.P) : gold, .5f + .4f * beat); break; }
                case Kind.Seed: Piece(ball, Matrix4x4.TRS(t.At + up * (.08f * beat), q, new Vector3(.24f, .32f, .24f) * pop), w is Peony ? c : ghostly, .8f); Halo(t.At, 2.2f + .4f * beat, Clear(w is Peony ? c : gold, .7f)); Ring(ground, .8f, w is Peony ? c : gold, .6f); break;
                case Kind.Plant: for (int k = 0; k < 9; k++) Piece(leaf, Matrix4x4.TRS(ground, Quaternion.Euler(-38 - 22 * (k % 2), k * 40 + 4 * Mathf.Sin(now * 2 + k), 0), new Vector3(1.3f, 1, 1.7f) * (s * pop)), k % 3 == 0 ? Look.Of(Pigment.G) : c, .45f); Ring(ground, 2.2f, c, .5f + .3f * beat); break;
                case Kind.Tree: { var top = ground + up * 2.6f * pop; Rod(ground, top, .22f, wood); for (int k = 0; k < 4; k++) { var at = top + Hero.Dir(k * 90 + 30) * (k == 3 ? 0 : .75f) + up * (k == 3 ? .8f : .1f); Piece(lump, Matrix4x4.TRS(at, Quaternion.Euler(0, k * 70, 0), Vector3.one * ((.8f + .25f * t.Fill) * pop)), c, .5f); } Halo(top, 5, Clear(c, .35f)); Ring(ground, 1.5f, Look.Of(Stag.After(t.Step)), .85f); break; }
                case Kind.Feather: { var turn = Quaternion.Euler(t.On ? 4 : 24 * Mathf.Sin(now * 3 + t.Yaw), t.Yaw + t.T, t.On ? 0 : 20); Piece(leaf, Matrix4x4.TRS(t.At - turn * Vector3.forward * .7f, turn, new Vector3(1.0f, 1, 1.6f)), c, .85f); Halo(t.At, 3.4f + .6f * beat, Clear(c, .8f)); Ring(ground, 1.2f, Look.Of(t.Tone.Opposite()), .85f); if (tick) fx.Splash(t.At, up, t.Tone, 1, .9f); break; }
                case Kind.Mask: { var at = t.At; var face = w is Fox { Phase: 1 } ? q : Quaternion.LookRotation(Flat(cam.transform.position - at)); float k = s / .8f; Piece(ball, Matrix4x4.TRS(at, face, new Vector3(.62f, .74f, .26f) * k), t.Hot ? gold : ghostly, t.Hot ? .9f : .45f); foreach (int x in two) { Piece(ball, Matrix4x4.TRS(at + face * new Vector3(x * .22f, .1f, .22f) * k, face * Quaternion.Euler(0, 0, x * 20), new Vector3(.13f, .06f, .08f) * k), black); Rod(at + face * new Vector3(x * .3f, .5f, 0) * k, at + face * new Vector3(x * .46f, 1.05f, 0) * k, .15f * k, ghostly, .3f, horn); } Piece(ball, Matrix4x4.TRS(at + face * new Vector3(0, -.22f, .24f) * k, face, new Vector3(.09f, .16f, .06f) * k), Look.Of(Pigment.R), .6f); if (t.Hot) Halo(at, 5, Clear(gold, .9f)); if (w is Fox { Phase: 0 }) Ring(ground, .9f, w is Fox { Scene: 3 } ? gold : ghostly, .5f); break; }
                case Kind.Ice: Piece(gem, Matrix4x4.TRS(ground + up * 1.15f, q, new Vector3(1.25f, 1.3f * pop, 1.25f)), Color.Lerp(Look.Of(Pigment.T), ghostly, .55f), .5f); Piece(ball, Matrix4x4.TRS(ground + up * 1.7f, q, new Vector3(.24f, .26f, .24f)), black); Ring(ground, 1.1f, Look.Of(Pigment.T), .6f); break;
                case Kind.Rock: Piece(rock, Matrix4x4.TRS(ground, q, Vector3.one * (1.5f * pop)), stoneGrey); Ring(ground, 2.3f, gold, .35f + .3f * beat); break;
                case Kind.Wagon: Piece(box, Matrix4x4.TRS(t.At + up * .2f, q * Quaternion.Euler(0, 0, 12), new Vector3(1.6f, .8f, 2.3f)), wood); foreach (int x in two) Piece(wheel, Matrix4x4.TRS(t.At + q * new Vector3(x * .95f, -.3f, .3f), q * Quaternion.Euler(t.On ? now * 700 : 0, 0, 90), new Vector3(.6f, .18f, .6f)), wood); Halo(t.At + up * .8f, 5 + beat, Clear(Look.Of(Pigment.O), .8f)); Ring(ground, 1.9f, gold, .5f + .4f * beat); if (tick) fx.Splash(t.At + up * .8f, up, rng.Value < .5f ? Pigment.R : Pigment.Y, 3, 1.2f); break;
            }
        }
        static readonly int[] two = { -1, 1 }; static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > .001f ? v : Vector3.forward; }

        /// <summary>What is painted on a card of the Gambler, so that a rule can be told from far away.</summary>
        void Sign(int rule, Vector3 at, Quaternion q)
        {
            var ink = black; void Dot(float x, float y, float r, Color c) => Piece(ball, Matrix4x4.TRS(at + q * new Vector3(x, y, .06f), q, new Vector3(r, r, .05f)), c, .5f); void Bar(float x, float y, float a, float len, Color c) => Piece(box, Matrix4x4.TRS(at + q * new Vector3(x, y, .06f), q * Quaternion.Euler(0, 0, a), new Vector3(.11f, len, .05f)), c, .4f); var white = ghostly;
            switch (rule) { case 0: Bar(0, .05f, 0, .8f, ink); Bar(-.16f, .32f, -45, .42f, ink); Bar(.16f, .32f, 45, .42f, ink); break; case 1: case 2: case 3: Dot(0, 0, .30f, white); break; case 4: for (int k = -1; k < 2; k++) { Bar(-.18f, k * .3f, 60, .42f, ink); Bar(.18f, k * .3f, -60, .42f, ink); } break; case 5: Dot(.12f, .3f, .15f, ink); Bar(-.05f, 0, -50, .55f, ink); Bar(-.3f, -.35f, -50, .2f, ink); break; case 6: Bar(-.12f, 0, 20, .9f, ink); Bar(.16f, 0, 20, .9f, ink); break; case 7: Bar(0, 0, 0, .9f, white); Bar(0, 0, 60, .9f, white); Bar(0, 0, -60, .9f, white); break; default: Dot(-.17f, .1f, .24f, Look.Of(Pigment.Y)); Dot(.17f, -.05f, .24f, Look.Of(Pigment.B)); break; }
        }
    }
}
