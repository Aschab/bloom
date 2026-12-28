using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BloomGame.Core
{
    [Serializable] public sealed class HeroRules
    {
        public float hp, run, sprint, sprintMs, accel, brake, turn, jump, gravity, dodge, dodgeMs, immuneMs, perfectMs, refillMs;
        public int dodges, whiteMax;
        public float surf, surfTurn, surfHit, inkMs, memoryMs, bufferMs, holdMs, goddessMs, goddessReach, goddessDamage, cancel;
    }

    [Serializable] public sealed class CrowdRules { public int[] attackers, archerMs, stageKills; public float arena, bodyHit; }
    [Serializable] public sealed class Loadout { public string[] R, G, B; }

    public enum Shape : byte { Arc, Fan, Disc, Lane }
    public enum Effect : byte { Hit, Launch, Lift, Pull, Root }

    [Serializable] public sealed class StrikeDef
    {
        public string id, clip, pigment, shape, effect;
        public float startup, active, recovery, move, reach, angle, width, damage, poise, power, stop, shake;
        public int pulses, sweep;
        public bool immune;
        [NonSerialized] public Pigment Pigment;
        [NonSerialized] public Shape Shape;
        [NonSerialized] public Effect Effect;
        [NonSerialized] public int S, A, R;
    }

    public sealed class EnemyDef
    {
        public string Id;
        public float Hp, Poise, Speed, Range, Damage, Scale, Weight;
        public int Windup, Active, Recovery, Cost;
        public float Radius => .42f * Scale;
    }

    /// <summary>All tuning, parsed once from Resources/Data.</summary>
    public sealed class GameData
    {
        [Serializable] sealed class File { public HeroRules hero; public CrowdRules crowd; public Loadout loadout; public StrikeDef[] strikes; }

        public HeroRules Hero;
        public CrowdRules Crowd;
        public EnemyDef[] Enemies;
        public readonly Dictionary<string, StrikeDef> Strikes = new();
        public readonly StrikeDef[][] Chains = new StrikeDef[4][];

        public static int Ticks(float ms) => Mathf.CeilToInt(ms * .06f - .001f);

        public static GameData Parse(string combatJson, string enemiesCsv)
        {
            var f = JsonUtility.FromJson<File>(combatJson);
            var d = new GameData { Hero = f.hero, Crowd = f.crowd };
            foreach (var s in f.strikes)
            {
                s.Pigment = Pigments.Parse(s.pigment);
                s.Shape = (Shape)Enum.Parse(typeof(Shape), s.shape, true);
                s.Effect = (Effect)Enum.Parse(typeof(Effect), s.effect, true);
                s.S = Ticks(s.startup); s.A = Ticks(s.active); s.R = Ticks(s.recovery);
                d.Strikes.Add(s.id, s);
            }
            d.Chains[(int)Pigment.R] = Array.ConvertAll(f.loadout.R, id => d.Strikes[id]);
            d.Chains[(int)Pigment.G] = Array.ConvertAll(f.loadout.G, id => d.Strikes[id]);
            d.Chains[(int)Pigment.B] = Array.ConvertAll(f.loadout.B, id => d.Strikes[id]);

            var rows = enemiesCsv.Trim().Split('\n');
            d.Enemies = new EnemyDef[rows.Length - 1];
            for (int i = 1; i < rows.Length; i++)
            {
                var c = rows[i].Trim().Split(',');
                float N(int k) => float.Parse(c[k], CultureInfo.InvariantCulture);
                d.Enemies[i - 1] = new EnemyDef
                {
                    Id = c[0], Hp = N(1), Poise = N(2), Speed = N(3), Range = N(4), Windup = Ticks(N(5)), Active = Ticks(N(6)),
                    Recovery = Ticks(N(7)), Damage = N(8), Scale = N(9), Weight = N(10), Cost = (int)N(11)
                };
            }
            return d;
        }
    }
}
