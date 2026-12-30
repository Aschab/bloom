using System;
using System.Collections.Generic;

namespace BloomGame.Core
{
    /// <summary>What the player has collected in a run. Cards replayed in order always give the same build, so a save only stores their ids.</summary>
    public sealed class Build
    {
        public readonly List<string> Taken = new();
        public readonly EvoDef[] Evo = new EvoDef[Pigments.Count];      // by the button pressed
        public readonly float[] Colour = new float[Pigments.Count];     // by the colour shown
        public float Reach = 1, Poise = 1, Surf = 1, Air = 1, Mono = 1, White = 1, Black = 1, SurfSpeed = 1, InkMs, MaxHp, Mend, MixedEcho, YellowStun, BluePull, Splash, Garden;
        public int PureWhite, Ghost;
        readonly GameData data;

        public Build(GameData d) { data = d; Array.Fill(Colour, 1); }

        /// <summary>Card ids: "evo.x.a" evolves the strikes of one button, "keep.R" strengthens a colour, anything else is an upgrade.</summary>
        public void Take(string id)
        {
            Taken.Add(id);
            if (id.StartsWith("evo.")) { var e = data.Evo(id[4..]); Evo[(int)e.Pigment] = e; return; }
            if (id.StartsWith("keep.")) { Colour[(int)Pigments.Parse(id[5..])] += .15f; return; }
            var c = Array.Find(data.Cards, x => x.id == id); float v = c.value;
            switch (c.effect)
            {
                case "reach_pct": Reach += v / 100; break;
                case "poise_pct": Poise += v / 100; break;
                case "surf_pct": Surf += v / 100; break;
                case "air_pct": Air += v / 100; break;
                case "mono_pct": Mono += v / 100; break;
                case "white_pct": White += v / 100; break;
                case "counter_pct": Black += v / 100; break;
                case "surf_speed_pct": SurfSpeed += v / 100; break;
                case "token_ms": InkMs += v; break;
                case "max_hp": MaxHp += v; break;
                case "heal": Mend += v; break;
                case "pure_count": PureWhite = (int)v; break;
                case "mixed_echo_pct": MixedEcho = v / 100; break;
                case "Y_stun_ms": YellowStun = v; break;
                case "B_pull_m": BluePull = v; break;
                case "repeat_every": Ghost = (int)v; break;
                case "collision_radius_m": Splash = v; break;
                case "garden_s": Garden = v; break;
                default: throw new ArgumentException("Unknown card effect " + c.effect);
            }
        }

        public EvoDef For(Pigment p, int step) => Evo[(int)p] is { } e && (e.step == 0 || e.step == step) ? e : null;

        /// <summary>Three different cards for a reward. The same seed always offers the same three.</summary>
        public string[] Offer(string kind, uint seed)
        {
            var r = new Rng(seed); var pick = new List<string>();
            if (kind == "technique" || kind == "evolution")
                foreach (var p in Pigments.Primaries)
                {
                    var pool = new List<string>(); foreach (var e in data.Evos) if (e.Pigment == p && Evo[(int)p] != e) pool.Add("evo." + e.id);
                    if (kind == "technique" && Evo[(int)p] != null) pool.Add("keep." + p);
                    pick.Add(pool[r.Range(0, pool.Count)]);
                }
            else
                for (int guard = 0; pick.Count < 3 && guard < 200; guard++)
                {
                    var c = data.Cards[r.Range(0, data.Cards.Length)]; if (c.pool != kind || pick.Contains(c.id) || Taken.Contains(c.id) || (c.rarity == "rare" && kind == "regular" && r.Value < .55f)) continue; pick.Add(c.id);
                }
            return pick.ToArray();
        }
    }
}
