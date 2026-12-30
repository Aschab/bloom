using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The first to forget. Every stroke that lands covers some of it again, in whatever colour. When it is covered it kneels and waits for White, and the last stroke chooses its markings.
    /// </summary>
    public sealed class Deer : Boss
    {
        const int Enough = 6; public bool Covered { get; private set; } public float Speed; public int Knelt; int strokes; Vector3 from;
        public Deer(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }

        public float Paint => Covered || Dying || Dead ? 1 : 1 - Share;
        public override bool Patient => true;
        protected override float Leash => 17;
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 15;

        /// <summary>Only White opens the shell.</summary>
        protected override bool Yields(Battle b, Pigment tint)
        {
            if (Covered) return tint == Pigment.W && Knelt > 40; Covered = true; Halt(b, 3); Tell(b, "covered", tint); return false;
        }

        protected override void Tend(Battle b)
        {
            if (!Covered) return; Reeling = 3; Knelt++; Speed = 0; foreach (var e in b.Events) if (e.Kind == EventKind.StrikeHit && e.Foe == Id && e.Pigment != Pigment.W) strokes++;
            if (strokes >= Enough && b.Hero.White == 0) { strokes = 0; b.Hero.White = 1; b.Emit(EventKind.WhiteGained, Pigment.W, b.Hero.Pos); Tell(b, "lent", Pigment.W); }      // two tries without a white charge: Tabi adds what was missing
        }

        protected override void Stalk(Battle b)
        {
            var d = ToHero(b); float m = d.magnitude; Face(b, 3); var want = Dir(Hero.YawOf(d) + (m < 6 ? 180 : m > 11 ? 0 : 90)); Speed = Mathf.Lerp(Speed, m is < 6 or > 11 ? 5 : 2.4f, .08f); Pos += want * (Speed / 60);
        }
        static Vector3 Dir(float yaw) => Hero.Dir(yaw);

        protected override void Open(Battle b, string move)
        {
            Speed = 0; from = Pos; if (move == "rush") main = Warn(b, Zone.Lane, Pos, Yaw, 19, 1.9f, Move.damage); else { main = Warn(b, Zone.Ring, Pos, 0, 2, 1.1f, Move.damage, low: true); main.EndSize = 15; }
        }

        protected override void Act(Battle b, string move)
        {
            if (move != "rush") return; if (!Locked) { Face(b, 3); if (main != null) main.Yaw = Yaw; }
            float u = Mathf.Clamp01((T - Move.W) / (float)Move.A); if (T >= Move.W && u < 1) { var was = Pos; Pos = from + Hero.Dir(Yaw) * (18 * Mathf.SmoothStep(0, 1, u)); Speed = (Pos - was).magnitude * 60; if (T % 4 == 0) b.Emit(EventKind.BossPart, Pigment.K, Pos, Hero.Dir(Yaw), foe: "trail"); } else Speed = 0;
        }

        protected override void Shape(Battle b)
        {
            Pos.y = 0; Body.Clear(); var f = Hero.Dir(Yaw); float low = Covered ? .7f : 1; Body.Add(new Vector4(Pos.x + f.x * .7f, 1.6f * low, Pos.z + f.z * .7f, 1.15f)); Body.Add(new Vector4(Pos.x - f.x * .9f, 1.5f * low, Pos.z - f.z * .9f, 1.15f)); Body.Add(new Vector4(Pos.x + f.x * 1.7f, 2.9f * low, Pos.z + f.z * 1.7f, .7f));
        }
    }
}
