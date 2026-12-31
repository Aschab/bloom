using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>One stretch of black water. Ink: 1 black, 0 clean. Tone: the colour that clears it, or none if any does. Won: the colour that did.</summary>
    public struct Stretch { public Vector3 At; public float Ink; public Pigment Tone, Won; }

    /// <summary>
    /// Spreads the Blight through a river that it leaves wherever it swims, and the river feeds its shell. Whatever is cleared of it runs back up the stream as colour: riding along it is quickest, strokes do it too, and a soldier who falls in dams it.
    /// First any colour clears the water. Then every stretch wants its own. At last it wants mixtures.
    /// It still shows a colour at its head before it rushes, and a stroke of that colour stops it dead.
    /// </summary>
    public sealed partial class Serpent : Boss
    {
        public const int Links = 32, Most = 64; const float Apart = 2.7f, Wide = 2.1f; const int Lap = 16;      // Lap: it swims this many stretches before it attacks for the first time, so that she sees what it leaves behind
         readonly Worm worm;
        public readonly Stretch[] River = new Stretch[Most]; public int Laid; Vector3 mouth;
        Vector3 from, to, middle; float turn = 1; static readonly Pigment[] tones = { Pigment.R, Pigment.Y, Pigment.B, Pigment.O, Pigment.G, Pigment.P };
        public Vector4[] Spine => worm.Spine; public float[] Girth => worm.Girth; public float Low { get => worm.Low; private set => worm.Low = value; }

        public Serpent(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { worm = new Worm(Links, 1, home, 180); Yaw = 180; mouth = home; }
        protected override float Leash => 34;
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 22 && Laid >= Lap;
        bool Charging => Move?.id is "rush" or "mirror" && Calls.Count > 0 && T >= Move.W - 28 && T <= Move.W + 36;
        public override int Spots(Spot[] into) { float black = 0; foreach (var c in River) black += c.Ink; into[0] = new Spot { Name = "river", Colour = Pigment.K, Fill = Mathf.Clamp01(black / 30) }; return 1; }
        public override Aid Help(Battle b) { int best = -1; float near = 1e9f; for (int k = 0; k < Most; k++) if (River[k].Ink > 0 && (River[k].At - b.Hero.Pos).magnitude is var m && m < near) { near = m; best = k; } return best < 0 ? default : new Aid { Any = true, At = River[best].At, Near = 2, Press = River[best].Tone }; }

        // ------------------------------------------------------------ the river
        void Lay(Battle b)
        {
            if ((Pos - mouth).magnitude < Apart) return; mouth = Pos; if (b.Deep(Pos)) return; ref var c = ref River[Laid % Most]; c = new Stretch { At = Flat(Pos), Ink = 1, Tone = Phase == 0 ? Pigment.None : Phase == 1 || b.Hero.Tier < 2 ? Pigments.Primaries[Laid / 9 % 3] : Mixtures[Laid / 9 % 3] }; Laid++; Supply(.0045f);
        }

        void Clear(Battle b, int k, float by, Pigment tint)
        {
            ref var c = ref River[k]; if (c.Ink <= 0) return; c.Ink -= by; if (c.Ink > 0) { if (by > .3f) Crack(b, .004f, tint, c.At, false); return; } c.Ink = 0; c.Won = tint; Tell(b, "stream", tint, k); Crack(b, .034f, tint, c.At);
        }

        void Wash(Battle b)
        {
            var h = b.Hero; bool stroke = Stroke(b), rides = h.Mode == HeroMode.Surf; if (!stroke && !rides) return;
            for (int k = 0; k < Most && Sealed; k++)
            {
                if (River[k].Ink <= 0) continue; var tone = River[k].Tone; bool fits = tone == Pigment.None || tone.Suits(h.Shown, rides ? h.Shown : h.Base) || h.IsDivine || h.Shown == Pigment.K;
                if (stroke && Reached(b, River[k].At, 1.4f)) Clear(b, k, fits ? 1 : .34f, h.Shown); else if (rides && (Flat(h.Pos) - River[k].At).magnitude < Wide + .5f) Clear(b, k, h.LastPigment == Pigment.None ? .03f : fits ? .25f : .06f, h.LastPigment);
            }
        }

        /// <summary>A body in the stream holds it up, and all of it around him clears.</summary>
        void Dam(Battle b, Vector3 at, Pigment tint) { for (int k = 0; k < Most; k++) if (River[k].Ink > 0 && (River[k].At - Flat(at)).magnitude < Wide) { for (int n = 0; n < Most && Sealed; n++) if ((River[n].At - River[k].At).magnitude < 3.4f) Clear(b, n, 1, tint); Tell(b, "dam", tint); return; } }
        public override void Landed(Battle b, ref Agent a) { if (a.Tint == Pigment.None) return; foreach (var c in River) if (c.Ink > 0 && (c.At - Flat(a.Pos)).magnitude < Wide) { var p = a.Pos; var tint = a.Tint; b.Fell(ref a, tint, Vector3.up); Dam(b, p, tint); return; } }
        public override void Felled(Battle b, in Agent a) { if (Sealed && a.State == AgentState.Air) Dam(b, a.Pos, a.Tint); }

        protected override void Opened(Battle b) { for (int k = 0; k < Most; k++) if (River[k].Ink > 0) { River[k].Ink = 0; River[k].Won = b.Hero.Shown; } }
        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (part != 0 || !Charging) return 0; if (!Calls[0].Suits(tint, pressed) && tint != Pigment.K) return Calls[0].Holds(pressed) ? .01f : 0; Tell(b, "rush", Calls[0]); Halt(b, 150); Crack(b, .15f, tint, Spine[0]); return .001f;
        }

        protected override void Tend(Battle b) { Lay(b); Wash(b); if (Phase > 0 && Age % 420 == 0) b.Summon("Kappa", Home + Hero.Dir(rng.Range(0f, 360f)) * 20, 2, 4); }

        // ------------------------------------------------------------ how it moves
        void Swim(float speed, float yaw, float rate) { Yaw = Mathf.MoveTowardsAngle(Yaw, yaw, rate); Pos += Hero.Dir(Yaw) * (speed / 60); }

        protected override void Stalk(Battle b)
        {
            Low = Mathf.MoveTowards(Low, 0, .03f); var d = ToHero(b); if (Age % 260 == 0) turn = -turn; float m = d.magnitude;
            Swim(m > 24 ? 15 : 11, Hero.YawOf(d) + turn * Mathf.Lerp(120, 25, Mathf.InverseLerp(8, 20, m)), 2.4f);
        }

        protected override void Open(Battle b, string move)
        {
            switch (move)
            {
                case "rush": case "mirror": main = Warn(b, Zone.Lane, Pos, Yaw, 26, 2.3f, Move.damage, active: 36); Call(tones[rng.Range(0, b.Hero.Tier > 1 ? 6 : 3)]); break;
                case "spiral":
                    middle = new Vector3(Pos.x, 0, Pos.z); float yaw = Hero.YawOf(ToHero(b)); for (int k = 0; k < 4; k++) { yaw += rng.Range(30f, 75f) * (rng.Range(0, 2) == 0 ? 1 : -1); var h = Warn(b, Zone.Ring, middle, 0, 2, .9f, Move.damage, low: true, delay: k * 50, active: 120); h.EndSize = 22; h.Gap = 64; h.GapYaw = yaw; if (k == 0) main = h; } break;
                case "tail": main = Warn(b, Zone.Fan, Pos, Yaw, 11, 150, Move.damage, low: true); break;
                case "coil": main = Warn(b, Zone.Ring, b.Hero.Pos, 0, 12, 1.1f, Move.damage, low: true, active: 66); main.EndSize = 1; break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            switch (move)
            {
                case "rush": case "mirror":
                    if (!Locked) { Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(ToHero(b)), 5); Pos -= Hero.Dir(Yaw) * .03f; main.Pos = new Vector3(Pos.x, 0, Pos.z); main.Yaw = Yaw; from = Pos; to = Pos + Hero.Dir(Yaw) * 24; }
                    Waver(b); if (T == Move.W - 19 && move == "mirror") { float y = Yaw + 90; var h = Warn(b, Zone.Lane, b.Hero.Pos - Hero.Dir(y) * 13, y, 26, 2.3f, Move.damage, active: 30); h.T = Move.W - 62; }
                    if (T >= Move.W && T <= Move.W + 36) Pos = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, (T - Move.W) / 36f));
                    if (T > Move.W + 36) Low = Mathf.MoveTowards(Low, 1, .08f); break;
                case "flood": Flood(b); break;
                case "tail":
                    if (!Locked) { var d = ToHero(b); if (d.magnitude > 6) Swim(13, Hero.YawOf(d), 5); else Face(b, 5); main.Pos = new Vector3(Pos.x, 0, Pos.z); main.Yaw = Yaw; }
                    else if (T < Move.W + Move.A) { Yaw += 360f / (20 + Move.A); Pos += Hero.Dir(Yaw) * .16f; }
                    else Low = Mathf.MoveTowards(Low, 1, .06f); break;
                case "spiral":
                    if (T < Move.W) { float a = T * 6.5f; Pos = Vector3.MoveTowards(Pos, middle + Hero.Dir(a) * Mathf.Lerp(7.5f, .2f, T / (float)Move.W), .9f); Yaw = Mathf.MoveTowardsAngle(Yaw, a + 90, 10); Low = Mathf.MoveTowards(Low, .4f, .02f); } else { Low = Mathf.MoveTowards(Low, 1, .06f); Face(b, 2); } break;
                case "coil":
                    if (T < Move.W + 66) { var c = main.Pos; var d = Pos - c; d.y = 0; float want = Mathf.Max(5, main.Reach); float a = Hero.YawOf(d) + 5.2f; Pos = Vector3.MoveTowards(Pos, c + Hero.Dir(a) * want, .85f); Yaw = Mathf.MoveTowardsAngle(Yaw, a + 90, 9); if (T < Move.W - 25) main.Pos = Vector3.MoveTowards(main.Pos, new Vector3(b.Hero.Pos.x, 0, b.Hero.Pos.z), .1f); }
                    else Low = Mathf.MoveTowards(Low, 1, .06f); break;
            }
        }

        protected override void Rest(Battle b) => Low = Mathf.MoveTowards(Low, 1, .1f);
        protected override void Shape(Battle b) { Body.Clear(); worm.Pos = Pos; worm.Yaw = Yaw; worm.Shape(Body, Age, Dead ? Fallen : 0); Pos.y = 0; }
    }
}
