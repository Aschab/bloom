namespace BloomGame.Core
{
    /// <summary>xorshift32, so runs and paintings replay identically everywhere.</summary>
    public struct Rng
    {
        uint s;
        public Rng(uint seed) { s = seed == 0 ? 1 : seed; }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int b) => a + (int)(Next() % (uint)(b - a));
    }
}
