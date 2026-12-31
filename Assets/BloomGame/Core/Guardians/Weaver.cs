using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>One thread of Blight from her to whatever holds its other end. Life: 1 whole, 0 cut.</summary>
    public struct Thread { public Vector3 End; public float Life; public Pigment Tone; public bool Sent; }

    /// <summary>
    /// Builds with the Blight. She hangs in a web, and every thread of it holds her up and holds her shell together. A thread snaps under its own colour, frays under any other, and tears when a soldier is thrown into it. Soldiers carry new ones out for her.
    /// First the threads are tied to stakes. Then her own army holds them, and to cut one means to beat whoever holds it. At last she ties one to the player, who can wind it around her by running circles.
    /// </summary>
    public sealed class Weaver : Boss
    {
        public const int Most = 6; const float Far = 12.5f, Winding = 540; const byte First = Battle.Guards + 31, Bearers = Battle.Guards + 39; public readonly Thread[] Web = new Thread[Most]; public float Height = 3.4f, Wound; public bool Tied; float ring; bool built; float last_; Vector3 from, to;      // Wound: degrees the player has run around her, either way

        public Weaver(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 16;
        int Threads => Phase == 1 ? 4 : Phase == 2 ? 0 : Most;
        public float Winds => Mathf.Clamp01(Mathf.Abs(Wound) / Winding);
        public override int Spots(Spot[] into) { if (Phase == 2) { into[0] = new Spot { Name = "wound", Colour = Pigment.Y, Fill = Winds, Wanted = Tied }; return 1; } int n = Mathf.Min(5, Threads); for (int k = 0; k < n; k++) into[k] = new Spot { Name = "thread", Colour = Phase == 1 ? Pigment.K : Web[k].Tone, Fill = Web[k].Life, Gone = Web[k].Life <= 0 }; return n; }

        public override Aid Help(Battle b)
        {
            var me = Flat(b.Hero.Pos); if (Phase == 2) { if (!Tied) return new Aid { Any = true, At = Flat(Pos), Near = 5 }; float y = Hero.YawOf(me - Flat(Pos)) + 34; return new Aid { Any = true, Ride = true, At = Flat(Pos) + Hero.Dir(y) * 8, Near = .5f }; }
            int best = -1; float near = 1e9f; for (int k = 0; k < Threads; k++) if (Web[k].Life > 0 && (Knot(k, .7f) - me).magnitude is var m && m < near) { near = m; best = k; } if (best < 0) return default; return Phase == 1 ? new Aid { Any = true, At = Flat(Web[best].End), Near = 1.6f } : new Aid { Any = true, At = Flat(Knot(best, .7f)), Near = 2, Press = Web[best].Tone };
        }

        // ------------------------------------------------------------ the web
        public Vector3 Middle => new(Pos.x, Height, Pos.z);
        public Vector3 Knot(int k, float u) => Vector3.Lerp(Middle, Web[k].End, u);
        void Tie(Battle b, int k) { Web[k] = new Thread { Life = 1, Tone = Primary(ref rng), End = Post(k) }; if (Phase == 1) b.Muster("Parasol", Post(k), Hero.YawOf(Hero.Dir(ring + k * 90)), 4, (byte)(First + k), true, 2); }
        Vector3 Post(int k) => Flat(Pos) + Hero.Dir(Phase == 1 ? ring + k * 90 : k * 60 + 30) * Far + Vector3.up * (Phase == 1 ? 1.5f : 1.9f);
        void Snap(Battle b, int k, Pigment tint) { if (Web[k].Life <= 0) return; Web[k].Life = 0; b.Emit(EventKind.BossPart, tint, Knot(k, .6f), foe: "thread", count: k); Crack(b, 1f / Mathf.Max(1, Threads) + .001f, tint, Middle); }

        void Weave(Battle b)
        {
            if (!built) { built = true; for (int k = 0; k < Threads; k++) Tie(b, k); return; } if (Phase == 2) { Bind(b); return; } var h = b.Hero; bool stroke = Stroke(b); ring += .16f;
            for (int k = 0; k < Threads && Sealed; k++)
            {
                if (Phase == 1) { var sum = Vector3.zero; int n = 0; var post = Post(k); var side = Hero.Dir(ring + k * 90 + 90); for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First + k || !Battle.Hittable(a)) continue; Battle.Send(ref a, post + side * ((n % 2 - .5f) * 1.6f) + Hero.Dir(ring + k * 90) * (n / 2 * 1.5f), 1.5f); sum += a.Pos; n++; } if (Web[k].Life <= 0) continue; if (n == 0) { Snap(b, k, h.Shown); continue; } Web[k].End = Flat(sum / n) + Vector3.up * 1.6f; }
                if (Web[k].Life <= 0) continue; bool near = false; if (stroke) for (int q = 2; q < 10 && !near; q++) near = Reached(b, Knot(k, q / 10f), .5f);
                if (near) { bool fits = Phase == 0 && Web[k].Tone.Suits(h.Shown, h.Base) || h.IsDivine || h.Shown == Pigment.K; if (fits) { Snap(b, k, h.Shown); continue; } Web[k].Life -= Phase == 1 ? .08f : .22f; if (Web[k].Life <= 0) { Web[k].Life = .001f; Snap(b, k, h.Shown); continue; } Crack(b, .006f, h.Shown, Knot(k, .6f), false); }
                var a0 = Flat(Middle); var way = Flat(Web[k].End) - a0; float len = way.magnitude; way /= Mathf.Max(.1f, len); for (int i = 0; i < b.Count; i++) { ref var m = ref b.Agents[i]; if (m.State != AgentState.Air || m.Bodies <= 0) continue; var o = Flat(m.Pos) - a0; float u = Vector3.Dot(o, way); if (u < 1.5f || u > len || (o - way * u).sqrMagnitude > 1) continue; m.Bodies = 0; m.Vel *= .15f; Web[k].Life -= .34f; Tell(b, "caught", m.Tint); Crack(b, .012f, m.Tint, m.Pos, false); if (Web[k].Life <= 0) { Web[k].Life = .001f; Snap(b, k, m.Tint); break; } }
            }
            for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group < Bearers || a.Group >= Bearers + Most || !Battle.Hittable(a)) continue; int k = a.Group - Bearers; if (k >= Threads || Web[k].Life > 0) { a.Group = 0; a.Black = a.Errand = false; continue; } Battle.Send(ref a, Flat(Post(k)), 1.1f, true, 1.6f); }
        }

        /// <summary>A bearer has brought the end of a thread to its stake.</summary>
        public override void Joined(Battle b, ref Agent a) { if (a.Group < Bearers || a.Group >= Bearers + Most) return; int k = a.Group - Bearers; a.Group = 0; a.Black = a.Errand = false; if (k >= Threads || Web[k].Life > 0) return; Tie(b, k); Supply(1f / Threads); Tell(b, "woven", Pigment.K, k); }
        public override void Felled(Battle b, in Agent a) { if (a.Group is >= Bearers and < Bearers + Most || Phase == 1 && a.Group is >= First and < First + Most) Crack(b, .015f, a.Tint, a.Pos, false); }

        /// <summary>The thread between her and the player goes around her as often as the player does.</summary>
        void Bind(Battle b)
        {
            if (!Tied) return; var o = Flat(b.Hero.Pos - Pos); if (o.magnitude > 17) { Tied = false; Tell(b, "slipped", Pigment.K); return; } float yaw = Hero.YawOf(o), by = Mathf.DeltaAngle(last_, yaw); last_ = yaw; if (o.magnitude < 1.5f || Mathf.Abs(by) > 30) return; float was = Mathf.Abs(Wound); Wound += by; if ((int)(Mathf.Abs(Wound) / 90) > (int)(was / 90)) { Crack(b, .02f, b.Hero.LastPigment == Pigment.None ? Pigment.Y : b.Hero.LastPigment, Middle, false); Stuck = Mathf.Min(Stuck, 300); }
            if (Mathf.Abs(Wound) < Winding) return; Wound = 0; Tied = false; var tint = b.Hero.LastPigment == Pigment.None ? Pigment.Y : b.Hero.LastPigment; Tell(b, "bound", tint); Halt(b, 150); Crack(b, .5f, tint, Middle);
        }

        protected override void Tend(Battle b) => Weave(b);
        protected override void Opened(Battle b) { for (int k = 0; k < Most; k++) Web[k].Life = 0; Tied = false; Wound = 0; }
        protected override void Turned(Battle b) => built = false;

        // ------------------------------------------------------------ what she does
        protected override string Choose(string move) { if (move != "spin" || Phase == 2) return move == "tie" && Tied ? "needles" : move; for (int k = 0; k < Threads; k++) if (Web[k].Life <= 0) return move; return "needles"; }
        protected override void Stalk(Battle b) { Face(b, 2.5f); Height = Mathf.Lerp(Height, (Phase == 2 ? 2.2f : 3.2f) + Mathf.Sin(Age * .04f) * .25f, .05f); if (Phase == 2) { var d = ToHero(b); Pos += Hero.Dir(Yaw) * (Mathf.Clamp(d.magnitude - 9, 0, 3) / 60); } }

        protected override void Open(Battle b, string move)
        {
            var me = Flat(b.Hero.Shadow); switch (move)
            {
                case "needles": for (int k = -1; k < 2 + (Level > 1 ? 1 : 0); k++) { var h = Warn(b, Zone.Lane, Pos, Yaw + k * 24, 24, 1.2f, Move.damage, delay: (k + 1) * 14, active: 16); if (k == 0) main = h; } break;
                case "net": for (int k = 0; k < 3 + Phase; k++) Warn(b, Zone.Disc, me + b.Hero.Vel * (.25f * k), 0, 3.2f, 0, Move.damage, delay: k * 26, active: 9); break;
                case "leap": from = Pos; to = me; main = Warn(b, Zone.Disc, to, 0, 5.5f, 0, Move.damage); break;
                case "drum": main = Warn(b, Zone.Ring, Pos, 0, 2, 1.1f, Move.damage, low: true, active: 80); main.EndSize = 19; break;
                case "tie": main = Warn(b, Zone.Lane, Pos, Yaw, 17, 1, 0, active: 12); break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            switch (move)
            {
                case "needles": if (T < Move.W - 24) Face(b, 3); break;
                case "leap": if (!Locked) main.Pos = to = Flat(b.Hero.Pos); float u = Mathf.Clamp01((T - (Move.W - 24)) / 24f); if (T <= Move.W) { Pos = Vector3.Lerp(from, to, u); Height = 2.2f + Mathf.Sin(u * Mathf.PI) * 5; if (T == Move.W) { Wound *= .5f; last_ = Hero.YawOf(Flat(b.Hero.Pos - Pos)); } } break;
                case "spin": if (T == Move.W) for (int k = 0, n = 0; k < Threads && n < 2; k++) if (Web[k].Life <= 0) { if (Phase == 1) { Tie(b, k); Supply(1f / Threads); Tell(b, "woven", Pigment.K, k); } else { byte g = (byte)(Bearers + k); int got = b.Gather(Pos, 34, 4, g); if (got < 3) b.Muster("Ashigaru", Pos + Hero.Dir(k * 60 + 210) * 5, Yaw, 4 - got, g); } n++; } break;
                case "tie": if (!Locked) { Face(b, 5); main.Yaw = Yaw; } if (T == Move.W + 4) { Tied = true; Wound = 0; last_ = Hero.YawOf(Flat(b.Hero.Pos - Pos)); Tell(b, "tied", Pigment.K); } break;
            }
        }

        protected override void Rest(Battle b) => Height = Mathf.MoveTowards(Height, Bare > 0 ? 1.1f : 1.6f, .12f);
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Height, Pos.z, Bare > 0 ? 2.6f : 1.9f)); }
    }
}
