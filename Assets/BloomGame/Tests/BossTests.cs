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
        static Battle Meet(string id, uint seed, int tier, int wash = 0) { var b = new Battle(data, seed) { Population = 0 }; b.Hero.Tier = tier; b.Boss = Boss.Make(System.Array.Find(data.Bosses, x => x.id == id), new Vector3(0, 0, 9), seed * 7 + 1, wash); return b; }
        static void Run(Battle b, int ticks, System.Func<InputFrame> play = null) { for (int k = 0; k < ticks; k++) { b.Events.Clear(); b.Step(play?.Invoke() ?? default); b.Hero.Hp = b.Hero.MaxHp; } }

        [Test] public void EveryGuardianFallsToAnyoneAndShowsAllItCanDo()
        {
            foreach (var (id, tier, must) in new[] { ("general", 1, "helmet shoulders gauntlets chest forbidden wall burn"), ("serpent", 2, "harden scales"), ("wolf", 3, "claws legs eyes tail back shake heart") })
            {
                var seen = new Dictionary<string, int>(); var times = new List<float>(); int hurt = 0, runs = 5, answers = 0, shapes = 0, away = 0;
                for (uint seed = 1; seed <= runs; seed++)
                {
                    var b = Meet(id, seed, tier); var bot = new Bot(); float yaw = 0; int t = 0; var boss = b.Boss;
                    for (; t < 60 * 60 * 8 && !boss.Dead; t++)
                    {
                        b.Events.Clear(); yaw = Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f); b.Step(bot.Next(b, yaw)); b.Hero.Hp = Mathf.Max(b.Hero.Hp, 500);
                        foreach (var e in b.Events) if (e.Kind == EventKind.BossPart && e.Foe != "") seen[e.Foe] = seen.GetValueOrDefault(e.Foe) + 1; else if (e.Kind == EventKind.HeroHurt) hurt++; else if (e.Kind == EventKind.BossMove && e.Foe == "answer") answers++; else if (e.Kind == EventKind.Shift && e.Foe != "") shapes++; if (boss.Away) { away++; Assert.AreEqual(0, boss.Body.Count); }
                    }
                    Assert.IsTrue(boss.Dead, $"{id} still stands after 8 minutes"); times.Add(t / 60f);
                }
                Debug.Log($"{id}: {string.Join(" ", times.Select(x => x.ToString("0")))} s, hurt {hurt / (float)runs:0.0} times a fight, answers {answers}, shapes {shapes / (float)runs:0.0} for {away / 60f / runs:0} s, {string.Join(", ", seen.Select(x => x.Key + " " + x.Value))}"); foreach (var m in must.Split(' ')) Assert.IsTrue(seen.ContainsKey(m), $"{id} never showed {m}");
            }
        }

        /// <summary>Hurries it into its other shape and waits until that shape begins to attack.</summary>
        static Battle Changed(string id, string shape, int wash) { var b = Meet(id, 11, 3, wash); int t = 0; b.Boss.Phase = 1; while (!(b.Boss.Guise == shape && b.Boss.Away) && t++ < 60 * 60) Run(b, 1); Assert.AreEqual(shape, b.Boss.Guise); return b; }

        [Test] public void AShapeOfPaintCannotBeTouchedAndEndsByItself([Values("general:edict", "serpent:flood", "wolf:moon")] string who, [Values(0, 1, 2)] int wash)
        {
            var w = who.Split(':'); var b = Changed(w[0], w[1], wash); var o = b.Boss; float hp = o.Hp; int most = 0, hurt = 0, t = 0; for (; o.Away && t < 60 * 30; t++) { o.Hurt(b, 500, 500, Pigment.R, Pigment.R, 0); o.Reel(b, Pigment.K); Run(b, 1); most = Mathf.Max(most, b.Hazards.Count); foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt) hurt++; }
            Assert.AreEqual(hp, o.Hp); Assert.IsFalse(o.Stunned); Assert.Less(t, 60 * 15); Assert.Greater(most, 1); Assert.Greater(hurt, 2, "standing still is no answer"); Assert.IsTrue(o.Resting); Assert.Greater(o.Body.Count, 0); o.Hurt(b, 500, 0, Pigment.R, Pigment.R, 0); Assert.Less(o.Hp, hp); Debug.Log($"{who} {wash + 1}: {t / 60f:0.0} s, up to {most} attacks at once, someone who stands still is hurt {hurt} times");
        }

        [Test] public void DodgingWellWearsAShapeOut([Values("general:edict", "serpent:flood", "wolf:moon")] string who)
        {
            var w = who.Split(':'); var b = Changed(w[0], w[1], 0); var o = b.Boss; int t = 0; while (o.Away && t++ < 60 * 20) { var i = new InputFrame(); foreach (var x in b.Threats) if (x.Sure && x.Left is > 0 and < 6) { i.Dodge = b.Hero.Mode is HeroMode.Free or HeroMode.Strike; i.Move = b.Hero.Pos.x > 0 ? Vector3.left : Vector3.right; } if (b.Hero.Ink > 0 && b.Hero.Mode == HeroMode.Free && t % 7 == 0) i.R = true; Run(b, 1, () => i); }
            Debug.Log($"{who}: worn out after {t / 60f:0.0} s"); Assert.Greater(o.Broken, 0);
        }

        [Test] public void AWaveIsRiddenOrLeaptOver()
        {
            var h = new Hazard { Shape = Zone.Wave, Pos = new Vector3(0, 0, -20), Size = 40, Width = 15, Windup = 10, Active = 80, T = 50 }; Assert.IsTrue(h.Hits(Vector3.zero)); Assert.IsFalse(h.Hits(Vector3.up * 2.5f)); Assert.IsFalse(h.Hits(Vector3.forward * 3)); Assert.IsTrue(h.Covers(Vector3.forward * 3)); Assert.IsFalse(h.Covers(Vector3.back * 3)); Assert.AreEqual(50, h.Lands(Vector3.zero));
        }

        [Test] public void HarderWashesKnowMore()
        {
            foreach (var d in data.Bosses) { if (d.id == "deer") continue; int Moves(int w) => string.Join(" ", d.In(w).patterns).Split(' ').Length; Assert.AreEqual(d.hp, d.In(0).hp); Assert.Greater(d.In(1).hp, d.hp); Assert.Greater(d.In(2).hp, d.In(1).hp); Assert.Greater(Moves(1), Moves(0)); Assert.Greater(Moves(2), Moves(1)); for (int w = 0; w < 3; w++) foreach (var p in d.In(w).patterns) foreach (var m in p.Split(' ')) Assert.IsNotNull(d.In(w).Move(m), m); }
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
