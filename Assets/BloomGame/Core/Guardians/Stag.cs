using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The Blight is its winter, and it roots in whatever stands still. What is in one season gives way to the next.
    /// First the four branches of its antlers, two and two in one season. Then the soldiers leave seeds: painted, they grow into traps that it walks into. At last the trees around it hold the shell, their season turns, and gardeners plant new ones.
    /// </summary>
    public sealed class Stag : Warden
    {
        /// <summary>Winter, spring, summer, autumn.</summary>
        public static readonly Pigment[] Year = { Pigment.B, Pigment.G, Pigment.Y, Pigment.R }; const byte First = Battle.Guards + 1; const int Trees = 5; public readonly int[] Season = new int[4], Life = new int[4]; int garden = 300, moon; float stride;
        public Stag(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Sprout();
        protected override float Near => Phase == 1 ? 1.5f : 7; protected override float Pace => Phase == 1 ? 3.8f : 2.6f;
        public static Pigment After(int season) => Year[(season + 1) % 4];
        void Sprout() { int a = rng.Range(0, 4); for (int k = 0; k < 4; k++) { Season[k] = (a + k / 2 * 2) % 4; Life[k] = 2; } }
        public override int Spots(Spot[] into)
        {
            if (Phase == 0) { for (int k = 0; k < 4; k++) into[k] = new Spot { Name = "season" + Season[k], Colour = Year[Season[k]], Fill = Life[k] / 2f, Gone = Life[k] == 0 }; return 4; } if (Phase == 1) { into[0] = new Spot { Name = "plant", Colour = Pigment.G, Fill = Mathf.Min(1, Many(Kind.Plant) / 3f), Wanted = Many(Kind.Plant) == 0 }; return 1; }
            int n = 0; foreach (var t in Things) if (t.Is == Kind.Tree && !t.Gone && n < 5) into[n++] = new Spot { Name = "season" + t.Step, Colour = t.Tone, Fill = t.Fill }; return n;
        }

        public override Aid Help(Battle b)
        {
            var me = b.Hero.Pos; if (Phase == 0) { for (int k = 0; k < 4; k++) if (Life[k] > 0) return new Aid { Any = true, At = Flat(Pos), Near = 2.8f, Press = After(Season[k]) }; return default; } if (Phase == 2) { var t = Nearest(Kind.Tree, me); return t == null ? default : new Aid { Any = true, At = Flat(t.At), Near = 2.2f, Press = After(t.Step) }; }
            var p = Nearest(Kind.Plant, me); if (p != null) return new Aid { Any = true, Hold = true, At = Flat(p.At) + Flat(p.At - Pos).normalized * 3.4f, Near = .8f }; var s = Nearest(Kind.Seed, me); if (s != null) return new Aid { Any = true, At = Flat(s.At), Near = 2 }; int best = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) if (Battle.Hittable(b.Agents[i]) && Flat(b.Agents[i].Pos - me).sqrMagnitude is var m && m < near) { near = m; best = i; } return best < 0 ? default : new Aid { Any = true, At = b.Agents[best].Pos, Near = 2 };
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (Phase != 0 || pressed == Pigment.None) return 0; if (!Once(b)) return .0008f; bool part_ = false; for (int k = 0; k < 4; k++)
            {
                if (Life[k] == 0) continue; var want = After(Season[k]); if (!Fits(b, want)) { part_ |= want.Holds(pressed); continue; } Life[k]--; Say(b, Life[k] == 0 ? "branch" : "bud", want, Pos + Vector3.up * 4, k); Crack(b, Life[k] == 0 ? .201f : .05f, want, Pos + Vector3.up * 3.5f); return .0008f;
            }
            if (part_) return .0008f; for (int k = 0; k < 4; k++) if (Life[k] > 0 && Year[Season[k]] == tint) { Supply(.04f); Say(b, "thrives", tint, Pos + Vector3.up * 4); break; } return 0;
        }

        public override void Felled(Battle b, in Agent a) { if (Phase == 1 && a.Pos.y < 2 && Many(Kind.Seed) + Many(Kind.Plant) < 9 && a.HitId % 2 == 0) Put(Kind.Seed, Flat(a.Pos) + Vector3.up * .4f, .5f, Pigment.W); }
        public override void Joined(Battle b, ref Agent a) { if (a.Group != First) return; Battle.Vanish(ref a); if (Phase != 2 || Many(Kind.Tree) >= Trees) return; Grow(Flat(a.Pos)); Supply(.12f); Say(b, "planted", Pigment.K, a.Pos); }
        void Grow(Vector3 at) { var t = Put(Kind.Tree, at, 1.3f, Year[moon]); t.Step = moon; t.Fill = 1; }

        protected override void Play(Battle b)
        {
            if (Phase == 1) { foreach (var t in Things) { if (t.Is == Kind.Seed) { if (t.T > 900) t.Gone = true; else if (t.T > 12 && Struck(b, t, .3f)) { t.Is = Kind.Plant; t.Tone = Ink(b); t.T = 0; t.Size = 1.2f; t.At.y = 0; Say(b, "grown", t.Tone, t.At); } } else if (t.Is == Kind.Plant) { if (t.T > 840) t.Gone = true; else if (t.T > 20 && Flat(t.At - Pos).magnitude < 2.7f) { Spring(b, t); return; } } } return; }
            if (Phase != 2) return; if (Many(Kind.Tree) == 0 && garden > 0 && Shell > .99f) for (int k = 0; k < Trees; k++) Grow(Home + Hero.Dir(k * 72 + 20) * 9.5f);
            if (Age % (760 - 90 * Level) == 0) { moon = (moon + 1) % 4; foreach (var t in Things) if (t.Is == Kind.Tree) { t.Step = moon; t.Tone = Year[moon]; } Say(b, "turns", Year[moon], Pos + Vector3.up * 4, moon); } Supply(.00005f * Many(Kind.Tree));
            for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == First && Battle.Hittable(a) && a.LureT <= 0) Battle.Send(ref a, Home + Hero.Dir(rng.Range(0, 5) * 72 + 20) * 9.5f, .8f, true, 1); } if (--garden <= 0) { garden = 620; if (Many(Kind.Tree) < Trees) b.Muster("Ashigaru", Home + Hero.Dir(rng.Range(0f, 360f)) * 17, 0, 3, First, true, 3); }
            foreach (var t in Things) { if (t.Is != Kind.Tree || !Struck(b, t, .4f)) continue; if (!Fits(b, After(t.Step))) { if (!After(t.Step).Holds(b.Hero.Base)) { Thud(b, Ink(b), t.At + Vector3.up); Offend(b, t.At); } continue; } t.Fill -= .5f; if (t.Fill > .01f) { Say(b, "bud", Ink(b), t.At + Vector3.up * 2); Crack(b, .02f, Ink(b), t.At + Vector3.up, false); continue; } t.Gone = true; Say(b, "branch", Ink(b), t.At + Vector3.up * 2); Crack(b, .22f, Ink(b), Pos + Vector3.up * 3); return; }
        }

        /// <summary>It has walked into something that grew for her. Red bursts, blue throws it up, everything else holds it.</summary>
        void Spring(Battle b, Thing t) { t.Gone = true; Say(b, "trap", t.Tone, t.At); b.Storm(t.At, 5, t.Tone); bool holds = !t.Tone.Holds(Pigment.R) && !t.Tone.Holds(Pigment.B); Halt(b, holds ? 120 : 60); Crack(b, .20f, t.Tone, Pos + Vector3.up * 2); }
        protected override void Turned(Battle b) { Sprout(); garden = 300; moon = rng.Range(0, 4); }
        protected override void Stalk(Battle b) { var was = Pos; Prowl(b); stride += (Pos - was).magnitude; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 1.9f, Pos.z, Bare > 0 ? 2.4f : 1.8f)); }
        public float Stride => stride;
    }
}
