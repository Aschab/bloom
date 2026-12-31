using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Flies too high for any brush, with the Blight in front of the sun. The only part of it that touches the ground is its shadow.
    /// First the whole shadow has to be painted. Then it loses burning feathers, and each goes out in the colour across the wheel. At last there are two shadows; soldiers seek the shade of the real one, and thrown up from there they hit it.
    /// </summary>
    public sealed class Falcon : Warden
    {
        public const int Cells = 11; const byte First = Battle.Guards + 1; const int Coats = 2; public readonly int[] Paint = new int[Cells], Dry = new int[Cells]; public Vector3 Shade, False_; public float High = 9, Bank; int drop = 60, crowd = 60; float orbit; static readonly Pigment[] fires = { Pigment.R, Pigment.O, Pigment.Y };
        public Falcon(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Shade = home; False_ = home + Vector3.right * 9; }
        protected override float Leash => 22;
        /// <summary>The shadow: four places along each wing, three along the body.</summary>
        public Vector3 Cell(int k) => Shade + Hero.Dir(Yaw + 90) * (k < 8 ? (k < 4 ? k - 4.4f : k - 2.6f) * 2.3f : 0) + Hero.Dir(Yaw) * (k < 8 ? -.5f * Mathf.Abs(k < 4 ? k - 4 : k - 3) : (k - 9) * 2.1f);
        public int Covered { get { int n = 0; foreach (int c in Paint) if (c >= Coats) n++; return n; } }
        public override int Spots(Spot[] into) { if (Phase == 1) { Thing f = Low(Home); into[0] = new Spot { Name = "feather", Colour = f?.Tone ?? Pigment.K, Fill = 1 }; into[1] = new Spot { Name = "cools", Colour = f?.Tone.Opposite() ?? Pigment.K, Fill = 1, Wanted = f != null }; return 2; } into[0] = new Spot { Name = Phase == 0 ? "shadow" : "shade", Colour = Pigment.B, Fill = Phase == 0 ? Covered / (float)(Cells - 1) : 1, Wanted = Phase == 0 }; return 1; }
        Thing Low(Vector3 at) { Thing best = null; float least = 1e9f; foreach (var t in Things) if (t.Is == Kind.Feather && !t.Gone && t.At.y < 5 && t.At.y * 1.5f + Flat(t.At - at).magnitude is var m && m < least) { least = m; best = t; } return best; }

        public override Aid Help(Battle b)
        {
            if (Phase == 0) { int k = -1; float near = 1e9f; for (int n = 0; n < Cells; n++) if (Paint[n] < Coats && Flat(Cell(n) - b.Hero.Pos).sqrMagnitude is var m && m < near) { near = m; k = n; } return new Aid { Any = true, At = Cell(Mathf.Max(0, k)), Near = 1.6f }; }
            if (Phase == 1) { var f = Low(b.Hero.Pos); return f == null ? new Aid { Any = true, Hold = true, At = Home, Near = 6 } : new Aid { Any = true, At = Flat(f.At), Near = 2, Press = f.Tone.Opposite() }; }
            int best = -1; float close = 1e9f; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (Battle.Hittable(a) && a.State != AgentState.Air && Flat(a.Pos - Shade).magnitude < 4.5f && Flat(a.Pos - b.Hero.Pos).sqrMagnitude is var m && m < close) { close = m; best = i; } } return best < 0 ? new Aid { Any = true, Hold = true, At = Shade, Near = 3 } : new Aid { Any = true, At = b.Agents[best].Pos, Near = 2, Press = Pigment.R };
        }

        protected override void Play(Battle b)
        {
            Glide(b); if (Phase == 0)
            {
                bool fresh = false; for (int k = 0; k < Cells; k++) { if (Dry[k] > 0 && --Dry[k] == 0) Paint[k] = 0; if (stroke && Paint[k] < Coats && Reached(b, Cell(k), .5f)) { Paint[k]++; Dry[k] = 560 - 60 * Level; fresh = true; } } if (fresh) { Say(b, "shaded", Ink(b), b.Hero.Pos + b.Hero.Forward * 2.5f); Crack(b, .004f, Ink(b), Shade, false); Stuck = Mathf.Min(Stuck, 240); } if (Covered < Cells - 1) return;
                System.Array.Clear(Paint, 0, Cells); Pos = Shade; Say(b, "pulled", Ink(b), Shade); Halt(b, 190); Crack(b, .5f, Ink(b), Shade + Vector3.up * 1.5f); return;
            }
            if (Phase == 1) { Shed(b); return; } if (--crowd <= 0) { crowd = 300; int n = b.Gather(Shade, 30, 9, First); if (n < 9) b.Muster("Ashigaru", Shade + Hero.Dir(Yaw + 180) * 6, Yaw, 9 - n, First, false); } int seat = 0; for (int i = 0; i < b.Count; i++)
            {
                ref var a = ref b.Agents[i]; if (a.Group == First && Battle.Hittable(a) && a.State != AgentState.Air) { a.Black = false; Battle.Send(ref a, Shade + Hero.Dir(seat * 137.5f) * (.9f * Mathf.Sqrt(seat + 1)), 1.5f); seat++; }
                if (a.State != AgentState.Air || a.Bodies <= 0 || a.Pos.y < 1.3f || a.Vel.y < 0 || Flat(a.Pos - Shade).magnitude > 5) continue; var tint = a.Tint == Pigment.None ? Ink(b) : a.Tint; var at = a.Pos; Battle.Vanish(ref a); Say(b, "below", tint, at); Crack(b, .075f, tint, Pos + Vector3.up * High); if (!Sealed) return;
            }
        }

        void Shed(Battle b)
        {
            if (--drop <= 0 && Many(Kind.Feather) < 5) { drop = 74 - 10 * Level; var f = Put(Kind.Feather, Flat(b.Hero.Pos) + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(2f, 8f) + Vector3.up * 9, .8f, fires[rng.Range(0, 3)]); f.Yaw = rng.Range(0f, 360f); }
            foreach (var f in Things)
            {
                if (f.Is != Kind.Feather) continue; if (f.At.y > .5f) { f.At.y -= 4.6f / 60; f.At += Hero.Dir(f.T * 3 + f.Yaw) * .02f; if (f.At.y <= .5f) { f.On = true; f.T = 0; Say(b, "lands", f.Tone, f.At); Lay(b, Zone.Disc, f.At, 0, 2.4f, 0, 40, 30, 10); } } else if (f.T > 330) { f.Gone = true; Supply(.03f); continue; }
                if (f.At.y > 5 || !Struck(b, f, .5f)) continue; if (!Fits(b, f.Tone.Opposite())) { if (f.Tone.Opposite().Holds(b.Hero.Base)) continue; Say(b, "flares", f.Tone, f.At); f.T = 0; continue; } f.Gone = true; Say(b, "out", Ink(b), f.At); Crack(b, .10f, Ink(b), Pos + Vector3.up * High); return;
            }
        }
        /// <summary>Whoever falls on a feather smothers it.</summary>
        public override void Felled(Battle b, in Agent a) { if (Phase != 1) return; foreach (var f in Things) if (f.Is == Kind.Feather && f.On && !f.Gone && Flat(f.At - a.Pos).magnitude < 1.6f) { f.Gone = true; Say(b, "out", a.Tint, f.At); Crack(b, .05f, a.Tint, Pos + Vector3.up * High); return; } }

        void Glide(Battle b) { High = Mathf.MoveTowards(High, 9, .12f); orbit += .34f; var goal = Flat(b.Hero.Pos) + Hero.Dir(orbit) * (Phase == 0 ? 6 : 8); var d = Flat(goal - Pos); Pos += Vector3.ClampMagnitude(d, 1) * ((Phase == 0 ? 2.2f : 3) / 60); float yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(d), .5f); Bank = Mathf.Lerp(Bank, Mathf.DeltaAngle(Yaw, yaw) * 30, .05f); Yaw = yaw; Shade = Flat(Pos); False_ = Vector3.Lerp(False_, Flat(b.Hero.Pos) + Hero.Dir(orbit + 170) * 7.5f, .02f); }
        protected override void Stalk(Battle b) { }
        protected override void Act(Battle b, string move) { float yaw = Yaw; base.Act(b, move); if (!rushes) Yaw = yaw; }
        protected override void Rest(Battle b) { High = Mathf.MoveTowards(High, 1.5f, .3f); Shade = Flat(Pos); }
        protected override void Turned(Battle b) { System.Array.Clear(Paint, 0, Cells); drop = crowd = 60; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, High, Pos.z, High < 3 ? 2.6f : 1.5f)); }
    }
}
