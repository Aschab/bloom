using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Bets the Blight on every hand. Three cards lie in front of her; the one she strikes says what hurts him, until the hand is over. He always keeps to his own rules.
    /// First one rule. Then a stake: whoever stays unhurt for a whole hand wins a great deal, whoever does not pays. At last two rules at once, and one of the cards lies face down.
    /// </summary>
    public sealed class Gambler : Warden
    {
        public const int Rules = 9; public static readonly string[] Names = { "air", "red", "yellow", "blue", "ride", "thrown", "edge", "finish", "mixed" }; static readonly float[] worth = { .08f, .06f, .06f, .06f, .12f, .09f, .10f, .12f, .10f }; const int Hand_ = 900;
        public int Rule = -1, Other = -1, Left; public bool Bet, Shown_; int deal = 60, edge; float hp;      // Rule and Other: what hurts him now. Left: ticks this hand still lasts. Shown_: the second rule has shown itself
        public Gambler(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 17; protected override float Near => 6; protected override float Pace => 2.4f;
        public override int Spots(Spot[] into) { if (Rule < 0) { int n = 0; for (int k = Things.Count - 1; k >= 0 && n < 3; k--) if (Things[k] is { Is: Kind.Card, Gone: false } t) into[n++] = new Spot { Name = t.On ? "hidden" : "rule." + Names[t.Step], Colour = t.Tone, Fill = 1, Wanted = true }; return n; } float left = Left / (float)Hand_; into[0] = new Spot { Name = "rule." + Names[Rule], Colour = Tint_(Rule), Fill = left, Wanted = true }; if (Other >= 0) into[1] = new Spot { Name = Shown_ ? "rule." + Names[Other] : "hidden", Colour = Shown_ ? Tint_(Other) : Pigment.K, Fill = left }; else if (Bet) into[1] = new Spot { Name = "stake", Colour = Pigment.Y, Fill = 1 - left }; else return 1; return 2; }
        public static Pigment Tint_(int rule) => rule switch { 1 => Pigment.R, 2 => Pigment.Y, 3 => Pigment.B, 8 => Pigment.G, 7 => Pigment.P, _ => Pigment.W };

        public override Aid Help(Battle b)
        {
            var h = b.Hero; if (Rule < 0) { Thing best = null; float least = 1e9f; foreach (var t in Things) if (t.Is == Kind.Card && !t.Gone && Flat(t.At - h.Pos).magnitude + (t.Step is 5 or 6 && !t.On ? 40 : 0) is var m && m < least) { least = m; best = t; } return best == null ? new Aid { Any = true, Hold = true, At = Home, Near = 5 } : new Aid { Any = true, At = Flat(best.At), Near = 1.8f }; }
            var a = new Aid { Any = true, At = Flat(Pos), Near = 2.4f }; switch (Rule) { case 0: a.Leap = true; break; case 1: a.Press = Pigment.R; break; case 2: a.Press = Pigment.Y; break; case 3: a.Press = Pigment.B; break; case 8: a.Press = Pigment.G; break; case 4: float far = Flat(Pos - h.Pos).magnitude; if (h.Mode == HeroMode.Surf && far < 3.4f) a.Now = true; else if (h.Mode == HeroMode.Strike) a.Hold = true; else { a.Ride = true; a.Near = 0; } break; } return a;
        }

        bool Hits(Battle b, int rule, Pigment tint, Pigment pressed) { var h = b.Hero; return rule switch { 0 => Aloft(b), 1 => pressed == Pigment.R, 2 => pressed == Pigment.Y, 3 => pressed == Pigment.B, 4 => h.Surfed, 6 => edge > 0, 7 => h.Finisher, 8 => tint.Tier() > 1, _ => false }; }
        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (pressed == Pigment.None) return 0; if (!Once(b)) return .0008f; if (Rule < 0) return 0; bool one = Hits(b, Rule, tint, pressed), two = Other >= 0 && Hits(b, Other, tint, pressed); if (!one && !two) return 0; if (two && !Shown_) { Shown_ = true; Say(b, "revealed", tint, Pos + Vector3.up * 3, Other); } Say(b, "pays", tint, Pos + Vector3.up * 2); Crack(b, ((one ? worth[Rule] : 0) + (two ? worth[Other] : 0)) * (Bet ? .8f : 1), tint, Pos + Vector3.up * 2); return .0008f;
        }
        public override void Pelt(Battle b, ref Agent a) { if (Rule != 5 && Other != 5) { Crack(b, .008f, a.Tint, a.Pos, false); return; } if (Other == 5) Shown_ = true; Say(b, "pays", a.Tint, a.Pos); Crack(b, worth[5], a.Tint, Pos + Vector3.up * 2); }
        protected override void Dodged(Battle b, Hazard h) => edge = 200;

        protected override void Play(Battle b)
        {
            var h = b.Hero; if (edge > 0) edge--; if (Rule < 0)
            {
                if (Many(Kind.Card) == 0) { if (--deal > 0) return; int n = rng.Range(0, Rules), left = Phase == 2 ? rng.Range(0, 3) : -1; for (int k = 0; k < 3; k++) { var t = Put(Kind.Card, Flat(Pos) + Hero.Dir(Hero.YawOf(ToHero(b)) + (k - 1) * 42) * 4.4f + Vector3.up * 1.3f, .9f, Pigment.W, Hero.YawOf(ToHero(b)) + 180); t.Step = (n + k * (rng.Value < .5f ? 1 : 2) + k) % Rules; t.On = k == left; t.Tone = t.On ? Pigment.K : Tint_(t.Step); } Say(b, "dealt", Pigment.W, Pos + Vector3.up * 2); return; }
                Thing pick = null; float near = 1e9f; foreach (var t in Things) if (t.Is == Kind.Card && t.T > 20 && Struck(b, t, .2f) && Flat(t.At - h.Pos - h.Forward * 1.5f).sqrMagnitude is var m && m < near) { near = m; pick = t; } if (pick == null) return; Rule = pick.Step; Shown_ = false; Other = -1; if (Phase == 2) do Other = rng.Range(0, Rules); while (Other == Rule); if (pick.On) { (Rule, Other) = (Other, Rule); } Bet = Phase == 1; Left = Hand_ - 120 * Level; hp = h.Hp; Clear(Kind.Card); Say(b, Bet ? "staked" : "drawn", Tint_(Rule), pick.At, Rule); return;
            }
            if (Bet && h.Hp < hp - .5f) { Say(b, "loses", Pigment.K, h.Pos + Vector3.up); Supply(.12f); Rule = -1; Bet = false; deal = 80; return; } hp = Bet ? Mathf.Max(hp, h.Hp) : h.Hp; if (--Left > 0) return; Rule = Other = -1; deal = 70; if (!Bet) { Say(b, "over", Pigment.K, Pos + Vector3.up * 2); return; } Bet = false; Say(b, "wins", Pigment.Y, Pos + Vector3.up * 2); Halt(b, 80); Crack(b, .24f, Ink(b), Pos + Vector3.up * 2);
        }
        protected override void Turned(Battle b) { Rule = Other = -1; Bet = false; deal = 50; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 2, Pos.z, Bare > 0 ? 2.3f : 1.5f)); }
    }
}
