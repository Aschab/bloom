namespace BloomGame.Core
{
    /// <summary>Painting colours. R Y B are primaries, O G P secondaries, V A H T I M tertiaries (vermilion, amber, chartreuse, teal, indigo, magenta). Saved scrolls hold these numbers: only append.</summary>
    public enum Pigment : byte { None, R, G, B, M, Y, T, W, K, O, P, V, A, H, I }

    public static class Pigments
    {
        public const int Count = 15;
        public static readonly Pigment[] Primaries = { Pigment.R, Pigment.Y, Pigment.B };

        public static Pigment Parse(string s) => (Pigment)System.Enum.Parse(typeof(Pigment), s);
        /// <summary>A phrase is a number in base four, one digit for each colour pressed, so that it costs nothing to look one up: R 1, Y 2, B 3, RY 1*4+2.</summary>
        public static int Digit(this Pigment p) => p == Pigment.R ? 1 : p == Pigment.Y ? 2 : 3;
        public static int Phrase(string s) { int n = 0; foreach (char c in s) n = n * 4 + "RYB".IndexOf(c) + 1; return n; }
        /// <summary>Red, yellow and blue one after the other, in any order: that is white, whoever has learned to mix what.</summary>
        public static bool Whole(int phrase) => (phrase >> 4) * (phrase >> 2 & 3) * (phrase & 3) == 6;
        /// <summary>The primaries in a colour as bits: red 1, yellow 2, blue 4. Of: the colour they make together.</summary>
        public static int Bits(this Pigment p) { int n = 0; for (int k = 0; k < 3; k++) if (p.Holds(Primaries[k])) n |= 1 << k; return n; }
        public static Pigment Of(int bits) => bits switch { 1 => Pigment.R, 2 => Pigment.Y, 4 => Pigment.B, 3 => Pigment.O, 5 => Pigment.P, 6 => Pigment.G, 7 => Pigment.W, _ => Pigment.None };
        public static int Parts(int bits) => (bits & 1) + (bits >> 1 & 1) + (bits >> 2 & 1);
        public static int Strokes(int phrase) => phrase == 0 ? 0 : phrase < 4 ? 1 : phrase < 16 ? 2 : 3;
        /// <summary>The buttons that make a colour, in the order that is easiest to say: "RY" for orange, "RRB" for magenta.</summary>
        public static string Recipe(this Pigment p) => p switch { Pigment.O => "RY", Pigment.G => "YB", Pigment.P => "RB", Pigment.V => "RRY", Pigment.A => "YYR", Pigment.H => "YYB", Pigment.T => "BBY", Pigment.I => "BBR", Pigment.M => "RRB", Pigment.W => "RYB", _ => p.ToString() };
        /// <summary>When a colour is learned: 1 from the start, 2 after the General, 3 after the Serpent.</summary>
        public static int Tier(this Pigment p) => p is Pigment.O or Pigment.G or Pigment.P ? 2 : p is Pigment.V or Pigment.A or Pigment.H or Pigment.T or Pigment.I or Pigment.M ? 3 : 1;
        public static bool Primary(this Pigment p) => p is Pigment.R or Pigment.Y or Pigment.B;

        /// <summary>The colour on the other side of the wheel.</summary>
        public static Pigment Opposite(this Pigment p) => p switch { Pigment.R => Pigment.G, Pigment.G => Pigment.R, Pigment.B => Pigment.O, Pigment.O => Pigment.B, Pigment.Y => Pigment.P, Pigment.P => Pigment.Y, Pigment.V => Pigment.T, Pigment.T => Pigment.V, Pigment.A => Pigment.I, Pigment.I => Pigment.A, Pigment.H => Pigment.M, Pigment.M => Pigment.H, _ => Pigment.None };
        /// <summary>Whether a stroke answers a wanted colour: by the colour it became, by the button that was pressed, or because white holds them all.</summary>
        public static bool Suits(this Pigment want, Pigment shown, Pigment pressed) => want != Pigment.None && (shown == want || pressed == want || shown == Pigment.W);
        /// <summary>Everything in this colour is also in the other one: a mixture on its way.</summary>
        public static bool Within(this Pigment part, Pigment whole) { if (part is Pigment.None or Pigment.K or Pigment.W || whole is Pigment.None or Pigment.K or Pigment.W) return false; string r = whole.Recipe(); foreach (char c in part.Recipe()) if (r.IndexOf(c) < 0) return false; return true; }
        public static bool Holds(this Pigment p, Pigment primary) => primary.Primary() && p != Pigment.None && p != Pigment.K && p.Recipe().Contains(primary.ToString());

        /// <summary>The colour of a phrase such as "RYY". Only the proportions matter, never the order.</summary>
        public static Pigment Mix(string phrase)
        {
            int r = 0, y = 0, b = 0; foreach (char c in phrase) if (c == 'R') r++; else if (c == 'Y') y++; else if (c == 'B') b++;
            if (r > 0 && y > 0 && b > 0) return Pigment.W;
            if (b == 0) return y == 0 ? r > 0 ? Pigment.R : Pigment.None : r == 0 ? Pigment.Y : r > y ? Pigment.V : y > r ? Pigment.A : Pigment.O;
            if (r == 0) return y == 0 ? Pigment.B : y > b ? Pigment.H : b > y ? Pigment.T : Pigment.G;
            return r > b ? Pigment.M : b > r ? Pigment.I : Pigment.P;
        }

        public static Pigment Mix(Pigment a, Pigment b) => !a.Primary() || a == b ? b : !b.Primary() ? a : Mix(a.ToString() + b);
    }
}
