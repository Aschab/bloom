using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The Blight froze on her, and whatever touches her freezes with it: the colour on a brush, a heart, a soldier.
    /// First a colour that has touched her stays frozen for a while, so three have to take turns. Then only warmth helps, and that comes from beaten soldiers. At last she turns them into statues of ice, and their splinters are the only thing that cuts her veil.
    /// </summary>
    public sealed class Bride : Warden
    {
        public const int Frozen = 250; public readonly int[] Frost = new int[3]; public int Row; public float Warm; int late, ice = 60;      // Frost: ticks red, yellow and blue stay frozen. Row: different colours in a row
        public Bride(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 18; protected override float Near => 5; protected override float Pace => 2;
        public override int Spots(Spot[] into) { if (Phase == 0) { for (int k = 0; k < 3; k++) into[k] = new Spot { Name = Frost[k] > 0 ? "frozen" : "thawed", Colour = Pigments.Primaries[k], Fill = 1 - Frost[k] / (float)Frozen, Gone = Frost[k] > 0, Wanted = Frost[k] == 0 }; return 3; } into[0] = Phase == 1 ? new Spot { Name = "warmth", Colour = Pigment.O, Fill = Warm, Wanted = Warm > .6f } : new Spot { Name = "ice", Colour = Pigment.T, Fill = Many(Kind.Ice) / 8f, Wanted = Many(Kind.Ice) > 0 }; return 1; }

        public override Aid Help(Battle b)
        {
            var me = Flat(b.Hero.Pos); if (Phase == 0) { for (int k = 0; k < 3; k++) if (Frost[k] == 0) return new Aid { Any = true, At = Flat(Pos), Near = 2.6f, Press = Pigments.Primaries[k] }; return new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 6 }; }
            if (Phase == 1) { if (Warm > .8f) return new Aid { Any = true, At = Flat(Pos), Near = 2.6f }; int man = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) if (Battle.Hittable(b.Agents[i]) && Flat(b.Agents[i].Pos - me).sqrMagnitude is var m && m < near) { near = m; man = i; } return man < 0 ? default : new Aid { Any = true, At = b.Agents[man].Pos, Near = 2 }; }
            var t = Nearest(Kind.Ice, me); if (t == null) return new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 8 }; var way = Flat(Pos - t.At).normalized; return new Aid { Any = true, At = Flat(t.At) - way * 1.7f, Face = way, Near = 1.1f };
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (!pressed.Primary() && tint != Pigment.W || pressed == Pigment.None || Phase == 2) return 0; if (!Once(b)) return .0008f; if (Phase == 1) { if (Warm < .4f) { Say(b, "cold", Pigment.T, b.Hero.Pos); return 0; } float by = Warm * .32f; Warm = 0; Say(b, "melts", tint, Pos + Vector3.up * 2); Crack(b, by, tint, Pos + Vector3.up * 2); return .0008f; }
            int k = Mathf.Max(0, Array.IndexOf(Pigments.Primaries, pressed)); if (Frost[k] > 0 && tint != Pigment.W) { Row = 0; Supply(.04f); Say(b, "cold", pressed, b.Hero.Pos); Frost[k] = Frozen; return 0; } Frost[k] = Frozen + 30 * Level; Row++; late = 420; Say(b, "warmed", pressed, Pos + Vector3.up * 2, Row); if (Row < 3) { Crack(b, .05f, pressed, Pos + Vector3.up * 2); return .0008f; } Row = 0; Say(b, "thaw", pressed, Pos + Vector3.up * 2); Crack(b, .24f, pressed, Pos + Vector3.up * 2); return .0008f;
        }
        public override void Felled(Battle b, in Agent a) { if (Phase != 1 || Flat(a.Pos - b.Hero.Pos).magnitude > 14) return; Warm = Mathf.Min(1, Warm + .075f); Stuck = Mathf.Min(Stuck, 400); b.Emit(EventKind.BossPart, a.Tint, a.Pos, foe: "warmth"); }

        protected override void Play(Battle b)
        {
            for (int k = 0; k < 3; k++) if (Frost[k] > 0 && --Frost[k] == 0 && Phase == 0) Say(b, "thawed", Pigments.Primaries[k], b.Hero.Pos); if (late > 0 && --late == 0) Row = 0; if (Phase == 1) { Warm = Mathf.Max(0, Warm - .0008f * (1 + .3f * Level)); return; } if (Phase != 2) return;
            if (--ice <= 0) { ice = 330 - 40 * Level; int n = 0; for (int i = 0; i < b.Count && n < 4 && Many(Kind.Ice) < 8; i++) { ref var a = ref b.Agents[i]; if (!Battle.Hittable(a) || a.State == AgentState.Air || b.Def(a).Cost > 1 || Flat(a.Pos - Pos).magnitude > 15) continue; var at = a.Pos; float yaw = a.Yaw; bool close = false; foreach (var o in Things) if (o.Is == Kind.Ice && Flat(o.At - at).magnitude < 2.5f) close = true; if (close) continue; Battle.Vanish(ref a); Put(Kind.Ice, Flat(at) + Vector3.up, .8f, Pigment.T, yaw); n++; } if (n > 0) Say(b, "freezes", Pigment.T, Pos + Vector3.up * 2, n); }
            foreach (var t in Things) { if (t.Is != Kind.Ice || t.T < 12 || !Struck(b, t, .2f)) continue; t.Gone = true; var way = Sent(b, t.At, Pos, 26); bool hits = Beside(t.At, way, Pos, 15) < 2.3f; b.Emit(EventKind.BossPart, Ink(b), t.At, way, foe: hits ? "shards" : "shatters"); Plough(b, t.At + way * 3, way, 1.8f, Pigment.T, 4); if (!hits) continue; Crack(b, .125f, Ink(b), Pos + Vector3.up * 2); if (!Sealed) return; }
        }
        protected override void Turned(Battle b) { Array.Clear(Frost, 0, 3); Row = 0; Warm = 0; ice = 40; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 1.8f, Pos.z, Bare > 0 ? 2.1f : 1.4f)); }
    }
}
