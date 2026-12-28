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
        static GameData Data() => GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"));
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
        }

        [Test] public void EveryCardWorksAndSavesByName()
        {
            var d = Data(); var ids = d.Cards.Select(c => c.id).Concat(d.Techs.Select(t => "tech." + t.id)).Concat(d.Evos.Select(e => "evo." + e.id)).Append("keep.G").ToList(); foreach (var id in ids) { var b = new Build(d); Assert.DoesNotThrow(() => b.Take(id), id); }
            foreach (var t in d.Techs) Assert.AreEqual(2, d.Evos.Count(e => e.id.StartsWith(t.id + ".")), t.id); foreach (var e in d.Evos) Assert.IsNotNull(d.Tech(e.id[..e.id.IndexOf('.')]), e.id);
            var english = Load("English.csv"); foreach (var id in ids.Where(i => !i.StartsWith("keep."))) { string key = id.Contains('.') ? id : "upgrade." + id; Assert.IsTrue(english.Contains("\n" + key + ","), "no name for " + key); Assert.IsTrue(english.Contains("\neffect." + id + ","), "no text for effect." + id); }
        }

        [Test] public void OffersNeverReroll() { var b = new Build(Data()); foreach (var k in new[] { "regular", "technique", "evolution", "masterpiece" }) CollectionAssert.AreEqual(b.Offer(k, 5), b.Offer(k, 5)); }

        [Test] public void AContinuedChapterRemembersWhatWasDone()
        {
            var b = new Battle(Data(), 3); var c = new Chapter(Valley(), 3); c.Load(new[] { "bridge", "west" }); c.Enter(b); Assert.IsTrue(c.Arrived); Assert.AreEqual(1, c.Wells); Assert.AreEqual(SiteState.Open, c["river"].State); Assert.AreEqual(SiteState.Hidden, c["lake"].State); Assert.AreEqual(0, c.Rewards.Count);
            var log = new Chronicle(); log.Do("general", Pigment.Y, Vector3.one); log.Marks.Add(new Mark { Tick = 5, Pigment = Pigment.R, Weight = 9, Foe = "general" }); log.Count("kills", 7); var back = Chronicle.FromJson(log.ToJson()); Assert.AreEqual("general", back.Deeds[0].Name); Assert.AreEqual("general", back.Marks[0].Foe); Assert.AreEqual(7, back["kills"]);
        }

        [Test] public void TheTutorialStopsForEveryControlAndEnds()
        {
            var b = new Battle(Data(), 4) { Population = 0 }; var t = new Tutorial(); var stops = new List<string>(); int step = 0; float yaw = 0; string held = ""; int since = 0;
            for (int k = 0; k < 60 * 240 && !t.Finished; k++)
            {
                var i = new InputFrame { CameraYaw = yaw }; string id = t.Now.Id;
                if (t.Frozen)
                {
                    if (stops.LastOrDefault() != id) stops.Add(id); var wrong = new InputFrame { CameraYaw = yaw }; Assert.IsFalse(t.Offer(ref wrong), id + " let an empty input through");
                    switch (id) { case "move": i.Move = Vector3.forward; break; case "look": yaw += 6; i.CameraYaw = yaw; break; case "green": i.G = true; break; case "blue": i.B = true; break; case "jump": i.Jump = true; break; case "dodge": i.Dodge = true; break; case "surf": i.Dodge = i.HoldDodge = true; break; case "goddess": i.Goddess = true; break; case "white": i.White = i.R = true; break; default: i.R = true; break; }
                    if (id == "look" && !t.Offer(ref i)) continue; if (id != "look") Assert.IsTrue(t.Offer(ref i), id); held = id; since = 0;
                }
                else
                {
                    since++; if (held == id) switch (id) { case "move": i.Move = Vector3.forward; break; case "look": yaw += 2; i.CameraYaw = yaw; break; case "red": i.R = since % 20 == 0; break; case "green": i.G = since % 20 == 0; break; case "blue": i.B = since % 20 == 0; break; case "mix": i.B = since == 20; i.R = since % 60 == 0; break; case "harmony": i.R = since % 60 == 0; i.G = since % 60 == 20; i.B = since % 60 == 40; break; case "jump": i.R = since == 10; i.Jump = since % 90 == 0; if (since % 90 == 10) i.R = true; break; case "surf": i.HoldDodge = true; i.Move = Hero.Dir(since * 3); break; }
                }
                b.Events.Clear(); b.Step(i); t.Step(b); step++;
            }
            Assert.IsTrue(t.Finished, "stuck at " + t.Now.Id + " after " + string.Join(" ", stops)); CollectionAssert.AreEqual(t.Lessons.Select(l => l.Id), stops); Debug.Log($"tutorial took {step / 60} s of play");
        }
    }
}
