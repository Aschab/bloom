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
        public float surf, surfTurn, surfHit, counterDash, inkMs, memoryMs, bufferMs, holdMs, goddessMs, goddessReach, goddessDamage, goddessHeal, goddessMend, goddessGuard, goddessWave, cancel, dawn;
        public float mercyMs, mercyHeavyMs, whiteHeal, whiteHealGiant; public HeroRules Copy() => (HeroRules)MemberwiseClone();      // dawn: life for spending a white charge. mercy: how long nothing can hurt her after a hit. whiteHeal: life for each soldier beaten with white
    }

    [Serializable] public sealed class CrowdRules { public int[] attackers, archerMs, stageKills; public float bodyHit, rankHp, rankDamage, dazeMs, dazeHeavyMs, dazeNearMs, dazeReach, dazeDamage; }      // daze: what a counter does to everyone it hits, to giants, and to those standing near

    /// <summary>What each colour leaves on whoever it touches. Damage is per half second.</summary>
    [Serializable] public sealed class StainRules { public float ms, bleed, burn, poison, slow, rootMs, freezeMs, vulnerable, burst, burstRadius, chain, chainReach, spreadReach, pull, share, shareRadius, dazzled = 1, jumps = 2, shatter; public StainRules Copy() => (StainRules)MemberwiseClone(); }      // dazzled: damage taken while blinded. jumps: how far lightning goes on. shatter: what a frozen foe does to its neighbours when it breaks
    /// <summary>What the ink of beaten enemies gives. One strength for each colour: more kills only make it last.</summary>
    [Serializable] public sealed class BuffRules { public float ms, damage, speed, recovery, reach, regen, crit, critDamage, leech, move, ink, windowMs, counter; public int phantom; public BuffRules Copy() => (BuffRules)MemberwiseClone(); }

    /// <summary>Something more that happens with a strike. Blast: share of its damage, a moment later. Zone: damage per half second to whoever stands there.</summary>
    [Serializable] public class Extra { public float blast, blastRadius, blastLength, blastAhead, blastMs, zone, zoneMs, zoneRadius; }

    /// <summary>What an evolution changes for the strikes of one button. Step 0 changes every strike, 3 only finishers.</summary>
    [Serializable] public sealed class EvoDef : Extra
    {
        public string id, pigment, effect = "";
        public int step, pulses;
        public float reach = 1, width = 1, damage = 1, poise = 1, heal, root;
        public bool dodge;                                                      // hits give a dodge back
        [NonSerialized] public Pigment Pigment;
    }

    [Serializable] public sealed class CardDef { public string id, pool, rarity, effect; public float value; }

    public enum Shape : byte { Arc, Fan, Disc, Lane }
    public enum Effect : byte { Hit, Launch, Lift, Pull, Root }

    /// <summary>One brush shape of a strike's look. Lengths are shares of its reach, angles are degrees.</summary>
    [Serializable] public sealed class DrawDef { public string shape; public int n = 1, dir = 1; public float turn, from, r = 1, angle = 360, w = .2f, y = .4f, y2 = -1, lift = .2f, bend, ahead; }

    /// <summary>One strike. A phrase is named after the buttons pressed, "RYB", and its colour follows from them.</summary>
    [Serializable] public sealed class StrikeDef : Extra
    {
        public string id, clip, pigment, shape, effect; public DrawDef[] draw = Array.Empty<DrawDef>();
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
        public Style Style; public float Hp, Poise, Speed, Range, Size, Damage, Scale, Weight;      // Range: how far away it starts an attack. Size: how much ground that attack covers
        public int Windup, Active, Recovery, Cost;
        public float Radius => .42f * Scale;
    }

    /// <summary>All tuning, parsed once from Resources/Data.</summary>
    public sealed partial class GameData
    {
        [Serializable] sealed class File { public HeroRules hero; public CrowdRules crowd; public StainRules stain; public BuffRules buff; public EvoDef[] evolutions; public CardDef[] cards; public StrikeDef[] strikes; }

        [Serializable] sealed class BossFile { public BossDef[] bosses; }

        public HeroRules Hero;
        public CrowdRules Crowd; public StainRules Stain; public BuffRules Buff;
        public readonly StrikeDef[] Phrases = new StrikeDef[64];      // by Pigments.Phrase
        public EnemyDef[] Enemies;
        public readonly Dictionary<string, StrikeDef> Strikes = new();
        public EvoDef[] Evos; public CardDef[] Cards; public BossDef[] Bosses = Array.Empty<BossDef>();
        public EvoDef Evo(string id) => Array.Find(Evos, t => t.id == id);

        public static int Ticks(float ms) => Mathf.CeilToInt(ms * .06f - .001f);

        public static GameData Parse(string combatJson, string enemiesCsv, string bossesJson, string wheelJson)
        {
            var f = JsonUtility.FromJson<File>(combatJson);
            var d = new GameData { Hero = f.hero, Crowd = f.crowd, Stain = f.stain, Buff = f.buff, Evos = f.evolutions, Cards = f.cards };
            foreach (var s in f.strikes)
            {
                bool phrase = string.IsNullOrEmpty(s.pigment); s.Pigment = phrase ? Pigments.Mix(s.id) : Pigments.Parse(s.pigment); if (string.IsNullOrEmpty(s.clip)) s.clip = s.id; if (phrase) d.Phrases[Pigments.Phrase(s.id)] = s;
                s.Shape = (Shape)Enum.Parse(typeof(Shape), s.shape, true);
                s.Effect = (Effect)Enum.Parse(typeof(Effect), s.effect, true);
                s.S = Ticks(s.startup); s.A = Ticks(s.active); s.R = Ticks(s.recovery);
                d.Strikes.Add(s.id, s);
            }
            foreach (var e in f.evolutions) e.Pigment = Pigments.Parse(e.pigment);

            d.Bosses = JsonUtility.FromJson<BossFile>(bossesJson).bosses; foreach (var x in d.Bosses) foreach (var m in x.moves) { m.W = Ticks(m.windup); m.A = Ticks(m.active); m.R = Ticks(m.recovery); }

            d.Nodes = JsonUtility.FromJson<WheelRules>(wheelJson).nodes; foreach (var n in d.Nodes) n.Pigment = n.colour == "" ? Pigment.None : Pigments.Parse(n.colour);

            var rows = enemiesCsv.Trim().Split('\n');
            d.Enemies = new EnemyDef[rows.Length - 1];
            for (int i = 1; i < rows.Length; i++)
            {
                var c = rows[i].Trim().Split(',');
                float N(int k) => float.Parse(c[k], CultureInfo.InvariantCulture);
                d.Enemies[i - 1] = new EnemyDef
                {
                    Id = c[0], Key = c[0].ToLowerInvariant(), Style = (Style)Enum.Parse(typeof(Style), c[1], true), Hp = N(2), Poise = N(3), Speed = N(4), Range = N(5), Size = N(6), Windup = Ticks(N(7)), Active = Ticks(N(8)),
                    Recovery = Ticks(N(9)), Damage = N(10), Scale = N(11), Weight = N(12), Cost = (int)N(13)
                };
            }
            return d;
        }
    }
}
