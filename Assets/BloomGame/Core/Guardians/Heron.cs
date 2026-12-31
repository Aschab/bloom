using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The Blight listens through it. While its eye is open it answers every stroke, and nothing protects from that; when it blinks it is only a bird. A soldier thrown at it makes it blink too.
    /// First it blinks after its own attacks. Then on the other leg, before them. At last its eye never closes, but it sees her through its reflection in the water: whoever breaks the reflection blinds it.
    /// </summary>
    public sealed class Heron : Warden
    {
        public int Shut, Calm; public float Lid; public Vector3 Twin; public bool Lies; public int Ripples; float side = 70; int wake;      // Shut: ticks its eye stays closed. Calm: ticks since the last useless stroke. Lies: it only pretends to blink. Ripples: ticks until the water is smooth again
        public Heron(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Twin = home;
        protected override float Near => 6; protected override float Pace => 2.2f;
        public bool Blind => Shut > 0;
        public override int Spots(Spot[] into) { into[0] = new Spot { Name = Blind ? "blind" : "eye", Colour = Blind ? Pigment.W : Pigment.K, Fill = 1, Wanted = Blind }; if (Phase < 2) return 1; into[1] = new Spot { Name = "image", Colour = Pigment.T, Fill = Whole ? 1 : 1 - Ripples / 300f, Wanted = Whole && !Blind, Gone = !Whole }; return 2; }
        /// <summary>The water shows it.</summary>
        public bool Whole => Phase == 2 && Ripples == 0 && Sealed;
        public override int Foremost => Whole && Body.Count > 1 ? 1 : 0;
        public override Aid Help(Battle b) => Blind ? new Aid { Any = true, At = Flat(Pos), Near = 2.4f } : Whole ? new Aid { Any = true, At = Flat(Twin), Near = 2.4f } : new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 6 };

        void Blink(int ticks) => Shut = Mathf.Max(Shut, ticks);

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (pressed == Pigment.None) return 0; if (part == 1) { if (Once(b)) Break(b, tint); return .0008f; } if (!Blind) { if (wake > 0) return .0008f; Calm = 0; Yaw = Hero.YawOf(ToHero(b)); return 0; } if (!Once(b)) return .0008f;
            float deep = .07f + .035f * Mathf.Min(3, tint.Tier()) + (Calm > 240 ? .08f : 0); Calm = 0; Shut = Mathf.Max(1, Shut - 24); Say(b, "peck", tint, Pos); Crack(b, deep, tint, Pos + Vector3.up * 3); if (Phase == 1 && Attacking && Sealed) { Halt(b, 70); Shut = 60; } return .0008f;
        }

        void Break(Battle b, Pigment tint) { if (!Whole) return; Ripples = 300; Blink(170 - 15 * Level); Stuck = Mathf.Min(Stuck, 200); Say(b, "ripples", tint, Twin); Crack(b, .05f, tint, Twin); }

        /// <summary>It cannot help stabbing at whatever comes flying.</summary>
        public override void Pelt(Battle b, ref Agent a)
        {
            if (Phase == 2 && Flat(a.Pos - Twin).sqrMagnitude < Flat(a.Pos - Pos).sqrMagnitude) { Break(b, a.Tint == Pigment.None ? Ink(b) : a.Tint); return; } if (Blind) { Crack(b, .02f, a.Tint, a.Pos, false); return; }
            var tint = a.Tint == Pigment.None ? Ink(b) : a.Tint; Yaw = Hero.YawOf(Flat(a.Pos - Pos)); Blink(110); Stuck = Mathf.Min(Stuck, 200); Say(b, "baited", tint, a.Pos); Crack(b, .05f, tint, a.Pos, false);
        }

        protected override void Play(Battle b)
        {
            Calm++; if (Shut > 0 && --Shut == 0) wake = 40; else if (wake > 0) wake--; if (Ripples > 0) Ripples--; Lid = Mathf.MoveTowards(Lid, Blind ? 1 : 0, .16f); Lies = false; if (Move is { guise: false } m)
            {
                int over = T - m.W - m.A; if (Phase == 1) { if (T == Mathf.RoundToInt(m.W * .25f)) Blink(Mathf.RoundToInt(m.W * .6f)); }
                else if (Phase == 0) { if (over == 0) Blink(80 + Mathf.Min(50, Calm / 8)); }
                if (Phase == 0 && Level > 0 && over == -m.A - 30 && rng.Value < .5f) Lies = true;
            }
            var goal = Flat(b.Hero.Pos) + Quaternion.Euler(0, side, 0) * Vector3.ClampMagnitude(Flat(Pos - b.Hero.Pos), 9); if (Whole) Twin = Vector3.MoveTowards(Twin, goal, .035f); else if (Ripples > 20) { side = -side * .98f; Twin = goal; Ripples = Mathf.Min(Ripples, 300); }
        }
        protected override void Turned(Battle b) { Shut = Calm = Ripples = 0; Twin = Flat(Pos) + Hero.Dir(Yaw + 80) * 7; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 2.4f, Pos.z, Bare > 0 ? 2.1f : 1.5f)); if (Whole) Body.Add(new Vector4(Twin.x, 1, Twin.z, 1.6f)); }
    }
}
