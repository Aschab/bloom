using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Buries itself beneath the Blight. Four legs stuck in mud carry it, and files of soldiers bring more. Strokes scrape the mud off slowly; the lanterns of its own army blow it off.
    /// First a lantern thrown at a leg is enough. Then it sinks into the ground and comes up under whoever it follows, and coming up into a crowd or among lanterns it blows its own mud off. At last the mud has dried hard and must be wetted with a colour that holds blue before a lantern can break it.
    /// </summary>
    public sealed class Mountain : Boss
    {
        public const int Legs = 4; const byte First = Battle.Guards + 61; public readonly float[] Mud = { 1, 1, 1, 1 }; public readonly int[] Wet = new int[Legs]; public float Walk, Sunk, Lean; int foot, supply = 150, lamps = 60; Vector3 rise;      // Sunk: 1 under the ground
        public Mountain(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 22;
        public override int Spots(Spot[] into) { for (int k = 0; k < Legs; k++) into[k] = new Spot { Name = "leg", Colour = Phase == 2 && Wet[k] > 0 ? Pigment.B : Pigment.K, Fill = Mud[k], Gone = Mud[k] <= 0 }; return Legs; }
        public Vector3 Foot(int k) => Flat(Pos) + Hero.Dir(Yaw) * (k < 2 ? 3.4f : -3.2f) + Hero.Dir(Yaw + 90) * (k % 2 == 0 ? 3 : -3);

        public override Aid Help(Battle b)
        {
            int best = -1; float near = 1e9f; for (int k = 0; k < Legs; k++) if (Mud[k] > 0 && (Foot(k) - Flat(b.Hero.Pos)).magnitude is var m && m < near) { near = m; best = k; } if (best < 0 || Sunk > .3f) return default; return new Aid { Any = true, At = Foot(best), Near = 2.6f, Press = Phase == 2 && Wet[best] == 0 ? Pigment.B : Pigment.None };
        }

        // ------------------------------------------------------------ the mud
        void Scrape(Battle b, int k, float by, Pigment tint, bool right)
        {
            if (Mud[k] <= 0) return; Mud[k] = Mathf.Max(0, Mud[k] - by); if (Mud[k] > .01f) { Crack(b, by * .12f, tint, Foot(k) + Vector3.up * 1.2f, false); if (right) Stuck = Mathf.Min(Stuck, 200); return; } Mud[k] = 0; b.Emit(EventKind.BossPart, tint, Foot(k), foe: "leg", count: k); float left = 0; foreach (float x in Mud) if (x > 0) left += .25f; Crack(b, Mathf.Max(.02f, Shell - left) + .001f, tint, Foot(k) + Vector3.up * 1.2f);
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (part < 0 || part >= Legs || Mud[part] <= 0) return 0; bool hard = Phase == 2; if (hard && Wet[part] == 0 && (tint.Holds(Pigment.B) || tint == Pigment.W)) { Tell(b, "wet", tint, part); Wet[part] = 480; } if (hard && Wet[part] == 0) return 0; Scrape(b, part, pressed == Pigment.None ? .008f : .022f * tint.Tier(), tint, false); return .001f;
        }

        public override void Pelt(Battle b, ref Agent a) { int best = 0; for (int k = 1; k < Legs; k++) if ((Foot(k) - a.Pos).sqrMagnitude < (Foot(best) - a.Pos).sqrMagnitude) best = k; if (Phase < 2 || Wet[best] > 0) Scrape(b, best, .05f, a.Tint == Pigment.None ? b.Hero.Shown : a.Tint, false); }

        public override void Blasted(Battle b, Vector3 at, float radius, Pigment tint)
        {
            if (!Sealed || Sunk > .5f) return; if (tint is Pigment.K or Pigment.None) tint = Pigment.R; for (int k = 0; k < Legs && Sealed; k++) { if (Mud[k] <= 0 || (Foot(k) - Flat(at)).magnitude > radius + 1.6f) continue; if (Phase == 2 && Wet[k] == 0) { Thud(b, tint, Foot(k) + Vector3.up); continue; } Tell(b, "blown", tint, k); Scrape(b, k, Phase == 2 ? 1 : .6f, tint, true); }
        }

        public override void Joined(Battle b, ref Agent a) { if (a.Group != First) return; Battle.Vanish(ref a); int k = 0; for (int n = 1; n < Legs; n++) if (Mud[n] < Mud[k]) k = n; if (Mud[k] <= 0) Supply(.25f * .2f); Mud[k] = Mathf.Min(1, Mud[k] + .2f); Tell(b, "buried", Pigment.K, k); }
        public override void Felled(Battle b, in Agent a) { if (a.Group == First) Crack(b, .008f, a.Tint, a.Pos, false); }

        protected override void Tend(Battle b)
        {
            for (int k = 0; k < Legs; k++) if (Wet[k] > 0) Wet[k]--; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == First && Battle.Hittable(a)) Battle.Send(ref a, Pos, .8f, true, 4.2f); }
            if (Sunk > .3f) return; if (--supply <= 0) { supply = Level > 1 ? 420 : 600; var at = Flat(Pos) + Hero.Dir(rng.Range(0f, 360f)) * 21; b.Muster("Ashigaru", at, Hero.YawOf(Pos - at), 6, First, true, 1); }
            if (--lamps <= 0) { lamps = 300; b.Summon("Chochin", Flat(Pos) + Hero.Dir(Hero.YawOf(ToHero(b)) + rng.Range(-60f, 60f)) * 12, 5, 9); }
        }
        protected override void Opened(Battle b) { for (int k = 0; k < Legs; k++) Mud[k] = 0; }
        protected override void Turned(Battle b) { for (int k = 0; k < Legs; k++) { Mud[k] = 1; Wet[k] = 0; } supply = 240; lamps = 90; }

        // ------------------------------------------------------------ how it moves
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 18;
        protected override void Stalk(Battle b)
        {
            Sunk = Mathf.MoveTowards(Sunk, 0, .04f); Lean = Mathf.Lerp(Lean, 0, .05f); Face(b, .7f); float m = ToHero(b).magnitude, go = Mathf.Clamp(m - 7, 0, 2.6f); Pos += Hero.Dir(Yaw) * (go / 60); Walk += go / 60; if (Walk < (foot + 1) * 2.4f) return; foot++; var at = Foot(foot % 4); b.Emit(EventKind.HazardHit, Pigment.None, at, size: 4, count: (int)Zone.Disc); var h = Lay(b, Zone.Ring, at, 0, 1, .8f, 38, 10, 34, true); h.EndSize = 8;      // every step is a small wave
        }

        protected override void Open(Battle b, string move)
        {
            var me = Flat(b.Hero.Shadow); switch (move)
            {
                case "stomp": main = Warn(b, Zone.Disc, Flat(Pos) + Vector3.ClampMagnitude(ToHero(b), 11), 0, 5.5f, 0, Move.damage); break;
                case "stones": for (int k = 0; k < 6 + Phase + Level; k++) Warn(b, Zone.Disc, k == 0 ? me : me + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(3f, 11f), 0, 2.9f, 0, Move.damage, delay: k * 11, active: 9); break;
                case "shrug": for (int k = 0; k < 2; k++) { var h = Warn(b, Zone.Ring, Pos, 0, 3, 1.1f, Move.damage, low: true, delay: k * 40, active: 80); h.EndSize = 21; if (k == 0) main = h; } break;
                case "burrow": rise = Flat(Pos); break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            if (move == "stomp") { if (!Locked) { Face(b, 1.2f); main.Pos = Vector3.MoveTowards(main.Pos, Flat(Pos) + Vector3.ClampMagnitude(ToHero(b), 11), .14f); } Lean = Mathf.Lerp(Lean, T < Move.W ? 1 : -.6f, .08f); return; } if (move != "burrow") { Lean = Mathf.Lerp(Lean, T < Move.W ? .7f : 0, .06f); return; }
            int end = Move.W + Move.A; Sunk = T < end ? Mathf.MoveTowards(Sunk, 1, .02f) : Mathf.MoveTowards(Sunk, 0, .07f); if (T < Move.W || T >= end) return; int left = end - T; if (left > 76) { var d = Flat(b.Hero.Shadow - Pos); Pos += Vector3.ClampMagnitude(d, 1) * (5.6f / 60); if (T % 5 == 0) Tell(b, "tremor", Pigment.K); rise = Flat(Pos); if (left == 77) main = Cast(b, Zone.Disc, rise, 0, 6.5f, 0, 76, 14); } else Pos = rise;
        }

        /// <summary>It comes up. Everyone who stood there is thrown, and what they carried blows the mud away.</summary>
        protected override void Land(Battle b, bool worn)
        {
            Sunk = .8f; int n = 0; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (!Battle.Hittable(a) || Flat(a.Pos - Pos).magnitude > 6.5f) continue; n += b.Data.Enemies[a.Type].Style == Style.Burst ? 6 : 1; } b.Storm(Pos, 7.5f, b.Hero.LastPigment == Pigment.None ? Pigment.R : b.Hero.LastPigment); if (worn || n < 5) return;
            var tint = b.Hero.LastPigment == Pigment.None ? Pigment.R : b.Hero.LastPigment; Crowded = Mathf.Min(n, 14); hue2 = tint;
        }
        /// <summary>How many it came up under, until its mud has paid for it.</summary>
        public int Crowded; Pigment hue2;
        protected override void Rest(Battle b) { Sunk = Mathf.MoveTowards(Sunk, 0, .06f); Lean = Mathf.Lerp(Lean, Bare > 0 ? -1.4f : -.4f, .06f); }

        protected override void Shape(Battle b)
        {
            Pos.y = 0; if (Crowded > 0 && Sealed) { float by = .06f * Crowded; Crowded = 0; Tell(b, "choked", hue2); for (int k = 0; k < Legs && Sealed; k++) Scrape(b, k, by, hue2, true); }
            Body.Clear(); for (int k = 0; k < Legs; k++) { var f = Foot(k); Body.Add(new Vector4(f.x, 1.1f, f.z, 1.7f)); } if (Bare > 0) Body.Add(new Vector4(Pos.x, 2.2f, Pos.z, 4.4f));
        }
    }
}
