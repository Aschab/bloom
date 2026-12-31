using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The Blight dampens it, so that nobody hears it any more. Struck on the beat it rings, and what rings shakes itself clean.
    /// First on every beat. Then beats are missing, and drummers of its own play wrong ones as long as they live. At last its clapper is gone: something heavy has to be thrown against it, and there is an army of that.
    /// </summary>
    public sealed class Bell : Warden
    {
        const byte First = Battle.Guards + 1; static readonly bool[] bar = { true, false, true, true, false, true, false, true }; public int Clock, Count_, Streak, Drums; public float Swing; int calm = 200;      // Clock: ticks since the last beat. Swing: how much it still sways
        public Bell(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 9; protected override float Near => 5; protected override float Pace => .9f;
        public int Every => (Phase == 2 ? 46 : 42) - 4 * (Level > 0 && Count_ / 16 % 2 == 1 ? 1 : 0);
        bool Sounds(int k) => Phase != 1 || bar[k % 8];
        /// <summary>How many ticks the next or the last beat is away.</summary>
        int Off { get { int off = 999; if (Sounds(Count_)) off = Clock; if (Sounds(Count_ + 1)) off = Mathf.Min(off, Every - Clock); return off; } }
        public float Nearing => Sounds(Count_ + 1) ? Clock / (float)Every : 0;
        public override int Spots(Spot[] into) { bool now = Off <= 7; into[0] = new Spot { Name = Phase == 2 ? "clapper" : "beat", Colour = now ? Pigment.Y : Pigment.K, Fill = Nearing, Wanted = now && Phase < 2 }; if (Phase != 1) return 1; into[1] = new Spot { Name = "drums", Colour = Pigment.K, Fill = Drums / 2f, Gone = Drums == 0 }; return 2; }

        public override Aid Help(Battle b)
        {
            if (Phase == 1 && Drums > 0) for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First && Battle.Hittable(b.Agents[i])) return new Aid { Any = true, At = b.Agents[i].Pos, Near = 2 }; if (Phase == 2) return new Aid { Any = true, At = Flat(Pos), Near = 5 };
            bool now = Clock == Every - 6 && Sounds(Count_ + 1); return new Aid { Any = true, Hold = !now, Now = now, At = Flat(Pos), Near = 2.6f, Press = Pigment.Y };
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part) { if (Phase == 2) return .0008f; if (pressed == Pigment.None) return 0; if (!Once(b)) return .0008f; if (Off > 7 - (Level > 1 ? 1 : 0)) { Streak = 0; return 0; } Streak++; Swing = 1; Say(b, "rang", tint, Pos + Vector3.up * 2.4f, Streak); Crack(b, (.05f + .02f * Mathf.Min(4, Streak)) * (Drums > 0 ? .5f : 1), tint, Pos + Vector3.up * 2.4f); return .0008f; }
        public override void Pelt(Battle b, ref Agent a) { bool on = Off <= 10; Swing = 1; if (Phase < 2) { Crack(b, .012f, a.Tint, a.Pos, false); return; } Say(b, on ? "rang" : "knock", a.Tint, a.Pos, on ? 4 : 0); Crack(b, on ? .12f : .04f, a.Tint == Pigment.None ? Ink(b) : a.Tint, Pos + Vector3.up * 2.4f); }
        public override void Felled(Battle b, in Agent a) { if (a.Group != First) return; Say(b, "drummer", a.Tint, a.Pos); Crack(b, .08f, a.Tint, Pos + Vector3.up * 2.4f); }

        protected override void Play(Battle b)
        {
            if (++Clock >= Every) { Clock = 0; Count_++; if (Sounds(Count_)) { Say(b, "beat", Pigment.Y, Pos, Count_ % 4 == 0 ? 1 : 0); Swing = Mathf.Max(Swing, .35f); if (Count_ % 8 == 6) { var h = Lay(b, Zone.Ring, Pos, 0, 2, 1, 52 * (1 + .25f * Level), Every * 2, 80, true); h.EndSize = 20; } } else Streak = 0; }
            Swing *= .97f; Drums = 0; if (Phase == 2) { Suck(b, Pos + Vector3.up * 2.4f, 6); return; } if (Phase != 1) return;
            for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First || !Battle.Hittable(a)) continue; Battle.Send(ref a, Flat(Pos) + Hero.Dir(Age * .05f + Drums * 180) * 8, 1.2f); Drums++; } if (Drums > 0 && Clock == Every / 2) Say(b, "false", Pigment.K, Pos); if (Drums == 0 && ++calm > 780) { calm = 0; for (int k = 0; k < 2; k++) b.Muster("Drummer", Flat(Pos) + Hero.Dir(Age * .05f + k * 180) * 8, 0, 1, First, true, 1); }
        }
        protected override void Turned(Battle b) { Clock = Count_ = Streak = 0; calm = 760; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 2.2f, Pos.z, Bare > 0 ? 2.6f : 2.1f)); }
    }
}
