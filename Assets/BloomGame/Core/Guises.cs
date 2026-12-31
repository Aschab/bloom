using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Shapes. Now and then a guardian dissolves into paint and comes back as something else. Nothing can touch it then, and it does nothing but attack: the way out is to learn its rhythm.
    /// Coming through an attack with skill wears the shape out (Strain). Worn out, it falls out of that shape and a third of its shell with it; otherwise the shape ends by itself.
    /// A shape is a move like any other: the wind-up is the dissolving, the strike is all the shape does, the recovery is the time in which the guardian lies open.
    /// </summary>
    public abstract partial class Boss
    {
        public float Melt, Strain; protected int verse;      // Melt: 0 its own body, 1 all paint
        /// <summary>It is paint, and nothing can touch it.</summary>
        public bool Away => Move is { guise: true } && T >= Prelude + (Move.W - Prelude) / 2 && T < Move.W + Move.A;
        /// <summary>The shape it has, or empty.</summary>
        public string Guise => Move is { guise: true } && T >= Prelude && T < Move.W + Move.A ? Move.id : "";
        /// <summary>What it does in its own body before it dissolves, in ticks of the wind-up.</summary>
        protected virtual int Prelude => 0;
        protected int Level => Def.Level;

        void Flow(Battle b)
        {
            if (Move is { guise: true } && T == Prelude) b.Emit(EventKind.Shift, Tint, Pos, foe: Move.id); Melt = Mathf.MoveTowards(Melt, Guise != "" ? 1 : 0, 1 / 34f); if (Move is { guise: true } && T == Move.W + Move.A) { Land(b, false); b.Emit(EventKind.Shift, Tint, Pos); }
            if (Away) foreach (var e in b.Events) if (e.Kind == EventKind.Counter) { Slip(b, null); break; }
        }

        /// <summary>The player came through an attack at the last moment, or on a wave, or threw black ink at it.</summary>
        public void Slip(Battle b, Hazard h)
        {
            if (!Away) { if (h != null && Sealed) Dodged(b, h); return; } Strain += 1f / Move.holds; Smudge(h); Tell(b, "strain", b.Hero.Shown, Mathf.RoundToInt(Strain * Move.holds)); if (Strain < .999f) return;
            b.Hazards.Clear(); Land(b, true); b.Emit(EventKind.Shift, b.Hero.Shown, Pos); if (!Shelled) { Wear(b, Def.poise * 2, b.Hero.Shown); return; } Halt(b, 110); Crack(b, .34f, b.Hero.Shown, Pos + Vector3.up);
        }

        /// <summary>It takes its own body again. Worn: because the player wore the shape out.</summary>
        protected virtual void Land(Battle b, bool worn) { }
        protected virtual void Smudge(Hazard h) { }

        /// <summary>One of the attacks of a shape. Wait: ticks from now until it lands.</summary>
        protected Hazard Cast(Battle b, Zone z, Vector3 at, float yaw, float size, float width, int wait, int active, bool low = false)
        {
            var h = Warn(b, z, at, yaw, size, width, Move.damage, low, active: active); h.Windup = wait; return h;
        }
    }

    /// <summary>Edict: he becomes a single stroke of the brush and writes a character over the whole field. Each stroke cuts where it is written, and when the last one is done all of them burn at once. The white of the paper is safe. A stroke that was dodged at the last moment is smudged and does not burn.</summary>
    public sealed partial class General
    {
        const float Sheet = 21, Pen = 1.5f; Vector3 sheet; float[] sign = Array.Empty<float>(); readonly bool[] smudged = new bool[8]; int began; public Vector3 Tip;      // Tip: where the brush is now
        int Between => Level > 1 ? 27 : Level > 0 ? 31 : 36;
        Vector3 At(int stroke, bool end) { int k = stroke * 4 + (end ? 2 : 0); return sheet + new Vector3((sign[k] - .5f) * Sheet, 0, (.5f - sign[k + 1]) * Sheet); }

        void Write(Battle b)
        {
            var all = Def.signs[verse++ % Def.signs.Length].Split(' '); sign = Array.ConvertAll(all, x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); Array.Clear(smudged, 0, smudged.Length); sheet = b.Hero.Shadow; sheet.y = 0; began = T;
            for (int k = 0; k < sign.Length / 4; k++) Line(b, k, 46 + k * Between, Pen);
        }

        Hazard Line(Battle b, int k, int wait, float wide) { var from = At(k, false); var way = At(k, true) - from; return Cast(b, Zone.Lane, from, Hero.YawOf(way), way.magnitude, wide, wait, 14); }

        void Edict(Battle b)
        {
            if (T < Move.W) { Tip = Vector3.Lerp(Pos, Pos + Vector3.up * 5, T / (float)Move.W); return; } if (T >= Move.W + Move.A) return; if (T == Move.W) Write(b);
            int n = sign.Length / 4, t = T - began - 46, k = Mathf.Clamp(t / Between, 0, n - 1), done = (n - 1) * Between + 16; float u = Mathf.Clamp01((t - k * Between) / 12f);
            var goal = t < 0 ? At(0, false) + Vector3.up * (.4f - t * .12f) : t - k * Between > 14 && k + 1 < n ? At(k + 1, false) + Vector3.up * 2 : Vector3.Lerp(At(k, false), At(k, true), u) + Vector3.up * .5f; if (t > done) goal = sheet + Vector3.up * 7; Tip = t < 0 || t - k * Between > 14 ? Vector3.Lerp(Tip, goal, .16f) : goal;
            Pos = new Vector3(Tip.x, 0, Tip.z); if (t == done) { for (int s = 0; s < n; s++) if (!smudged[s]) Line(b, s, 52, Pen + .5f); Tell(b, "burn", Pigment.R); } if (t == done + 84 && T < Move.W + Move.A - 150) Write(b);
        }

        protected override void Smudge(Hazard h) { if (h == null || sign.Length == 0) return; for (int k = 0; k < sign.Length / 4; k++) if ((At(k, false) - h.Pos).sqrMagnitude < .01f && Mathf.Abs(Mathf.DeltaAngle(Hero.YawOf(At(k, true) - At(k, false)), h.Yaw)) < 1) smudged[k] = true; }

        protected override void Land(Battle b, bool worn)
        {
            var d = ToHero(b); if (d.magnitude < 3) Pos = b.Hero.Shadow + (d.sqrMagnitude > .1f ? -d.normalized : Vector3.forward) * 4; Pos.y = 0; Yaw = Hero.YawOf(ToHero(b));
        }
    }

    /// <summary>Flood: it sinks into its own basin and becomes the river. Waves cross the whole field. She can ride through them, dodge at the last moment, or leap high. From the second wash on they have a colour and only carry ink that fits.</summary>
    public sealed partial class Serpent
    {
        void Flood(Battle b)
        {
            Low = Mathf.MoveTowards(Low, 1, .06f); if (T >= Move.W + Move.A) return; var me = b.Hero.Shadow; me.y = 0; var d = ToHero(b); if (T < Move.W) { Yaw += 4; Pos += Hero.Dir(Yaw) * .1f; return; }
            Swim(d.magnitude > 9 ? 11 : 5, Hero.YawOf(d), 3); int t = T - Move.W, every = Level > 1 ? 84 : Level > 0 ? 96 : 112; if (t % every != 0 || t > Move.A - 190) return;
            float way = Mathf.Round(rng.Range(0f, 8f)) * 45; Roll(b, me, way, 0); if (Level > 0 && verse++ % 2 == 1) Roll(b, me, way + 90, 46);
        }

        void Roll(Battle b, Vector3 me, float way, int late) { var h = Cast(b, Zone.Wave, me - Hero.Dir(way) * 21, way, 42, 19, 58 + late, 118); if (Level > 0) h.Tint = tones[rng.Range(0, 3)]; }

        /// <summary>In the third wash the colour at its head changes at the last moment.</summary>
        void Waver(Battle b) { if (Level < 2 || T != Move.W - 40 || Calls.Count == 0) return; int k = Array.IndexOf(tones, Calls[0]); Calls[0] = tones[(k + rng.Range(1, 3)) % 3]; Tell(b, "", Calls[0]); }
    }

    /// <summary>Moon: it leaps at the moon, swallows it, and rises over the field as what it has eaten. Light falls in spots and in lanes, the tide runs out from under it, and from the second wash on the night leaves only one bright place to stand in. When it is worn out it falls from the sky, and wherever it falls is no place to be.</summary>
    public sealed partial class Wolf
    {
        void Moon(Battle b)
        {
            if (T < Rises) { Swallow(b); return; } Ease(T < Move.W ? -1 : 1, 1); if (T < Move.W) { Pos = Vector3.MoveTowards(Pos, new Vector3(Home.x, 0, Home.z), .12f); return; } int t = T - Move.W, left = Move.A - t; if (left <= 0) return; var me = b.Hero.Shadow; me.y = 0;
            if (left == 74) { to = me; Cast(b, Zone.Disc, to, 0, 6.5f, 0, 74, 12); } if (left < 74) { Pos = Vector3.Lerp(Pos, to, .08f); return; } var o = Hero.Dir(Age * .35f) * 5; Pos = Vector3.Lerp(Pos, new Vector3(Home.x + o.x, 0, Home.z + o.z), .03f);
            int every = Level > 1 ? 88 : Level > 0 ? 100 : 114; if (t % every != 0 || left < 74 + every) return;
            switch (verse++ % (Level > 0 ? 4 : 3))
            {
                case 0: for (int k = 0; k < 7 + Level; k++) Cast(b, Zone.Disc, k == 0 ? me : me + Hero.Dir(k * 137.5f + Age) * (2.6f + k * 1.25f), 0, 2.9f, 0, 54 + k * 7, 9); break;
                case 1: float open = Hero.YawOf(me - Pos) + rng.Range(50f, 120f) * (rng.Range(0, 2) == 0 ? 1 : -1); for (int k = 0; k < 2; k++) { var h = Cast(b, Zone.Ring, Pos, 0, 2, 1, 56 + k * 44, 100, true); h.EndSize = 25; h.Gap = 58; h.GapYaw = open + k * 150; } break;
                case 2: float yaw = rng.Range(0f, 360f); var f = Hero.Dir(yaw); var s = Hero.Dir(yaw + 90); for (int k = -3; k < 4; k++) Cast(b, Zone.Lane, me + s * (k * 4.3f) - f * 20, yaw, 40, 1.9f, k % 2 == 0 ? 56 : 98, 16); break;
                default: var spot = me + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(5f, 8f); Cast(b, Zone.Ring, spot, 0, 18.4f, 15.4f, 96, 12); break;      // all but one small round place
            }
        }

        public const int Rises = 150, Gulp = 100; const int Jumps = 72; public Vector3 Sky;      // Sky: where the moon hangs that it goes for
        protected override int Prelude => Move?.id == "moon" ? Rises : 0;
        void Swallow(Battle b)
        {
            Face(b, 2.5f); if (T == 1) { from = Flat(Pos); Sky = from - ToHero(b).normalized * 2.5f; } if (T < 44) { Ease(-1, .1f); return; } if (T < Jumps) { Ease(-1, 1); return; }
            if (T <= Gulp) { float u = (T - Jumps) / (float)(Gulp - Jumps); Pos = Vector3.Lerp(from, Sky, u); Leap = 5.6f * Mathf.Sin(u * Mathf.PI * .5f); Ease(-.7f, 0); if (T == Gulp) Tell(b, "gulp", Pigment.Y); return; } float d = (T - Gulp) / 24f; Leap = Mathf.Max(0, 5.6f * (1 - d * d)); Ease(d < 1 ? .1f : -.6f, d < 1 ? .2f : 1);
        }

        protected override void Land(Battle b, bool worn)
        {
            if (worn) { Pos = b.Hero.Shadow - Hero.Dir(b.Hero.Yaw) * 9; Pos.y = 0; } Yaw = Hero.YawOf(ToHero(b)); if (Level > 1 && !worn) for (int k = 0; k < 2; k++) b.Summon("ShadowWolf", Pos + Hero.Dir(Yaw + (k == 0 ? 80 : -80)) * 7, 3, 16);
        }
    }
}
