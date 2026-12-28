using System;
using System.Collections.Generic;

namespace BloomGame.Core
{
    /// <summary>What the player has collected in a run. Cards replayed in order always give the same build, so a save only stores their ids.</summary>
    public sealed class Build
    {
        public readonly List<string> Taken = new();
        public readonly TechDef[] Tech = new TechDef[4];      // by pigment
        public readonly EvoDef[] Evo = new EvoDef[4];
        public readonly float[] Colour = { 1, 1, 1, 1 };
        public float Reach = 1, Poise = 1, Surf = 1, Air = 1, Mono = 1, White = 1, Black = 1, SurfSpeed = 1, InkMs, MaxHp, Mend, MagentaEcho, YellowStun, CyanPull, Splash, Garden;
        public int PureWhite, Ghost;
        readonly GameData data;

        public Build(GameData d) { data = d; foreach (var t in d.Techs) if (Tech[(int)t.Pigment] == null) Tech[(int)t.Pigment] = t; }

        /// <summary>Card ids: "tech.x" swaps a technique, "evo.x.a" evolves it, "keep.R" strengthens a colour, anything else is an upgrade.</summary>
        public void Take(string id)
        {
            Taken.Add(id);
            if (id.StartsWith("tech.")) { var t = data.Tech(id[5..]); Tech[(int)t.Pigment] = t; Evo[(int)t.Pigment] = null; return; }
            if (id.StartsWith("evo.")) { var e = data.Evo(id[4..]); Evo[(int)data.Tech(e.id[..e.id.IndexOf('.')]).Pigment] = e; return; }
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
                case "M_echo_pct": MagentaEcho = v / 100; break;
                case "Y_stun_ms": YellowStun = v; break;
                case "C_pull_m": CyanPull = v; break;
                case "repeat_every": Ghost = (int)v; break;
                case "collision_radius_m": Splash = v; break;
                case "garden_s": Garden = v; break;
                default: throw new ArgumentException("Unknown card effect " + c.effect);
            }
        }

        public EvoDef For(Pigment p, StrikeDef s) { var e = Evo[(int)p]; if (e == null) return null; int at = Array.IndexOf(Tech[(int)p].Chain, s) + 1; return at > 0 && (e.step == 0 || e.step == at) ? e : null; }

        /// <summary>Three different cards for a reward. The same seed always offers the same three.</summary>
        public string[] Offer(string kind, uint seed)
        {
            var r = new Rng(seed); var pick = new List<string>();
            if (kind == "technique" || kind == "evolution")
                for (int p = 1; p < 4; p++)
                {
                    var t = Tech[p]; var pool = new List<string>(); foreach (var e in data.Evos) if (e.id.StartsWith(t.id + ".") && Evo[p] != e) pool.Add("evo." + e.id);
                    if (kind == "technique") foreach (var o in data.Techs) if (o.Pigment == t.Pigment && o != t) { pool.Add("tech." + o.id); pool.Add("tech." + o.id); }
                    if (kind == "technique" && Evo[p] != null) pool.Add("keep." + (Pigment)p);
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
