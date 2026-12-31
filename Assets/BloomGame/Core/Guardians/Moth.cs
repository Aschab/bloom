using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>One meal: a handful of soldiers who carry Blight and wait for her under a falling light. Painted: how many of them have been given a colour.</summary>
    public struct Meal { public Vector3 At; public int Total, Painted, Left; public bool Set; }

    /// <summary>
    /// Feeds on the Blight, and nothing reaches her up there. She marks soldiers who carry it, they gather and wait, and she comes down to eat. Whoever paints most of the meal before she lands makes her swallow colour: she chokes and falls.
    /// First any colour does. Then she has learned the taste of the last one. At last she lays two tables at once.
    /// </summary>
    public sealed class Moth : Boss
    {
        const byte First = Battle.Guards + 21; public const int Plate = 12; public const float Enough = .6f;
        public float High = 4.6f, Flap; public readonly Meal[] Meals = new Meal[2]; public Pigment Taste; public bool Fed; float orbit; Vector3 from, to; int course;      // Taste: the colour she swallowed last and will not swallow again

        public Moth(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 24;
        protected override int Aim => 24;
        int Tables => Phase == 2 ? 2 : 1;
        public override int Spots(Spot[] into) { int n = 0; foreach (var m in Meals) if (m.Set) into[n++] = new Spot { Name = "meal", Colour = m.Painted >= m.Total * Enough ? b_ : Pigment.K, Fill = Mathf.Clamp01(m.Painted / (m.Total * Enough)) }; if (Phase > 0 && Taste != Pigment.None) into[n++] = new Spot { Name = "taste", Colour = Taste, Fill = 1 }; return n; }
        Pigment b_ = Pigment.R;      // the colour that was used on the meal, for the display

        public override Aid Help(Battle b)
        {
            if (High < 3) return new Aid { Any = true, At = Flat(Pos), Near = 2.4f }; int best = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group is >= First and < First + 2 && Battle.Hittable(a) && Meals[a.Group - First] is var m && m.Painted < m.Total * Enough && (a.Pos - b.Hero.Pos).magnitude is var q && q < near) { near = q; best = i; } }
            return best < 0 ? default : new Aid { Any = true, At = b.Agents[best].Pos, Near = 1.8f, Ride = near > 11, Press = Phase > 0 ? Taste == Pigment.R ? Pigment.B : Pigment.R : Pigment.None };
        }

        // ------------------------------------------------------------ the table
        void Lay(Battle b, int k)
        {
            var me = Flat(b.Hero.Shadow); var at = me + Hero.Dir(Hero.YawOf(ToHero(b)) + (k == 0 ? -1 : 1) * rng.Range(35f, 80f)) * rng.Range(8f, 12f); var off = at - Home; off.y = 0; if (off.magnitude > 21) at = Home + off.normalized * 21; byte group = (byte)(First + k); int n = b.Gather(at, 30, Plate, group); if (n < Plate) b.Muster("Ashigaru", at, Yaw, Plate - n, group);
            for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == group) b.Agents[i].Hp = Mathf.Max(b.Agents[i].Hp, 190); Meals[k] = new Meal { At = Flat(at), Total = Plate, Left = Plate, Set = true };
        }

        void Wait(Battle b)
        {
            Meals[0].Left = Meals[1].Left = 0; for (int i = 0; i < b.Count; i++)
            {
                ref var a = ref b.Agents[i]; if (a.Group is < First or >= First + 2 || !Battle.Hittable(a)) continue; int k = a.Group - First; if (!Meals[k].Set) { a.Group = 0; a.Black = false; continue; } int n = Meals[k].Left++; Battle.Send(ref a, Meals[k].At + Hero.Dir(n * 137.5f) * (1 + .75f * Mathf.Sqrt(n)), 1.9f); a.Cool = 60;
                if (!a.Black || a.Tint == Pigment.None || a.Flash <= 0) continue; a.Black = false; Paint(b, k, a.Tint, a.Pos);      // one stroke is enough to spoil him
            }
        }
        void Paint(Battle b, int k, Pigment tint, Vector3 at) { if (tint is Pigment.None or Pigment.K) return; if (Phase > 0 && tint == Taste) { Thud(b, tint, at); return; } Meals[k].Painted++; b_ = tint; Stuck = Mathf.Min(Stuck, 400); if (Meals[k].Painted == Mathf.CeilToInt(Meals[k].Total * Enough)) Tell(b, "poison", tint, k); else Crack(b, .004f, tint, at, false); }
        public override void Felled(Battle b, in Agent a) { if (a.Group is >= First and < First + 2 && a.Black && Meals[a.Group - First].Set) Paint(b, a.Group - First, a.Tint, a.Pos); }

        /// <summary>She has landed on it.</summary>
        void Eat(Battle b, int k)
        {
            var m = Meals[k]; Meals[k].Set = false; bool good = m.Painted >= m.Total * Enough; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First + k || !Battle.Hittable(a)) continue; if (good) { a.Group = 0; a.Black = false; b.Turn(ref a, b_); a.Ally = false; b.Fell(ref a, b_, Flat(a.Pos - Pos).normalized); } else Battle.Vanish(ref a); }
            if (!good) { Supply(.10f); Tell(b, "fed", Pigment.K, m.Painted); return; } Taste = b_; Tell(b, "choke", b_); if (!Meals[1 - k].Set) Halt(b, 230); Crack(b, Phase == 2 ? .26f : .34f, b_, Pos + Vector3.up * 1.5f);
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part) => High < 3 ? .012f : 0;
        protected override void Tend(Battle b) => Wait(b);
        protected override void Opened(Battle b) { Meals[0].Set = Meals[1].Set = false; }
        protected override void Turned(Battle b) => course = 0;

        // ------------------------------------------------------------ in the air
        void Glide(Vector3 goal, float high, float fast) { var d = Flat(goal - Pos); Pos += Vector3.ClampMagnitude(d * .06f, fast / 60); High = Mathf.Lerp(High, high, .06f); Flap += High > 3 ? .3f : .12f; }
        protected override void Stalk(Battle b) { orbit += .6f; Face(b, 3); Glide(Flat(b.Hero.Pos) + Hero.Dir(orbit) * 10, 4.6f + .7f * Mathf.Sin(Age * .03f), 9); }
        protected override string Choose(string move) => Meals[0].Set || Meals[1].Set ? "feast" : move;      // whatever interrupted her, she comes back for what is laid

        protected override void Open(Battle b, string move)
        {
            var me = Flat(b.Hero.Shadow); switch (move)
            {
                case "feast": course = 0; if (!Meals[0].Set && !Meals[1].Set) for (int k = 0; k < Tables; k++) Lay(b, k); from = Pos; break;
                case "dust": for (int k = 0; k < 6 + Phase + Level; k++) Warn(b, Zone.Disc, k == 0 ? me : me + Hero.Dir(k * 137.5f + Age) * (2.4f + k * 1.3f), 0, 2.7f, 0, Move.damage, delay: k * 8, active: 9); break;
                case "gale": float yaw = Yaw; for (int k = 0; k < 1 + (Phase > 1 ? 1 : 0); k++) { var h = Warn(b, Zone.Wave, me - Hero.Dir(yaw) * 19, yaw, 38, 17, Move.damage, delay: k * 60, active: 104); if (k == 0) main = h; yaw += 90; } break;
                case "dive": main = Warn(b, Zone.Lane, Pos, Yaw, 26, 2.6f, Move.damage, active: 30); break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            switch (move)
            {
                case "feast":
                    int now = Tables == 2 && (T > Move.W + 70 || T < Move.W - 30 && !Meals[0].Set) ? 1 : 0, land = Move.W + now * 100; var at = Meals[now].At; if (T < land - 26) { orbit += .5f; Face(b, 2); Glide(Vector3.Lerp(at, Flat(b.Hero.Pos), .25f) + Hero.Dir(orbit) * 5, 5, 11); from = Pos; from.y = High; }
                    else if (T <= land) { float u = (T - land + 26) / 26f; Pos = Vector3.Lerp(Flat(from), at, u * u); High = Mathf.Lerp(from.y, 1.2f, u * u); Flap += .6f; if (T == land && Meals[now].Set) { b.Emit(EventKind.HazardHit, Pigment.None, at, size: 5, count: (int)Zone.Disc); Eat(b, now); } }
                    else { High = Mathf.Lerp(High, 1.3f, .1f); Flap += .1f; } break;
                case "dive":
                    if (!Locked) { Face(b, 4); Glide(Pos - Hero.Dir(Yaw) * .4f, 4, 6); main.Pos = Flat(Pos); main.Yaw = Yaw; from = Flat(Pos); to = from + Hero.Dir(Yaw) * 24; } else if (T >= Move.W && T <= Move.W + 30) { Pos = Vector3.Lerp(from, to, (T - Move.W) / 30f); High = Mathf.Lerp(High, 1.4f, .3f); Flap += .5f; } else if (T > Move.W + 30) High = Mathf.Lerp(High, 6.5f, .03f); else High = Mathf.Lerp(High, 1.8f, .12f); break;
                case "gale": Face(b, 2); Glide(Pos, 4.2f, 2); Flap += .5f; break;
                default: Face(b, 2); Glide(Flat(b.Hero.Pos) + Hero.Dir(orbit) * 9, 4.6f, 6); break;
            }
        }

        protected override void Rest(Battle b) { High = Mathf.MoveTowards(High, 1.1f, .22f); Flap += .05f; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, High, Pos.z, Bare > 0 ? 2.8f : 2.2f)); }
    }
}
