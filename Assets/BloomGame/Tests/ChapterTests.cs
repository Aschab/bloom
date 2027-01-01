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
        static Plan Map(int chapter, uint seed) => new(WorldDef.Parse(Load("World.json")).chapters[chapter], seed, Data());

        [TestCase(1u)] [TestCase(2u)]
        public void ABotCanFinishARun(uint seed)
        {
            var log = new Chronicle(); log.Count("chapter", 1); var way = WorldDef.Parse(Load("World.json")).Route(seed); CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, way); for (int k = 0; k < 3; k++) { Play(way[k], k, seed, log); log = Chronicle.FromJson(log.ToJson()); }
            var kit = PaintingKit.Parse(Load("Painting.json")); var art = new[] { "Paper", "Wolf", "Serpent", "Temple", "Girl_Back" }.Select(n => new ArtInfo { Name = n, Aspect = 1.4f }).ToArray(); CollectionAssert.IsSubsetOf(new[] { "general", "serpent", "wolf" }, log.Deeds.Select(d => d.Name));
            var p = Composer.Compose(log, kit, art, seed); var open = p.ops.Where(o => o.stage == Stage.Stroke).Aggregate(0, (m, o) => m | o.part); foreach (var o in p.ops.Where(o => o.part > 0 && o.stage == Stage.Picture)) Assert.IsTrue((open & 1 << (o.part - 1)) != 0, o.subject + " was beaten but stays blank"); CollectionAssert.IsSubsetOf(new[] { "Wolf", "Serpent", "Temple" }, p.ops.Where(o => o.part > 0 && o.stage == Stage.Picture).Select(o => o.subject));
        }

        static void Play(int chapter, int stage, uint seed, Chronicle log)
        {
            var b = new Battle(Data(), seed); var c = new Chapter(Map(chapter, seed)); var bot = new Bot(); c.Enter(b, stage); var when = new List<string>(); int hurt = 0, most = 0; float yaw = 0;
            for (int t = 0; t < 60 * 60 * 25 && !c.Finished; t++)
            {
                b.Events.Clear(); yaw = Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f); b.Step(bot.Next(b, yaw, c)); log.Observe(b); c.Step(b); most = Mathf.Max(most, b.Count); foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt) hurt++;
                foreach (var n in c.News) if (n.Kind is NewsKind.Done or NewsKind.Boss) when.Add($"{n.Site.Def.id}.{n.Kind} {t / 3600}:{t / 60 % 60:00}");
                b.Hero.Hp = Mathf.Max(b.Hero.Hp, 400);      // this checks the course of the chapter, not the difficulty
            }
            Debug.Log($"{c.Def.id} {seed}: {string.Join(", ", when)}; kills {b.Kills}, times hurt {hurt}, ink {b.Harvest:0}, most soldiers {most}"); Assert.IsTrue(c.Finished, string.Join(", ", when) + " stuck at " + (c.Active?.Def.id ?? "nothing") + " " + b.Hero.Pos);
            Assert.Greater(b.Harvest, 150);
        }

        [Test] public void AMapIsTheSameForTheSameRunAndNewForTheNext([Values(0, 1, 2)] int chapter)
        {
            string Where(Plan p) => string.Join(" ", p.Sites.Select(s => $"{s.id}:{s.x:0.0},{s.z:0.0}")) + string.Join(" ", p.Props.Select(o => $"{o.id}{o.x:0.00},{o.z:0.00}")); Assert.AreEqual(Where(Map(chapter, 5)), Where(Map(chapter, 5))); Assert.AreNotEqual(Where(Map(chapter, 5)), Where(Map(chapter, 6)));
            var english = Load("English.csv"); for (uint seed = 1; seed < 30; seed++)
            {
                var p = Map(chapter, seed); Assert.AreEqual(p.Def.colours.Length + p.Def.hidden.Length + 1, p.Sites.Length); CollectionAssert.AllItemsAreUnique(p.Sites.Select(s => s.id));
                foreach (var k in p.Def.camps) Assert.Greater(p.Banks.Dry(new Vector3(k.x, 0, k.z)), 8, $"the camp at {k.x},{k.z} stands in the river"); foreach (var s in p.Sites) Assert.Greater(p.Banks.Dry(s.Pos), 3, s.id + " is in the river");
                foreach (var s in p.Sites) { Assert.Less(Mathf.Abs(s.x), p.Def.halfX); Assert.Less(Mathf.Abs(s.z), p.Def.halfZ); var at = s.Pos; if (s.kind != "well") Assert.Less((p.Walls.Push(at) - at).magnitude, .01f, $"seed {seed}: something stands on {s.id}"); if (s.id != "gate" && s.kind is "banner" or "well" or "tree") Assert.Greater(p.Wet(new Vector2(s.x, s.z)), 1, $"seed {seed}: {s.id} is under water"); }
            }
            var d = Map(chapter, 1).Def; foreach (var key in new[] { "chapter." + d.id, "story." + d.id, "aim." + d.quest + "s", "aim." + d.quest + "s.hint", "aim." + d.gate.kind, "aim." + d.gate.kind + ".hint", "open." + d.gate.kind }) Assert.IsTrue(english.Contains("\n" + key + ","), "no text for " + key);
        }

        [Test] public void EveryColourOnTheWheelWorksAndIsPaidOnce()
        {
            var d = Data(); var english = Load("English.csv"); foreach (var n in d.Nodes) { var ids = Enumerable.Repeat(n.id, n.cost.Length).ToArray(); Assert.DoesNotThrow(() => d.With(ids), n.id); foreach (var end in new[] { "", ".text" }) Assert.IsTrue(english.Contains("\nnode." + n.id + end + ","), "no text for " + n.id); }
            Assert.Greater(d.With(new[] { "R.a" }).Stain.bleed, d.Stain.bleed); Assert.Greater(d.With(new[] { "O.boost" }).Gift.Damage[(int)Pigment.O], 1); Assert.AreEqual(1, d.With(new[] { "O.boost" }).Gift.Damage[(int)Pigment.R]);
            var p = new Profile { ink = 5000 }; NodeDef a = d.Nodes.First(n => n.id == "R.a"), b = d.Nodes.First(n => n.id == "R.b"); Assert.AreEqual(a.cost[0], p.Price(a)); Assert.IsTrue(p.Take(a, d.Nodes)); int second = p.Price(b); Assert.Greater(second, b.cost[0], "the next one costs more"); Assert.IsTrue(p.Take(b, d.Nodes)); float left = p.ink; Assert.AreEqual(5000 - a.cost[0] - second, left); CollectionAssert.AreEqual(new[] { "R.b" }, p.InUse);
            Assert.IsTrue(p.Take(a, d.Nodes)); Assert.AreEqual(left, p.ink); CollectionAssert.AreEqual(new[] { "R.a" }, p.InUse); Assert.IsTrue(p.Take(a, d.Nodes)); CollectionAssert.IsEmpty(p.InUse); Assert.AreEqual(left, p.ink);
        }

        [Test] public void OneInkAndOneStyleOfAColourAtATime()
        {
            var d = Data(); var p = new Profile { ink = 1e5f, beaten = new List<string> { "general:0", "serpent:0", "wolf:0" } }; NodeDef N(string id) => d.Nodes.First(n => n.id == id); foreach (var id in new[] { "R.a", "R.sun", "Y.lotus", "R.dash", "R.tremor", "O.a", "O.splash", "wings" }) Assert.IsTrue(p.Take(N(id), d.Nodes), id); CollectionAssert.AreEquivalent(new[] { "R.a", "Y.lotus", "R.dash", "R.tremor", "O.splash", "wings" }, p.InUse);
            var use = d.With(p.InUse); Assert.AreEqual("R.tremor", use.Gift.Style[(int)Pigment.R].id); Assert.AreEqual(1, use.Gift.Wings); Assert.AreEqual(0, d.Gift.Wings); p.ink = 0; Assert.IsFalse(p.Take(N("wings"), d.Nodes), "bought without ink"); Assert.IsFalse(p.Take(N("R.dash"), d.Nodes), "a move is not put away");
            p.free = true; Assert.IsTrue(p.Take(N("wings"), d.Nodes), "unlocked, but not free"); Assert.AreEqual(0, p.ink); Assert.AreEqual(3, p.Learned); Assert.AreEqual(1, p.tier); p.free = false; Assert.IsFalse(p.Take(N("life"), d.Nodes)); Assert.AreEqual(1, p.Learned);
        }

        [Test] public void GuardiansOpenTheWheel()
        {
            var d = Data(); var english = Load("English.csv"); var p = new Profile { ink = 1e6f }; NodeDef N(string id) => d.Nodes.First(n => n.id == id); foreach (var n in d.Nodes) if (n.after != "") Assert.IsTrue(english.Contains("\nafter." + n.after.Replace(':', '.') + ","), n.after); foreach (var c in Pigments.Primaries) Assert.IsTrue(d.Nodes.Any(n => n.Pigment == c && !p.Shut(n)));
            Assert.IsTrue(p.Shut(N("R.cyclone"))); Assert.IsFalse(p.Take(N("R.cyclone"), d.Nodes)); Assert.AreEqual(1e6f, p.ink); Assert.Greater(p.Beat("general", 0, d.Nodes), 0); Assert.AreEqual(0, p.Beat("general", 0, d.Nodes)); Assert.IsTrue(p.Take(N("R.cyclone"), d.Nodes));
            p.Beat("wolf", 0, d.Nodes); Assert.IsTrue(p.Beaten("wolf")); Assert.IsFalse(p.Beaten("wolf:2")); Assert.IsTrue(p.Shut(N("R.summit"))); p.Beat("wolf", 2, d.Nodes); p.Beat("wolf", 0, d.Nodes); Assert.IsTrue(p.Beaten("wolf:2"), "an easier wash must not take back what a harder one gave"); Assert.IsFalse(p.Shut(N("R.summit")));
            Assert.IsTrue(p.Shut(N("W.b"))); p.free = true; Assert.IsFalse(p.Shut(N("W.b"))); var old = new Profile { memories = new List<string> { "deer:W:tide", "general:P:dusk" }, owned = new List<string> { "R.summit" } }; old.Tidy(d.Nodes); CollectionAssert.AreEqual(new[] { "general:0" }, old.beaten); Assert.IsFalse(old.Shut(N("R.summit")), "owned things stay");
        }

        [Test] public void AnOldProfileKeepsItsWorth() { var d = Data(); var p = new Profile { ink = 10, chapters = 1, owned = new List<string> { "memory", "R.a", "gone" }, off = new List<string> { "gone" } }; p.Tidy(d.Nodes); Assert.AreEqual(910, p.ink); CollectionAssert.AreEquivalent(new[] { "R.a", "wings" }, p.owned); CollectionAssert.IsEmpty(p.off); }

        [Test] public void AContinuedChapterRemembersWhatWasDone()
        {
            var b = new Battle(Data(), 3); var c = new Chapter(Map(1, 3)); c.Load(new[] { "well1", "well0" }); c.Enter(b); Assert.IsTrue(c.Arrived); Assert.AreEqual(2, c.Done); Assert.AreEqual(SiteState.Open, c["well2"].State); Assert.AreEqual(SiteState.Open, c.Gate.State); Assert.AreEqual(3, b.Hero.Tier);
            var log = new Chronicle(); log.Do("general", Pigment.Y, Vector3.one); log.Marks.Add(new Mark { Tick = 5, Pigment = Pigment.R, Weight = 9, Foe = "general" }); log.Count("kills", 7); var back = Chronicle.FromJson(log.ToJson()); Assert.AreEqual("general", back.Deeds[0].Name); Assert.AreEqual("general", back.Marks[0].Foe); Assert.AreEqual(7, back["kills"]);
        }

        /// <summary>With a seed in which every situation comes up that a lesson waits for.</summary>
        [Test] public void TabiStopsForEachThingOnceAndWaitsForTheRightButton()
        {
            var known = new List<string>(); var hints = new HashSet<string>(); var english = Load("English.csv"); var stops = new List<string>(); int from = 0, last = -999; var pupil = new Bot(); bool Said(string key) => english.Contains("\n" + key + ",");
            for (int chapter = 0; chapter < 3; chapter++)
            {
                var b = new Battle(chapter == 2 ? Data().With(new[] { "wings" }) : Data(), 6); var c = new Chapter(Map(chapter, 6)); c.Enter(b); var t = new Teacher(known, new List<string>()); float yaw = 0;
                for (int k = 0; k < 60 * 60 * 14 && !c.Finished; k++)
                {
                    if (t.Now != null) { Assert.IsTrue(Said("learn." + t.Now.Id), t.Now.Id); Assert.IsTrue(Said("learn." + t.Now.Id + ".text"), t.Now.Id); Assert.IsTrue(t.Now.Told || Said("learn." + t.Now.Id + ".try"), t.Now.Id); } if (t.Tip != null && hints.Add(t.Tip)) Assert.IsTrue(Said(t.Tip), "no text for " + t.Tip); if (b.Boss is { Dead: false }) Assert.IsFalse(t.Frozen || t.Now != null, "a lesson during a guardian");
                    if (t.Reading) { stops.Add(t.Now.Id); Assert.IsTrue(t.Now.Here || t.Now.Moment != null || k - last > 50, stops[^1] + " came right after another card"); last = k; Assert.IsFalse(t.Offer(new InputFrame { R = true, Dodge = true }), "the card closed by itself"); t.Read(); Assert.IsFalse(t.Reading); continue; }
                    var i = pupil.Learn(t, b, yaw, c); yaw = i.CameraYaw == yaw ? Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f) : i.CameraYaw; i.CameraYaw = yaw;
                    if (t.Holding) { Assert.IsFalse(t.Offer(new InputFrame { CameraYaw = yaw }), t.Now.Id + " let an empty input through"); if (!t.Offer(i)) continue; }
                    b.Events.Clear(); b.Step(i); c.Step(b); t.Step(b, c); b.Hero.Hp = Mathf.Max(b.Hero.Hp, 400);
                }
                CollectionAssert.AllItemsAreUnique(stops.Skip(from), "a card opened twice in one chapter"); from = stops.Count; last = -999;
            }
            Debug.Log("Tabi taught " + string.Join(" ", known) + "; stopped for " + string.Join(" ", stops)); CollectionAssert.AllItemsAreUnique(known); Assert.Greater(hints.Count, 5); CollectionAssert.AreEqual(Teacher.Basics, known.Take(2)); CollectionAssert.IsSubsetOf(new[] { "dodge", "black", "smoke", "banner", "ink", "mix", "well", "third", "tree" }, known);
        }
    }
}
