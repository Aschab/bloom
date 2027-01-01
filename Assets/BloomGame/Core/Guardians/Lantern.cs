using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Hides in the dark, and the dark is the Blight. Yellow ink leaves light on the ground, and what swims through light can be hit.
    /// First she lights the field and waits until it comes through. Then seven friendly lights ask to be saved, and only the one that throws a shadow is real. At last it comes to eat her light, and is open as long as its mouth is.
    /// </summary>
    public sealed class Lantern : Warden
    {
        public const int Lures = 7; public bool Lit; public int Known, Gape; public float Seen; int dark = 60, lamps = 200; float orbit;      // Known: ticks it can still be seen without light. Gape: ticks its mouth stays open
        public Lantern(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 21;
        public override int Spots(Spot[] into) { into[0] = new Spot { Name = Phase == 1 ? "lure" : Phase == 2 ? "bait" : "light", Colour = Phase == 2 && Gape > 0 ? Pigment.R : Pigment.Y, Fill = Phase == 1 ? 1 : Many(Kind.Lamp) / 6f, Wanted = Phase == 0 && !Lit || Phase == 2 && (Gape > 0 || Bait == null) }; return 1; }

        public override Aid Help(Battle b)
        {
            var me = Flat(b.Hero.Pos); if (Phase == 1) { foreach (var t in Things) if (t.Is == Kind.Lure && t.On && !t.Gone) return new Aid { Any = true, At = Flat(t.At), Near = 1.8f }; return default; }
            if (Phase == 2) { if (Gape > 0) return new Aid { Any = true, At = Flat(Pos), Near = 2.4f }; var l = Bait; return l == null ? new Aid { Any = true, At = Flat(me - Home).magnitude > Leash - 3 ? Home : me + b.Hero.Forward, Near = 9, Press = Pigment.Y } : new Aid { Any = true, Hold = true, At = l.At, Near = 5 }; }
            return Lit || Known > 0 ? new Aid { Any = true, At = Flat(Pos), Near = 2.4f } : new Aid { Any = true, At = Flat(Pos), Near = 6, Press = Pigment.Y };
        }

        /// <summary>The light it comes for: none that lies where it cannot go.</summary>
        Thing Bait { get { Thing best = null; float near = 1e9f; foreach (var t in Things) if (t.Is == Kind.Lamp && !t.Gone && Flat(t.At - Home).magnitude < Leash + 1 && Flat(t.At - Pos).sqrMagnitude is var m && m < near) { near = m; best = t; } return best; } }

        void Shine(Battle b, Vector3 at) { if (Many(Kind.Lamp) >= 6) { Thing old = null; foreach (var t in Things) if (t.Is == Kind.Lamp && !t.Gone && (old == null || t.T > old.T)) old = t; old.Gone = true; } Put(Kind.Lamp, Flat(at), 5.2f, Pigment.Y); Say(b, "lamp", Pigment.Y, Flat(at)); }
        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (pressed == Pigment.None || Phase == 1) return 0; bool can = Phase == 0 ? Lit || Known > 0 : Gape > 0; if (!can) return 0; if (!Once(b)) return .0008f; Say(b, "bitten", tint, Pos); Crack(b, (Phase == 0 ? .055f : .09f) + .02f * tint.Tier(), tint, Pos + Vector3.up); return .0008f;
        }
        /// <summary>Whoever bounces off nothing in the dark shows where it is.</summary>
        public override void Pelt(Battle b, ref Agent a) { Known = 200; Say(b, "bumped", a.Tint, a.Pos); Crack(b, .03f, a.Tint, a.Pos, false); }
        public override void Blasted(Battle b, Vector3 at, float radius, Pigment tint) { if (!Sealed) return; Shine(b, at); if (Flat(Pos - at).magnitude > radius + 2.2f) return; Known = 200; Crack(b, Phase == 2 && Gape > 0 ? .25f : .10f, tint is Pigment.K or Pigment.None ? Pigment.Y : tint, Pos + Vector3.up); }

        protected override void Play(Battle b)
        {
            var h = b.Hero; if (stroke && h.Primary && (h.Base == Pigment.Y || h.Shown.Holds(Pigment.Y)) && Phase != 1) Shine(b, h.Pos + h.Forward * 2.4f); if (Known > 0) Known--; Lit = false; foreach (var t in Things) if (t.Is == Kind.Lamp) { t.Fill = Mathf.Min(1, t.Fill + .08f); if (t.T > 840) t.Gone = true; else if (Flat(t.At - Pos).magnitude < t.Size + .6f) Lit = true; }
            Seen = Mathf.MoveTowards(Seen, Phase != 1 && (Lit || Known > 0 || Gape > 0) ? 1 : 0, .05f); if (--lamps <= 0) { lamps = 520; b.Summon("Chochin", Flat(h.Pos) + Hero.Dir(rng.Range(0f, 360f)) * 11, 3, 6); } if (Phase == 1) { Choose_(b); return; } if (Phase == 2 && Gape > 0 && --Gape == 0) { var l = Nearest(Kind.Lamp, Pos); if (l != null && Flat(l.At - Pos).magnitude < 3) { l.Gone = true; Supply(.05f); Say(b, "ate", Pigment.K, l.At); } }
        }

        void Choose_(Battle b)
        {
            int n = Many(Kind.Lure); if (n == 0) { if (--dark > 0) return; dark = 90; int real = rng.Range(0, Lures); float turn = rng.Range(0f, 360f); for (int k = 0; k < Lures; k++) { var t = Put(Kind.Lure, Flat(b.Hero.Pos) + Hero.Dir(turn + k * 360f / Lures) * (6.5f + 2.5f * (k % 2)) + Vector3.up * 1.4f, .8f, Pigment.Y); t.On = k == real; t.Step = k; } Say(b, "lures", Pigment.Y, Pos); return; }
            foreach (var t in Things)
            {
                if (t.Is != Kind.Lure) continue; if (Level > 1) t.At += Hero.Dir(t.Step * 51 + t.T * .8f) * (1.2f / 60); if (t.T < 30 || !Struck(b, t, .2f)) continue; if (t.On) { Pos = Flat(t.At); Known = 160; Clear(Kind.Lure); Say(b, "found", Ink(b), t.At); Halt(b, 100); Crack(b, .34f, Ink(b), t.At); return; } t.Gone = true; Say(b, "lured", Pigment.K, t.At); Supply(.03f); Lay(b, Zone.Disc, t.At, 0, 4.4f, 0, 62 * (1 + .25f * Level), 26, 10); if (n < 3) Clear(Kind.Lure); return;
            }
        }

        protected override void Stalk(Battle b)
        {
            if (Phase == 2) { if (Gape > 0) return; var l = Bait; if (l != null) { var d = Flat(l.At - Pos); Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(d), 5); Pos += Vector3.ClampMagnitude(d, 1) * (5.4f / 60); if (d.magnitude < 1.2f) { Gape = 100 - 12 * Level; Say(b, "gape", Pigment.R, Pos); } return; } }
            orbit += .5f; var goal = Flat(b.Hero.Pos) + Hero.Dir(orbit * 1.5f) * (6.5f + 2.5f * Mathf.Sin(orbit * .03f)); var way = Flat(goal - Pos); Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(way), 4); Pos += Vector3.ClampMagnitude(way, 1) * ((Lit ? 2.6f : 4.6f) / 60);
        }
        protected override void Act(Battle b, string move) { base.Act(b, move); if (Move is { guise: false } && !leaps && !rushes && Gape == 0 && T > Move.W) Stalk(b); }
        protected override bool Ready(Battle b) => Gape == 0;
        protected override void Rest(Battle b) { base.Rest(b); Seen = Mathf.MoveTowards(Seen, 1, .08f); }
        protected override void Turned(Battle b) { dark = 90; Known = Gape = 0; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); if (Phase == 1 && Sealed && Known == 0) return; Body.Add(new Vector4(Pos.x, Hop + 1.4f, Pos.z, Bare > 0 ? 2.3f : 1.7f)); }
    }
}
