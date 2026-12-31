using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The sea itself, with the Blight on its crest. Nothing breaks it at once; colours that follow each other around the wheel lift each other until it breaks by itself.
    /// First four strokes in the order of the wheel. Then it comes in bands, and she rides through each one in its colour. At last its own soldiers ride on the crest, and without them it falls.
    /// </summary>
    public sealed class Wave : Warden
    {
        public const int Riders = 6; const byte First = Battle.Guards + 1; static readonly Pigment[] all = { Pigment.R, Pigment.O, Pigment.Y, Pigment.G, Pigment.B, Pigment.P }; static readonly float[] lift = { .08f, .15f, .24f, .34f };
        public Pigment Crest = Pigment.R; public int Run, Left; public float High = 1; int late, turn = 1, away = 120; bool mixes = true;      // Run: how many right strokes in a row. Left: riders on the crest
        public Wave(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Near => 7.5f; protected override float Pace => 3.4f;
        public Pigment Next { get { int k = Array.IndexOf(all, Crest), by = mixes ? 1 : 2; return all[(k + by * turn + 6) % 6]; } }
        public override int Spots(Spot[] into) { if (Phase == 0) { into[0] = new Spot { Name = "crest", Colour = Crest, Fill = 1 }; into[1] = new Spot { Name = "next", Colour = Next, Fill = Run / 4f, Wanted = true }; return 2; } into[0] = Phase == 1 ? new Spot { Name = "band", Colour = band, Fill = band == Pigment.K ? 0 : 1, Wanted = band != Pigment.K } : new Spot { Name = "riders", Colour = Pigment.K, Fill = Left / (float)Riders }; return 1; }
        Pigment band = Pigment.K;
        Hazard Coming(Battle b) { Hazard best = null; foreach (var h in b.Hazards) if (h.Shape == Zone.Wave && h.Tint != Pigment.None && !h.Done && (best == null || h.Windup - h.T < best.Windup - best.T) && h.Covers(b.Hero.Pos)) best = h; return best; }

        public override Aid Help(Battle b)
        {
            if (Phase == 0) return new Aid { Any = true, At = Flat(Pos), Near = 4, Press = Next }; if (Phase == 1) { var h = Coming(b); if (h == null) return new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 9 }; return b.Hero.Shown == h.Tint ? new Aid { Any = true, Ride = true, At = Flat(b.Hero.Pos) - Hero.Dir(h.Yaw) * 6, Near = 1 } : new Aid { Any = true, At = Flat(b.Hero.Pos) + b.Hero.Forward, Near = 9, Press = h.Tint }; }
            for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First && Battle.Hittable(b.Agents[i])) return new Aid { Any = true, At = b.Agents[i].Pos, Near = 2 }; return new Aid { Any = true, At = Flat(Pos), Near = 4 };
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (Phase != 0 || pressed == Pigment.None) return 0; if (!Once(b)) return .0008f; var want = Next; if (Fits(b, want)) { Run++; late = 420; Crest = want; High = Mathf.Min(2, High + .25f); Say(b, "lifted", want, Pos + Vector3.up * 2, Run); Crack(b, lift[Mathf.Min(Run, 4) - 1], want, Pos + Vector3.up * 2); if (Run >= 4) { Run = 0; if (Level > 0) turn = -turn; } return .0008f; }
            if (tint == Crest || pressed == Crest || want.Holds(pressed)) return .0008f; if (Run > 0) Say(b, "broke", Pigment.K, Pos); Run = 0; High = 1; return 0;
        }
        protected override void Dodged(Battle b, Hazard h) { if (Phase != 1 || h.Shape != Zone.Wave) return; if (h.Tint == Pigment.None || b.Hero.Mode != HeroMode.Surf) { Crack(b, .03f, Ink(b), b.Hero.Pos, false); return; } Say(b, "rode", h.Tint, b.Hero.Pos); Crack(b, .19f, h.Tint, Pos + Vector3.up * 2); }
        public override void Felled(Battle b, in Agent a) { if (Phase != 2 || a.Group != First) return; Left--; Say(b, "rider", a.Tint, a.Pos); Crack(b, Left <= 0 ? .24f : .055f, a.Tint, Pos + Vector3.up * 2.4f); }

        protected override void Play(Battle b)
        {
            if (mixes && b.Hero.Tier < 2) mixes = false; if (!mixes && Crest.Tier() > 1) Crest = Pigment.R; if (late > 0 && --late == 0) { Run = 0; High = 1; } band = Coming(b)?.Tint ?? Pigment.K; if (Level > 1 && Phase == 1) foreach (var h in b.Hazards) if (h.Shape == Zone.Wave && h.T == h.Windup - 34) h.Tint = Primary(ref rng);
            if (Phase != 2) return; Left = 0; var f = Hero.Dir(Yaw); var s = Hero.Dir(Yaw + 90); for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First || !Battle.Hittable(a)) continue; Battle.Send(ref a, Flat(Pos) + f * 3.2f + s * ((Left - 2.5f) * 1.7f), 1.7f); Left++; }
            High = Mathf.Lerp(High, .7f + .2f * Left, .03f); if (Left == 0 && ++away > 200) { away = 0; b.Muster("Ashigaru", Flat(Pos) + f * 4, Yaw, Riders, First, true, 6); Say(b, "crewed", Pigment.K, Pos); }
        }
        protected override void Open(Battle b, string move) { base.Open(b, move); if (move != "band") return; for (int k = 0; k < 3; k++) { float yaw = Yaw + (k == 1 ? 40 : k == 2 ? -40 : 0); var h = Warn(b, Zone.Wave, Flat(b.Hero.Shadow) - Hero.Dir(yaw) * 20, yaw, 40, 18, Move.damage, delay: k * 76, active: 108); h.Tint = Pigments.Primaries[(verse + k) % 3]; if (k == 0) main = h; } verse++; }
        protected override void Turned(Battle b) { Run = 0; High = 1; away = 150; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); var s = Hero.Dir(Yaw + 90); for (int k = -2; k < 3; k++) { var p = Pos + s * (k * 2.5f) - Hero.Dir(Yaw) * (Mathf.Abs(k) * .5f); Body.Add(new Vector4(p.x, 1.5f, p.z, Bare > 0 ? 2.1f : 1.7f)); } }
    }
}
