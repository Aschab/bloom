using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Stopped its hours with the Blight. Twelve stones stand around the needle, and its shadow goes from one to the next; the stone it touches wants its colour.
    /// First three right hours in a row strike the bell. Then the hand runs backwards and leaps, and guards stand on the stones that come next. At last there is no hand any more: whoever is beaten beside a stone in its colour strikes it.
    /// </summary>
    public sealed class Sundial : Warden
    {
        public const int Hours = 12; public const float Ring = 9.2f; const byte First = Battle.Guards + 1; public int Hour, Next = 1, Row; public float Hand, Bow; int clock, sentry; bool met;      // Hand: where the shadow points, in degrees. Bow: how far the needle is bent
        public Sundial(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => .1f; int Span => (Phase == 0 ? 190 : 175) - 22 * Level;
        public Vector3 At(int hour) => Home + Hero.Dir(hour * 30) * Ring;
        Thing Stone(int hour) { foreach (var t in Things) if (t.Is == Kind.Stone && t.Step == hour) return t; return null; }
        public override int Spots(Spot[] into) { if (Phase == 2) { int lit = 0; foreach (var t in Things) if (t.Is == Kind.Stone && t.On) lit++; into[0] = new Spot { Name = "hours", Colour = Pigment.Y, Fill = lit / 9f }; return 1; } var now = Stone(Hour); var then = Stone(Next); into[0] = new Spot { Name = "now", Colour = now?.Tone ?? Pigment.K, Fill = 1 - clock / (float)Span, Gone = met, Wanted = !met }; into[1] = new Spot { Name = "next2", Colour = then?.Tone ?? Pigment.K, Fill = 1 }; into[2] = new Spot { Name = "row", Colour = Pigment.Y, Fill = Row / 3f }; return 3; }

        public override Aid Help(Battle b)
        {
            if (Phase == 2) { int man = -1; Thing at = null; float near = 1e9f; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (!Battle.Hittable(a) || Flat(a.Pos - b.Hero.Pos).sqrMagnitude is var m && m >= near) continue; foreach (var t in Things) if (t.Is == Kind.Stone && !t.On && Flat(t.At - a.Pos).magnitude < 2.6f) { near = Flat(a.Pos - b.Hero.Pos).sqrMagnitude; man = i; at = t; break; } } return man < 0 ? new Aid { Any = true, Hold = true, At = At(Age / 200), Near = 3 } : new Aid { Any = true, At = b.Agents[man].Pos, Near = 2, Press = at.Tone }; }
            if (met) return new Aid { Any = true, Hold = true, At = At(Next) * .8f + Home * .2f, Near = 1 }; if (Blocked(b, Hour)) for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First && Battle.Hittable(b.Agents[i]) && Flat(b.Agents[i].Pos - At(Hour)).magnitude < 2.6f) return new Aid { Any = true, At = b.Agents[i].Pos, Near = 2 }; return new Aid { Any = true, At = At(Hour), Near = 2.4f, Press = Stone(Hour)?.Tone ?? Pigment.R };
        }
        bool Blocked(Battle b, int hour) { if (Phase != 1) return false; for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First && Battle.Hittable(b.Agents[i]) && Flat(b.Agents[i].Pos - At(hour)).magnitude < 2.4f) return true; return false; }

        void Lay_(Battle b) { for (int k = 0; k < Hours; k++) { var t = Put(Kind.Stone, At(k) + Vector3.up * .8f, 1.1f, Tone(), k * 30); t.Step = k; } Next = Then(); }
        Pigment Tone() => Level > 1 && rng.Value < .5f ? Mixtures[rng.Range(0, 3)] : Primary(ref rng);
        int Then() => Phase == 0 ? (Hour + 1) % Hours : (Hour + (rng.Value < .3f ? 9 : 11)) % Hours;

        protected override void Play(Battle b)
        {
            if (Many(Kind.Stone) == 0) Lay_(b); Bow = Mathf.MoveTowards(Bow, 0, .03f); foreach (var t in Things) if (t.Is == Kind.Stone) t.Fill = Mathf.MoveTowards(t.Fill, t.On ? 1 : 0, .06f); if (Phase == 2) { March(b); return; }
            Hand = Mathf.MoveTowardsAngle(Hand, Hour * 30, 3); if (++clock == Span - 46) Say(b, "ticks", Pigment.Y, At(Next)); if (clock >= Span)
            {
                clock = 0; if (!met && Row > 0) { Row = 0; Say(b, "late", Pigment.K, At(Hour)); } var old = Stone(Hour); old.On = false; old.Tone = Tone(); met = false; Hour = Next; Next = Then(); if (Phase == 1 && ++sentry % 2 == 0) { var at = At(Next); b.Muster("Ashigaru", at, Hero.YawOf(Home - at), 3, First, true, 3); }
            }
            if (Phase == 1) for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == First && Battle.Hittable(a) && a.LureT <= 0) Battle.Send(ref a, Flat(a.Pos), .6f, false, 1.2f); }
            var s = Stone(Hour); if (met || !Struck(b, s, .4f)) return; if (Blocked(b, Hour)) { Say(b, "guarded", Pigment.K, s.At); return; } if (!Fits(b, s.Tone)) { if (s.Tone.Holds(b.Hero.Base)) return; if (Row > 0) Say(b, "late", Pigment.K, s.At); Row = 0; Thud(b, Ink(b), s.At); Offend(b, s.At); return; }
            met = s.On = true; Row++; Say(b, "chime", Ink(b), s.At + Vector3.up, Row); if (Row < 3) { Crack(b, .09f, Ink(b), Home + Vector3.up * 2.5f); return; } Row = 0; Bow = 1; Say(b, "hour", Ink(b), Home + Vector3.up * 3); Halt(b, 110); Crack(b, .34f, Ink(b), Home + Vector3.up * 2.5f);
        }

        /// <summary>A file of soldiers walks around the circle where the shadow used to be.</summary>
        void March(Battle b)
        {
            Hand += .3f; int n = 0; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First || !Battle.Hittable(a)) continue; Battle.Send(ref a, Home + Hero.Dir(Hand + n * 24) * Ring, 1.5f, false, .5f); n++; } if (n < 6 && ++sentry > 240) { sentry = 0; b.Muster("Ashigaru", Home + Hero.Dir(Hand) * (Ring + 3), Hand + 90, 9 - n, First, true, 3); } bool all = true; foreach (var t in Things) if (t.Is == Kind.Stone && !t.On) all = false; if (all) foreach (var t in Things) if (t.Is == Kind.Stone) t.On = false;
        }
        public override void Felled(Battle b, in Agent a) { if (Phase != 2 || a.Tint is Pigment.None or Pigment.K) return; foreach (var t in Things) if (t.Is == Kind.Stone && !t.On && Flat(t.At - a.Pos).magnitude < 3.2f && (t.Tone.Suits(a.Tint, a.Tint) || a.Tint.Holds(t.Tone))) { t.On = true; Say(b, "chime", a.Tint, t.At + Vector3.up, 2); Crack(b, .11f, a.Tint, Home + Vector3.up * 2.5f); return; } }
        protected override void Turned(Battle b) { clock = Row = 0; met = false; sentry = 200; }
        protected override void Stalk(Battle b) => Face(b, 1);
        protected override void Rest(Battle b) => Bow = Mathf.MoveTowards(Bow, 1, .04f);
        protected override void Shape(Battle b) { Pos = Home; Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, 1.8f, Pos.z, Bare > 0 ? 2.3f : 1.5f)); }
    }
}
