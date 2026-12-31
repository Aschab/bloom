using System.Collections.Generic;
using System.Linq;
using BloomGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace BloomGame.Tests
{
    public sealed class PrologueTests
    {
        static string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n);
        static readonly GameData data = GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"), Load("Wheel.json"));
        static readonly Plan plan = new(WorldDef.Parse(Load("World.json")).prologue, 7, data);
        static (Prologue p, Battle b) Wake() { var b = new Battle(data, 7) { Population = 0 }; plan.Shape(b); b.Hero.Pos = new Vector3(plan.Def.startX, 0, plan.Def.startZ); b.Hero.Palette = 0; return (new Prologue(plan), b); }

        /// <summary>One tick, as the game does it. A line is read in two seconds.</summary>
        static void Tick(Prologue p, Battle b, InputFrame i, ref int reading, List<string> said) { b.Events.Clear(); b.Step(p.Filter(i, b)); p.Step(b); if (p.Lines.Count > 0 && ++reading > 120) { said.Add(p.Lines.Peek()); p.Heard(); reading = 0; } }

        [Test] public void EveryOrderOfThePigmentsLeadsToTheEnd([Values("BYR", "BRY", "YBR", "YRB", "RBY", "RYB")] string order)
        {
            var (p, b) = Wake(); var bot = new Bot(); int reading = 0, t = 0; var said = new List<string>(); var beats = new List<string>(); var cues = new Dictionary<string, int>(); Beat was = Beat.Dark;
            for (; t < 60 * 60 * 7 && p.Beat != Beat.Done; t++) { Tick(p, b, bot.Dream(p, b, b.Hero.Yaw, order), ref reading, said); foreach (var c in p.Cues) cues[c] = cues.GetValueOrDefault(c) + 1; if (p.Beat != was) { beats.Add($"{p.Beat} {t / 60}"); was = p.Beat; } Assert.Greater(b.Hero.Hp, 0); }
            Debug.Log($"{order}: {string.Join(", ", beats)}; {said.Count} lines; {string.Join(" ", cues.Select(c => c.Key + ":" + c.Value))}"); Assert.AreEqual(Beat.Done, p.Beat, $"stuck in {was} at {b.Hero.Pos}, scene '{p.Scene}', got {p.Got} did {p.Did}");
            foreach (var c in new[] { "got R", "got Y", "got B", "did R", "did Y", "did B", "wash", "shed", "touch" }) Assert.AreEqual(1, cues[c], c); Assert.AreEqual(said.Count, said.Distinct().Count(), "a line was said twice"); Assert.GreaterOrEqual(said.Count, 28, string.Join(" ", said)); Assert.AreEqual(1, cues["blots"]);
        }

        [Test] public void AScenePassesOverToTheSameWorldWhenItIsSkipped()
        {
            var (p, b) = Wake(); var bot = new Bot(); int reading = 0, t = 0; var said = new List<string>(); for (; t < 60 * 60 * 7 && p.Beat != Beat.Done; t++) { Tick(p, b, bot.Dream(p, b, b.Hero.Yaw, "YBR"), ref reading, said); if (p.Busy && p.SceneT == 20) { p.Skip(b); Assert.IsFalse(p.Busy); } } Assert.AreEqual(Beat.Done, p.Beat); Assert.IsTrue(p.Armed); Assert.AreEqual(7, p.Got); Assert.AreEqual(7, p.Did);
        }

        [Test] public void TheLightsWaitUntilTabiHasSaidThatSomethingIsMissing()
        {
            var (p, b) = Wake(); var bot = new Bot(); int reading = 0; var said = new List<string>(); for (int t = 0; t < 60 * 60 * 3 && p.Lights == 0; t++) Tick(p, b, bot.Dream(p, b, b.Hero.Yaw, "BYR"), ref reading, said); Assert.Greater(p.Lights, 0); Assert.Contains("intro.brush.03", said); Assert.AreEqual(0, p.Got);
        }

        /// <summary>Before the deer with everything she needs. Play: what the player presses, given the tick.</summary>
        static (Prologue p, Battle b, List<string> said) Lesson(int ticks, System.Func<Prologue, Battle, int, InputFrame> play)
        {
            var (p, b) = Wake(); p.Load(7, 7, b); int reading = 0; var said = new List<string>(); for (int t = 0; t < 60 * 60 && p.Beat != Beat.Fight; t++) Tick(p, b, new InputFrame { Move = Vector3.forward }, ref reading, said);
            for (int t = 0; t < ticks && p.Drill; t++) { var i = play(p, b, t); if (p.Waits && !p.Offer(i)) continue; Tick(p, b, i, ref reading, said); } return (p, b, said);
        }

        [Test] public void TheDeerKeepsRunningAndEveryWoundIsMended()
        {
            var (p, b, said) = Lesson(60 * 40, (_, _, _) => default); Assert.IsTrue(p.Drill); Assert.GreaterOrEqual(p.Missed, 4); Assert.IsTrue(p.Waits, "the world does not wait for her"); Assert.Contains("intro.help.01", said); Assert.Contains("intro.help.02", said); Assert.AreEqual(b.Hero.MaxHp, b.Hero.Hp, 1); Assert.AreEqual(0, b.Count);
        }

        [Test] public void OneCounterEndsTheLesson()
        {
            var (p, b, said) = Lesson(60 * 60, (p, b, t) => new InputFrame { Dodge = p.Waits, R = b.Hero.Ink > 0 && b.Tick - b.Hero.Evaded > 200 }); Assert.IsFalse(p.Drill, "after waiting three seconds with a loaded brush the counter found nobody"); Assert.AreEqual(6, b.Count); Assert.Less(p.Deer.Share, 1);
        }

        [Test] public void NothingHappensToSomeoneWhoStandsStill() { var (p, b) = Wake(); int r = 0; var said = new List<string>(); for (int t = 0; t < 3600; t++) Tick(p, b, default, ref r, said); Assert.AreEqual(Beat.Dark, p.Beat); Assert.AreEqual("move", p.Hint); Assert.IsEmpty(said); }

        [Test] public void NobodyLeavesTheClearingAndItsPaths([Values(0, 2, 4, 7)] int did)
        {
            var (p, b) = Wake(); p.Load(did, did, b); var r = new Rng((uint)did + 5); int reading = 0, shut = 0; var said = new List<string>(); for (int k = 0; k < plan.Roads.Length; k++) if (!p.Open(plan.Def.roads[k].when)) shut |= 1 << k; Assert.AreEqual(3, shut & 3, "the trail behind her is still open"); float yaw = 0, far = 0;
            for (int t = 0; t < 60 * 90 && !p.Busy; t++) { if (t % 80 == 0) yaw = r.Range(0f, 360f); Tick(p, b, new InputFrame { Move = Hero.Dir(yaw), Dodge = t % 50 == 0, HoldDodge = t % 400 < 200, Jump = t % 130 == 0 }, ref reading, said); far = Mathf.Max(far, plan.Room(new Vector2(b.Hero.Pos.x, b.Hero.Pos.z), shut)); } Assert.Less(far, .3f);
        }

        [Test] public void APlaceStaysClosedUntilItsPigmentIsUsed([Values(Pigment.R, Pigment.Y, Pigment.B)] Pigment c)
        {
            var (p, b) = Wake(); int bit = c == Pigment.R ? 1 : c == Pigment.Y ? 2 : 4; p.Load(bit, 0, b); Assert.AreEqual(c, p.Task, "nothing to do"); Assert.IsTrue(p.Target(0, out _)); var glade = plan.Def.glades[c == Pigment.B ? 2 : c == Pigment.Y ? 3 : 4]; var at = new Vector2(glade.x, glade.z); int r = Prologue.Road(c), reading = 0; var said = new List<string>();
            Assert.IsFalse(p.Open(plan.Def.roads[r].when)); Assert.IsFalse(p.Open(plan.Def.roads[r + 1].when)); var rng = new Rng(9); float yaw = 0; for (int t = 0; t < 60 * 40; t++) { if (t % 70 == 0) yaw = rng.Range(0f, 360f); Tick(p, b, new InputFrame { Move = Hero.Dir(yaw), Dodge = c != Pigment.B && t % 60 == 0 }, ref reading, said); if (p.Knows(c)) break; Assert.Less((new Vector2(b.Hero.Pos.x, b.Hero.Pos.z) - at).magnitude, glade.r + .4f, "she walked off"); }
        }

        [Test] public void HoldingTheButtonIsEnoughToRideTheStream([Values(true, false)] bool steers, [Values(0, 40)] int waits)
        {
            var (p, b) = Wake(); p.Load(4, 0, b); int reading = 0, began = -1; var said = new List<string>(); bool held = false;
            for (int t = 0; t < 60 * 15 && !p.Knows(Pigment.B); t++) { if (p.Current && began < 0) began = t; bool hold = began >= 0 && t >= began + waits, press = hold && !held; held = hold; Tick(p, b, new InputFrame { B = t == 30, Dodge = press, HoldDodge = hold, Move = hold && steers ? Vector3.left : Vector3.zero }, ref reading, said); }
            Assert.IsTrue(p.Current, "no stream"); Assert.IsTrue(p.Knows(Pigment.B), $"stands at {b.Hero.Pos}, {b.Hero.Mode}");
        }

        [Test] public void ASaveWithSeveralUnusedPigmentsGoesOnToTheDeer()
        {
            var (p, b) = Wake(); p.Load(7, 0, b); Assert.AreEqual(Pigment.None, p.Task); int reading = 0; var said = new List<string>(); for (int t = 0; t < 120 && p.Beat == Beat.Paths; t++) Tick(p, b, new InputFrame { Move = Vector3.forward }, ref reading, said); Assert.AreEqual(Beat.Deer, p.Beat);
        }

        [Test] public void EveryWayHomeIsBarredAtBothEndsAndLeadsBack()
        {
            var (p, _) = Wake(); foreach (var c in Pigments.Primaries) { int r = Prologue.Road(c); Assert.Greater(p.Length(r), 130, "the path is short"); Assert.AreEqual("!" + c, plan.Def.roads[r].when); Assert.AreEqual(2, p.Gates.Count(g => g.When == c.ToString()), "gates of " + c); var end = plan.Roads[r + 1][^1]; Assert.Less(plan.Room(end, 1 << r + 1), 0, "leads nowhere"); }
            foreach (var o in plan.Props) if (o.r > 1) Assert.Greater(plan.Room(new Vector2(o.x, o.z)), -o.r, $"{o.id} at {o.x},{o.z} stands in the way");
        }

        [Test] public void AStrokeWithoutItsPigmentIsDry()
        {
            var b = new Battle(data, 3) { Population = 0, Peaceful = true }; b.Hero.Palette = Prologue.Bit(Pigment.Y); b.SpawnBlock(new Vector3(0, 0, 3), 180, "Ashigaru 4", 1, false); float hp = b.Agents[0].Hp; var shown = new List<Pigment>();
            for (int t = 0; t < 200; t++) { b.Events.Clear(); b.Step(new InputFrame { R = t == 5, Y = t == 100 }); foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive) shown.Add(e.Pigment); if (t == 90) Assert.AreEqual(hp, b.Agents[0].Hp); } CollectionAssert.AreEqual(new[] { Pigment.None, Pigment.Y }, shown); Assert.Less(Enumerable.Range(0, b.Count).Min(k => b.Agents[k].Hp), hp);
        }

        [Test] public void TheRiverPutsHerBackUntilTheStreamCarriesHer()
        {
            var (p, b) = Wake(); p.Load(4, 0, b); b.Hero.Pos = p["bridge"] + Vector3.right; int r = 0; var said = new List<string>(); bool splash = false; for (int t = 0; t < 200; t++) { Tick(p, b, new InputFrame { Move = Vector3.left, Dodge = t == 5, HoldDodge = true }, ref r, said); splash |= b.Events.Exists(e => e.Kind == EventKind.Splash); }
            Assert.IsTrue(splash); Assert.Greater(b.Hero.Pos.x, p["ripple"].x); Assert.IsFalse(p.Knows(Pigment.B));
        }
    }
}
