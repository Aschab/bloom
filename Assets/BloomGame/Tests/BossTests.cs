using System.Collections.Generic;
using System.Linq;
using BloomGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace BloomGame.Tests
{
    public sealed class BossTests
    {
        static string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n);
        static readonly GameData data = GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"), Load("Wheel.json"));
        static Battle Meet(string id, uint seed, int tier) { var b = new Battle(data, seed) { Population = 0 }; b.Hero.Tier = tier; b.Boss = Boss.Make(System.Array.Find(data.Bosses, x => x.id == id), new Vector3(0, 0, 9), seed * 7 + 1); return b; }
        static void Run(Battle b, int ticks, System.Func<InputFrame> play = null) { for (int k = 0; k < ticks; k++) { b.Events.Clear(); b.Step(play?.Invoke() ?? default); b.Hero.Hp = b.Hero.MaxHp; } }

        [Test] public void EveryGuardianFallsToAnyoneAndShowsAllItCanDo()
        {
            foreach (var (id, tier, must) in new[] { ("general", 1, "helmet shoulders gauntlets chest forbidden wall"), ("serpent", 2, "harden scales"), ("wolf", 3, "claws legs eyes tail back shake heart") })
            {
                var seen = new Dictionary<string, int>(); var times = new List<float>(); int hurt = 0, runs = 5, answers = 0;
                for (uint seed = 1; seed <= runs; seed++)
                {
                    var b = Meet(id, seed, tier); var bot = new Bot(); float yaw = 0; int t = 0; var boss = b.Boss;
                    for (; t < 60 * 60 * 8 && !boss.Dead; t++)
                    {
                        b.Events.Clear(); yaw = Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f); b.Step(bot.Next(b, yaw)); b.Hero.Hp = Mathf.Max(b.Hero.Hp, 500);
                        foreach (var e in b.Events) if (e.Kind == EventKind.BossPart && e.Foe != "") seen[e.Foe] = seen.GetValueOrDefault(e.Foe) + 1; else if (e.Kind == EventKind.HeroHurt) hurt++; else if (e.Kind == EventKind.BossMove && e.Foe == "answer") answers++;
                    }
                    Assert.IsTrue(boss.Dead, $"{id} still stands after 8 minutes"); times.Add(t / 60f);
                }
                Debug.Log($"{id}: {string.Join(" ", times.Select(x => x.ToString("0")))} s, hurt {hurt / (float)runs:0.0} times a fight, answers {answers}, {string.Join(", ", seen.Select(x => x.Key + " " + x.Value))}"); foreach (var m in must.Split(' ')) Assert.IsTrue(seen.ContainsKey(m), $"{id} never showed {m}");
            }
        }

        [Test] public void TheOozeOnlyEverGetsLessAndIsGoneWhenAGuardianKneels([Values("general", "serpent", "wolf")] string id)
        {
            var b = Meet(id, 3, 2); var bot = new Bot(); float yaw = 0, was = b.Boss.Foul; Assert.AreEqual(1, was, .001f);
            for (int t = 0; t < 60 * 60 * 8 && !b.Boss.Dying && !b.Boss.Dead; t++) { b.Events.Clear(); yaw = Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f); b.Step(bot.Next(b, yaw)); b.Hero.Hp = Mathf.Max(b.Hero.Hp, 500); Assert.LessOrEqual(b.Boss.Foul, was + .0001f); was = b.Boss.Foul; }
            Assert.IsTrue(b.Boss.Dying || b.Boss.Dead); Assert.AreEqual(0, b.Boss.Foul);
        }

        [Test] public void ArmourFallsToItsOwnColourOnly()
        {
            var b = Meet("general", 3, 1); var g = (General)b.Boss; var c = g.Plate[1]; var other = Pigments.Primaries.First(p => p != c); int need = Mathf.CeilToInt(1 / g.Def.mark); float hp = g.Hp; g.Hurt(b, 10, 0, other, other, 0); float plain = hp - g.Hp; Assert.AreEqual(0, g.Crack[1]);
            for (int k = 0; k < need - 1; k++) g.Hurt(b, 10, 0, c, c, 0); Assert.IsFalse(g.Off(1)); hp = g.Hp; g.Hurt(b, 10, 0, c, c, 0); Assert.IsTrue(g.Off(1)); Assert.AreEqual(plain / g.Def.match * g.Def.perfect, hp - g.Hp, .01f, "the blow that breaks it is a perfect one");
        }

        [Test] public void ThreeStrokesWrittenBackBreakTheGeneral()
        {
            var b = Meet("general", 5, 1); var g = (General)b.Boss; g.Hp = g.Def.hp * .51f; g.Hurt(b, g.Def.hp * .1f, 0, Pigment.K); Run(b, 1); int t = 0, wait = 0;
            while (g.Broken == 0 && t++ < 60 * 90) { var i = new InputFrame(); if (g.Move?.id == "sequence" && ++wait % 24 == 1) { var p = g.Calls[System.Array.IndexOf(g.Met, false)]; i.R = p == Pigment.R; i.Y = p == Pigment.Y; i.B = p == Pigment.B; } Run(b, 1, () => i); }
            Assert.Greater(g.Broken, 0);
        }

        [Test] public void TheRightColourStopsTheRushAndTheOppositeOneBreaksTheScales()
        {
            var b = Meet("serpent", 2, 2); var s = (Serpent)b.Boss; int t = 0; while (!(s.Move?.id == "rush" && s.T == s.Move.W - 5) && t++ < 3000) Run(b, 1); var c = s.Calls[0]; s.Hurt(b, 10, 0, c, c, 0); Assert.IsTrue(s.Stunned); Assert.AreEqual(0, b.Hazards.Count);
            b = Meet("serpent", 2, 2); s = (Serpent)b.Boss; for (int k = 0; k < 5; k++) s.Hurt(b, 10, 0, Pigment.O, Pigment.Y, 2); Assert.AreEqual(Pigment.O, s.Scale); float hp = s.Hp; s.Hurt(b, 10, 0, Pigment.O, Pigment.Y, 2); float hard = hp - s.Hp; hp = s.Hp; s.Hurt(b, 10, 0, Pigment.B, Pigment.B, 2); Assert.AreEqual(Pigment.None, s.Scale); Assert.Greater(hp - s.Hp, hard * 3);
        }

        [Test] public void ACoveredWolfShakesAndPaysForIt()
        {
            var b = Meet("wolf", 4, 3); var w = (Wolf)b.Boss; int n = 0; while (w.Soak.Any(x => x < 1) && n++ < 200) w.Hurt(b, 1, 0, Pigment.O, Pigment.Y, 0); Assert.Less(n, 200, "paint must run on to dry parts"); float hp = w.Hp; var thrown = new HashSet<Pigment>(); for (int k = 0; k < 200; k++) { Run(b, 1); foreach (var h in b.Hazards) thrown.Add(h.Tint); }
            Assert.Less(w.Hp, hp - w.Def.hp * .05f); Assert.AreEqual(0, w.Soak.Sum()); CollectionAssert.IsSubsetOf(new[] { Pigment.R, Pigment.Y }, thrown); CollectionAssert.DoesNotContain(thrown, Pigment.B);
        }
    }
}
