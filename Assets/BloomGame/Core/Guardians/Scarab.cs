using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Has rolled the Blight into a ball, and rolls it over everything. The ball takes soldiers along and grows heavier with each. What it cannot do is stop it.
    /// First a stroke is enough to send the ball back over the scarab. Then the ball burns and lets itself be touched only by the colour across the wheel. At last there are two balls and it rides on one: they have to meet.
    /// </summary>
    public sealed class Scarab : Warden
    {
        public const float Small = 1.5f; static readonly Pigment[] burns = { Pigment.O, Pigment.G, Pigment.P }; float legs;
        public Scarab(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 21; int Balls => Phase == 2 ? 2 : 1; public float Legs => legs;
        public override int Spots(Spot[] into) { var t = First; if (Phase != 1) { into[0] = new Spot { Name = "ball", Colour = Pigment.K, Fill = t == null ? 0 : Mathf.Clamp01(t.Fill / 10) }; return 1; } into[0] = new Spot { Name = "burning", Colour = t?.Tone ?? Pigment.K, Fill = 1 }; into[1] = new Spot { Name = "cools", Colour = t?.Tone.Opposite() ?? Pigment.K, Fill = 1, Wanted = true }; return 2; }
        Thing First { get { foreach (var t in Things) if (t.Is == Kind.Boulder && !t.Gone) return t; return null; } }

        public override Aid Help(Battle b)
        {
            var t = Phase == 2 ? Nearest(Kind.Boulder, b.Hero.Pos) : First; if (t == null) return default; var goal = Pos; if (Phase == 2) foreach (var o in Things) if (o.Is == Kind.Boulder && o != t) goal = o.At; var way = Flat(goal - t.At).normalized; return new Aid { Any = !t.On, Hold = t.On, At = Flat(t.At) - way * (t.Size + 1.3f), Face = way, Near = 1.4f, Press = Phase == 1 ? t.Tone.Opposite() : Pigment.None };
        }

        protected override void Play(Battle b)
        {
            if (Many(Kind.Boulder) < Balls) for (int k = Many(Kind.Boulder); k < Balls; k++) { var t = Put(Kind.Boulder, Flat(Pos) + Hero.Dir(Yaw + k * 90) * (3 + 4 * k), Small, Phase == 1 ? burns[rng.Range(0, 3)] : Pigment.K); t.At.y = Small; t.Step = k; }
            for (int k = 0; k < Things.Count; k++) if (Things[k] is { Is: Kind.Boulder } t) { Roll(b, t); if (!Sealed) return; }
        }

        void Roll(Battle b, Thing t)
        {
            var h = b.Hero; var d = Flat(h.Shadow - t.At); bool pushed = Phase == 2 || Flat(Pos - t.At).magnitude < t.Size + 2.4f && Reeling == 0; if (t.On) { t.Way *= .988f; if (t.T > 110) t.On = false; } else if (pushed) t.Way = Vector3.RotateTowards(t.Way.sqrMagnitude < .1f ? d.normalized : t.Way, d, .022f, 0).normalized * Mathf.MoveTowards(t.Way.magnitude, 4.1f + .5f * Level, .06f); else t.Way *= .97f;
            t.At += t.Way / 60; t.At.y = t.Size; t.Yaw += t.Way.magnitude / 60 / t.Size * Mathf.Rad2Deg; var o = Flat(t.At - Home); if (o.magnitude > 20) { t.At = Home + o.normalized * 20 + Vector3.up * t.Size; t.Way = Vector3.Reflect(t.Way, -o.normalized) * .7f; }
            if (t.Way.magnitude > 1.5f) for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (!Battle.Hittable(a) || a.State == AgentState.Air || b.Def(a).Cost > 1 || Flat(a.Pos - t.At).magnitude > t.Size + .3f) continue; var at = a.Pos; Battle.Vanish(ref a); t.Fill++; t.Size = Mathf.Min(2.7f, t.Size + .07f); Say(b, "rolledup", Pigment.K, at, (int)t.Fill); }
            if (stroke && Reached(b, t.At, t.Size)) { if (Phase != 1 || Fits(b, t.Tone.Opposite())) { var goal = Pos; if (Phase == 2) foreach (var x in Things) if (x.Is == Kind.Boulder && x != t) goal = x.At; t.Way = Sent(b, t.At, goal, 24) * 15; t.On = true; t.T = 0; Stuck = Mathf.Min(Stuck, 240); Say(b, "pushed", Ink(b), t.At); } else if (!t.Tone.Opposite().Holds(b.Hero.Base)) { Say(b, "flares", t.Tone, t.At); Lay(b, Zone.Disc, t.At, 0, 4.2f, 0, 50, 24, 10); } }
            if (!t.On && t.Way.magnitude > 2 && Flat(h.Shadow - t.At).magnitude < t.Size + .2f && h.Pos.y < t.Size * 2 && t.Step < 9) { int was = h.Evaded; if (h.TakeHit(66 * (1 + .25f * Level) * Def.might, t.At, b, Pos, Blow.Heavy) || h.Evaded != was) t.Way *= .3f; }
            if (!t.On || t.T < 4) return; if (Phase == 2) { foreach (var x in Things) if (x.Is == Kind.Boulder && x != t && !x.Gone && Flat(x.At - t.At).magnitude < x.Size + t.Size) { float men = t.Fill + x.Fill; Say(b, "crash", Ink(b), (t.At + x.At) * .5f, (int)men); x.Gone = t.Gone = true; Halt(b, 110); Crack(b, .30f + .012f * Mathf.Min(10, men), Ink(b), Pos + Vector3.up); return; } return; }
            if (Flat(Pos - t.At).magnitude > t.Size + 1.6f) return; float n = t.Fill; t.Gone = true; Say(b, "ownball", Ink(b), t.At, (int)n); Halt(b, 120); Crack(b, .27f + .014f * Mathf.Min(10, n), Ink(b), Pos + Vector3.up);
        }

        protected override void Stalk(Battle b)
        {
            var t = First; if (t == null) { Prowl(b); return; } if (Phase == 2) { Pos = Vector3.MoveTowards(Flat(Pos), Flat(t.At), .4f); Hop = Mathf.MoveTowards(Hop, t.Size * 2, .3f); Face(b, 4); legs += t.Way.magnitude / 60; return; }
            Hop = Mathf.MoveTowards(Hop, 0, .2f); var d = Flat(b.Hero.Pos - t.At).normalized; var goal = Flat(t.At) - d * (t.Size + 1.5f); var way = Flat(goal - Pos); var o = Flat(Pos - t.At); if (o.magnitude < t.Size + 1.3f && Vector3.Dot(o, d) > 0) way += new Vector3(-o.z, 0, o.x).normalized * 3; Pos += Vector3.ClampMagnitude(way, 1) * ((t.On ? 3.2f : 5.6f) / 60); legs += Vector3.ClampMagnitude(way, 1).magnitude * .09f; Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(Flat(t.At - Pos)), 5);
        }
        protected override void Act(Battle b, string move) { base.Act(b, move); if (Move is { guise: false } && !leaps && !rushes) Stalk(b); }
        protected override bool Ready(Battle b) => First is not { On: true };
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 1.1f, Pos.z, Bare > 0 ? 2 : 1.4f)); }
    }
}
