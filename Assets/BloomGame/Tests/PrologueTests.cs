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
            foreach (var c in new[] { "got R", "got Y", "got B", "did R", "did Y", "did B", "wash", "shed", "touch" }) Assert.AreEqual(1, cues[c], c); Assert.AreEqual(said.Count, said.Distinct().Count(), "a line was said twice"); Assert.AreEqual(25, said.Count);
        }

        [Test] public void AScenePassesOverToTheSameWorldWhenItIsSkipped()
        {
            var (p, b) = Wake(); var bot = new Bot(); int reading = 0, t = 0; var said = new List<string>(); for (; t < 60 * 60 * 7 && p.Beat != Beat.Done; t++) { Tick(p, b, bot.Dream(p, b, b.Hero.Yaw, "YBR"), ref reading, said); if (p.Busy && p.SceneT == 20) { p.Skip(b); Assert.IsFalse(p.Busy); } } Assert.AreEqual(Beat.Done, p.Beat); Assert.IsTrue(p.Armed); Assert.AreEqual(7, p.Got); Assert.AreEqual(7, p.Did);
        }

        [Test] public void NothingHappensToSomeoneWhoStandsStill() { var (p, b) = Wake(); int r = 0; var said = new List<string>(); for (int t = 0; t < 3600; t++) Tick(p, b, default, ref r, said); Assert.AreEqual(Beat.Dark, p.Beat); Assert.AreEqual("move", p.Hint); Assert.IsEmpty(said); }

        [Test] public void AStrokeWithoutItsPigmentIsDry()
        {
            var b = new Battle(data, 3) { Population = 0, Peaceful = true }; b.Hero.Palette = Prologue.Bit(Pigment.Y); b.SpawnBlock(new Vector3(0, 0, 3), 180, "Ashigaru 4", 1, false); float hp = b.Agents[0].Hp; var shown = new List<Pigment>();
            for (int t = 0; t < 200; t++) { b.Events.Clear(); b.Step(new InputFrame { R = t == 5, Y = t == 100 }); foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive) shown.Add(e.Pigment); if (t == 90) Assert.AreEqual(hp, b.Agents[0].Hp); } CollectionAssert.AreEqual(new[] { Pigment.None, Pigment.Y }, shown); Assert.Less(Enumerable.Range(0, b.Count).Min(k => b.Agents[k].Hp), hp);
        }

        [Test] public void TheRiverPutsHerBackUntilTheStreamCarriesHer()
        {
            var (p, b) = Wake(); p.Load(4, 0, b); b.Hero.Pos = p["bridge"] + Vector3.right; int r = 0; var said = new List<string>(); bool splash = false; for (int t = 0; t < 200; t++) { Tick(p, b, new InputFrame { Move = Vector3.left, Dodge = t == 5, HoldDodge = true }, ref r, said); splash |= p.Cues.Contains("splash"); }
            Assert.IsTrue(splash); Assert.Greater(b.Hero.Pos.x, p["ripple"].x); Assert.IsFalse(p.Knows(Pigment.B));
        }
    }
}
