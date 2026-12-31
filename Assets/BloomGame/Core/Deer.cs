using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The first to forget. Every stroke that lands covers some of it again, in whatever colour. When it is covered it kneels and waits for White, and the last stroke chooses its markings.
    /// </summary>
    public sealed class Deer : Boss
    {
        const int Enough = 6; public bool Covered { get; private set; } public float Speed; public int Knelt; int strokes; float skid; Vector3 from;
        /// <summary>The lesson: it only runs at her, again and again, and nothing wears it down until it has been countered.</summary>
        public bool Drill, Calm;      // Calm: it only watches her
        public Deer(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }

        public float Paint => Covered || Dying || Dead ? 1 : 1 - Share;
        public override bool Gentle => true;
        protected override float Leash => 17;
        protected override bool Ready(Battle b) => !Calm && ToHero(b).magnitude < 15;

        protected override string Choose(string move) => Drill ? "rush" : move;

        /// <summary>Only White opens the shell.</summary>
        protected override bool Yields(Battle b, Pigment tint)
        {
            if (Covered) return tint == Pigment.W && Knelt > 40; Covered = true; Halt(b, 3); Tell(b, "covered", tint); return false;
        }

        protected override void Tend(Battle b)
        {
            if (Drill) { Hp = Mathf.Max(Hp, Def.hp * .8f); Poise = Def.poise; } if (!Covered) return; Reeling = 3; Knelt++; Speed = 0; foreach (var e in b.Events) if (e.Kind == EventKind.StrikeHit && e.Foe == Id && e.Pigment != Pigment.W) strokes++;
            if (strokes >= Enough && b.Hero.White == 0) { strokes = 0; b.Hero.White = 1; b.Emit(EventKind.WhiteGained, Pigment.W, b.Hero.Pos); Tell(b, "lent", Pigment.W); }      // two tries without a white charge: Tabi adds what was missing
        }

        protected override void Stalk(Battle b)
        {
            var d = ToHero(b); float m = d.magnitude; Face(b, 3); var want = Dir(Hero.YawOf(d) + (m < 6 ? 180 : m > 11 ? 0 : 90)); Speed = Mathf.Lerp(Speed, m is < 6 or > 11 ? 5 : 2.4f, .08f); Pos += want * (Speed / 60);
        }
        static Vector3 Dir(float yaw) => Hero.Dir(yaw);

        protected override void Open(Battle b, string move)
        {
            Speed = skid = 0; from = Pos; if (move == "rush") main = Warn(b, Zone.Lane, Pos, Yaw, 19, 1.9f, Move.damage); else { main = Warn(b, Zone.Ring, Pos, 0, 2, 1.1f, Move.damage, low: true); main.EndSize = 15; main.Blow = Blow.Plain; }      // leapt over or dodged: here everything is still allowed
        }

        protected override void Act(Battle b, string move)
        {
            if (move != "rush") return; if (!Locked) { Face(b, 3); if (main != null) main.Yaw = Yaw; }
            if (skid > 0) { skid = skid < .02f ? 0 : skid * .86f; Speed = skid * 60; Pos += Hero.Dir(Yaw) * skid; }
            int end = Move.W + Move.A; if (Drill && T > end + 70) T = b.Hero.Ink > 0 ? end + 70 : end + Move.R;      // it stands open for as long as the black ink waits, and does not keep her waiting otherwise
            float u = Mathf.Clamp01((T - Move.W) / (float)Move.A); if (T >= Move.W && u < 1) { var was = Pos; Pos = from + Hero.Dir(Yaw) * (18 * Mathf.SmoothStep(0, 1, u)); Speed = (Pos - was).magnitude * 60; if (T % 4 == 0) b.Emit(EventKind.BossPart, Pigment.K, Pos, Hero.Dir(Yaw), foe: "trail"); if (b.Hero.Evaded >= b.Tick - 1 && b.Hero.Evaded > 0) { skid = Mathf.Min((Pos - was).magnitude, .5f); T = end; } }      // it ran into nothing and stumbles, so the counter can reach it
            else if (skid <= 0) Speed = 0;
        }

        protected override void Shape(Battle b)
        {
            Pos.y = 0; Body.Clear(); var f = Hero.Dir(Yaw); float low = Covered ? .7f : 1; Body.Add(new Vector4(Pos.x + f.x * .7f, 1.6f * low, Pos.z + f.z * .7f, 1.15f)); Body.Add(new Vector4(Pos.x - f.x * .9f, 1.5f * low, Pos.z - f.z * .9f, 1.15f)); Body.Add(new Vector4(Pos.x + f.x * 1.7f, 2.9f * low, Pos.z + f.z * 1.7f, .7f));
        }
    }
}
