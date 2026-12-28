namespace BloomGame.Core
{
    public enum Pigment : byte { None, R, G, B, M, Y, C, W, K }

    public static class Pigments
    {
        public static Pigment Parse(string s) => (Pigment)System.Enum.Parse(typeof(Pigment), s);

        public static Pigment Mix(Pigment a, Pigment b)
        {
            if (a == b || a == Pigment.None) return b;
            bool r = a == Pigment.R || b == Pigment.R, g = a == Pigment.G || b == Pigment.G;
            return r && g ? Pigment.Y : r ? Pigment.M : Pigment.C;
        }
    }
}
