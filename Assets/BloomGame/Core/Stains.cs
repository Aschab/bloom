using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>What a colour goes on doing to whoever it touched.</summary>
    public sealed partial class Battle
    {
        /// <summary>Ink won in this battle: the currency of the colour wheel.</summary>
        public float Harvest; public int Wash;

        /// <summary>A stroke leaves its colour behind. nth: which foe of this strike it is, because effects that reach others only start from the first few.</summary>
        void Soil(ref Agent a, int index, Hero h, int nth)
        {
            var s = Data.Stain; var p = h.Shown; bool light = Def(a).Cost < 2, low = light && a.State != AgentState.Air;
            switch (p)
            {
                case Pigment.G: if (low) Hold(ref a, s.rootMs); break;
                case Pigment.T: if (low) Hold(ref a, s.freezeMs); break;
                case Pigment.I: if (low) { var to = Flat(h.Pos + h.Forward * Mathf.Min(4, h.Reach * .5f) - a.Pos); a.Vel = to.normalized * (Mathf.Min(s.pull, to.magnitude) * 5); a.Drag = 12; } break;
                case Pigment.A: if (nth <= 3) Leap(index, a.Pos, s.chain); break;
                case Pigment.M: if (nth <= 2) blasts.Add(new Blast { Pos = Flat(a.Pos), Radius = s.shareRadius, Damage = h.Damage * s.share, At = Tick + 5 + nth * 3, Pigment = p }); break;
                case Pigment.W or Pigment.K or Pigment.None: return;
            }
            if (a.Hp <= 0) { if (p == Pigment.O && nth <= 3) Burst(a.Pos, p, s.burst); return; }
            a.Stain = p; a.StainT = GameData.Ticks(s.ms);
        }

        static void Hold(ref Agent a, float ms) { if (a.State != AgentState.Stagger) Set(ref a, AgentState.Stagger); a.Root = Mathf.Max(a.Root, GameData.Ticks(ms)); }

        void Burst(Vector3 at, Pigment p, float damage) { if (blasts.Count < 8) blasts.Add(new Blast { Pos = Flat(at), Radius = Data.Stain.burstRadius, Damage = damage, At = Tick + 10, Pigment = p }); }

        /// <summary>Lightning jumps to the nearest others.</summary>
        void Leap(int from, Vector3 at, float damage)
        {
            int last = -1;
            for (int n = 0; n < (int)Data.Stain.jumps; n++)
            {
                int best = -1; float near = Data.Stain.chainReach * Data.Stain.chainReach;
                for (int k = 0; k < Count; k++) { if (k == from || k == last || !Hittable(Agents[k]) || Agents[k].Stain == Pigment.A) continue; float m = Flat(Agents[k].Pos - at).sqrMagnitude; if (m < near) { near = m; best = k; } }
                if (best < 0) return; last = best; ref var a = ref Agents[best]; a.Stain = Pigment.A; a.StainT = 60; Emit(EventKind.Chain, Pigment.A, at, a.Pos); Hurt(ref a, damage, 15, Effect.Hit, Flat(a.Pos - at).normalized, .4f, Pigment.A, at, true);
            }
        }

        /// <summary>Bleeding, burning and poison, twice a second. True when it was too much.</summary>
        bool Work(ref Agent a, int index)
        {
            var s = Data.Stain; var p = a.Stain; if (--a.StainT == 0) a.Stain = Pigment.None; if (a.StainT % 30 != 15 || a.Hp <= 0) return false;
            float dmg = p == Pigment.R ? s.bleed : p == Pigment.V ? s.burn : p == Pigment.H ? s.poison : 0; if (dmg == 0) return false;
            if (p == Pigment.H) Spread(index, a.Pos, a.StainT); if (a.Hp <= dmg) { Hurt(ref a, dmg, 0, Effect.Hit, Vector3.zero, .3f, p, a.Pos, true); return true; }
            a.Hp -= dmg; a.Flash = Mathf.Max(a.Flash, 3); a.Tint = p; return false;
        }

        void Spread(int from, Vector3 at, int left)
        {
            if (left < 40) return; float r = Data.Stain.spreadReach * Data.Stain.spreadReach;
            for (int k = 0; k < Count; k++) { ref var b = ref Agents[k]; if (k == from || !Hittable(b) || b.Stain == Pigment.H || Flat(b.Pos - at).sqrMagnitude > r) continue; b.Stain = Pigment.H; b.StainT = left - 30; return; }
        }
    }
}
