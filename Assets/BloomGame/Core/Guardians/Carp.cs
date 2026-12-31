using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Outruns the Blight and drags it behind: what is fast enough to keep up can wash it off, and nothing else.
    /// First she rides beside it and strikes out of the ride. Then it hunts her, and runs head first into the sluices if she stands behind one. At last it leaps for the gate at the top of the falls, and has nothing beneath it while it flies.
    /// </summary>
    public sealed class Carp : Warden
    {
        public float Speed, Roll; public int Slowed; float round; int flew = 99;      // Slowed: ticks something still holds it back. flew: ticks since it was last in the air: a counter ends its leap before the stroke is counted
        public Carp(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 20; protected override int Flight => Phase == 2 ? 72 : 28; protected override float Peak => 3.4f;
        bool Flies => leaps && Attacking && Hop > .8f;
        public override int Spots(Spot[] into) { into[0] = new Spot { Name = Phase == 0 ? "speed" : Phase == 1 ? "sluice" : "leap", Colour = Phase == 2 && Flies ? Pigment.Y : Pigment.B, Fill = Phase == 0 ? Mathf.Clamp01(Speed / 9) : 1, Wanted = Phase == 2 && Flies || Phase == 1 && rushes && Attacking }; return 1; }

        public override Aid Help(Battle b)
        {
            if (Phase == 0) { bool rides = b.Hero.Mode == HeroMode.Surf && b.Hero.ModeT > 14 && Flat(Pos - b.Hero.Pos).magnitude < 5; return new Aid { Any = true, Ride = !rides, Now = rides, At = Flat(Pos) + Hero.Dir(Yaw) * 3, Near = 6 }; }
            if (Phase == 1) { var g = Nearest(Kind.Gate, Pos); return g == null ? default : new Aid { Any = true, Hold = true, At = g.At + Flat(g.At - Pos).normalized * 4, Near = .8f }; }
            return Move?.id == "leap" && Attacking && T > Move.W - 64 ? new Aid { Any = true, Leap = true, At = Flat(Pos), Near = 3.5f } : new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 7 };
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            var h = b.Hero; if (Phase == 1) return 0; if (Phase == 2) { if (flew > 5 || !Aloft(b) || pressed == Pigment.None) return 0; if (!Once(b)) return .0008f; flew = 99; Say(b, "caught2", tint, Pos + Vector3.up * Hop); Halt(b, 110); Crack(b, .34f, tint, Pos + Vector3.up * 2); return .0008f; }
            bool fast = pressed != Pigment.None ? h.Surfed || h.Strike != null && h.Strike.id.StartsWith("Dash") : h.Mode == HeroMode.Surf; if (!fast) return 0; if (pressed == Pigment.None) { Slowed = Mathf.Max(Slowed, 30); return .012f; } if (!Once(b)) return .0008f; Slowed = 90; Say(b, "flank", tint, Pos); Crack(b, .13f + .02f * tint.Tier(), tint, Pos + Vector3.up); return .0008f;
        }
        /// <summary>A soldier in its way holds it back, and while it flies he takes some of the Blight with him.</summary>
        public override void Pelt(Battle b, ref Agent a) { Slowed = 150; if (Phase == 2 && Flies) { Say(b, "flank", a.Tint, a.Pos); Crack(b, .10f, a.Tint, a.Pos); } else Crack(b, Phase == 0 ? .03f : .012f, a.Tint, a.Pos, false); }

        void Swim(Battle b, float fast)
        {
            if (Slowed > 0) { Slowed--; fast *= .45f; } Speed = Mathf.Lerp(Speed, fast, .06f); if (Phase == 0) { round += Speed / 10.5f * Mathf.Rad2Deg / 60; var goal = Home + Hero.Dir(round + 24) * (10.5f + 2.4f * Mathf.Sin(round * .05f)); Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(Flat(goal - Pos)), 3.2f); Pos += Hero.Dir(Yaw) * (Speed / 60); }
            else { var d = ToHero(b); Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(d) + (d.magnitude < 8 ? 70 : 0), 3); Pos += Hero.Dir(Yaw) * (Speed * (d.magnitude < 8 ? .7f : 1) / 60); } Roll = Mathf.Lerp(Roll, Mathf.Sin(Age * .13f) * Mathf.Clamp01(Speed / 6), .2f);
        }
        protected override void Stalk(Battle b) => Swim(b, Phase == 0 ? 8.4f + .8f * Level : 5.5f);
        protected override void Act(Battle b, string move) { base.Act(b, move); if (Move is { guise: false } && !rushes && !leaps) Swim(b, Phase == 0 ? 6.5f : 2); if (Move is { guise: false } && T >= Move.W) Plough(b, Pos, Hero.Dir(Yaw), 1.6f, Pigment.B, 2); }

        /// <summary>It comes down as a ring of water that she can leap over, because leaping is what reaches it.</summary>
        protected override void Open(Battle b, string move) { base.Open(b, move); if (leaps) main.Low = true; }
        protected override int Aim => leaps ? 74 : base.Aim;
        protected override void Rushed(Battle b, Vector3 was, Vector3 way)
        {
            foreach (var g in Things) { if (g.Is != Kind.Gate || g.Hot || Flat(g.At - Pos).magnitude > 2.7f) continue; g.Hot = true; g.T = 0; var tint = b.Hero.LastPigment == Pigment.None ? Pigment.B : b.Hero.LastPigment; Say(b, "sluice", tint, g.At); Pos = g.At - way * 2; Halt(b, 130); Crack(b, .34f, tint, Pos + Vector3.up); return; }
        }
        protected override void Play(Battle b)
        {
            if (Phase == 1 && Many(Kind.Gate) == 0) for (int k = 0; k < 3; k++) Put(Kind.Gate, Home + Hero.Dir(60 + k * 120) * 10, 2, Pigment.B, 60 + k * 120).Step = k; foreach (var g in Things) if (g.Is == Kind.Gate && g.Hot && g.T > 720) g.Hot = false;
            flew = Flies ? 0 : flew + 1; if (Flies && Slowed > 0) Slowed--; if (Phase == 0 && Speed > 5 && Age % 5 == 0) Plough(b, Pos + Hero.Dir(Yaw) * 1.6f, Hero.Dir(Yaw), 1.4f, Pigment.B, 1);
        }
        protected override void Turned(Battle b) { round = Hero.YawOf(Flat(Pos - Home)); }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); var f = Hero.Dir(Yaw); Body.Add(new Vector4(Pos.x + f.x * 1.1f, Hop + 1.1f, Pos.z + f.z * 1.1f, Bare > 0 || Flies ? 1.9f : 1.35f)); Body.Add(new Vector4(Pos.x - f.x * 1.3f, Hop + 1, Pos.z - f.z * 1.3f, 1.1f)); }
    }
}
