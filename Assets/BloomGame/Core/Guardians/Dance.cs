using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Cloth, bamboo and thirty-two dancers under it, and the Blight makes them dance. Without dancers a stretch of it lies on the ground, but its neighbours pull it up again.
    /// First it goes down from its ends. Then every stretch only lets go in the colour of its cloth. At last the head chases her in circles, and if the circle is small enough it bites its own tail.
    /// </summary>
    public sealed class Dance : Warden
    {
        public const int Parts = 8, Links = 27, Men = 4; const byte First = Battle.Guards + 1; static readonly Pigment[] cloth = { Pigment.R, Pigment.O, Pigment.Y, Pigment.G, Pigment.B, Pigment.P, Pigment.R, Pigment.Y };
        readonly Worm worm; public readonly float[] Need = new float[Parts]; public readonly int[] Down = new int[Parts]; readonly int[] call = new int[Parts], there = new int[Parts]; int sated; public float Bite;      // Need: dancers this stretch still has. Down: ticks it has been lying, 0 while it dances
        public Dance(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { worm = new Worm(Links, .8f, home, 180); Array.Fill(Need, Men); }
        public Vector4[] Spine => worm.Spine; public float[] Girth => worm.Girth; public float Low => worm.Low; public Pigment Cloth(int s) => cloth[s]; public static int Middle(int s) => 3 + s * 3; protected override float Leash => 24;
        Vector3 At(int s) => Flat((Vector3)worm.Spine[Middle(s)]);
        public override int Spots(Spot[] into) { for (int s = 0; s < Parts; s++) into[s] = new Spot { Name = "stretch", Colour = Phase == 1 ? cloth[s] : Pigment.K, Fill = Down[s] > 0 ? 0 : Need[s] / Men, Gone = Down[s] > 0, Wanted = Loose(s) }; return Parts; }
        /// <summary>Whether it would stay down: at an end, or beside one that lies already.</summary>
        public bool Loose(int s) => Down[s] == 0 && (s == 0 || s == Parts - 1 || Down[s - 1] > 0 || Down[s + 1] > 0);

        public override Aid Help(Battle b)
        {
            var me = Flat(b.Hero.Pos); if (Phase == 2) { var o = me - Home; float turn = Hero.YawOf(o) + 40; return new Aid { Any = true, Hold = true, At = Home + Hero.Dir(turn) * 3.4f, Near = .3f }; } int best = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; int s = a.Group - First; if (s < 0 || s >= Parts || !Battle.Hittable(a) || !Loose(s)) continue; float m = Flat(a.Pos - me).sqrMagnitude + (Need[s] < Men ? -30 : 0); if (m < near) { near = m; best = i; } }
            return best < 0 ? new Aid { Any = true, At = Flat(Pos), Near = 5 } : new Aid { Any = true, At = b.Agents[best].Pos, Near = 2, Press = Phase == 1 ? cloth[b.Agents[best].Group - First] : Pigment.None };
        }

        public override void Felled(Battle b, in Agent a)
        {
            int s = a.Group - First; if (!Sealed || s < 0 || s >= Parts || Down[s] > 0) return; float by = Phase != 1 || cloth[s].Suits(a.Tint, a.Tint) || a.Tint == Pigment.W ? 1 : a.Tint != Pigment.None && cloth[s].Holds(a.Tint) ? .5f : 0; if (by == 0) { Say(b, "wrongcloth", cloth[s], a.Pos + Vector3.up); return; } Need[s] -= by; if (Need[s] > .01f) { Crack(b, .008f, a.Tint, a.Pos, false); return; }
            if (!Loose(s)) { Need[s] = 2; Say(b, "pulledup", Pigment.K, At(s) + Vector3.up, s); return; } Fallen(b, s, a.Tint, Phase == 2 ? .08f : .126f);
        }
        void Fallen(Battle b, int s, Pigment tint, float by) { Down[s] = 1; Need[s] = 0; for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First + s) b.Agents[i].Group = 0; Say(b, "stretch", tint, At(s) + Vector3.up, s); Crack(b, by, tint, At(s) + Vector3.up); }

        protected override void Play(Battle b)
        {
            if (sated > 0) sated--; Bite = Mathf.MoveTowards(Bite, 0, .04f); Array.Clear(there, 0, Parts); for (int i = 0; i < b.Count; i++)
            {
                ref var a = ref b.Agents[i]; int s = a.Group - First; if (s < 0 || s >= Parts || !Battle.Hittable(a)) continue; if (Down[s] > 0 || there[s] >= Mathf.CeilToInt(Need[s])) { a.Group = 0; continue; } int n = there[s]++; if (a.State == AgentState.Air) continue; var l = worm.Spine[Middle(s)]; var side = Hero.Dir(l.w + 90) * (n % 2 == 0 ? .8f : -.8f); Battle.Send(ref a, Flat(l) + side + Hero.Dir(l.w) * (n < 2 ? .7f : -.7f), 2.6f, false, .3f);
            }
            for (int s = 0; s < Parts; s++) { if (Down[s] > 0) { Down[s]++; if (Phase == 2 && Down[s] > 840) { Down[s] = 0; Need[s] = Men; Say(b, "rises", Pigment.K, At(s) + Vector3.up, s); } continue; } int want = Mathf.CeilToInt(Need[s]); if (there[s] >= want || --call[s] > 0) continue; call[s] = 50; b.Muster("Ashigaru", At(s), worm.Spine[Middle(s)].w, want - there[s], (byte)(First + s), true, 2); }
            if (Phase != 2 || sated > 0) return; var nose = Flat(Pos) + Hero.Dir(worm.Yaw) * 1.4f; for (int s = 2; s < Parts; s++) { if (Down[s] > 0) continue; for (int k = -1; k < 2; k++) if (Flat((Vector3)worm.Spine[Middle(s) + k] - nose).magnitude < 1.75f) { sated = 150; Bite = 1; var tint = Ink(b); Say(b, "bites", tint, nose + Vector3.up, s); Fallen(b, s, tint, .001f); Halt(b, 80); Crack(b, .25f, tint, nose + Vector3.up); return; } }
        }

        protected override void Stalk(Battle b)
        {
            worm.Low = Mathf.MoveTowards(worm.Low, 0, .03f); var d = ToHero(b); float yaw = Hero.YawOf(d); if (Phase == 2) { worm.Swim(5.3f + .4f * Level, yaw, 1.75f); if (d.magnitude < 1.9f && Age % 40 == 0 && sated == 0) Lay(b, Zone.Fan, Pos, worm.Yaw, 4, 80, 46, 14, 8); } else { float round = d.magnitude > 9 ? 25 : 88; worm.Swim(2.7f + .3f * Level, yaw + round, 1.3f); } Pos = worm.Pos; Yaw = worm.Yaw;
        }
        protected override bool Ready(Battle b) => Phase != 2 || Round > 2 || Age % 900 < 120;
        protected override void Act(Battle b, string move) { base.Act(b, move); if (Move is not { guise: false }) return; if (rushes || leaps) { worm.Pos = Flat(Pos); worm.Yaw = Yaw; } else { worm.Swim(1.2f, Yaw, .8f); Pos = worm.Pos; } }
        protected override void Rest(Battle b) { base.Rest(b); worm.Low = Mathf.MoveTowards(worm.Low, 1, .05f); }
        protected override void Turned(Battle b) { Array.Fill(Need, Men); Array.Clear(Down, 0, Parts); Array.Clear(call, 0, Parts); sated = 120; }
        protected override void Shape(Battle b) { worm.Pos = Flat(Pos); Body.Clear(); worm.Shape(Body, Age, Dying ? T : 0); }
    }
}
