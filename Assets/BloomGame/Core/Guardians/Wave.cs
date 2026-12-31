using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The sea itself. The Blight is the wall behind the waves, and nothing but its own waves can break it: struck in its colour, or ridden through in it, a wave turns round and rolls back.
    /// First every wave has a colour, and each comes a little faster. Then black ones come in between, and those can only be leapt over. At last its own soldiers ride on the crests, and go back with the wave.
    /// </summary>
    public sealed class Wave : Warden
    {
        public const int Riders = 5; const byte First = Battle.Guards + 1; const int Bands = 3;
        public Pigment Crest = Pigment.B, Band = Pigment.K; public float High = 1; int thrown; readonly Hazard[] carried = new Hazard[Bands];      // Band: the colour of the wave that comes next, black when it has none
        public Wave(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Near => 13; protected override float Pace => 3; protected override float Leash => 14;
        public override int Spots(Spot[] into) { into[0] = new Spot { Name = "band", Colour = Band, Fill = Band == Pigment.K ? 0 : 1, Wanted = Band != Pigment.K }; return 1; }
        /// <summary>How far a wave still is from her. Behind her: negative.</summary>
        static float Gap(Hazard h, Vector3 her) => Vector3.Dot(Flat(her - h.Pos), Hero.Dir(h.Yaw)) - h.Size * h.Strike;
        Hazard Coming(Battle b) { Hazard best = null; foreach (var h in b.Hazards) if (h.Shape == Zone.Wave && !h.Done && Gap(h, b.Hero.Pos) > -Hazard.Crest && (best == null || h.Lands(b.Hero.Pos) - h.T < best.Lands(b.Hero.Pos) - best.T)) best = h; return best; }

        public override Aid Help(Battle b)
        {
            var h = Coming(b); if (h == null || h.Tint == Pigment.None) return new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 11 };
            return new Aid { Any = true, Hold = !h.Live || Gap(h, b.Hero.Pos) > 6.2f, Now = h.Live && Gap(h, b.Hero.Pos) is > 1 and < 6.2f, At = Flat(b.Hero.Pos) - Hero.Dir(h.Yaw) * 2, Near = 3, Press = h.Tint };
        }

        void Send(Battle b, int k, int wait, Pigment tone, bool crewed)
        {
            float yaw = Hero.YawOf(ToHero(b)), fast = Mathf.Min(1.5f, 1 + .07f * thrown + .12f * Level); var h = Lay(b, Zone.Wave, Flat(Pos) + Hero.Dir(yaw) * 1.5f, yaw, 44, 19, Move.damage, Move.W + wait, Mathf.RoundToInt(230 / fast)); h.Tint = tone; if (k == 0) main = h;
            carried[k] = null; if (!crewed) return; carried[k] = h; b.Muster("Ashigaru", Flat(Pos) + Hero.Dir(yaw) * 2, yaw, Riders, (byte)(First + k), true, Riders);
        }
        protected override void Open(Battle b, string move)
        {
            base.Open(b, move); if (move != "band") return; bool mixes = Level > 0 && Phase > 0 && b.Hero.Tier > 1; int turn = rng.Range(0, 3);
            for (int k = 0; k < (Phase == 0 ? 2 : Bands); k++) { bool blank = Phase > 0 && k == 1; Send(b, k, k * (Phase == 0 ? 130 : 95), blank ? Pigment.None : mixes ? Mixtures[(turn + k) % 3] : Pigments.Primaries[(turn + k) % 3], Phase == 2 && !blank); }
        }

        /// <summary>It turns round, and whoever rode on it goes with it.</summary>
        void Back(Battle b, Hazard h)
        {
            h.Done = true; thrown++; var way = -Hero.Dir(h.Yaw); var at = Flat(b.Hero.Pos) + Hero.Dir(h.Yaw) * -Mathf.Max(1, Gap(h, b.Hero.Pos)); var s = Put(Kind.Surge, at, 9, h.Tint, Hero.YawOf(way)); s.Way = way; Say(b, "rode", h.Tint, at + Vector3.up); b.Hero.Refund();
            for (int k = 0; k < Bands; k++) if (carried[k] == h) { carried[k] = null; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == First + k && Battle.Hittable(a)) b.Fell(ref a, h.Tint, (way + Vector3.up * .4f).normalized); } }
            b.Hazards.Remove(h);
        }
        public override void Felled(Battle b, in Agent a) { if (a.Group is < First or >= First + Bands) return; Say(b, "rider", a.Tint, a.Pos); Crack(b, .035f, a.Tint, a.Pos); }

        protected override void Play(Battle b)
        {
            var hero = b.Hero; var next = Coming(b); Band = next == null || next.Tint == Pigment.None ? Pigment.K : next.Tint; if (Band != Pigment.K) Crest = Band; High = Mathf.Lerp(High, Move?.id == "band" && T < Move.W ? 1.5f : 1, .05f);
            for (int k = b.Hazards.Count - 1; k >= 0; k--)
            {
                var h = b.Hazards[k]; if (h.Shape != Zone.Wave || h.Tint == Pigment.None || h.Done || !h.Live || Gap(h, hero.Pos) is var gap && (gap < -Hazard.Crest || gap > hero.Reach + 3)) continue; if (hero.Mode == HeroMode.Surf && Gap(h, hero.Pos) < 1.6f && h.Tint.Suits(hero.Shown, hero.Shown)) { Back(b, h); if (!Sealed) return; k = Mathf.Min(k, b.Hazards.Count); continue; }
                if (!hero.Active || Vector3.Dot(hero.Forward, Hero.Dir(h.Yaw)) > .3f) continue; if (Fits(b, h.Tint)) { Back(b, h); if (!Sealed) return; k = Mathf.Min(k, b.Hazards.Count); } else if (stroke && !Ink(b).Within(h.Tint)) Offend(b, hero.Pos - Hero.Dir(h.Yaw) * 2);
            }
            foreach (var h in b.Hazards)      // it takes its own men along, so that nobody has to fight them and wait for the water at once
            {
                if (h.Shape != Zone.Wave || !h.Live || h.Done) continue; var way = Hero.Dir(h.Yaw); for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group is >= First and < First + Bands || !Battle.Hittable(a) || a.State == AgentState.Air || b.Def(a).Cost > 1 || Mathf.Abs(Gap(h, a.Pos)) > Hazard.Crest) continue; b.Carry(ref a, way); }
            }
            for (int k = 0; k < Bands; k++)
            {
                if (carried[k] is not { } h) continue; bool over = !b.Hazards.Contains(h) || Gap(h, hero.Pos) < -7; int n = 0; var f = Hero.Dir(h.Yaw); var side = Hero.Dir(h.Yaw + 90);
                for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First + k || !Battle.Hittable(a)) continue; var at = h.Pos + f * (h.Size * h.Strike - .3f) + side * ((n++ - (Riders - 1) * .5f) * 2.1f); if (over) { a.Pos.y = 0; a.Group = 0; a.Black = false; a.LureT = 0; continue; } a.Pos = new Vector3(at.x, h.Live ? 1.5f : 0, at.z); a.Yaw = h.Yaw; Battle.Send(ref a, at, 1); }
                if (over) carried[k] = null;
            }
            foreach (var s in Things)
            {
                if (s.Is != Kind.Surge || s.Gone) continue; s.At += s.Way * (24f / 60); Plough(b, s.At, s.Way, 5, s.Tone, 6); if (Vector3.Dot(Flat(Pos - s.At), s.Way) > .8f && s.T < 150) continue; s.Gone = true; Say(b, "rolled", s.Tone, Pos + Vector3.up * 2); Crack(b, Phase == 2 ? .16f : .26f, s.Tone, Pos + Vector3.up * 2.4f); if (!Sealed) return;
            }
        }
        protected override void Turned(Battle b) { thrown = 0; System.Array.Clear(carried, 0, Bands); }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); var s = Hero.Dir(Yaw + 90); for (int k = -2; k < 3; k++) { var p = Pos + s * (k * 2.5f) - Hero.Dir(Yaw) * (Mathf.Abs(k) * .5f); Body.Add(new Vector4(p.x, 1.5f, p.z, Bare > 0 ? 2.1f : 1.7f)); } }
    }
}
