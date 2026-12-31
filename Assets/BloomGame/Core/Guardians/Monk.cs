using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>A stroke he has taken in and gives back. Way: 0 circles in his hand, 1 flies at the player, 2 flies back at him. Volley: how often he has already returned it. Pierced: soldiers it went through on its way to him.</summary>
    public sealed class Pearl { public Vector3 Pos, Dir; public Pigment Tone; public int Way, Volley, Pierced, T; public float Speed; public bool Gone; }

    /// <summary>
    /// Returns the Blight. Every stroke that reaches him goes into his bowl and comes back as a black pearl with its colour at the rim. The same colour strikes it back, and his own return is the one thing he cannot swallow. On its way through his army it grows with everyone it takes along.
    /// First one return is enough. Then he returns it once more, in another colour. At last twice, each time in the colour across the wheel.
    /// </summary>
    public sealed class Monk : Boss
    {
        public const int Hand = 5; public const float Size = 1.15f; const byte First = Battle.Guards + 51; public readonly List<Pearl> Pearls = new(16); public float Float = .6f, Bowl; int lonely, wait; Vector3 from, to;      // Bowl: how full it is
        public Monk(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 17;
        int Held { get { int n = 0; foreach (var p in Pearls) if (p.Way == 0) n++; return n; } }
        public override int Spots(Spot[] into) { int n = 0; foreach (var p in Pearls) if (n < Hand && p.Way != 2) into[n++] = new Spot { Name = p.Way == 0 ? "held" : "coming", Colour = p.Tone, Fill = 1, Wanted = p.Way == 1 }; return n; }

        public override Aid Help(Battle b)
        {
            Pearl next = null; float near = 1e9f; foreach (var p in Pearls) if (p.Way == 1 && Flat(p.Pos - b.Hero.Pos).magnitude is var m && m < near) { near = m; next = p; } if (next != null) return new Aid { Any = near < 7.5f, At = Flat(next.Pos), Near = 6, Press = next.Tone };
            return new Aid { Any = Held < 2, At = Flat(Pos), Near = 2.6f };
        }

        // ------------------------------------------------------------ the bowl
        Pigment Wheel(Battle b, Pigment p) => p.Primary() || p.Tier() == 2 && b.Hero.Tier > 1 ? p : Primary(ref rng);
        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part) { if (pressed == Pigment.None || Held >= Hand) return 0; Pearls.Add(new Pearl { Tone = Wheel(b, Phase == 0 ? pressed : tint), Pos = Pos + Vector3.up * 2 }); lonely = 0; wait = Mathf.Max(wait, 50); Bowl = 1; Tell(b, "swallow", tint); return 0; }

        void Throw(Battle b, Pearl p, float yaw) { p.Way = 1; p.T = 0; p.Dir = Hero.Dir(yaw); p.Speed = 8.5f + 2.5f * p.Volley + 1.2f * Phase; b.Emit(EventKind.BossPart, p.Tone, p.Pos, p.Dir, foe: "thrown"); }

        void Play(Battle b)
        {
            var h = b.Hero; bool stroke = Stroke(b); if (Bowl > 0) Bowl = Mathf.Max(0, Bowl - .02f); if (wait > 0) wait--; if (Held == 0 && ++lonely > 230) { lonely = 0; Pearls.Add(new Pearl { Tone = Primary(ref rng), Pos = Pos + Vector3.up * 2 }); wait = 30; }      // if nobody strikes him he has enough of his own
            int n = 0; bool threw = false; for (int k = 0; k < Pearls.Count; k++)
            {
                var p = Pearls[k]; p.T++; if (p.Way == 0) { p.Pos = Vector3.Lerp(p.Pos, Pos + Hero.Dir(Age * 2.4f + n++ * 72) * 1.9f + Vector3.up * 2.1f, .2f); if (!threw && wait == 0 && (Move == null || Resting) && Reeling == 0) { threw = true; wait = 62 - 8 * Phase; Throw(b, p, Hero.YawOf(ToHero(b))); } continue; }
                if (p.Way == 1)
                {
                    var d = Flat(h.Shadow + Vector3.up - p.Pos); if (d.magnitude > 4.5f) p.Dir = Hero.Dir(Mathf.MoveTowardsAngle(Hero.YawOf(p.Dir), Hero.YawOf(d), 1.7f)); p.Pos += p.Dir * (p.Speed / 60); p.Pos.y = Mathf.Lerp(p.Pos.y, 1.2f, .08f);
                    if (stroke && Reached(b, p.Pos, Size)) { bool fits = p.Tone.Suits(h.Shown, h.Base) || h.Shown == Pigment.K || h.IsDivine; if (fits) { p.Way = 2; p.T = 0; p.Pierced = 0; p.Tone = h.Shown is Pigment.None or Pigment.K ? p.Tone : h.Shown; Stuck = Mathf.Min(Stuck, 300); b.Emit(EventKind.BossPart, p.Tone, p.Pos, h.Forward, foe: "struck"); continue; } p.Pos += h.Forward * 1.8f; p.Speed *= .8f; Crack(b, .006f, h.Shown, p.Pos, false); if (!Sealed) return; }
                    if (d.magnitude < Size && h.Pos.y < 2.2f) { int was = h.Evaded; bool hit = h.TakeHit(62 * (Level > 0 ? 1.25f : 1) * Def.might, p.Pos, b, Pos); if (hit || h.Evaded != was) { p.Gone = true; if (hit) Supply(.03f); } } if (p.T > 330) p.Gone = true; continue;
                }
                var back = Pos + Vector3.up * 1.6f - p.Pos; p.Dir = Flat(back).normalized; p.Pos += back.normalized * (27f / 60); for (int i = 0; i < b.Count && p.Pierced < 8; i++) { ref var a = ref b.Agents[i]; if (!Battle.Hittable(a) || a.State == AgentState.Air || Flat(a.Pos - p.Pos).sqrMagnitude > 3.2f) continue; p.Pierced++; b.Fell(ref a, p.Tone, (p.Dir + Hero.Dir(Hero.YawOf(p.Dir) + (i % 2 == 0 ? 70 : -70)) * .8f).normalized); }
                if (back.magnitude > 1.9f) continue; if (p.Volley < Phase && p.Pierced < 5) { p.Volley++; p.Tone = Phase == 2 && b.Hero.Tier > 1 && p.Tone.Opposite() is var o && o != Pigment.None && o.Tier() < 3 ? o : Pigments.Primaries[(Array.IndexOf(Pigments.Primaries, p.Tone) + rng.Range(1, 3)) % 3]; Bowl = 1; Tell(b, "returned2", p.Tone); Throw(b, p, Hero.YawOf(ToHero(b))); continue; }      // with enough of his own men behind it, it is too much for him at once
                p.Gone = true; Tell(b, "spilled", p.Tone, p.Pierced); if (!Attacking) Halt(b, 46); Crack(b, .17f + .02f * p.Pierced, p.Tone, Pos + Vector3.up * 1.6f); if (!Sealed) return;
            }
            Pearls.RemoveAll(gone);
        }
        public override void Loose(List<Missile> into) { foreach (var p in Pearls) if (p.Way == 1 && !p.Gone) into.Add(new Missile { At = p.Pos, Way = p.Dir * (p.Speed / 60) }); }
        static readonly Predicate<Pearl> gone = p => p.Gone;

        /// <summary>Pilgrims bring him more.</summary>
        public override void Joined(Battle b, ref Agent a) { if (a.Group != First) return; Battle.Vanish(ref a); Supply(.045f); Bowl = 1; Tell(b, "poured", Pigment.K); }
        public override void Felled(Battle b, in Agent a) { if (a.Group == First) Crack(b, .02f, a.Tint, a.Pos, false); }
        protected override void Tend(Battle b) { for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == First && Battle.Hittable(a)) Battle.Send(ref a, Pos, .9f, true, 2.2f); } Play(b); }
        protected override void Opened(Battle b) => Pearls.Clear();

        // ------------------------------------------------------------ what he does
        protected override void Stalk(Battle b) { Face(b, 3); float m = ToHero(b).magnitude; Pos += Hero.Dir(Yaw) * (Mathf.Clamp(m - 9, -2.5f, 3.5f) / 60) + Hero.Dir(Yaw + 90) * (Mathf.Sin(Age * .012f) * 1.6f / 60); Float = Mathf.Lerp(Float, .6f + .15f * Mathf.Sin(Age * .05f), .1f); }

        protected override void Open(Battle b, string move)
        {
            switch (move)
            {
                case "palm": main = Warn(b, Zone.Fan, Pos, Yaw, 11, 80, Move.damage); break;
                case "bell": for (int k = 0; k < 1 + Mathf.Min(1, Phase); k++) { var h = Warn(b, Zone.Ring, Pos, 0, 16, 1.1f, Move.damage, low: true, delay: k * 46, active: 74); h.EndSize = 1; if (k == 0) main = h; } break;
                case "step": from = Pos; to = Flat(b.Hero.Shadow); main = Warn(b, Zone.Disc, to, 0, 5, 0, Move.damage); break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            switch (move)
            {
                case "palm": if (!Locked) { Face(b, 4); main.Pos = Flat(Pos); main.Yaw = Yaw; } break;
                case "step": if (!Locked) main.Pos = to = Flat(b.Hero.Pos); float u = Mathf.Clamp01((T - (Move.W - 20)) / 20f); if (T <= Move.W) { Pos = Vector3.Lerp(from, to, u); Float = .6f + Mathf.Sin(u * Mathf.PI) * 5; } else Float = Mathf.Lerp(Float, .2f, .2f); break;
                case "pilgrims": Face(b, 2); if (T == Move.W) { var at = Flat(b.Hero.Pos) + (Flat(b.Hero.Pos - Pos).normalized + Hero.Dir(rng.Range(0f, 360f)) * .8f).normalized * 13; b.Muster("Ashigaru", at, Hero.YawOf(Pos - at), 8 + Phase * 2, First, true, 2); } break;
                case "scatter": Face(b, 3); if (T == Move.W) for (int k = 0; k < 5; k++) { var p = new Pearl { Tone = Pigments.Primaries[(k + verse) % 3], Pos = Pos + Vector3.up * 1.8f, Volley = 0 }; Pearls.Add(p); Throw(b, p, Yaw + (k - 2) * 26); } if (T == Move.W + 1) verse++; break;
            }
        }

        protected override void Rest(Battle b) => Float = Mathf.MoveTowards(Float, 0, .05f);
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Float + 1.6f, Pos.z, Bare > 0 ? 2.1f : 1.6f)); }
    }
}
