using System.Collections.Generic;
using System.Linq;
using BloomGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace BloomGame.Tests
{
    public class ChapterTests
    {
        static string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n);
        static GameData Data() => GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"), Load("Wheel.json"));
        static ChapterDef Valley() => ChapterDef.Parse(Load("Valley.json"));

        [TestCase(1u)] [TestCase(2u)]
        public void ABotCanFinishTheChapter(uint seed)
        {
            var b = new Battle(Data(), seed); var c = new Chapter(Valley(), seed); var log = new Chronicle(); var bot = new Bot(); c.Enter(b); var when = new List<string>(); int hurt = 0; float yaw = 0;
            for (int t = 0; t < 60 * 60 * 30 && !c.Finished; t++)
            {
                b.Events.Clear(); yaw = Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f); b.Step(bot.Next(b, yaw, c)); log.Observe(b); c.Step(b); foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt) hurt++;
                foreach (var n in c.News) if (n.Kind is NewsKind.Done or NewsKind.Boss) when.Add($"{n.Site.Def.id}.{n.Kind} {t / 3600}:{t / 60 % 60:00}");
                while (c.Rewards.Count > 0) { var s = c.Rewards.Dequeue(); var o = b.Build.Offer(s.Def.reward, c.RewardSeed(s)); Assert.AreEqual(3, o.Distinct().Count()); b.Hero.Take(o[t % 3]); }
                b.Hero.Hp = Mathf.Max(b.Hero.Hp, 400);      // this checks the course of the chapter, not the difficulty
            }
            Debug.Log($"seed {seed}: {string.Join(", ", when)}; kills {b.Kills}, times hurt {hurt}, cards {string.Join(" ", b.Build.Taken)}"); Assert.IsTrue(c.Finished, string.Join(", ", when) + " stuck at " + (c.Active?.Def.id ?? "nothing") + " " + b.Hero.Pos);
            CollectionAssert.IsSubsetOf(new[] { "general", "serpent", "wolf" }, log.Deeds.Select(d => d.Name));
            var kit = PaintingKit.Parse(Load("Painting.json")); var art = new[] { "Paper", "Wolf", "Serpent", "Temple", "Girl_Back" }.Select(n => new ArtInfo { Name = n, Aspect = 1.4f }).ToArray(); log.Count("chapter", 1);
            var p = Composer.Compose(log, kit, art, seed); var open = p.ops.Where(o => o.stage == Stage.Stroke).Aggregate(0, (m, o) => m | o.part); foreach (var o in p.ops.Where(o => o.part > 0 && o.stage == Stage.Picture)) Assert.IsTrue((open & 1 << (o.part - 1)) != 0, o.subject + " was beaten but stays blank"); CollectionAssert.IsSubsetOf(new[] { "Wolf", "Serpent", "Temple" }, p.ops.Where(o => o.part > 0 && o.stage == Stage.Picture).Select(o => o.subject));
        }

        [Test] public void EveryCardWorksAndSavesByName()
        {
            var d = Data(); var ids = d.Cards.Select(c => c.id).Concat(d.Evos.Select(e => "evo." + e.id)).Append("keep.Y").ToList(); foreach (var id in ids) { var b = new Build(d); Assert.DoesNotThrow(() => b.Take(id), id); }
            foreach (var p in Pigments.Primaries) Assert.GreaterOrEqual(d.Evos.Count(e => e.Pigment == p), 2, p.ToString());
            var english = Load("English.csv"); foreach (var id in ids.Where(i => !i.StartsWith("keep."))) { string key = id.Contains('.') ? id : "upgrade." + id; Assert.IsTrue(english.Contains("\n" + key + ","), "no name for " + key); Assert.IsTrue(english.Contains("\neffect." + id + ","), "no text for effect." + id); }
        }

        [Test] public void EveryColourOnTheWheelWorksAndIsPaidOnce()
        {
            var d = Data(); var english = Load("English.csv"); foreach (var n in d.Nodes) { var ids = Enumerable.Repeat(n.id, n.cost.Length).ToArray(); Assert.DoesNotThrow(() => d.With(ids), n.id); foreach (var end in new[] { "", ".text" }) Assert.IsTrue(english.Contains("\nnode." + n.id + end + ","), "no text for " + n.id); }
            Assert.Greater(d.With(new[] { "R.a" }).Stain.bleed, d.Stain.bleed); Assert.Greater(d.With(new[] { "O.boost" }).Gift.Damage[(int)Pigment.O], 1); Assert.AreEqual(1, d.With(new[] { "O.boost" }).Gift.Damage[(int)Pigment.R]);
            var p = new Profile { ink = 500 }; NodeDef a = d.Nodes.First(n => n.id == "R.a"), b = d.Nodes.First(n => n.id == "R.b"); Assert.IsTrue(p.Take(a)); Assert.IsTrue(p.Take(b)); float left = p.ink; Assert.AreEqual(500 - a.cost[0] - b.cost[0], left); CollectionAssert.AreEqual(new[] { "R.b" }, p.InUse);
            Assert.IsTrue(p.Take(a)); Assert.AreEqual(left, p.ink); CollectionAssert.AreEqual(new[] { "R.a" }, p.InUse); Assert.IsFalse(p.Take(d.Nodes.First(n => n.id == "memory"))); Assert.AreEqual(left, p.ink);
        }

        [Test] public void OffersNeverReroll() { var b = new Build(Data()); foreach (var k in new[] { "regular", "technique", "evolution", "masterpiece" }) CollectionAssert.AreEqual(b.Offer(k, 5), b.Offer(k, 5)); }

        [Test] public void AContinuedChapterRemembersWhatWasDone()
        {
            var b = new Battle(Data(), 3); var c = new Chapter(Valley(), 3); c.Load(new[] { "flagred", "flagblue", "bridge", "west" }); c.Enter(b); Assert.IsTrue(c.Arrived); Assert.AreEqual(1, c.Wells); Assert.AreEqual(SiteState.Open, c["river"].State); Assert.AreEqual(SiteState.Hidden, c["lake"].State); Assert.AreEqual(0, c.Rewards.Count);
            var log = new Chronicle(); log.Do("general", Pigment.Y, Vector3.one); log.Marks.Add(new Mark { Tick = 5, Pigment = Pigment.R, Weight = 9, Foe = "general" }); log.Count("kills", 7); var back = Chronicle.FromJson(log.ToJson()); Assert.AreEqual("general", back.Deeds[0].Name); Assert.AreEqual("general", back.Marks[0].Foe); Assert.AreEqual(7, back["kills"]);
        }

        [Test] public void TabiTeachesEachThingOnceAndWaitsForTheRightButton()
        {
            var b = new Battle(Data(), 4); var c = new Chapter(Valley(), 4); c.Enter(b); var known = new List<string>(); var t = new Teacher(known, new List<string>()); var pupil = new Bot(); var stops = new List<string>(); float yaw = 0; var english = Load("English.csv");
            for (int k = 0; k < 60 * 60 * 14 && !c.Finished; k++)
            {
                if (t.Now != null) { Assert.IsTrue(english.Contains("\nlearn." + t.Now.Id + ","), t.Now.Id); Assert.IsTrue(english.Contains("\nlearn." + t.Now.Id + ".text,"), t.Now.Id); } if (t.Tip != null) Assert.IsTrue(english.Contains("\n" + t.Tip + ","), "no text for " + t.Tip);
                var i = pupil.Learn(t, b, yaw, c); yaw = i.CameraYaw == yaw ? Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f) : i.CameraYaw; i.CameraYaw = yaw;
                if (t.Frozen) { if (stops.LastOrDefault() != t.Now.Id) stops.Add(t.Now.Id); Assert.IsFalse(t.Offer(new InputFrame { CameraYaw = yaw }), t.Now.Id + " let an empty input through"); if (!t.Offer(i)) continue; }
                b.Events.Clear(); b.Step(i); c.Step(b); t.Step(b, c); b.Hero.Hp = Mathf.Max(b.Hero.Hp, 400); while (c.Rewards.Count > 0) { var s = c.Rewards.Dequeue(); b.Hero.Take(b.Build.Offer(s.Def.reward, c.RewardSeed(s))[0]); }
            }
            Debug.Log("Tabi taught " + string.Join(" ", known) + "; stopped for " + string.Join(" ", stops)); CollectionAssert.AllItemsAreUnique(known); CollectionAssert.AreEqual(Teacher.Basics, known.Take(5)); CollectionAssert.IsSubsetOf(new[] { "dodge", "black", "banner", "ink", "mix", "well", "tree" }, known);
        }
    }
}
