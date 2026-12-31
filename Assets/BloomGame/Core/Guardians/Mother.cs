using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Drinks the Blight out of the sea with eight arms, and everything slides towards her. Without four of them the water stands still.
    /// First each arm wants its colour. Then she turns the whirl around, faster, and the arms come back in mixed colours. At last only her mouth is left: she drinks black soldiers, and chokes on painted ones.
    /// </summary>
    public sealed class Mother : Warden
    {
        public const int Arms = 8; const byte First = Battle.Guards + 1; public readonly Pigment[] Tone = new Pigment[Arms]; public readonly float[] Paint = new float[Arms]; public readonly int[] Curl = new int[Arms]; public float Turn, Drink; int food = 60;      // Curl: ticks an arm stays rolled up
        public Mother(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Dress();
        protected override float Leash => .1f;
        void Dress() { int by = rng.Range(0, 3); for (int k = 0; k < Arms; k++) { Tone[k] = Phase == 0 ? Pigments.Primaries[(k + by) % 3] : Mixtures[(k + by) % 3]; Paint[k] = 0; Curl[k] = 0; } }
        public int Curled { get { int n = 0; foreach (int c in Curl) if (c > 0) n++; return n; } }
        public Vector3 Arm(int k) => Home + Hero.Dir(Turn + k * 45) * 7.2f;
        public override int Spots(Spot[] into) { if (Phase == 2) { into[0] = new Spot { Name = "mouth", Colour = Pigment.K, Fill = 1 }; return 1; } int f = near_; into[0] = new Spot { Name = "arm", Colour = Tone[f], Fill = 1 - Paint[f], Gone = Curl[f] > 0, Wanted = Curl[f] == 0 }; into[1] = new Spot { Name = "curled", Colour = Pigment.B, Fill = Curled / 4f }; return 2; }
        int near_; int Closest(Vector3 at) { int best = 0; float near = 1e9f; for (int k = 0; k < Arms; k++) if (Flat(Arm(k) - at).sqrMagnitude + (Curl[k] > 0 ? 999 : 0) is var m && m < near) { near = m; best = k; } return best; }

        public override Aid Help(Battle b)
        {
            if (Phase < 2) { int k = Closest(b.Hero.Pos); return new Aid { Any = true, At = Arm(k) + Hero.Dir(Turn + k * 45) * 1.6f, Near = 1.6f, Press = Tone[k] }; }
            int best = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == First && a.Black && Battle.Hittable(a) && Flat(a.Pos - b.Hero.Pos).sqrMagnitude is var m && m < near) { near = m; best = i; } } return best < 0 ? new Aid { Any = true, Hold = true, At = Home, Near = 9 } : new Aid { Any = true, At = b.Agents[best].Pos, Near = 2 };
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (Phase == 2 || part < 0 || part >= Arms || Curl[part] > 0) return 0; bool right = Tone[part].Suits(tint, pressed) || b.Hero.IsDivine || tint == Pigment.K; if (pressed != Pigment.None && !Once(b)) return .0008f; if (pressed != Pigment.None && !right) return tint.Within(Tone[part]) ? .0008f : 0; Paint[part] += pressed == Pigment.None ? .02f : .5f; if (Paint[part] < 1) return .006f; Roll(b, part, tint); return .0008f;
        }
        void Roll(Battle b, int k, Pigment tint) { Paint[k] = 0; Curl[k] = 1000; Say(b, "curled", tint, Arm(k), k); Crack(b, .2501f, tint, Arm(k) + Vector3.up); }
        /// <summary>A soldier thrown against an arm hurts it as well.</summary>
        public override void Pelt(Battle b, ref Agent a) { if (Phase == 2) { Choke(b, a.Tint == Pigment.None ? Ink(b) : a.Tint, .05f); Battle.Vanish(ref a); return; } int k = Closest(a.Pos); if (Curl[k] > 0) return; Paint[k] += .2f; if (Paint[k] >= 1) Roll(b, k, a.Tint == Pigment.None ? Ink(b) : a.Tint); else Crack(b, .006f, a.Tint, a.Pos, false); }
        void Choke(Battle b, Pigment tint, float by) { Drink = 1; Say(b, "choke2", tint, Home + Vector3.up * 1.5f); Crack(b, by, tint, Home + Vector3.up * 1.5f); }
        public override void Joined(Battle b, ref Agent a) { if (a.Group != First) return; var tint = a.Tint; bool black = a.Black; Battle.Vanish(ref a); if (black) { Supply(.02f); Drink = 1; Say(b, "drank", Pigment.K, Home); } else Choke(b, tint == Pigment.None ? Pigment.B : tint, .085f); }
        public override void Felled(Battle b, in Agent a) { if (Phase == 2 && a.Group == First && Flat(a.Pos - Home).magnitude < 12) Choke(b, a.Tint, .055f); }

        protected override void Play(Battle b)
        {
            float speed = Phase == 1 ? -.36f : .20f, still = 1 - Curled / 5f; Turn += speed * Mathf.Max(.2f, still); if (Drink > 0) Drink -= .03f; near_ = Closest(b.Hero.Pos); for (int k = 0; k < Arms; k++) if (Curl[k] > 0 && --Curl[k] == 0) { Supply(.25f); Say(b, "uncurled", Pigment.K, Arm(k), k); }
            Pull(b, Mathf.Max(.15f, still) * (1 + .15f * Level), Mathf.Sign(speed)); if (Phase != 2) return; int n = 0; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First || !Battle.Hittable(a)) continue; n++; Battle.Send(ref a, Home, .42f, true, 2.6f); if (a.Black && a.Flash > 0 && a.Tint != Pigment.None) { a.Black = false; Stuck = Mathf.Min(Stuck, 200); } }
            if (--food <= 0 && n < 14) { food = 230; b.Muster("Ashigaru", Home + Hero.Dir(rng.Range(0f, 360f)) * 14, 0, 7, First, true, 4); }
        }

        /// <summary>The water takes everyone along who does not ride.</summary>
        void Pull(Battle b, float force, float way)
        {
            for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.State is AgentState.Air or AgentState.Dead or AgentState.Float) continue; var o = Flat(Home - a.Pos); float m = o.magnitude; if (m > 17 || m < 2.6f) continue; a.Pos += (o / m * .022f + new Vector3(-o.z, 0, o.x) / m * (.05f * way)) * force; }
            var h = b.Hero; var d = Flat(Home - h.Pos); float far = d.magnitude; if (h.Mode is HeroMode.Dead or HeroMode.Dodge or HeroMode.Surf || !h.Grounded || far > 18) return; if (far > 2.4f) { h.Pos += (d / far * Mathf.Lerp(.055f, .02f, far / 18) + new Vector3(-d.z, 0, d.x) / far * (.04f * way)) * force; return; } if (Age % 40 == 0) h.TakeHit(46, Home, b, Home);
        }
        protected override void Turned(Battle b) { Dress(); food = 60; }
        protected override void Stalk(Battle b) => Face(b, 1);
        protected override void Shape(Battle b)
        {
            Pos = Home; Pos.y = 0; Body.Clear(); if (Bare > 0) { Body.Add(new Vector4(Pos.x, 1.6f, Pos.z, 3)); return; } if (Phase == 2) { Body.Add(new Vector4(Pos.x, 1, Pos.z, 2)); return; } for (int k = 0; k < Arms; k++) { var p = Arm(k); Body.Add(new Vector4(p.x, Curl[k] > 0 ? -20 : 1.2f, p.z, 1.2f)); }
        }
    }
}
