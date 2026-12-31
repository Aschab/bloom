using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Carries the Blight across the desert, barrel by barrel, and never stops. Without its wagons it is only a cart.
    /// First the last wagon in the row has to go, then the next. Then crews run beside every wagon and guard the wheels. At last beaten wagons stand burning in the sand, and one good stroke sends them back into the train.
    /// </summary>
    public sealed class Caravan : Warden
    {
        public const int Wagons = 6; public const float Round_ = 12.5f, Gap = 23; const byte First = Battle.Guards + 1; public readonly float[] Life = new float[Wagons]; public readonly int[] Crew = new int[Wagons]; public float Way, Rattle; int loose = 60, bump, crews = 30;
        public Caravan(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Hitch(); Pos = At(0); }
        protected override float Leash => 20; protected override Vector3 Muzzle => At(Mathf.Min(Tail, verse % Wagons));
        void Hitch() { for (int k = 0; k < Wagons; k++) { Life[k] = 1; Crew[k] = 0; } }
        /// <summary>The last wagon that is still there. 0 is the one that pulls.</summary>
        public int Tail { get { for (int k = Wagons - 1; k > 0; k--) if (Life[k] > 0) return k; return 0; } }
        public Vector3 At(int k) => Home + Hero.Dir(Way - k * Gap) * Round_;
        public override int Spots(Spot[] into) { if (Phase == 2) { into[0] = new Spot { Name = "burning2", Colour = Pigment.R, Fill = Many(Kind.Wagon) / 3f, Wanted = Many(Kind.Wagon) > 0 }; return 1; } int t = Tail; into[0] = new Spot { Name = "wagons", Colour = Pigment.K, Fill = t / (float)(Wagons - 1) }; into[1] = new Spot { Name = "wheels", Colour = Pigment.Y, Fill = Life[t], Wanted = Phase == 0 || Crew[t] == 0 }; return 2; }

        public override Aid Help(Battle b)
        {
            var me = Flat(b.Hero.Pos); if (Phase == 2) { var w = Nearest(Kind.Wagon, me); if (w == null || w.On) return new Aid { Any = true, Hold = true, At = Home, Near = 3 }; var goal = Goal(w.At, Flat(w.At - me)); var way = Flat(goal - w.At).normalized; return new Aid { Any = true, At = Flat(w.At) - way * 2, Face = way, Near = 1.2f }; }
            int t = Tail; if (Phase == 1) { for (int k = 1; k < Wagons; k++) if (Life[k] > 0 && Crew[k] == 0) t = k; if (Crew[t] > 0) for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First + t && Battle.Hittable(b.Agents[i])) return new Aid { Any = true, At = b.Agents[i].Pos + Hero.Dir(Way - t * Gap + 90) * 1.5f, Near = 2.4f }; } var at = At(t) + Hero.Dir(Way - t * Gap + 90) * 1.6f - Hero.Dir(Way - t * Gap) * 2; float far = Flat(at - me).magnitude; return new Aid { Any = true, Ride = far > 7, At = at, Near = 2.6f };
        }
        /// <summary>The wagon a burning one would meet, a little ahead of where it is now.</summary>
        Vector3 Goal(Vector3 at, Vector3 way) { Vector3 best = Home; float least = 1e9f; for (int k = 0; k < Wagons; k++) { if (Life[k] <= 0) continue; float t = Flat(At(k) - at).magnitude / 18; var p = Home + Hero.Dir(Way - k * Gap + Fast * 60 * t) * Round_; float x = Vector3.Angle(way, Flat(p - at)); if (x < least) { least = x; best = p; } } return best; }
        float Fast => (4.4f + .5f * Level) / Round_ * Mathf.Rad2Deg / 60;

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (Phase == 2 || part < 1 || part >= Wagons || Life[part] <= 0) return 0; if (Phase == 0 ? part != Tail : Crew[part] > 0) return 0; if (pressed != Pigment.None && !Once(b)) return .0008f; Life[part] -= pressed == Pigment.None ? .03f : .22f + .05f * tint.Tier(); if (Life[part] > 0) { Say(b, "wheel", tint, At(part), part); return .008f; }
            Life[part] = 0; Say(b, "wagon", tint, At(part), part); b.Storm(At(part), 4.5f, tint); Crack(b, Phase == 0 ? .201f : .17f, tint, At(part) + Vector3.up); return .0008f;
        }
        public override void Felled(Battle b, in Agent a) { if (Phase == 1 && a.Group is > First and < First + Wagons) { Say(b, "rider", a.Tint, a.Pos); Crack(b, .012f, a.Tint, a.Pos, false); } }

        protected override void Play(Battle b)
        {
            if (Reeling == 0) { Way += Fast; Rattle += .3f; } var h = b.Hero; if (bump > 0) bump--; for (int k = 0; k < Wagons; k++) if (Life[k] > 0) { var at = At(k); if (Reeling == 0) Plough(b, at + Hero.Dir(Way - k * Gap + 90) * 1.4f, Hero.Dir(Way - k * Gap), 1.1f, Pigment.K, 1); if (bump == 0 && Reeling == 0 && Flat(h.Shadow - at) is var o && o.magnitude < 1.7f && Vector3.Dot(o, Hero.Dir(Way - k * Gap + 90)) > .9f && h.Pos.y < 2 && h.Mode is not (HeroMode.Surf or HeroMode.Dodge)) { bump = 70; h.TakeHit(44 * (1 + .25f * Level) * Def.might, at, b, at); } }
            if (Phase == 1) { bool more = --crews <= 0; if (more) crews = 660; for (int k = 1; k < Wagons; k++) { int n = 0; byte g = (byte)(First + k); var side = Hero.Dir(Way - k * Gap); for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != g || !Battle.Hittable(a)) continue; if (Life[k] <= 0) { a.Group = 0; a.Black = false; continue; } Battle.Send(ref a, At(k) - side * 2.3f + Hero.Dir(Way - k * Gap + 90) * (1.6f + (n - 1) * 1.4f), 2.4f, false, .4f); n++; } Crew[k] = n; if (more && n == 0 && Life[k] > 0 && (Shell > .99f || k % 2 == 0)) b.Muster("Ashigaru", At(k) - side * 2.3f, Way - k * Gap + 90, 3, g, true, 3); } return; }
            if (Phase != 2) return; if (Many(Kind.Wagon) < 3 && --loose <= 0) { loose = 210; var w = Put(Kind.Wagon, Home + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(3f, 6.5f), 1.3f, Pigment.R, rng.Range(0f, 360f)); w.At.y = .9f; Say(b, "stranded", Pigment.R, w.At); }
            foreach (var w in Things)
            {
                if (w.Is != Kind.Wagon) continue; if (!w.On) { if (Struck(b, w, .4f)) { w.On = true; w.T = 0; w.Way = Sent(b, w.At, Goal(w.At, h.Forward), 32) * 18; w.Yaw = Hero.YawOf(w.Way); Say(b, "pushed", Ink(b), w.At); } continue; } w.At += w.Way / 60; Plough(b, w.At, w.Way.normalized, 1.6f, Pigment.R, 2); if (w.T > 90) { w.Gone = true; continue; }
                for (int k = 0; k < Wagons; k++) if (Life[k] > 0 && Flat(At(k) - w.At).magnitude < 2.7f) { w.Gone = true; if (k > 0 && k == Tail) Life[k] = 0; Say(b, "rammed", Ink(b), w.At); Halt(b, 70); Crack(b, .26f, Ink(b), At(k) + Vector3.up); return; }
            }
        }
        protected override void Turned(Battle b) { Hitch(); crews = 20; loose = 60; }
        protected override void Stalk(Battle b) { }
        protected override void Act(Battle b, string move) { base.Act(b, move); if (!rushes) Yaw = Way + 90; }
        protected override void Shape(Battle b)
        {
            Pos = At(0); Pos.y = 0; Yaw = Way + 90; Body.Clear(); if (Bare > 0) { Body.Add(new Vector4(Pos.x, 1.5f, Pos.z, 2.7f)); return; } for (int k = 0; k < Wagons; k++) { var p = At(k); Body.Add(new Vector4(p.x, Life[k] > 0 ? 1.3f : -20, p.z, 1.7f)); }
        }
    }
}
