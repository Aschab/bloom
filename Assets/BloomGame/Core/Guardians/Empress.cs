using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Paints with the Blight, and paints whatever she sees. Nobody has ever shown her something she did not already know.
    /// First she copies the last colour shown to her, and while she paints with it the colour across the wheel goes through. Then she steals a colour and hides it in her court. At last she is a lotus, and every petal opens for a colour she has not seen yet.
    /// </summary>
    public sealed class Empress : Warden
    {
        const byte First = Battle.Guards + 1; const int Court = 8; public static readonly Pigment[] Petals = { Pigment.R, Pigment.O, Pigment.Y, Pigment.G, Pigment.B, Pigment.P }; public readonly int[] Seen = new int[6]; public Pigment Copy = Pigment.O, Stolen = Pigment.None; public int Holders; int answered = -1, quiet = 90, court;      // Seen: ticks a petal stays open. Holders: how many still carry the stolen colour
        public Empress(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 14; protected override float Near => 7; protected override float Pace => 1.9f; public bool Paints => Phase == 0 && Attacking && Move is { guise: false };
        public override int Spots(Spot[] into)
        {
            if (Phase == 0) { into[0] = new Spot { Name = "copies", Colour = Copy, Fill = 1 }; into[1] = new Spot { Name = "across", Colour = Copy.Opposite(), Fill = 1, Wanted = Paints }; return 2; } if (Phase == 1) { into[0] = new Spot { Name = "stolen", Colour = Stolen, Fill = Holders / (float)Court, Gone = Stolen == Pigment.None, Wanted = Holders > 0 }; return 1; }
            for (int k = 0; k < 6; k++) into[k] = new Spot { Name = "petal", Colour = Petals[k], Fill = Seen[k] > 0 ? 0 : 1, Gone = Seen[k] > 0, Wanted = Seen[k] == 0 }; return 6;
        }

        public override Aid Help(Battle b)
        {
            var me = b.Hero.Pos; if (Phase == 0) return Paints ? new Aid { Any = true, At = Flat(Pos), Near = 2.6f, Press = Copy.Opposite() } : new Aid { Any = true, At = Flat(Pos), Near = 2.8f, Press = Copy.Primary() ? Mixtures[Age / 400 % 3] : Copy }; if (Phase == 2) { for (int k = 0; k < 6; k++) if (Seen[k] == 0) return new Aid { Any = true, At = Flat(Pos), Near = 2.6f, Press = Petals[k] }; return default; }
            int best = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First && Battle.Hittable(b.Agents[i]) && Flat(b.Agents[i].Pos - me).sqrMagnitude is var m && m < near) { near = m; best = i; } if (best < 0) return new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 7 }; return new Aid { Any = true, At = b.Agents[best].Pos, Near = 2, Press = Stolen == Pigment.R ? Pigment.Y : Pigment.R };
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (pressed == Pigment.None) return 0; if (!Once(b)) return .0008f; if (Phase == 1) { if (Stolen != Pigment.None && tint.Holds(Stolen)) { Supply(.03f); Say(b, "feeds", Stolen, Pos + Vector3.up * 2); return 0; } return .0008f; }
            if (Phase == 0) { if (!Paints) return .0008f; if (tint == Copy) { Supply(.03f); Say(b, "known", tint, Pos + Vector3.up * 2); return 0; } if (answered == verse || tint.Within(Copy.Opposite()) && tint != Copy.Opposite()) return .0008f; if (!Fits(b, Copy.Opposite())) return 0; answered = verse; Say(b, "answered", tint, Pos + Vector3.up * 2); Halt(b, 80); Crack(b, .21f, tint, Pos + Vector3.up * 2); return .0008f; }
            int k = Array.IndexOf(Petals, tint); if (tint == Pigment.W || b.Hero.IsDivine) k = Array.FindIndex(Seen, s => s == 0); if (k < 0) return 0; if (Seen[k] > 0) { for (int n = 0; n < 6; n++) if (Seen[n] == 0 && n != k && tint.Within(Petals[n])) return .0008f; Say(b, "known", tint, Pos + Vector3.up * 2); return 0; } Open(b, k); return .0008f;
        }
        void Open(Battle b, int k) { Seen[k] = 1500 - 220 * Level; Say(b, "opens", Petals[k], Pos + Vector3.up * 2, k); Crack(b, .17f, Petals[k], Pos + Vector3.up * 2); }
        public override void Pelt(Battle b, ref Agent a) { int k = Array.IndexOf(Petals, a.Tint); if (Phase == 2 && k >= 0 && Seen[k] == 0) { Open(b, k); return; } Crack(b, .01f, a.Tint, a.Pos, false); }

        protected override void Open(Battle b, string move) { verse++; base.Open(b, move); if (Phase == 0 && !Move.guise) { foreach (var h in b.Hazards) if (h.T == 0 && h.Tint == Pigment.None) h.Tint = Copy; Say(b, "paints", Copy, Pos + Vector3.up * 2); } }

        protected override void Play(Battle b)
        {
            for (int k = 0; k < 6; k++) if (Seen[k] > 0 && --Seen[k] == 0 && Phase == 2) Say(b, "forgets", Petals[k], Pos + Vector3.up * 2, k); if (Phase == 0) { if (stroke && !Attacking && Ink(b) != Copy) { Copy = Ink(b); if (Copy.Opposite() == Pigment.None) Copy = b.Hero.Base; Say(b, "copied", Copy, Pos + Vector3.up * 2); } return; } if (Phase != 1) return;
            if (Stolen == Pigment.None) { if (--quiet > 0) return; quiet = 200; Stolen = b.Hero.Base.Primary() ? b.Hero.Base : Primary(ref rng); court = 0; b.Muster("Parasol", Flat(Pos) - Hero.Dir(Yaw) * 5, Yaw, Court, First, true, 4); Holders = Court; Say(b, "steals", Stolen, b.Hero.Pos + Vector3.up); return; }
            court++; int n = 0; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First || !Battle.Hittable(a)) continue; if (n >= Court) { a.Group = 0; continue; } if (a.LureT <= 0) Battle.Send(ref a, Home + Hero.Dir(court * .2f + n * 360f / Court) * 8.5f, 1.1f, false, .6f); n++; } if (n < Holders) { Holders = n; Say(b, "gives", Stolen, b.Hero.Pos + b.Hero.Forward * 2, n); Crack(b, .012f, Stolen, Pos + Vector3.up * 2, false); }
            if (court > 40 && n == 0) { var back = Stolen; Stolen = Pigment.None; quiet = 170; Say(b, "regained", back, b.Hero.Pos + Vector3.up); Halt(b, 90); Crack(b, .34f, back, Pos + Vector3.up * 2); } else if (court % 240 == 0) Supply(.02f);
        }
        protected override void Turned(Battle b) { Array.Clear(Seen, 0, 6); Stolen = Pigment.None; Holders = 0; quiet = 60; }
        protected override void Opened(Battle b) { base.Opened(b); Stolen = Pigment.None; Holders = 0; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 2, Pos.z, Bare > 0 ? 2.3f : 1.6f)); }
    }
}
