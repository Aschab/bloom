using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The Blight hangs from its fingers in strings, and somebody dances on every one of them. The puppet cannot be hurt. The strings can.
    /// First four of them hold the puppet, too high for anyone who stands. Then it plays with a whole row of soldiers. At last it has tied one to her: it pulls, and only a string that is stretched can be cut.
    /// </summary>
    public sealed class Hand : Warden
    {
        public const int Strings = 4; const byte First = Battle.Guards + 1; public Vector3 Palm; public float Taut, Limp; public bool Tied; int tie = 90, call = 30, knot;      // Palm: where the hand is. Taut: how far the string to her is stretched
        public Hand(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Palm = home + Vector3.up * 8;
        protected override float Leash => 17; protected override float Near => 4; protected override float Pace => 2.4f;
        public override int Spots(Spot[] into) { if (Phase == 0) { int n = 0; foreach (var t in Things) if (t.Is == Kind.Cord && !t.Gone && n < 4) into[n++] = new Spot { Name = "string", Colour = t.Tone, Fill = 1, Wanted = true }; return n; } into[0] = Phase == 1 ? new Spot { Name = "puppets", Colour = Pigment.K, Fill = 1 } : new Spot { Name = Taut > .8f ? "taut" : "slack", Colour = Taut > .8f ? Pigment.W : Pigment.K, Fill = Taut, Wanted = Taut > .8f, Gone = !Tied }; return 1; }

        public override Aid Help(Battle b)
        {
            var me = Flat(b.Hero.Pos); if (Phase == 0) { var t = Nearest(Kind.Cord, me); return t == null ? default : new Aid { Any = true, Leap = true, At = Flat(t.At), Near = 1.2f, Press = t.Tone }; } if (Phase == 2) { if (!Tied) return new Aid { Any = true, Hold = true, At = Flat(Pos) + (me - Flat(Pos)).normalized * 6, Near = 1 }; var out_ = (me - Flat(Pos)).normalized; if (out_ == Vector3.zero) out_ = Vector3.back; return Taut > .86f ? new Aid { Any = true, Now = Age % 5 == 0, At = me + out_ * .3f, Near = 1 } : new Aid { Any = true, Hold = true, At = me + out_ * 5, Near = 1 }; }
            int best = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == First && Battle.Hittable(a) && a.State != AgentState.Air && Flat(a.Pos - me).sqrMagnitude is var m && m < near) { near = m; best = i; } } return best < 0 ? new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 7 } : new Aid { Any = true, At = b.Agents[best].Pos, Near = 2, Press = Pigment.R };
        }

        protected override void Play(Battle b)
        {
            Palm = Vector3.Lerp(Palm, Flat(Pos) + Vector3.up * (Phase == 2 ? 7 : 8) + Hero.Dir(Age * .7f) * 1.2f, .05f); Limp = Mathf.MoveTowards(Limp, 0, .02f); var h = b.Hero; if (Phase == 0)
            {
                if (Many(Kind.Cord) == 0 && knot == 0) { knot = 1; int first = rng.Range(0, 3); for (int k = 0; k < Strings; k++) { var c = Put(Kind.Cord, Pos, 1.1f, Pigments.Primaries[(first + k) % 3]); c.Step = k; } } foreach (var t in Things) if (t.Is == Kind.Cord) t.At = Flat(Pos) + Hero.Dir(Yaw + 45 + t.Step * 90) * 1.5f + Vector3.up * 3.2f;
                if (!stroke) return; Thing cut = null, near = null; float a0 = 1e9f, a1 = 1e9f; foreach (var t in Things) { if (t.Is != Kind.Cord || t.Gone || !Reached(b, new Vector3(t.At.x, h.Pos.y + .8f, t.At.z), t.Size)) continue; float m = Flat(t.At - h.Pos).sqrMagnitude; if (m < a1) { a1 = m; near = t; } if (Fits(b, t.Tone) && m < a0) { a0 = m; cut = t; } } if (near == null) return; if (!Aloft(b)) { Say(b, "toohigh", Pigment.K, near.At); return; } if (cut == null) { Say(b, "twang", near.Tone, near.At); return; }
                cut.Gone = true; Limp = 1; Say(b, "cut", cut.Tone, cut.At, cut.Step); Halt(b, 60); Crack(b, .251f, cut.Tone, cut.At); return;
            }
            if (Phase == 1)
            {
                int n = 0; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First || !Battle.Hittable(a)) continue; if (a.State == AgentState.Air && a.Pos.y > .9f) { a.Group = 0; a.Black = false; var tint = a.Tint == Pigment.None ? Ink(b) : a.Tint; Say(b, "tears", tint, a.Pos + Vector3.up); Crack(b, .12f, tint, a.Pos + Vector3.up); if (!Sealed) return; continue; } var seat = Flat(Pos) + Hero.Dir(Yaw + 90) * ((n % 5 - 2) * 2.1f) + Hero.Dir(Yaw) * (2.5f + n / 5 * 2); if (a.LureT <= 0) Battle.Send(ref a, seat, 1.6f, false, .8f); n++; }
                if (--call > 0 || n > 3) return; call = 260; int more = 9 - n, got = b.Gather(Flat(Pos), 24, more, First); if (got < more) b.Muster("Ashigaru", Flat(Pos) - Hero.Dir(Yaw) * 3, Yaw, more - got, First, true, 5); Say(b, "strung", Pigment.K, Pos + Vector3.up * 3); return;
            }
            if (!Tied) { Taut = 0; if (--tie > 0 || h.Mode == HeroMode.Dead) return; Tied = true; Say(b, "leashed", Pigment.K, h.Pos + Vector3.up); return; }
            var o = Flat(h.Pos - Pos); float far = o.magnitude; bool away = far > 5 && Vector3.Dot(Flat(h.Vel), o.normalized) > 1.5f; Taut = Mathf.Clamp01(Taut + (away ? .0135f - .0015f * Level : -.007f)); float pull = Mathf.Lerp(.05f, .085f, Taut) * Mathf.Clamp01((far - 3) / 3); if (h.Mode is not (HeroMode.Dead or HeroMode.Dodge)) h.Pos -= o.normalized * pull; if (far > 13) h.Pos = Flat(Pos) + o.normalized * 13 + Vector3.up * h.Pos.y; if (!stroke) return;
            if (Taut < .8f) { Say(b, "slack", Pigment.K, h.Pos + Vector3.up); return; } Tied = false; tie = 170 - 30 * Level; Taut = 0; Limp = 1; Say(b, "snaps", Ink(b), h.Pos + Vector3.up); Plough(b, Vector3.Lerp(Flat(h.Pos), Flat(Pos), .5f), -o.normalized, 4, Ink(b)); Halt(b, 90); Crack(b, .34f, Ink(b), Palm);
        }
        /// <summary>A puppet beaten where it stands frays its string. Thrown into the air it tears.</summary>
        public override void Felled(Battle b, in Agent a) { if (Phase != 1 || a.Group != First) return; Say(b, "limp", a.Tint, a.Pos + Vector3.up); Crack(b, .035f, a.Tint, a.Pos + Vector3.up); }
        protected override void Opened(Battle b) { base.Opened(b); Tied = false; }
        protected override void Rest(Battle b) { base.Rest(b); if (Bare > 0) Palm = Vector3.MoveTowards(Palm, Flat(Pos) + Vector3.up * 1.6f - Hero.Dir(Yaw) * 1.5f, .25f); }
        protected override void Turned(Battle b) { Tied = false; tie = 100; knot = 0; call = 20; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 1.5f, Pos.z, Bare > 0 ? 2.4f : 1.4f)); }
    }
}
