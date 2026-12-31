using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>A drop of Blight on its way from one body to the other. U: how far it has come, 0 to 1. Tone: the colour that cuts it, or none if any does.</summary>
    public struct Drop { public Vector3 Pos; public float U; public bool On, Back; public Pigment Tone; }

    /// <summary>
    /// Two dragons and one shell: the Blight circulates between them. The black one is out of reach behind it, but the way from one body to the other leads right through the field, and there it can be cut, or soaked up by soldiers who are thrown into it.
    /// First any colour cuts it. Then it wants the other side of the wheel: cool for what the warm dragon sends, warm for the cool one. At last it streams both ways at once.
    /// </summary>
    public sealed class Jade : Boss
    {
        public const int Drops = 9, Links = 20; const int Travel = 230, Behind = 16; const float Far = 15; public readonly Worm[] Dragon = new Worm[2]; public readonly Drop[] Stream = new Drop[Drops * 2]; public int Holder; public float Drive; public int Passing = -1; int hold; float orbit; readonly Vector3[] from = new Vector3[2], to = new Vector3[2]; readonly Hazard[] mine = new Hazard[2];

        public Jade(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; for (int k = 0; k < 2; k++) Dragon[k] = new Worm(Links, .82f, home + Vector3.right * (k == 0 ? -Far : Far), 180); }
        protected override float Leash => 24;
        /// <summary>How black each of them is.</summary>
        public float Black(int k) => Bare > 0 ? 0 : Passing < 0 ? k == Holder ? 1 : .22f : Mathf.Lerp(k == Holder ? 1 : .22f, k == Holder ? .22f : 1, Passing / (float)Travel);
        Vector3 Chest(int k) { var s = Dragon[k].Spine[3]; return new Vector3(s.x, 1.5f, s.z); }
        public override int Spots(Spot[] into) { for (int k = 0; k < 2; k++) into[k] = new Spot { Name = k == 0 ? "warm" : "cool", Colour = k == Holder ? Pigment.K : k == 0 ? Pigment.O : Pigment.T, Fill = k == Holder ? 1 - .8f * Drive : 1, Wanted = Phase > 0 && Passing >= 0 && k != Holder }; return 2; }

        public override Aid Help(Battle b)
        {
            int best = -1; float near = 1e9f; for (int k = 0; k < Stream.Length; k++) if (Stream[k].On && Stream[k].U is > .02f and < .95f && Flat(Stream[k].Pos - b.Hero.Pos).magnitude is var m && m < near) { near = m; best = k; } if (best >= 0) return new Aid { Any = true, At = Flat(Stream[best].Pos), Near = 2.2f, Press = Stream[best].Tone };
            int half = Body.Count / 2; near = 1e9f; var at = Pos; for (int k = 0; k < half; k++) { var p = Body[k + Holder * half]; if (Flat((Vector3)p - b.Hero.Pos).magnitude is var m && m < near) { near = m; at = Flat(p); } } return new Aid { Any = Passing < 0, At = at, Near = 2.4f };
        }

        // ------------------------------------------------------------ what runs between them
        Pigment Tone(Battle b, int giver, int k) => Phase == 0 ? Pigment.None : giver == 0 ? b.Hero.Tier > 1 && Phase == 2 && k % 6 > 2 ? Pigment.G : Pigment.B : b.Hero.Tier > 1 && Phase == 2 && k % 6 > 2 ? Pigment.O : k % 6 > 2 ? Pigment.Y : Pigment.R;

        void Pass(Battle b)
        {
            if (Passing < 0) { if (++hold < 440 - 70 * Phase && Drive < 1 || Move != null && Attacking) return; Passing = 0; for (int k = 0; k < Stream.Length; k++) { bool back = k >= Drops; Stream[k] = new Drop { On = !back || Phase == 2, Back = back, Tone = Tone(b, back ? 1 - Holder : Holder, k), Pos = Chest(back ? 1 - Holder : Holder) }; } Tell(b, "stream2", Pigment.K); return; }
            Passing++; bool any = false; var h = b.Hero; bool stroke = Stroke(b); for (int k = 0; k < Stream.Length; k++)
            {
                ref var s = ref Stream[k]; if (!s.On) continue; s.U = Mathf.Clamp01((Passing - k % Drops * Behind) / (float)Travel); if (s.U <= 0) { any = true; s.Pos = Chest(s.Back ? 1 - Holder : Holder); continue; } if (s.U >= 1) { s.On = false; if (Phase > 0) Supply(.012f); continue; } any = true;
                var a = Chest(s.Back ? 1 - Holder : Holder); var c = Chest(s.Back ? Holder : 1 - Holder); var side = Vector3.Cross(Vector3.up, (c - a).normalized); s.Pos = Vector3.Lerp(a, c, s.U) + side * (Mathf.Sin(s.U * 6.28f + k) * 1.5f) + Vector3.up * (Mathf.Sin(s.U * Mathf.PI) * .9f - .3f);
                if (stroke && Reached(b, s.Pos, 1.1f)) { if (s.Tone == Pigment.None || s.Tone.Suits(h.Shown, h.Base) || h.Shown.Holds(s.Tone) || h.IsDivine || h.Shown == Pigment.K) { Cut(b, ref s, h.Shown); if (!Sealed) return; continue; } Crack(b, .006f, h.Shown, s.Pos, false); }
                for (int i = 0; i < b.Count; i++) { ref var m = ref b.Agents[i]; if (m.State != AgentState.Air || (m.Pos + Vector3.up - s.Pos).sqrMagnitude > 2.4f) continue; var tint = m.Tint == Pigment.None ? h.Shown : m.Tint; Cut(b, ref s, tint); if (!Sealed) return; b.Fell(ref m, tint, Vector3.up); break; }
            }
            if (any) return; Passing = -1; hold = 0; Drive = 0; Holder = 1 - Holder;
        }
        void Cut(Battle b, ref Drop s, Pigment tint) { s.On = false; Tell(b, "drop", tint); b.Emit(EventKind.Touch, tint, s.Pos, Vector3.up, size: 1); Crack(b, Phase == 2 ? .055f : .07f, tint, s.Pos); }

        /// <summary>Hitting the black one drives the Blight out of it sooner.</summary>
        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part) { if (part < 0 || Passing >= 0 || part / Mathf.Max(1, Body.Count / 2) != Holder) return 0; Drive += pressed == Pigment.None ? .04f : .15f; return .006f; }
        protected override void Tend(Battle b) => Pass(b);
        protected override void Opened(Battle b) { Passing = -1; for (int k = 0; k < Stream.Length; k++) Stream[k].On = false; }
        protected override void Turned(Battle b) { hold = 0; Drive = 0; }

        // ------------------------------------------------------------ how they move
        protected override void Stalk(Battle b)
        {
            orbit += .5f; var me = Flat(b.Hero.Pos); for (int k = 0; k < 2; k++) { var w = Dragon[k]; w.Low = Mathf.MoveTowards(w.Low, 0, .03f); var goal = me + Hero.Dir(orbit + k * 180) * (Far + 1.5f * Mathf.Sin(Age * .013f + k)); var d = goal - Flat(w.Pos); w.Swim(Mathf.Clamp(d.magnitude * 2.2f, 5, 15), Hero.YawOf(d), 4.5f); }
        }

        protected override void Open(Battle b, string move)
        {
            var me = Flat(b.Hero.Pos); mine[0] = mine[1] = null; switch (move)
            {
                case "cross": for (int k = 0; k < 2; k++) { from[k] = Flat(Dragon[k].Pos); float y = Hero.YawOf(me - from[k]); mine[k] = Warn(b, Zone.Lane, from[k], y, 33, 2, Move.damage, delay: k * 34, active: 34); } main = mine[0]; break;
                case "breath": for (int k = 0; k < 2; k++) mine[k] = Warn(b, Zone.Fan, Dragon[k].Pos, Hero.YawOf(me - Flat(Dragon[k].Pos)), 18, 40, Move.damage, delay: k * 30, active: 24); main = mine[0]; break;
                case "ring": float gap = rng.Range(0f, 360f); for (int k = 0; k < 2 + Phase; k++) { var h = Warn(b, Zone.Ring, me, 0, 17, 1, Move.damage, low: true, delay: k * 48, active: 90); h.EndSize = 1; h.Gap = 74; h.GapYaw = gap + k * 100; if (k == 0) main = h; } break;
                case "rain": for (int k = 0; k < 7 + Level; k++) Warn(b, Zone.Disc, k == 0 ? me : me + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(3f, 11f), 0, 2.8f, 0, Move.damage, delay: k * 9, active: 9); break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            for (int k = 0; k < 2; k++)
            {
                var w = Dragon[k]; int t = T - k * (move == "cross" ? 34 : 30), late = Move.W - 18; var me = Flat(b.Hero.Pos); if (move is "ring" or "rain") { var d = me + Hero.Dir(orbit + k * 180) * (Far + 1) - Flat(w.Pos); orbit += .5f; w.Swim(12, Hero.YawOf(d), 5); continue; }
                if (t < late) { w.Yaw = Mathf.MoveTowardsAngle(w.Yaw, Hero.YawOf(me - Flat(w.Pos)), 5); w.Low = Mathf.MoveTowards(w.Low, 0, .05f); if (mine[k] != null) { mine[k].Pos = Flat(w.Pos); mine[k].Yaw = w.Yaw; } from[k] = Flat(w.Pos); to[k] = from[k] + Hero.Dir(w.Yaw) * 31; }
                else if (move == "cross" && t >= Move.W && t <= Move.W + 34) w.Pos = Vector3.Lerp(from[k], to[k], Mathf.SmoothStep(0, 1, (t - Move.W) / 34f)); else if (t > Move.W + 34) w.Low = Mathf.MoveTowards(w.Low, .8f, .05f);
            }
        }

        protected override void Rest(Battle b) { for (int k = 0; k < 2; k++) { var w = Dragon[k]; w.Low = Mathf.MoveTowards(w.Low, 1, .08f); if (Bare > 0 && Def.window * 60 - Bare < 40) { var d = Flat(Pos) + Hero.Dir(orbit + k * 180) * 4 - Flat(w.Pos); if (d.magnitude > 1) w.Swim(16, Hero.YawOf(d), 9); } } }
        protected override void Shape(Battle b)
        {
            Body.Clear(); for (int k = 0; k < 2; k++) { var w = Dragon[k]; var o = Flat(w.Pos - Home); if (o.magnitude > 34) w.Pos = Home + o.normalized * 34; w.Shape(Body, Age + k * 40, Dead ? Fallen : 0); } if (Bare == 0 && Growing == 0 || Pos == Home) Pos = Vector3.Lerp(Pos, Flat(Dragon[0].Pos + Dragon[1].Pos) * .5f, .06f); Yaw = Hero.YawOf(ToHero(b));
        }
    }
}
