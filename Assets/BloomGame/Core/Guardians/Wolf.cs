using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Carries the Blight in its fur, five clots of it. Painting a part full makes its clot let go: it drops as a pack of black wolves that runs, turns round and wants back into the fur. Only a pack that is beaten is gone for good.
    /// First any colour works. Then the fur knows a colour that has worked, and every part wants another. At last the clots jump into soldiers of the army, who all run home at once.
    /// </summary>
    public sealed partial class Wolf : Boss
    {
        public float HeadLow, Walk, Crouch, Leap; public int Paw; Vector3 from, to; float turn = 1; readonly List<Hazard> echoes = new(); const byte First = Battle.Guards + 11;
        public const int Parts = 5; static readonly string[] names = { "claws", "legs", "eyes", "tail", "back" }; public readonly float[] Soak = new float[Parts]; public readonly Pigment[] Dye = new Pigment[Parts]; public readonly bool[] Clean = new bool[Parts], Out = new bool[Parts]; readonly int[] pack = new int[Parts], left = new int[Parts];      // Out: its clot runs about. pack: ticks until that one turns round
        public Wolf(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 24;
        bool Heart => Move?.id == "heart" && T > Move.W;
        public override int Spots(Spot[] into) { for (int k = 0; k < Parts; k++) into[k] = new Spot { Name = names[k], Colour = Clean[k] || Soak[k] > 0 ? Dye[k] : Pigment.K, Fill = Clean[k] ? 1 : Out[k] ? left[k] / 4f : Soak[k], Gone = Clean[k], Wanted = Out[k] }; return Parts; }
        static int Part(int body) => body < 0 ? -1 : body < 2 ? 0 : body < 4 ? 1 : body == 4 ? 4 : body == 5 ? 3 : 2;
        /// <summary>A colour that has already cleaned a part.</summary>
        bool Known(Pigment p) { if (Phase == 0 || p == Pigment.W) return false; for (int k = 0; k < Parts; k++) if ((Clean[k] || Out[k]) && Dye[k] == p) return true; return false; }

        public override Aid Help(Battle b)
        {
            float near = 1e9f; var at = Pos; bool any = false; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group is >= First and < First + Parts && Battle.Hittable(a) && (a.Pos - b.Hero.Pos).magnitude is var m && m < near) { near = m; at = a.Pos; any = true; } } if (any) return new Aid { Any = true, At = at, Near = 1.6f };
            at = Pos; near = 1e9f; foreach (var p in Body) if (Flat((Vector3)p - b.Hero.Pos).magnitude is var m && m < near) { near = m; at = Flat(p); } var press = Pigment.None; foreach (var p in tones) if (!Known(p) && p.Tier() <= b.Hero.Tier) { press = p; break; } return new Aid { Any = true, At = at, Near = 3, Press = press };
        }
        static readonly Pigment[] tones = { Pigment.R, Pigment.Y, Pigment.B, Pigment.O, Pigment.G, Pigment.P };

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (Heart && pressed != Pigment.None && tint != Pigment.K) { for (int k = 0; k < Calls.Count; k++) if (Calls[k].Suits(tint, pressed) && !Met[k]) { Met[k] = true; Tell(b, "", Calls[k]); } if (Calls.Count > 0 && Met[0] && Met[1] && Met[2]) { Tell(b, "heart", Pigment.W); Halt(b, 150); Crack(b, .25f, Pigment.W, Pos + Vector3.up * 3); return .001f; } }
            if (Move?.id == "shake") return .0008f; if (tint is Pigment.None or Pigment.K || Known(tint)) return 0; int p = Part(part); if (p < 0 || Clean[p] || Out[p]) { p = -1; for (int k = 0; k < Parts; k++) if (!Clean[k] && !Out[k] && (p < 0 || Soak[k] > Soak[p])) p = k; } if (p < 0) return .0008f;      // paint that finds no room runs on to the part that is nearly full
            Soak[p] += (pressed == Pigment.None ? .25f : tint.Tier() > 1 ? 1.4f : 1) * Def.mark; Dye[p] = tint; if (Soak[p] < 1) return .004f; Soak[p] = 1; Drop(b, p, tint); return .004f;
        }

        /// <summary>Where a part of it is, for whatever falls off there.</summary>
        Vector3 Spot(int p) => p switch { 0 => Foot(0), 1 => Foot(2), 2 => Pos + Hero.Dir(Yaw) * 6, 3 => Pos - Hero.Dir(Yaw) * 6, _ => Pos + Hero.Dir(Yaw + 90) * 3 };

        void Drop(Battle b, int p, Pigment tint)
        {
            Out[p] = true; Tell(b, names[p], tint, p); byte group = (byte)(First + p); pack[p] = Phase == 2 ? 120 : 200; left[p] = Phase == 2 ? b.Gather(Pos, 26, 6, group) : 0; if (left[p] < 3) { b.Muster("ShadowWolf", Spot(p), Yaw + 180, 4, group); left[p] = 4; }
        }

        void Hunt(Battle b)
        {
            Array.Clear(left, 0, Parts); for (int i = 0; i < b.Count; i++)
            {
                ref var a = ref b.Agents[i]; if (a.Group is < First or >= First + Parts || !Battle.Hittable(a)) continue; int p = a.Group - First; left[p]++; if (pack[p] > 0) { var away = Flat(a.Pos - b.Hero.Pos); Battle.Send(ref a, a.Pos + Hero.Dir(Hero.YawOf(away) + (a.Phase - .5f) * 120) * 6, .85f); } else Battle.Send(ref a, Pos, Phase == 2 ? 1.5f : .7f, true, 3.2f);
            }
            for (int p = 0; p < Parts; p++) { if (!Out[p]) continue; if (pack[p] > 0) pack[p]--; if (left[p] > 0) continue; Out[p] = false; Clean[p] = true; Tell(b, "clean", Dye[p], p); Crack(b, 1f / Parts + .001f, Dye[p], Pos + Vector3.up * 3); if (!Sealed) return; }
        }

        /// <summary>One of them made it back into the fur, and the clot with it.</summary>
        public override void Joined(Battle b, ref Agent a)
        {
            if (a.Group is < First or >= First + Parts) return; int p = a.Group - First; Battle.Vanish(ref a); if (!Out[p]) return; Out[p] = false; Soak[p] = Mathf.Lerp(.75f, .35f, left[p] / 4f); Tell(b, "returned", Pigment.K, p); for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First + p) { b.Agents[i].Group = 0; b.Agents[i].Black = b.Agents[i].Errand = false; }
        }

        public override void Felled(Battle b, in Agent a) { if (a.Group is >= First and < First + Parts) Crack(b, .012f, a.Tint, a.Pos, false); }
        protected override void Tend(Battle b) => Hunt(b);
        protected override void Turned(Battle b) { Array.Clear(Soak, 0, Parts); Array.Clear(Dye, 0, Parts); Array.Clear(Clean, 0, Parts); Array.Clear(Out, 0, Parts); }

        /// <summary>The paint flies off as what it is made of: red bursts, yellow shoots out in lines, blue rolls over the ground. What had not let go yet is lost.</summary>
        void Shake(Battle b)
        {
            int r = 0, y = 0, u = 0; foreach (var d in Dye) { if (d == Pigment.W) continue; if (d.Holds(Pigment.R)) r++; if (d.Holds(Pigment.Y)) y++; if (d.Holds(Pigment.B)) u++; } var top = r >= y && r >= u ? Pigment.R : y >= u ? Pigment.Y : Pigment.B; float turn = rng.Range(0f, 45f);
            void Throw(Zone z, Vector3 at, float yaw, float size, float width, int wait, int active, bool low = false, float end = 0) { var h = Warn(b, z, at, yaw, size, width, Move.damage, low, active: active); h.Windup = wait; h.EndSize = end; }
            if (top == Pigment.R) for (int k = 0; k < 7; k++) Throw(Zone.Disc, k == 0 ? b.Hero.Shadow : b.Hero.Shadow + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(4f, 11f), 0, 3.1f, 0, 60 + k * 9, 10);
            else if (top == Pigment.Y) for (int k = 0; k < 8; k++) Throw(Zone.Lane, Pos, turn + k * 45, 24, 1.1f, 62, 22); else Throw(Zone.Ring, Pos, 0, 3, 1.1f, 60, 100, true, 26);
            for (int k = 0; k < Parts; k++) if (!Clean[k] && !Out[k]) Soak[k] *= .4f; Tell(b, "shake", top);
        }
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 19;
        public Vector3 Foot(int k) => Pos + Hero.Dir(Yaw) * (k < 2 ? 2.7f : -2.6f) + Hero.Dir(Yaw + 90) * (k % 2 == 0 ? 1.35f : -1.35f);

        protected override void Stalk(Battle b)
        {
            Ease(0, 0); var d = ToHero(b); float m = d.magnitude; if (Age % 300 == 0) turn = -turn; Face(b, m > 16 ? 3 : 1.6f); float go = Mathf.Clamp((m - 9.5f) * .9f, -2.5f, 8) * (Clean[1] ? .6f : 1);
            var v = Hero.Dir(Yaw) * go + Hero.Dir(Yaw + 90) * (turn * 2.2f); Pos += v / 60; Walk += v.magnitude / 60;
        }

        void Ease(float head, float crouch) { HeadLow = Mathf.Lerp(HeadLow, head, .09f); Crouch = Mathf.Lerp(Crouch, crouch, .09f); }
        Vector3 Near(Battle b, float reach) { var d = ToHero(b); return Pos + Vector3.ClampMagnitude(d, reach); }

        protected override void Open(Battle b, string move)
        {
            Paw = Vector3.Dot(ToHero(b), Hero.Dir(Yaw + 90)) > 0 ? 0 : 1; echoes.Clear();
            switch (move)
            {
                case "paw": main = Warn(b, Zone.Disc, Near(b, 10), 0, 5.5f, 0, Move.damage); break;
                case "sweep": main = Warn(b, Zone.Fan, Pos, Yaw, 14, 165, Move.damage, low: true); break;
                case "bite": main = Warn(b, Zone.Lane, Pos, Yaw, 17, 2.4f, Move.damage, active: 18); break;
                case "lanes": float a = rng.Range(20f, 70f); for (int k = 0; k < 2; k++) { float y = Yaw + (k == 0 ? a : -a); var h = Warn(b, Zone.Lane, b.Hero.Pos - Hero.Dir(y) * 20, y, 40, 2.5f, Move.damage, delay: k * 60, active: 24); if (k == 0) main = h; else echoes.Add(h); } break;
                case "reflection": main = Warn(b, Zone.Disc, Near(b, 11), 0, 5.5f, 0, Move.damage, active: 14); for (int k = 1; k < 3; k++) { var h = Warn(b, Zone.Disc, main.Pos, 0, 5.5f, 0, Move.damage, delay: k * 51, active: 14); echoes.Add(h); } break;
                case "heart": foreach (var p in Pigments.Primaries) Call(p); break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            bool strike = T >= Move.W && T < Move.W + Move.A;
            switch (move)
            {
                case "paw": case "reflection":
                    if (!Locked) { Face(b, 2.2f); main.Pos = Vector3.MoveTowards(main.Pos, Near(b, 10), .16f); }
                    if (move == "reflection" && T == Move.W + 14) { var f = Hero.Dir(Yaw); var o = main.Pos - Pos; echoes[0].Pos = Pos + f * (2 * Vector3.Dot(o, f)) - o; } if (move == "reflection" && T == Move.W + 62) echoes[1].Pos = Near(b, 12);
                    Ease(.25f, strike ? .6f : .2f); break;
                case "sweep": if (!Locked) { Face(b, 2.5f); main.Pos = Pos; main.Yaw = Yaw; } Ease(.2f, .5f); break;
                case "bite":
                    if (!Locked) { Face(b, 3); main.Pos = Pos; main.Yaw = Yaw; from = Pos; to = Pos + Hero.Dir(Yaw) * 8; } if (T >= Move.W && T <= Move.W + 18) Pos = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, (T - Move.W) / 18f)); Ease(T > Move.W - 10 ? 1 : .1f, T < Move.W ? .8f : .7f); break;
                case "howl": Ease(-1, 0); if (T == Move.W) for (int k = 0; k < 2; k++) b.Summon("ShadowWolf", b.Hero.Pos + Hero.Dir(Yaw + (k == 0 ? 70 : -70)) * 15, 4, 16); break;
                case "moon": Moon(b); break;
                case "shake": Ease(.5f, .8f); if (T == Move.W) Shake(b); break;
                case "lanes": Ease(-.2f, .9f); Face(b, 1); break;
                case "heart": Ease(-.8f, 1); break;      // rears its head back and shows the eclipse on its chest
            }
        }

        protected override void Rest(Battle b) => Ease(1, 1);

        protected override void Shape(Battle b)
        {
            if (Move?.id != "moon") Leap = Mathf.MoveTowards(Leap, 0, .4f); Body.Clear(); for (int k = 0; k < 4; k++) { var f = Foot(k); Body.Add(new Vector4(f.x, .6f + Leap, f.z, 1.45f)); }
            Body.Add(new Vector4(Pos.x, Mathf.Lerp(3.6f, 2.2f, Crouch) + Leap, Pos.z, 2.3f)); var back = Pos - Hero.Dir(Yaw) * 5; Body.Add(new Vector4(back.x, 1.7f, back.z, 1.2f)); if (HeadLow > .5f) { var m = Pos + Hero.Dir(Yaw) * 6.2f; Body.Add(new Vector4(m.x, 1, m.z, 2)); }
        }
    }
}
