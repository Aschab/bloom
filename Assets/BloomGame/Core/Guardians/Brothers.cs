using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Each carries the Blight of the other, and only they are strong enough to beat it off. They would never do that on purpose.
    /// First they rush at her from two sides, and meet if she stands between them. Then they take turns, and throw soldiers past her at each other. At last each has to wear the colour of the other, both at the same time.
    /// </summary>
    public sealed class Brothers : Warden
    {
        public readonly Vector3[] Man = new Vector3[2]; public readonly float[] Look = new float[2], Paint = new float[2]; public readonly int[] Wet = new int[2]; public int Thrower; readonly Hazard[] lane = new Hazard[2]; readonly Vector3[] start = new Vector3[2], end = new Vector3[2]; bool met; float walk;      // Paint: how much of the other colour each wears. Wet: ticks a whole coat still holds
        public Brothers(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Man[0] = home + new Vector3(-5, 0, -2); Man[1] = home + new Vector3(5, 0, -2); }
        protected override float Leash => 20; protected override Vector3 Muzzle => Flat(Man[verse % 2]); public float Walk => walk;
        static Pigment Own(int k) => k == 0 ? Pigment.R : Pigment.B; static Pigment Wants(int k) => k == 0 ? Pigment.B : Pigment.R;
        public override int Spots(Spot[] into) { for (int k = 0; k < 2; k++) into[k] = Phase == 2 ? new Spot { Name = k == 0 ? "red" : "blue", Colour = Wants(k), Fill = Paint[k], Wanted = Paint[k] < 1 } : new Spot { Name = k == 0 ? "red" : "blue", Colour = Own(k), Fill = 1, Wanted = Phase == 1 && Move?.id == "hurl" && Thrower != k }; return 2; }

        public override Aid Help(Battle b)
        {
            if (Phase == 2) { int k = Wet[0] > 0 || Wet[1] == 0 && Paint[1] > Paint[0] ? 1 : 0; return new Aid { Any = true, At = Flat(Man[k]), Near = 2.6f, Press = Wants(k) }; } var mid = Flat(Man[0] + Man[1]) * .5f; return new Aid { Any = true, Hold = true, At = mid, Near = .6f };
        }

        /// <summary>How well she stands between them: 180 when they look at each other through her.</summary>
        float Between(Vector3 at) => Vector3.Angle(Flat(Man[0] - at), Flat(Man[1] - at));

        protected override void Open(Battle b, string move)
        {
            base.Open(b, move); if (move == "clash") { met = false; for (int k = 0; k < 2; k++) lane[k] = Warn(b, Zone.Lane, Man[k], 0, 12, 1.7f, Move.damage, delay: Phase > 0 ? k * 44 : 0, active: 20); main = lane[0]; Aim_(b); }
            else if (move == "hurl") { Thrower = verse++ % 2; main = Warn(b, Zone.Lane, Man[Thrower], 0, 26, 1.3f, Move.damage, active: 26); for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (!Battle.Hittable(a) || b.Def(a).Cost > 1 || Flat(a.Pos - Man[Thrower]).magnitude > 12) continue; Say(b, "grabs", Own(Thrower), a.Pos); Battle.Vanish(ref a); break; } var t = Put(Kind.Ball, Man[Thrower] + Vector3.up * 3, .75f, Own(Thrower)); t.Step = 3; }
        }
        void Aim_(Battle b) { var me = Flat(b.Hero.Pos); for (int k = 0; k < 2; k++) { start[k] = Flat(Man[k]); var d = me - start[k]; end[k] = start[k] + d.normalized * (d.magnitude + 4.5f); lane[k].Pos = start[k]; lane[k].Yaw = Look[k] = Hero.YawOf(d); lane[k].Size = d.magnitude + 5.5f; } }

        protected override void Act(Battle b, string move)
        {
            base.Act(b, move); if (Move == null) return; if (move == "clash")
            {
                if (!Locked) { Aim_(b); return; } for (int k = 0; k < 2; k++) { int t = T - Move.W - (Phase > 0 ? k * 44 : 0); if (t < 0 || t > 20) continue; Man[k] = Vector3.Lerp(start[k], end[k], t / 20f); walk += .4f; Plough(b, Man[k], (end[k] - start[k]).normalized, 1.8f, Own(k), 2); }
                if (Phase > 0 || met || T < Move.W + 4 || Flat(Man[0] - Man[1]).magnitude > 4.2f) return; met = true; if (Vector3.Angle(end[0] - start[0], end[1] - start[1]) < 118) { Say(b, "passed", Pigment.K, Pos); return; } var at = Flat(Man[0] + Man[1]) * .5f; for (int k = 0; k < 2; k++) Man[k] = at + (start[k] - at).normalized * 2.4f; Say(b, "collide", Pigment.P, at + Vector3.up * 1.6f); b.Storm(at, 6, Pigment.P); Halt(b, 110); Crack(b, .34f, Pigment.P, at + Vector3.up * 1.6f); return;
            }
            if (move != "hurl") return; Thing man = null; foreach (var t in Things) if (t.Is == Kind.Ball && t.Step == 3) man = t; if (man == null) return; if (!Locked) { main.Pos = Flat(Man[Thrower]); main.Yaw = Look[Thrower] = Hero.YawOf(Flat(b.Hero.Pos - Man[Thrower])); } if (T < Move.W) { man.At = Man[Thrower] + Vector3.up * 3.2f; return; }
            var way = Hero.Dir(main.Yaw); man.At = Vector3.Lerp(man.At, Flat(man.At) + Vector3.up * 1.3f, .2f) + way * (26 / 26f); Plough(b, man.At, way, 1.3f, Own(Thrower), 2); int o = 1 - Thrower; if (Flat(man.At - Man[o]).magnitude < 2.2f) { man.Gone = true; Say(b, "hithim", Own(Thrower), man.At, o); Halt(b, 80); Crack(b, .22f, Own(Thrower), Man[o] + Vector3.up * 2); return; } if (T > Move.W + Move.A) man.Gone = true;
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (Phase != 2 || part is < 0 or > 1) return 0; bool right = tint.Holds(Wants(part)) || pressed == Wants(part) || tint == Pigment.W; if (!right) return 0; if (pressed != Pigment.None && !Once(b)) return .0008f; if (Wet[part] > 0) return .0008f; Paint[part] = Mathf.Min(1, Paint[part] + (pressed == Pigment.None ? .02f : .2f)); if (Paint[part] >= 1) { Wet[part] = 480 - 90 * Level; Say(b, "wears", Wants(part), Man[part] + Vector3.up * 2, part); } if (Wet[0] == 0 || Wet[1] == 0) return .006f;
            Paint[0] = Paint[1] = 0; Wet[0] = Wet[1] = 0; Say(b, "bruised", Pigment.P, Pos + Vector3.up * 2); Halt(b, 130); Crack(b, .5f, Pigment.P, Pos + Vector3.up * 2); return .0008f;
        }
        public override void Pelt(Battle b, ref Agent a) { int k = Flat(a.Pos - Man[0]).sqrMagnitude < Flat(a.Pos - Man[1]).sqrMagnitude ? 0 : 1; if (Phase == 2 && a.Tint.Holds(Wants(k))) Paint[k] = Mathf.Min(.99f, Paint[k] + .05f); Crack(b, .008f, a.Tint, a.Pos, false); }

        protected override void Play(Battle b)
        {
            if (Move is not { id: "hurl" }) foreach (var t in Things) if (t.Step == 3 && t.Is == Kind.Ball) t.Gone = true; for (int k = 0; k < 2; k++) if (Wet[k] > 0) Wet[k]--; else if (Paint[k] > 0 && Age % 2 == 0) Paint[k] = Mathf.Max(0, Paint[k] - .0009f * (1 + .4f * Level)); if (Attacking && Move.id is "clash" or "hurl" && Attacking || Reeling > 0) return;
            var me = Flat(b.Hero.Pos); float a0 = Hero.YawOf(Man[0] - me), gap = Mathf.DeltaAngle(a0, Hero.YawOf(Man[1] - me)), want = Mathf.Sign(gap == 0 ? 1 : gap) * 80; for (int k = 0; k < 2; k++) { float yaw = k == 0 ? a0 - (want - gap) * .25f : a0 + gap + (want - gap) * .25f; var goal = me + Hero.Dir(yaw) * (k == 0 ? 7 : 9); var was = Man[k]; Man[k] = Vector3.MoveTowards(Man[k], goal, (k == 0 ? 3.1f : 2.2f) / 60); walk += (Man[k] - was).magnitude; Look[k] = Mathf.MoveTowardsAngle(Look[k], Hero.YawOf(me - Man[k]), 3); }
        }
        protected override void Turned(Battle b) { Paint[0] = Paint[1] = 0; Wet[0] = Wet[1] = 0; }
        protected override void Stalk(Battle b) { }
        protected override void Rest(Battle b) { if (Bare > 0) for (int k = 0; k < 2; k++) Man[k] = Vector3.MoveTowards(Man[k], Pos + (Man[k] - Pos).normalized * 1.9f, .1f); }
        protected override void Shape(Battle b) { Pos = Flat(Man[0] + Man[1]) * .5f; Body.Clear(); for (int k = 0; k < 2; k++) Body.Add(new Vector4(Man[k].x, 2, Man[k].z, Bare > 0 ? 2.2f : 1.6f)); }
    }
}
