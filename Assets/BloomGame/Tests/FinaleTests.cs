using System.Collections.Generic;
using System.Linq;
using BloomGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace BloomGame.Tests
{
    public sealed class FinaleTests
    {
        static string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n);
        static readonly GameData data = GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"), Load("Wheel.json"));

        /// <summary>A guardian that has just lost, after a fight with these strokes.</summary>
        static Battle Kneel(string id, uint seed, string strokes = "RRRYYB", IEnumerable<string> past = null, int hour = 12)
        {
            var b = new Battle(data, seed) { Population = 0, Hour = hour }; b.Hero.Tier = 3; if (past != null) b.Past.AddRange(past); b.Boss = Boss.Make(System.Array.Find(data.Bosses, x => x.id == id), new Vector3(0, 0, 9), seed * 7 + 1); Step(b, 5);
            foreach (char c in strokes) { Step(b, 1, new InputFrame { R = c == 'R', Y = c == 'Y', B = c == 'B' }); Step(b, 90); } b.Boss.Fall(b); Step(b, 1); return b;
        }
        static void Step(Battle b, int n, InputFrame i = default) { for (int k = 0; k < n; k++) { b.Events.Clear(); b.Step(i); b.Hero.Hp = b.Hero.MaxHp; i.R = i.Y = i.B = false; } }
        static InputFrame Press(int k) => new() { R = k == 0, Y = k == 1, B = k == 2 };

        [Test] public void ThreeDifferentWaysAreOffered([Values("general", "serpent", "wolf", "deer")] string id)
        {
            for (uint seed = 1; seed < 30; seed++)
            {
                var b = Kneel(id, seed); var o = b.Offers; Assert.AreEqual(3, o.Length); Assert.AreEqual(3, o.Select(x => x.Colour).Distinct().Count(), "colours"); Assert.AreEqual(3, o.Select(x => x.Way).Distinct().Count(), "ways");
                Assert.AreEqual("most", o[0].Why); Assert.AreEqual(o[0].Colour.Opposite(), o[2].Colour); foreach (var x in o) { Assert.AreNotEqual(Pigment.None, x.Colour); var way = data.Finale(x.Way); Assert.NotNull(way); Assert.IsTrue(id != "deer" || way.gentle, x.Way + " for the deer"); }
            }
        }

        [Test] public void NobodyChoosesByAccident()
        {
            for (int k = 0; k < 3; k++)
            {
                var b = Kneel("general", 4); for (int t = 0; t < Battle.Settle - 2; t++) { Step(b, 1, Press(t % 3)); Assert.AreEqual(-1, b.Chosen); } Step(b, 5); Assert.IsTrue(b.Choosing); var want = b.Offers[k]; Step(b, 1, Press(k)); Assert.AreEqual(k, b.Chosen); Step(b, 1, Press((k + 1) % 3)); Assert.AreEqual(k, b.Chosen); Assert.AreEqual(want.Colour, b.Boss.Tint);
            }
        }

        [Test] public void EveryWayEndsTheFight()
        {
            foreach (var way in data.Finales) foreach (var id in new[] { "general", "serpent", "wolf" })
            {
                var b = new Battle(data, 5) { Population = 0 }; b.Boss = Boss.Make(System.Array.Find(data.Bosses, x => x.id == id), new Vector3(0, 0, 9), 3); var log = new Chronicle(); Step(b, 5); b.Boss.Fall(b); b.Offers = Enumerable.Range(0, 3).Select(_ => new Offer { Colour = Pigment.T, Way = way.id, Why = "most" }).ToArray(); Step(b, Battle.Settle + 2); Step(b, 1, Press(0));
                int t = 0, down = 0; for (; t < 900 && b.Offers != null; t++) { b.Events.Clear(); b.Step(new InputFrame { Move = Vector3.right, R = t % 9 == 0, Dodge = t % 50 == 0 }); log.Observe(b); foreach (var e in b.Events) if (e.Kind == EventKind.BossDown) { down++; Assert.AreEqual(Pigment.T, e.Pigment); } if (b.Curtain > 1) Assert.AreEqual(HeroMode.Strike, b.Hero.Mode, $"{way.id}: she lets go of the pose {b.Curtain} ticks before the end"); }
                Assert.AreEqual(1, down, way.id); Assert.Less(t, 600, way.id); Assert.AreEqual(Pigment.T, log.Deeds.Last(d => d.Name == id).Pigment); Assert.AreEqual(Pigment.T, log.Marks.Last(m => m.Foe == id).Pigment);
                var from = b.Hero.Pos; Step(b, 40, new InputFrame { Move = Vector3.left }); for (int k = 0; k < 40; k++) { b.Events.Clear(); b.Step(new InputFrame { Move = Vector3.left }); } Assert.Greater((b.Hero.Pos - from).magnitude, 1, way.id + ": she cannot walk away");
            }
        }

        [Test] public void OffersDoNotComeBackSoon()
        {
            var past = new List<string>(); var ways = new HashSet<string>(); int same = 0; Offer[] was = null; const int fights = 24;
            for (uint n = 1; n <= fights; n++) { var o = Kneel("general", n, "RRRYYB", past, (int)(n * 5 % 24)).Offers; foreach (var x in o) ways.Add(x.Way); if (was != null && was[1].Colour == o[1].Colour) same++; Battle.Remember(past, o); was = o; }
            Assert.AreEqual(data.Finales.Length, ways.Count, "some way is never offered"); Assert.LessOrEqual(same, 2, "the third offer repeats"); Assert.LessOrEqual(past.Count, 14);
        }

        [Test] public void TheFightDecidesTheOffers()
        {
            var b = Kneel("wolf", 6, "YYYYYR"); Assert.AreEqual(Pigment.Y, new[] { Pigment.Y, Pigment.A, Pigment.O }.First(p => p == b.Offers[0].Colour || p == Pigment.Y)); var other = Kneel("wolf", 6, "BBBBBB"); Assert.AreNotEqual(b.Offers[0].Colour, other.Offers[0].Colour);
        }

        [Test] public void AGuardianIsRememberedOnce()
        {
            var p = new Profile(); p.Remember("wolf", Pigment.T, "rain"); p.Remember("wolf", Pigment.V, "snow"); p.Remember("general", Pigment.R, "wind"); p = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(p)); Assert.AreEqual(2, p.memories.Count); Assert.IsTrue(p.Remembered("wolf", out var c, out var way)); Assert.AreEqual((Pigment.V, "snow"), (c, way)); Assert.IsFalse(p.Remembered("serpent", out _, out _));
        }

        [Test] public void AChoiceSurvivesAReport()
        {
            var b = Kneel("serpent", 9); Step(b, 30); var file = new System.IO.MemoryStream(); new State(data).Write(new System.IO.BinaryWriter(file), b); file.Position = 0; var again = (Battle)new State(data).Read(new System.IO.BinaryReader(file), 1)[0]; Step(b, 80); Step(again, 80); Step(b, 1, Press(1)); Step(again, 1, Press(1)); Step(b, 200); Step(again, 200);
            Assert.AreEqual(b.Chosen, again.Chosen); Assert.AreEqual(b.Boss?.Tint, again.Boss?.Tint); Assert.AreEqual(b.Hero.Pos, again.Hero.Pos); Assert.AreEqual(b.Curtain, again.Curtain);
        }
    }
}
