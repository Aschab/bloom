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
        public float surf, surfTurn, surfHit, counterDash, inkMs, memoryMs, bufferMs, holdMs, goddessMs, goddessReach, goddessDamage, cancel;
        public float mercyMs, mercyHeavyMs, whiteHeal, whiteHealGiant;      // mercy: how long nothing can hurt her after a hit. whiteHeal: life for each soldier beaten with white
    }

    [Serializable] public sealed class CrowdRules { public int[] attackers, archerMs, stageKills; public float bodyHit, rankHp, rankDamage, dazeMs, dazeHeavyMs, dazeNearMs, dazeReach, dazeDamage; }      // daze: what a counter does to everyone it hits, to giants, and to those standing near
        /// <summary>A base technique: three strikes of one colour.</summary>
    [Serializable] public sealed class TechDef { public string id, pigment; public string[] strikes; [NonSerialized] public Pigment Pigment; [NonSerialized] public StrikeDef[] Chain; }

    /// <summary>What an evolution changes. Step 0 changes every strike of the chain, 3 only the finisher.</summary>
    [Serializable] public sealed class EvoDef
    {
        public string id, effect = "";
        public int step, pulses;
        public float reach = 1, width = 1, damage = 1, poise = 1, heal, root;
        public float blast, blastRadius, blastLength, blastAhead, blastMs;      // blast: share of the strike's damage
        public float zone, zoneMs, zoneRadius;                                  // zone: damage per half second
        public bool dodge;                                                      // hits give a dodge back
    }

    [Serializable] public sealed class CardDef { public string id, pool, rarity, effect; public float value; }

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
        public string Id, Key;
        public float Hp, Poise, Speed, Range, Damage, Scale, Weight;
        public int Windup, Active, Recovery, Cost;
        public float Radius => .42f * Scale;
    }

    /// <summary>All tuning, parsed once from Resources/Data.</summary>
    public sealed class GameData
    {
        [Serializable] sealed class File { public HeroRules hero; public CrowdRules crowd; public TechDef[] techniques; public EvoDef[] evolutions; public CardDef[] cards; public StrikeDef[] strikes; }

        [Serializable] sealed class BossFile { public BossDef[] bosses; }

        public HeroRules Hero;
        public CrowdRules Crowd;
        public EnemyDef[] Enemies;
        public readonly Dictionary<string, StrikeDef> Strikes = new();
        public TechDef[] Techs; public EvoDef[] Evos; public CardDef[] Cards; public BossDef[] Bosses = Array.Empty<BossDef>();
        public TechDef Tech(string id) => Array.Find(Techs, t => t.id == id);
        public EvoDef Evo(string id) => Array.Find(Evos, t => t.id == id);

        public static int Ticks(float ms) => Mathf.CeilToInt(ms * .06f - .001f);

        public static GameData Parse(string combatJson, string enemiesCsv, string bossesJson)
        {
            var f = JsonUtility.FromJson<File>(combatJson);
            var d = new GameData { Hero = f.hero, Crowd = f.crowd, Techs = f.techniques, Evos = f.evolutions, Cards = f.cards };
            foreach (var s in f.strikes)
            {
                s.Pigment = Pigments.Parse(s.pigment);
                s.Shape = (Shape)Enum.Parse(typeof(Shape), s.shape, true);
                s.Effect = (Effect)Enum.Parse(typeof(Effect), s.effect, true);
                s.S = Ticks(s.startup); s.A = Ticks(s.active); s.R = Ticks(s.recovery);
                d.Strikes.Add(s.id, s);
            }
            foreach (var t in f.techniques) { t.Pigment = Pigments.Parse(t.pigment); t.Chain = Array.ConvertAll(t.strikes, id => d.Strikes[id]); }

            d.Bosses = JsonUtility.FromJson<BossFile>(bossesJson).bosses; foreach (var x in d.Bosses) foreach (var m in x.moves) { m.W = Ticks(m.windup); m.A = Ticks(m.active); m.R = Ticks(m.recovery); }

            var rows = enemiesCsv.Trim().Split('\n');
            d.Enemies = new EnemyDef[rows.Length - 1];
            for (int i = 1; i < rows.Length; i++)
            {
                var c = rows[i].Trim().Split(',');
                float N(int k) => float.Parse(c[k], CultureInfo.InvariantCulture);
                d.Enemies[i - 1] = new EnemyDef
                {
                    Id = c[0], Key = c[0].ToLowerInvariant(), Hp = N(1), Poise = N(2), Speed = N(3), Range = N(4), Windup = Ticks(N(5)), Active = Ticks(N(6)),
                    Recovery = Ticks(N(7)), Damage = N(8), Scale = N(9), Weight = N(10), Cost = (int)N(11)
                };
            }
            return d;
        }
    }
}
