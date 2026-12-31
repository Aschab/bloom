using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BloomGame.Core
{
    [Serializable] public sealed class HeroRules
    {
        public float hp, run, sprint, sprintMs, accel, brake, turn, jump, gravity, dodge, dodgeMs, immuneMs, perfectMs, refillMs, wasteMs, dullMs, skidMs, thirst = 1, relief;      // waste: how long a dodge that got away from nothing dulls the next one. dull: how short that one protects. skid: how long she is open after it in a fight. thirst: how much of all healing is left against a guardian. relief: life for breaking its shell
        public int dodges, whiteMax, graceColours;
        public float surf, surfTurn, surfHit, counterDash, inkMs, memoryMs, wetMs, bufferMs, holdMs, goddessMs, goddessReach, goddessDamage, goddessHeal, goddessMend, goddessGuard, goddessWave, graceMs, graceLossMs, graceWound, cancel, dawn, climb, pauseMs, pauseEndMs;
        public float mercyMs, mercyHeavyMs, whiteHeal, whiteHealGiant; public HeroRules Copy() => (HeroRules)MemberwiseClone();      // grace: how many colours of ink have to work together for the Goddess, how long until she comes and how long until all of it is lost. dawn: life for spending a white charge. climb: how much each stroke in the air adds to the crash. pause: how long to wait before a finisher of its own, and until when. mercy: how long nothing can hurt her after a hit. whiteHeal: life for each soldier beaten with white
    }

    [Serializable] public sealed class CrowdRules { public int[] attackers, archerMs, stageKills; public float bodyHit, rankHp, rankDamage, dazeMs, dazeHeavyMs, dazeNearMs, dazeReach, dazeDamage; }      // daze: what a counter does to everyone it hits, to giants, and to those standing near

    /// <summary>What each colour leaves on whoever it touches. Damage is per half second.</summary>
    [Serializable] public sealed class StainRules { public float ms, bleed, burn, poison, slow, rootMs, freezeMs, vulnerable, burst, burstRadius, chain, chainReach, spreadReach, pull, share, shareRadius, dazzled = 1, jumps = 2, shatter; public StainRules Copy() => (StainRules)MemberwiseClone(); }      // dazzled: damage taken while blinded. jumps: how far lightning goes on. shatter: what a frozen foe does to its neighbours when it breaks
    /// <summary>What the ink of beaten enemies gives. One strength for each colour: more kills only make it last.</summary>
    [Serializable] public sealed class BuffRules { public float ms, damage, speed, recovery, reach, regen, crit, critDamage, leech, move, ink, windowMs, counter; public int phantom; public BuffRules Copy() => (BuffRules)MemberwiseClone(); }

    /// <summary>Something more that happens with a strike. Blast: share of its damage, a moment later. Zone: damage per half second to whoever stands there.</summary>
    [Serializable] public class Extra { public float blast, blastRadius, blastLength, blastAhead, blastMs, zone, zoneMs, zoneRadius; }

    /// <summary>What a style changes for the strokes of one button. Step 0 changes every stroke, 3 only finishers.</summary>
    [Serializable] public sealed class StyleDef : Extra
    {
        public string id, effect = "";
        public int step, pulses;
        public float reach = 1, width = 1, damage = 1, poise = 1, heal, root;
        public bool dodge;                                                      // hits give a dodge back
    }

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
        public StrikeDef Moving(float metres) { var d = (StrikeDef)MemberwiseClone(); d.move = metres; return d; }
    }

    public sealed class EnemyDef
    {
        public string Id, Key;
        public Style Style; public float Hp, Poise, Speed, Range, Size, Damage, Scale, Weight;      // Range: how far away it starts an attack. Size: how much ground that attack covers
        public int Windup, Active, Recovery, Cost; public bool Swims; public float Foul; public Blow Blow;      // Swims: a river does not stop it. Foul: how much black ooze it carries, 0 for ordinary soldiers
        public float Radius => .42f * Scale;
    }

    /// <summary>All tuning, parsed once from Resources/Data.</summary>
    public sealed partial class GameData
    {
        [Serializable] sealed class File { public HeroRules hero; public CrowdRules crowd; public StainRules stain; public BuffRules buff; public StyleDef[] styles; public StrikeDef[] strikes; }

        [Serializable] sealed class BossFile { public BossDef[] bosses; public WashDef[] washes; public FinaleDef[] finales; }

        public HeroRules Hero;
        public CrowdRules Crowd; public StainRules Stain; public BuffRules Buff;
        public readonly StrikeDef[] Phrases = new StrikeDef[64];      // by Pigments.Phrase
        public EnemyDef[] Enemies;
        public readonly Dictionary<string, StrikeDef> Strikes = new();
        public StyleDef[] Styles; public BossDef[] Bosses = Array.Empty<BossDef>(); public WashDef[] Washes = Array.Empty<WashDef>(); public FinaleDef[] Finales = Array.Empty<FinaleDef>(); public FinaleDef Finale(string id) => Array.Find(Finales, f => f.id == id);

        public static int Ticks(float ms) => Mathf.CeilToInt(ms * .06f - .001f);

        public static GameData Parse(string combatJson, string enemiesCsv, string bossesJson, string wheelJson)
        {
            var f = JsonUtility.FromJson<File>(combatJson);
            var d = new GameData { Hero = f.hero, Crowd = f.crowd, Stain = f.stain, Buff = f.buff, Styles = f.styles };
            foreach (var s in f.strikes)
            {
                bool phrase = string.IsNullOrEmpty(s.pigment); s.Pigment = phrase ? Pigments.Mix(s.id) : Pigments.Parse(s.pigment); if (string.IsNullOrEmpty(s.clip)) s.clip = s.id; if (phrase) d.Phrases[Pigments.Phrase(s.id)] = s;
                s.Shape = (Shape)Enum.Parse(typeof(Shape), s.shape, true);
                s.Effect = (Effect)Enum.Parse(typeof(Effect), s.effect, true);
                s.S = Ticks(s.startup); s.A = Ticks(s.active); s.R = Ticks(s.recovery);
                d.Strikes.Add(s.id, s);
            }
            var guardians = JsonUtility.FromJson<BossFile>(bossesJson); d.Bosses = guardians.bosses; d.Finales = guardians.finales; foreach (var x in d.Bosses) foreach (var m in x.moves) { m.W = Ticks(m.windup); m.A = Ticks(m.active); m.R = Ticks(m.recovery); } d.Washes = guardians.washes; foreach (var x in d.Bosses) x.Washes = Array.ConvertAll(new[] { 0, 1, 2 }, k => x.At(k, d.Washes[k]));

            var shop = JsonUtility.FromJson<WheelRules>(wheelJson); d.Nodes = shop.nodes; foreach (var n in d.Nodes) n.Grow = shop.grow; foreach (var n in d.Nodes) n.Pigment = n.colour == "" ? Pigment.None : Pigments.Parse(n.colour);

            var rows = enemiesCsv.Trim().Split('\n');
            d.Enemies = new EnemyDef[rows.Length - 1];
            for (int i = 1; i < rows.Length; i++)
            {
                var c = rows[i].Trim().Split(',');
                float N(int k) => float.Parse(c[k], CultureInfo.InvariantCulture);
                d.Enemies[i - 1] = new EnemyDef
                {
                    Id = c[0], Key = c[0].ToLowerInvariant(), Style = (Style)Enum.Parse(typeof(Style), c[1], true), Hp = N(2), Poise = N(3), Speed = N(4), Range = N(5), Size = N(6), Windup = Ticks(N(7)), Active = Ticks(N(8)),
                    Recovery = Ticks(N(9)), Damage = N(10), Scale = N(11), Weight = N(12), Cost = (int)N(13), Swims = N(14) > 0, Foul = N(15), Blow = (Blow)(int)N(16)
                };
            }
            return d;
        }
    }
}
