using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Blooms inside the Blight and lets nothing in. Its petals open to their own colours, and its courtiers walk in from all sides to close them again.
    /// First there are three rings of petals. Then six petals that turn, and only the one in front of her counts. At last it is shut for good, and only its courtiers can go in: painted in the colour they carry, they open it for her.
    /// </summary>
    public sealed class Peony : Warden
    {
        const byte First = Battle.Guards + 1, Court = Battle.Guards + 9; public const int Petals = 6; public readonly Pigment[] Tone = new Pigment[Petals]; public readonly int[] Open_ = new int[Petals]; public float Turn; int bees = 300, puff; readonly int[] gone = new int[3];      // Open_: ticks a petal still stays open
        public Peony(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Dress();
        protected override float Leash => .1f;
        public int Shown => Phase == 1 ? Petals : 3;
        void Dress() { for (int k = 0; k < Petals; k++) { Open_[k] = 0; Tone[k] = k < 3 ? Mixtures[k] : Pigments.Primaries[k - 3]; } for (int k = Shown - 1; k > 0; k--) { int j = rng.Range(0, k + 1); (Tone[k], Tone[j]) = (Tone[j], Tone[k]); } }
        /// <summary>The petal she stands in front of.</summary>
        public int Facing(Vector3 at) => (Mathf.RoundToInt((Hero.YawOf(Flat(at - Pos)) - Turn) / 60) % 6 + 6) % 6;
        public override int Spots(Spot[] into) { if (Phase == 1) { int f = facing; into[0] = new Spot { Name = "petal", Colour = Tone[f], Fill = Open_[f] > 0 ? 0 : 1, Gone = Open_[f] > 0, Wanted = Open_[f] == 0 }; return 1; } for (int k = 0; k < 3; k++) into[k] = new Spot { Name = Phase == 0 ? "ring" : "pollen", Colour = Tone[k], Fill = 1 - Open_[k] / 900f, Gone = Phase == 0 && Open_[k] > 0, Wanted = Phase == 0 && Open_[k] == 0 && k == Next }; return 3; }
        int facing; int Next { get { for (int k = 0; k < Shown; k++) if (Open_[k] == 0) return k; return 0; } }

        public override Aid Help(Battle b)
        {
            if (Phase == 0) return new Aid { Any = true, At = Pos, Near = 4.8f, Press = Tone[Next] }; if (Phase == 1) { int f = Facing(b.Hero.Pos); if (Open_[f] == 0) return new Aid { Any = true, At = Pos, Near = 5, Press = Tone[f] }; return new Aid { Any = true, Hold = true, At = Pos + Hero.Dir(Hero.YawOf(Flat(b.Hero.Pos - Pos)) + 40) * 5, Near = .5f }; }
            int best = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group is >= First and < First + 3 && Battle.Hittable(a) && Flat(a.Pos - b.Hero.Pos).sqrMagnitude is var m && m < near) { near = m; best = i; } } return best < 0 ? default : new Aid { Any = true, At = b.Agents[best].Pos, Near = 2, Press = Tone[b.Agents[best].Group - First] };
        }

        void Unfold(Battle b, int k, Pigment tint) { Open_[k] = Phase == 0 ? 900 : 1300; Say(b, "petal", tint, Pos + Hero.Dir(Phase == 1 ? Turn + k * 60 : Yaw) * 2.6f, k); Crack(b, 1f / Shown + .001f, tint, Pos + Vector3.up * 2); }
        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (pressed == Pigment.None || Phase == 2) return 0; if (Phase == 0) { for (int k = 0; k < 3; k++) if (Open_[k] == 0 && Fits(b, Tone[k])) { if (Once(b)) Unfold(b, k, tint); return .0008f; } for (int k = 0; k < 3; k++) if (Open_[k] == 0 && tint.Within(Tone[k])) return .0008f; return 0; }
            int f = Facing(b.Hero.Pos); if (Open_[f] > 0) return .0008f; if (Fits(b, Tone[f])) { if (Once(b)) Unfold(b, f, tint); return .0008f; } if (tint.Within(Tone[f])) return .0008f; if (puff == 0) { puff = 50; for (int k = 0; k < 5; k++) Shoot(Pos + Hero.Dir(Turn + f * 60) * 2.5f, Turn + f * 60 + (k - 2) * 16, 5, Tone[f], 34); } return 0;
        }

        protected override void Play(Battle b)
        {
            facing = Facing(b.Hero.Pos); if (puff > 0) puff--; if (Phase == 1) Turn += .22f + .08f * Level; for (int k = 0; k < Shown; k++) if (Phase < 2 && Open_[k] > 0 && --Open_[k] == 0) Shut(b, k); if (Phase == 2) { Pollen(b); return; }
            if (--bees <= 0) { bees = Level > 1 ? 420 : 560; var at = Pos + Hero.Dir(rng.Range(0f, 360f)) * 16; b.Muster("Parasol", at, Hero.YawOf(Pos - at), 4, Court, true, 2); } for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == Court && Battle.Hittable(a)) Battle.Send(ref a, Pos, .9f, true, 3.4f); }
        }
        void Shut(Battle b, int k) { Open_[k] = 0; Supply(1f / Shown); Say(b, "closed", Pigment.K, Pos + Vector3.up * 2, k); }

        /// <summary>Three companies carry pollen around it. One stroke in their colour, and they run to the flower.</summary>
        void Pollen(Battle b)
        {
            for (int k = 0; k < 3; k++)
            {
                byte g = (byte)(First + k); int n = 0; var sum = Vector3.zero; Turn += .05f; var stand = Pos + Hero.Dir(Turn + k * 120) * 9; for (int i = 0; i < b.Count; i++)
                {
                    ref var a = ref b.Agents[i]; if (a.Group != g || a.State == AgentState.Dead) continue; if (a.Ally) { Battle.Send(ref a, Pos, 1.8f, true, 3.2f); continue; } if (!Battle.Hittable(a)) continue; if (a.Flash > 0 && a.Tint != Pigment.None && Tone[k].Suits(a.Tint, a.Tint)) { Say(b, "sent", a.Tint, a.Pos); b.Turn(ref a, a.Tint); Battle.Send(ref a, Pos, 1.8f, true, 3.2f); Stuck = Mathf.Min(Stuck, 200); continue; }
                    n++; sum += a.Pos; Battle.Send(ref a, stand + Hero.Dir(i * 137) * 1.4f, 1.1f);
                }
                Thing seed = null; foreach (var t in Things) if (t.Is == Kind.Seed && t.Step == k) seed = t; if (n == 0) { if (seed != null) seed.Gone = true; if (++gone[k] < 260) continue; gone[k] = 0; b.Muster("Ashigaru", stand, Turn, 5, g, true, 3); for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == g) b.Agents[i].Hp = 420; continue; }
                gone[k] = 0; if (seed == null) { seed = Put(Kind.Seed, stand, .55f, Tone[k]); seed.Step = k; } seed.At = Vector3.Lerp(seed.At, sum / n + Vector3.up * 3.1f, .1f);
            }
        }
        public override void Joined(Battle b, ref Agent a)
        {
            if (a.Group == Court) { Battle.Vanish(ref a); int k = -1; for (int n = 0; n < Shown; n++) if (Open_[n] > 0 && (k < 0 || Open_[n] < Open_[k])) k = n; if (k >= 0) Shut(b, k); return; }
            if (!a.Ally || a.Group is < First or >= First + 3) return; var tint = a.Tint; Battle.Vanish(ref a); Say(b, "pollen", tint, Pos + Vector3.up * 2); Crack(b, .11f, tint, Pos + Vector3.up * 2.4f);
        }
        public override void Felled(Battle b, in Agent a) { if (a.Group == Court) Crack(b, .01f, a.Tint, a.Pos, false); }
        protected override void Turned(Battle b) { Dress(); gone[0] = gone[1] = gone[2] = 200; bees = 400; }
        protected override void Stalk(Battle b) => Face(b, .4f);
        protected override void Shape(Battle b) { Pos = Home; Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, 1.8f, Pos.z, 2.7f)); }
    }
}
