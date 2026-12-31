using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Sleeps under the Blight as under a blanket. Quick strokes tickle it awake, one great stroke while it breathes in goes through.
    /// First it sleeps, and drummers who do not know better have to be kept quiet. Then it is awake and has to be tired out. At last it walks in its sleep, towards the last noise it heard, and there are rocks in its way.
    /// </summary>
    public sealed class Hill : Warden
    {
        const byte First = Battle.Guards + 1; public const int Breath = 270, In = 150; public int Air; public float Stir, Tired; public Vector3 Noise; public float Walk; int drums = 240, rocks;      // Air: ticks into this breath, the first In of them it breathes in. Stir: at 1 it wakes. Tired: at 1 it falls asleep on the spot
        public Hill(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Noise = home;
        protected override float Leash => Phase == 0 ? 2 : 18; protected override float Near => 5; protected override float Pace => 3.2f; protected override float Turning => 1.6f;
        public bool Inhales => Air < In; public bool Asleep => Phase != 1 && Bare == 0;
        public override int Spots(Spot[] into) { if (Phase == 1) { into[0] = new Spot { Name = "tired", Colour = Pigment.B, Fill = Tired, Wanted = false }; return 1; } if (Phase == 2) { into[0] = new Spot { Name = "noise", Colour = Pigment.Y, Fill = 1 }; return 1; } into[0] = new Spot { Name = Inhales ? "in" : "out", Colour = Inhales ? Pigment.W : Pigment.K, Fill = Inhales ? Air / (float)In : 1 - (Air - In) / (float)(Breath - In), Wanted = Inhales }; into[1] = new Spot { Name = "stir", Colour = Pigment.R, Fill = Stir }; return 2; }

        public override Aid Help(Battle b)
        {
            var me = Flat(b.Hero.Pos); if (Phase == 0) { for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First && Battle.Hittable(b.Agents[i])) return new Aid { Any = true, At = b.Agents[i].Pos, Near = 2 }; bool great = b.Hero.Finisher || b.Hero.Phrase > 3; float far = Flat(Pos - me).magnitude; return new Aid { Any = true, Hold = !(Air < In - 34 && far < 13), At = Pos + Flat(me - Pos).normalized * (great ? 4 : 11.5f), Near = great ? 3 : 2 }; }
            if (Phase == 1) return new Aid { Any = true, At = Flat(Pos), Near = 3, Press = Pigment.B }; var r = Nearest(Kind.Rock, Pos); return r == null ? new Aid { Any = true, Hold = true, At = Home, Near = 8 } : new Aid { Any = true, At = r.At + Flat(r.At - Pos).normalized * 3.6f, Near = 1.2f };
        }

        static bool Great(Hero h) => h.Finisher || h.IsDivine || h.Strike != null && (h.Strike.id[0] is 'H' or 'W' or 'K' || h.Strike.id.StartsWith("Rest"));
        protected override int Patience => Phase == 0 ? 0 : base.Patience;      // it wakes up instead
        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (pressed == Pigment.None) return 0; if (!Once(b)) return .0008f; if (Phase == 2) return 0; if (Phase == 1) { if (!tint.Holds(Pigment.B) && tint != Pigment.W) return 0; Tired += .035f + .02f * tint.Tier(); Say(b, "lulled", tint, Pos); return .008f; }
            if (Great(b.Hero)) { if (Inhales) { Say(b, "deep", tint, Pos + Vector3.up * 2); Crack(b, .15f + .02f * tint.Tier(), tint, Pos + Vector3.up * 2.4f); return .0008f; } Stir += .2f; return .03f; } Stir += .3f; Say(b, "stirs", Pigment.K, Pos); if (Stir >= 1) Wake(b); return 0;
        }
        void Wake(Battle b) { Stir = 0; Supply(.10f); Say(b, "woken", Pigment.K, Pos); Lay(b, Zone.Disc, Pos, 0, 8.5f, 0, 90 * (1 + .25f * Level), 38, 12); var h = Lay(b, Zone.Ring, Pos, 0, 2, 1.1f, 60, 70, 80, true); h.EndSize = 20; }
        public override void Pelt(Battle b, ref Agent a) { if (Phase == 0) Stir = Mathf.Min(.95f, Stir + .02f); Crack(b, .008f, a.Tint, a.Pos, false); }
        public override void Felled(Battle b, in Agent a) { if (Phase == 0 && a.Group == First) { Stir = Mathf.Max(0, Stir - .3f); Say(b, "quiet", a.Tint, a.Pos); Crack(b, .04f, a.Tint, a.Pos, false); } }

        protected override void Play(Battle b)
        {
            Air = (Air + 1) % Breath; if (Phase == 0) { Stir = Mathf.Max(0, Stir - .0009f); int n = 0; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First || !Battle.Hittable(a)) continue; n++; Battle.Send(ref a, Home + Flat(a.Pos - Home).normalized * 8.5f, .9f); Stir += .0016f; } if (Stir >= 1) { Wake(b); return; } if (n == 0 && --drums <= 0) { drums = 560 - 90 * Level; b.Muster("Drummer", Home + Hero.Dir(rng.Range(0f, 360f)) * 13, 0, 1 + Level / 2, First, true, 1); } return; }
            if (Phase == 1) { if (Tired < 1) return; Tired = 0; var tint = b.Hero.LastPigment == Pigment.None ? Pigment.B : b.Hero.LastPigment; Say(b, "yawns", tint, Pos + Vector3.up * 2); Halt(b, 170); Crack(b, .5f, tint, Pos + Vector3.up * 2); return; }
            if (Many(Kind.Rock) < 4 && ++rocks > (Many(Kind.Rock) == 0 && Shell > .99f ? 5 : 420)) { rocks = 0; for (int k = 0; k < 4; k++) { var at = Home + Hero.Dir(45 + k * 90) * 8.5f; var r = Nearest(Kind.Rock, at); if ((r == null || Flat(r.At - at).magnitude > 1) && Flat(at - Pos).magnitude > 4) { Put(Kind.Rock, at, 1.5f, Pigment.None, k * 77); if (Shell < .99f) break; } } } if (stroke) { Noise = Flat(b.Hero.Pos + b.Hero.Forward * 1.5f); Say(b, "heard", Pigment.Y, Noise); }
            foreach (var r in Things) if (r.Is == Kind.Rock && !r.Gone && Flat(r.At - Pos).magnitude < 3.5f) { r.Gone = true; var tint = Ink(b); Say(b, "bumps", tint, r.At + Vector3.up); Halt(b, 90); Crack(b, .26f, tint, Pos + Vector3.up * 2); return; }
        }

        protected override void Stalk(Battle b)
        {
            if (Phase == 0) { Pos = Vector3.MoveTowards(Flat(Pos), Home, .05f); return; } if (Phase == 1) { var was = Pos; Prowl(b); Walk += (Pos - was).magnitude; return; }
            var d = Flat(Noise - Pos); if (d.magnitude < 1.5f) return; Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(d), 2.4f); Pos += Hero.Dir(Yaw) * (3.4f / 60); Walk += 3.4f / 60; if (Age % 8 == 0) { int n = Plough(b, Pos + Hero.Dir(Yaw) * 1.5f, Hero.Dir(Yaw), 2.3f, Ink(b), 4); if (n > 0) Crack(b, .012f * n, Ink(b), Pos + Vector3.up, false); }
        }
        protected override void Rushed(Battle b, Vector3 was, Vector3 way) { Walk += Flat(Pos - was).magnitude; int n = Plough(b, Pos, way, 2.4f, Ink(b), 3); if (n > 0) Tired += .02f * n; if (T == Move.W + Move.A) { Tired += .26f; Say(b, "pants", Pigment.B, Pos); } }
        protected override bool Ready(Battle b) => Phase == 0 ? ToHero(b).magnitude < 17 : Phase == 1 || Age % 600 < 60;      // whoever walks in his sleep seldom stops to strike
        protected override void Turned(Battle b) { Stir = Tired = 0; drums = 300; rocks = 0; Noise = Flat(b.Hero.Pos); }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 1.8f, Pos.z, Bare > 0 ? 3.4f : 2.7f)); }
    }
}
