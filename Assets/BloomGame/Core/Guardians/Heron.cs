using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The Blight listens through it. While its eye is open every stroke is answered before it lands; when it blinks it is only a bird. It has to stab at something first, and a soldier thrown at it is something.
    /// First it blinks after its own attacks. Then on the other leg, before them. At last there are two of it, and one of them has no feet in the water.
    /// </summary>
    public sealed class Heron : Warden
    {
        public int Shut, Calm; public float Lid; public Vector3 Twin; public bool Lies; int cool; float side = 110;      // Shut: ticks its eye stays closed. Calm: ticks since the last useless stroke. Lies: the reflection blinks
        public Heron(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Twin = home;
        protected override float Near => 6; protected override float Pace => 2.2f;
        public bool Blind => Shut > 0;
        public override int Spots(Spot[] into) { into[0] = new Spot { Name = Blind ? "blind" : "eye", Colour = Blind ? Pigment.W : Pigment.K, Fill = 1, Wanted = Blind }; return 1; }
        public override Aid Help(Battle b) => Blind ? new Aid { Any = true, At = Flat(Pos), Near = 2.4f } : new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 6 };

        void Stab(Battle b, Vector3 at) { if (cool > 0) return; cool = 50; Calm = 0; Yaw = Hero.YawOf(Flat(at - Pos)); Lay(b, Zone.Lane, Pos, Yaw, 10, 1, 58 * (1 + .25f * Level), 20, 10); Say(b, "stab", Pigment.K, Pos); }
        void Blink(int ticks) => Shut = Mathf.Max(Shut, ticks);

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (pressed == Pigment.None) return 0; if (part == 1) { if (Once(b)) { Say(b, "hollow", tint, Twin); Stab(b, b.Hero.Pos); } return 0; } if (!Blind) { if (Once(b)) { Supply(.04f); Stab(b, b.Hero.Pos); } return 0; } if (!Once(b)) return .0008f;
            float deep = .07f + .035f * Mathf.Min(3, tint.Tier()) + (Calm > 240 ? .08f : 0); Calm = 0; Shut = Mathf.Max(1, Shut - 24); Say(b, "peck", tint, Pos); Crack(b, deep, tint, Pos + Vector3.up * 3); if (Phase == 1 && Attacking && Sealed) { Halt(b, 70); Shut = 60; } return .0008f;
        }

        /// <summary>It cannot help stabbing at whatever comes flying.</summary>
        public override void Pelt(Battle b, ref Agent a)
        {
            if (Phase == 2 && Flat(a.Pos - Twin).sqrMagnitude < Flat(a.Pos - Pos).sqrMagnitude) { Say(b, "hollow", a.Tint, Twin); return; } if (Blind) { Crack(b, .02f, a.Tint, a.Pos, false); return; }
            var tint = a.Tint == Pigment.None ? Ink(b) : a.Tint; Yaw = Hero.YawOf(Flat(a.Pos - Pos)); Blink(110); cool = 60; Stuck = Mathf.Min(Stuck, 200); Say(b, "baited", tint, a.Pos); Crack(b, .05f, tint, a.Pos, false);
        }

        protected override void Play(Battle b)
        {
            Calm++; if (Shut > 0) Shut--; if (cool > 0) cool--; Lid = Mathf.MoveTowards(Lid, Blind ? 1 : 0, .16f); Lies = false; if (Move is { guise: false } m)
            {
                int over = T - m.W - m.A; if (Phase == 1) { if (T == Mathf.RoundToInt(m.W * .25f)) Blink(Mathf.RoundToInt(m.W * .6f)); }
                else if (Phase == 0) { if (over == 0) Blink(80 + Mathf.Min(50, Calm / 8)); }
                else { Lies = over is > 0 and < 60; if (over == 50) Blink(90); }
                if (Phase == 0 && Level > 0 && over == -m.A - 30 && rng.Value < .5f) Lies = true;
            }
            side += .12f; var goal = Flat(b.Hero.Pos) + Quaternion.Euler(0, side, 0) * Flat(Pos - b.Hero.Pos); Twin = Vector3.Lerp(Twin, goal, .04f);
        }
        protected override void Turned(Battle b) { Shut = Calm = 0; Twin = Pos; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 2.4f, Pos.z, Bare > 0 ? 2.1f : 1.5f)); if (Phase == 2 && Sealed) Body.Add(new Vector4(Twin.x, 2.4f, Twin.z, 1.4f)); }
    }
}
