using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Two of stone who share one Blight and throw it to each other, as a ball of black light, through whoever stands between them. In its own colour it can be sent back.
    /// It comes slowly, and a little faster each time it goes back and forth, until the one who throws cannot catch it any more. Then there are two balls, and each turns whom it hits to stone that can be cracked. At last they have swallowed the ball: when a mouth opens it glows in there, and a stroke of its colour or a soldier thrown into it makes the lion choke.
    /// </summary>
    public sealed class Lions : Warden
    {
        public const int Enough = 3; const float Far = 13.5f; public Pigment Meal = Pigment.R; public readonly Vector3[] Den = new Vector3[2]; public readonly float[] Look = new float[2]; public readonly int[] Stone = new int[2]; public int Rally, Mouth, Gape; int holder, hold = 60; float axis = 90;      // Gape: ticks the mouth of lion number Mouth stays open
        public Lions(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Den[0] = home + Vector3.left * 12; Den[1] = home + Vector3.right * 12; }
        protected override float Leash => 24; protected override Vector3 Muzzle => Flat(Den[Phase == 2 ? Mouth : verse % 2]);
        public override int Spots(Spot[] into)
        {
            if (Phase == 0) { Thing ball = null; foreach (var t in Things) if (t.Is == Kind.Ball) ball = t; into[0] = new Spot { Name = "rally", Colour = ball?.Tone ?? Pigment.K, Fill = Rally / (float)Enough, Wanted = ball is { On: false } }; return 1; }
            for (int k = 0; k < 2; k++) into[k] = Phase == 1 ? new Spot { Name = "stone", Colour = Stone[k] > 0 ? Pigment.W : Pigment.K, Fill = Stone[k] > 0 ? Stone[k] / 420f : 1, Wanted = Stone[k] > 0 } : new Spot { Name = "mouth", Colour = Gape > 0 && Mouth == k ? Meal : Pigment.K, Fill = 1, Wanted = Gape > 0 && Mouth == k }; return 2;
        }

        public override Aid Help(Battle b)
        {
            if (Phase == 2) return new Aid { Any = true, At = Flat(Den[Mouth]), Near = 2.6f, Hold = Gape == 0, Press = Gape > 0 ? Meal : Pigment.None }; if (Phase == 1) for (int k = 0; k < 2; k++) if (Stone[k] > 40) return new Aid { Any = true, At = Flat(Den[k]), Near = 2.6f };
            Thing next = null; float near = 1e9f; foreach (var t in Things) if (t.Is == Kind.Ball && !t.On && !t.Hot && Flat(t.At - b.Hero.Pos).magnitude is var m && m < near) { near = m; next = t; } return next != null ? new Aid { Any = true, Hold = near > 6, Now = near < 5, At = near > 9 ? Flat(Pos) : Flat(next.At), Near = 6, Press = next.Tone } : new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 3 };
        }

        Pigment Other(Pigment p) { Pigment q; do q = Primary(ref rng); while (q == p); return q; }
        void Throw(Battle b, int by, Thing t, Pigment tone) { t ??= Put(Kind.Ball, Den[by] + Vector3.up * 1.6f, .95f); t.At = Den[by] + Vector3.up * 1.6f; t.Tone = tone; t.On = t.Hot = false; t.Step = 1 - by; t.T = 0; t.Way = Flat(b.Hero.Pos - t.At).normalized; Say(b, "thrown", tone, t.At); }

        void Pass(Battle b, Thing t)
        {
            var h = b.Hero; float speed = t.On ? 17 + 4 * Rally : 6 + 3 * Rally + Level; if (!t.Hot && !t.On) { var d = Flat(h.Shadow - t.At); if (Vector3.Dot(d, t.Way) < 0) t.Hot = true; else t.Way = Hero.Dir(Mathf.MoveTowardsAngle(Hero.YawOf(t.Way), Hero.YawOf(d), 2)); } else t.Way = Flat(Den[t.Step] - t.At).normalized;
            t.At += t.Way * (speed / 60); t.At.y = Mathf.Lerp(t.At.y, 1.3f, .1f); if (t.On && t.Fill < 8) t.Fill += Plough(b, t.At, t.Way, 1.8f, t.Tone, 3);
            if (!t.On && Struck(b, t, .4f)) { if (Fits(b, t.Tone)) { t.On = true; t.Step = 1 - t.Step; t.T = 0; t.Fill = 0; Rally++; Stuck = Mathf.Min(Stuck, 200); Say(b, "struck", Ink(b), t.At); return; } t.At -= t.Way * 2; if (!Ink(b).Within(t.Tone)) Offend(b, t.At); Crack(b, .006f, Ink(b), t.At, false); if (!Sealed) return; }
            if (!t.On && Flat(h.Shadow - t.At).magnitude < 1.2f && h.Pos.y < 2.1f) { int was = h.Evaded; if (h.TakeHit(60 * (1 + .25f * Level) * Def.might, t.At, b, Pos)) { t.Hot = true; Rally = Mathf.Max(0, Rally - 1); Supply(.03f); } else if (h.Evaded != was) t.Hot = true; }
            if (Flat(Den[t.Step] - t.At).magnitude > 1.7f) return; int who = t.Step; if (!t.On) { t.Gone = true; holder = who; hold = 46; if (Phase == 0) Rally = Mathf.Max(0, Rally - 1); return; }
            if (Phase == 1) { t.Gone = true; hold = 60; holder = 1 - who; Stone[who] = 420; Say(b, "stone", t.Tone, Den[who], who); Crack(b, .05f + .01f * t.Fill, t.Tone, Den[who] + Vector3.up); return; }
            if (Rally < Enough) { Say(b, "caught3", t.Tone, Den[who], who); Throw(b, who, t, Other(t.Tone)); return; } t.Gone = true; Rally = 0; hold = 110; holder = who; Say(b, "missed", t.Tone, Den[who], who); Halt(b, 80); Crack(b, .34f + .015f * t.Fill, t.Tone, Den[who] + Vector3.up);
        }

        protected override void Play(Battle b)
        {
            axis += .07f; for (int k = 0; k < 2; k++) { if (Stone[k] > 0) { Stone[k]--; continue; } var goal = Flat(b.Hero.Pos) + Hero.Dir(axis + k * 180) * Far; Den[k] = Vector3.MoveTowards(Den[k], goal, 4.2f / 60); Look[k] = Mathf.MoveTowardsAngle(Look[k], Hero.YawOf(Flat(b.Hero.Pos - Den[k])), 3); } Pos = Flat(Den[0] + Den[1]) * .5f;
            if (Phase < 2) { int balls = 0; for (int k = 0; k < Things.Count; k++) if (Things[k] is { Is: Kind.Ball, Gone: false } t) { balls++; Pass(b, t); if (!Sealed) return; } if (balls <= Phase && --hold <= 0 && Stone[holder] == 0) { hold = 90; Pigment used = Pigment.None; foreach (var t in Things) if (t.Is == Kind.Ball) used = t.Tone; Throw(b, holder, null, Other(used)); holder = 1 - holder; } return; }
            if (Gape > 0) { Gape--; var jaw = Den[Mouth] + Hero.Dir(Look[Mouth]) * .8f + Vector3.up * 1.5f; Suck(b, jaw, 9); if (Gape == 0) { hold = 70 - 10 * Level; Lay(b, Zone.Fan, Den[Mouth], Look[Mouth], 10, 90, 70, 26, 12); } } else if (--hold <= 0) { Mouth = Flat(b.Hero.Pos - Den[0]).sqrMagnitude < Flat(b.Hero.Pos - Den[1]).sqrMagnitude ? 0 : 1; Gape = 270; Meal = Other(Meal); Say(b, "gape", Meal, Den[Mouth], Mouth); }      // the one next to her, so that she can answer
        }
        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (Phase == 2 && Gape > 0 && part == Mouth && pressed != Pigment.None) { if (!Fits(b, Meal)) return tint.Within(Meal) ? .0008f : 0; if (Once(b)) Choke(b, tint, .24f); return .0008f; } if (Phase != 1 || part is < 0 or > 1 || Stone[part] == 0 || pressed == Pigment.None) return 0; if (!Once(b)) return .0008f; Stone[part] = Mathf.Max(1, Stone[part] - 40); Say(b, "chip", tint, Den[part], part); Crack(b, .055f + .025f * tint.Tier(), tint, Den[part] + Vector3.up); return .0008f;
        }
        void Choke(Battle b, Pigment tint, float by) { int k = Mouth; Gape = 0; hold = 80 - 10 * Level; Say(b, "swallowed", tint, Den[k] + Vector3.up); Crack(b, by, tint, Den[k] + Vector3.up * 1.5f); }
        public override void Pelt(Battle b, ref Agent a)
        {
            int k = Flat(a.Pos - Den[0]).sqrMagnitude < Flat(a.Pos - Den[1]).sqrMagnitude ? 0 : 1; if (Phase != 2 || Gape == 0 || k != Mouth) { Crack(b, .008f, a.Tint, a.Pos, false); return; } var tint = a.Tint == Pigment.None ? Ink(b) : a.Tint; var at = a.Pos; Battle.Vanish(ref a); Gape = Mathf.Max(Gape, 40); Say(b, "swallowed", tint, at); Crack(b, .10f, tint, Den[k] + Vector3.up * 1.5f);
        }
        protected override void Opened(Battle b) { base.Opened(b); Stone[0] = Stone[1] = Gape = Rally = 0; }
        protected override void Turned(Battle b) { hold = 60; axis = Hero.YawOf(Den[0] - Den[1]); }
        protected override void Stalk(Battle b) { }
        protected override void Rest(Battle b) { if (Bare == 0) return; for (int k = 0; k < 2; k++) Den[k] = Vector3.MoveTowards(Den[k], Pos + (Den[k] - Pos).normalized * 2.2f, .28f); }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); for (int k = 0; k < 2; k++) Body.Add(new Vector4(Den[k].x, 1.4f, Den[k].z, Bare > 0 ? 2 : 1.6f)); }
    }
}
