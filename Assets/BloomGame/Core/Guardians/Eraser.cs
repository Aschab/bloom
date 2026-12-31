using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Is made of nothing but Blight. There is no body under the shell, so there is nothing to uncover: it has to be filled with colour until it has one. It swallows whoever is near, with the colour they were painted in, so its army is what it can be fed with. Strokes feed it too, but little.
    /// First it lacks red, yellow and blue. Then the mixtures. At last all six.
    /// </summary>
    public sealed class Eraser : Boss
    {
        const float Mouth = 17; public readonly float[] Fed = new float[Pigments.Count]; public float Swell, Flow, Squash; Vector3 from, to;
        static readonly Pigment[] all = { Pigment.R, Pigment.Y, Pigment.B, Pigment.O, Pigment.G, Pigment.P };
        public Eraser(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 21;
        /// <summary>The colours it lacks in this form begin at From, and there are Wants of them.</summary>
        int From => Phase == 1 && Mixes ? 3 : 0; int Wants => Phase == 2 && Mixes ? 6 : 3; public bool Mixes = true;
        public int Lacks => Wants; public Pigment Lack(int k) => all[From + k];
        bool Inhaling => Move?.id == "inhale" && T >= Move.W && T < Move.W + Move.A;
        public override int Spots(Spot[] into) { int n = 0; for (int pass = 0; pass < 2; pass++) for (int k = 0; k < Wants && n < 5; k++) { var p = all[From + k]; if (Fed[(int)p] >= 1 == (pass == 1)) into[n++] = new Spot { Name = "lack", Colour = p, Fill = .15f + .85f * Fed[(int)p], Gone = Fed[(int)p] >= 1, Wanted = pass == 0 && n == 0 }; } return n; }

        public override Aid Help(Battle b) { if (Move?.id == "inhale" && T > Move.W - 50 && T < Move.W + Move.A) return new Aid { Any = true, Hold = true, At = Flat(Pos) + Flat(b.Hero.Pos - Pos).normalized * 9, Near = 1 }; for (int k = 0; k < Wants; k++) if (Fed[(int)all[From + k]] < 1) return new Aid { Any = true, At = Flat(Pos), Near = 5, Press = all[From + k] }; return default; }

        // ------------------------------------------------------------ feeding it
        void Feed(Battle b, Pigment tint, float by, Vector3 at, bool right)
        {
            if (!Sealed) return; Pigment want = Pigment.None; for (int k = 0; k < Wants; k++) { var p = all[From + k]; if (Fed[(int)p] >= 1) continue; if (p == tint || tint == Pigment.W) { want = p; break; } if (want == Pigment.None && p.Primary() && tint.Holds(p)) want = p; }
            if (want == Pigment.None) { if (right) Thud(b, tint, at); return; } if (want != tint) by *= .4f; if (right) by *= Def.yields; ref float full = ref Fed[(int)want]; full += by; Swell = 1; Stuck = Mathf.Min(Stuck, 420); if (full < 1) { Crack(b, by * .06f, tint, at, false); return; } full = 1; Tell(b, "filled", want); float left = 0; for (int k = 0; k < Wants; k++) if (Fed[(int)all[From + k]] < 1) left += 1f / Wants; Crack(b, Shell - left + .001f, want, Pos + Vector3.up * 2.5f);
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part) { float was = 0; foreach (float x in Fed) was += x; Feed(b, tint, pressed == Pigment.None ? .008f : .032f, Pos + Vector3.up * 2, false); foreach (float x in Fed) was -= x; if (was < -.0001f) return .001f; for (int k = 0; k < Wants; k++) if (Fed[(int)all[From + k]] < 1 && tint.Within(all[From + k])) return .0008f; return 0; }
        public override void Pelt(Battle b, ref Agent a) { if (a.Tint is Pigment.None or Pigment.K) return; var tint = a.Tint; var at = a.Pos; Battle.Vanish(ref a); b.Emit(EventKind.BossPart, tint, at, foe: "swallowed"); Feed(b, tint, .20f, at, true); }
        /// <summary>While it breathes in, the colour of everyone who falls nearby goes with it.</summary>
        public override void Felled(Battle b, in Agent a) { if (Inhaling && Flat(a.Pos - Pos).magnitude < Mouth && a.State != AgentState.Dead) { b.Emit(EventKind.BossPart, a.Tint, a.Pos, foe: "swallowed"); Feed(b, a.Tint, .20f, a.Pos, true); } }

        void Inhale(Battle b)
        {
            for (int i = 0; i < b.Count; i++)
            {
                ref var a = ref b.Agents[i]; if (a.State is AgentState.Dead or AgentState.Float || b.Data.Enemies[a.Type].Cost > 1) continue; var d = Flat(Pos - a.Pos); float m = d.magnitude; if (m > Mouth) continue; float pull = Mathf.Lerp(.26f, .09f, m / Mouth); a.Pos += d / Mathf.Max(.1f, m) * pull; if (m > 3) continue;
                var tint = a.Stain != Pigment.None ? a.Stain : a.Tint; var at = a.Pos; Battle.Vanish(ref a); if (tint is Pigment.None or Pigment.K) { Supply(.004f); continue; } b.Emit(EventKind.BossPart, tint, at, foe: "swallowed"); Feed(b, tint, .22f, at, true); if (!Sealed) return;
            }
            var o = Flat(Pos - b.Hero.Pos); float far = o.magnitude; if (far < Mouth && far > 2.5f && b.Hero.Mode is not (HeroMode.Dead or HeroMode.Dodge)) b.Hero.Pos += o / far * (Mathf.Lerp(.085f, .03f, far / Mouth)); if (far < 3.6f && b.Hero.Grounded && T % 30 == 0) b.Hero.TakeHit(Move.damage, Pos, b, Pos, Blow.Heavy);
        }

        protected override void Tend(Battle b) { if (Mixes && b.Hero.Tier < 2) Mixes = false; Swell = Mathf.Max(0, Swell - .03f); for (int k = 0; k < Fed.Length; k++) if (Fed[k] < 1) Fed[k] = Mathf.Max(0, Fed[k] - .00012f); }
        protected override void Turned(Battle b) => Array.Clear(Fed, 0, Fed.Length);

        // ------------------------------------------------------------ how it wipes the paper clean
        protected override void Stalk(Battle b) { Face(b, 1.8f); float m = ToHero(b).magnitude, go = Mathf.Clamp(m - 8, 0, 4); Pos += Hero.Dir(Yaw) * (go / 60); Flow += go / 60; Squash = Mathf.Lerp(Squash, .06f * Mathf.Sin(Age * .09f), .1f); }

        protected override void Open(Battle b, string move)
        {
            var me = Flat(b.Hero.Shadow); switch (move)
            {
                case "wipe": var f = Hero.Dir(Yaw); var s = Hero.Dir(Yaw + 90); int way = rng.Range(0, 2) * 2 - 1; for (int k = -1; k < 2; k++) { var h = Warn(b, Zone.Lane, Flat(Pos) + s * (k * way * 6.4f), Yaw, 27, 3, Move.damage, delay: (k + 1) * 34, active: 26); if (k == -1) main = h; } break;
                case "drops": for (int k = 0; k < 8 + Level; k++) Warn(b, Zone.Disc, k == 0 ? me : me + Hero.Dir(k * 137.5f + Age) * (2 + k * 1.25f), 0, 2.9f, 0, Move.damage, delay: k * 8, active: 9); break;
                case "blank": var spot = me + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(5f, 8f); main = Warn(b, Zone.Ring, spot, 0, 18.4f, 15.2f, Move.damage, active: 12); break;      // all but one small round place
                case "tide": for (int k = 0; k < 2; k++) { var h = Warn(b, Zone.Wave, me - Hero.Dir(Yaw + k * 90) * 20, Yaw + k * 90, 40, 18, Move.damage, delay: k * 62, active: 112); if (k == 0) main = h; } break;
                case "slam": from = Pos; to = me; main = Warn(b, Zone.Disc, to, 0, 6.5f, 0, Move.damage); break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            if (move == "inhale") { Squash = Mathf.Lerp(Squash, T < Move.W ? -.25f : .22f + .05f * Mathf.Sin(Age * .5f), .1f); if (Inhaling) Inhale(b); return; }
            if (move == "slam") { if (!Locked) main.Pos = to = Flat(b.Hero.Pos); float u = Mathf.Clamp01((T - (Move.W - 30)) / 30f); if (T <= Move.W) { Pos = Vector3.Lerp(from, to, u); Pos.y = Mathf.Sin(u * Mathf.PI) * 7; } else Pos.y = 0; Squash = Mathf.Lerp(Squash, T < Move.W - 30 ? -.35f : T < Move.W ? .35f : -.4f, .14f); return; }
            Squash = Mathf.Lerp(Squash, T < Move.W ? .25f : -.15f, .08f); if (move != "wipe" && move != "blank") Face(b, 1);
        }

        protected override void Rest(Battle b) { Pos.y = Mathf.MoveTowards(Pos.y, 0, .3f); Squash = Mathf.Lerp(Squash, -.35f, .06f); }
        protected override void Shape(Battle b) { Body.Clear(); Body.Add(new Vector4(Pos.x, Pos.y + 2, Pos.z, 3.1f)); }
    }
}
