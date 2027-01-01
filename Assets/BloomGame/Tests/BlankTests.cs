using System.Collections.Generic;
using System.Linq;
using BloomGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace BloomGame.Tests
{
    /// <summary>The second half of the prologue, the doll in it and the orbs every guardian may use.</summary>
    public sealed class BlankTests
    {
        static string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n);
        static readonly GameData data = GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"), Load("Wheel.json"));
        static readonly Plan plan = new(WorldDef.Parse(Load("World.json")).blank, 7, data);
        static (Blank p, Battle b) Wake(Leaf at = Leaf.Arrive) { var b = new Battle(data, 7) { Population = 0 }; plan.Shape(b); b.Hero.Pos = new Vector3(plan.Def.startX, 0, plan.Def.startZ); var p = new Blank(plan); p.Load(at, b); p.Equip(b); return (p, b); }
        static void Tick(Blank p, Battle b, InputFrame i, ref int reading, List<string> said) { b.Events.Clear(); b.Step(p.Filter(i, b)); p.Step(b); if (p.Lines.Count > 0 && ++reading > 120) { said.Add(p.Lines.Peek()); p.Heard(); reading = 0; } }
        static (Battle b, Daruma d) Meet(uint seed = 4) { var b = new Battle(data, seed) { Population = 0 }; b.Hero.Tier = 3; var d = (Daruma)Boss.Make(System.Array.Find(data.Bosses, x => x.id == "daruma"), new Vector3(0, 0, 9), seed); b.Boss = d; return (b, d); }

        [Test] public void EveryLessonOfTheBlankPageCanBeLearned([Values(1u, 2u, 3u)] uint seed)
        {
            var (p, b) = Wake(); var bot = new Bot(); int reading = 0, t = 0; var said = new List<string>(); var when = new List<string>(); var was = Leaf.Arrive; var lights = new List<string>(); int step = -1; for (uint k = 1; k < seed; k++) bot.Next(b, 0);
            for (; t < 60 * 60 * 12 && p.Leaf != Leaf.Done; t++)
            {
                Tick(p, b, bot.Page(p, b, b.Hero.Yaw), ref reading, said); Assert.Greater(b.Hero.Hp, 0); foreach (var c in p.Cues) if (c.StartsWith("light")) lights.Add(c); if (p.Leaf != was) { when.Add($"{was} until {t / 60}"); was = p.Leaf; } if (p.Doll != null && p.Doll.Lesson != step) { step = p.Doll.Lesson; when.Add($"blow {step} {t / 60}"); }
            }
            Debug.Log($"{string.Join(", ", when)}; {said.Count} lines: {string.Join(" ", said)}"); Assert.AreEqual(Leaf.Done, p.Leaf, $"stuck in {was}, scene '{p.Scene}' {p.SceneT}, hint {p.Hint}, found {p.Found.Count}, kinds {p.Kinds}, blow {p.Doll?.Lesson} shell {p.Doll?.Shell} at {b.Hero.Pos}; {string.Join(", ", when)}");
            CollectionAssert.AreEqual(new[] { "light 0", "light 1", "light 2" }, lights); Assert.AreEqual(said.Count, said.Distinct().Count(), "a line was said twice"); var english = Load("English.csv"); foreach (var l in said) Assert.IsTrue(english.Contains("\n" + l + ","), "no text for " + l);
        }

        [Test] public void AScenePassesOverToTheSamePageWhenItIsSkipped()
        {
            var (p, b) = Wake(); var bot = new Bot(); int reading = 0; var said = new List<string>(); for (int t = 0; t < 60 * 60 * 12 && p.Leaf != Leaf.Done; t++) { Tick(p, b, bot.Page(p, b, b.Hero.Yaw), ref reading, said); if (p.Busy && p.SceneT == 20) { p.Skip(b); Assert.IsFalse(p.Busy); } } Assert.AreEqual(Leaf.Done, p.Leaf); Assert.AreEqual(7, p.Lights);
        }

        /// <summary>Lets the doll send one orb of the given colours and returns it once it is close.</summary>
        static Thing Orb(Battle b, Daruma d, int step) { d.Lesson = step; for (int t = 0; t < 2000; t++) { b.Hero.Pos = new Vector3(0, 0, -6); b.Events.Clear(); b.Step(default); b.Hero.Hp = b.Hero.MaxHp; if (d.Orb is { } o && (o.At - b.Hero.Pos).magnitude < 3) return o; } Assert.Fail("no orb came"); return null; }
        static void Stroke(Battle b, Thing o, InputFrame i, int ticks = 30) { i.Move = o.At - b.Hero.Pos; i.Move.y = 0; b.Events.Clear(); b.Step(i); for (int k = 0; k < ticks; k++) { b.Events.Clear(); b.Step(default); } }

        /// <summary>Keeps her away from it until her last stroke is forgotten, then lets it come.</summary>
        static void Await(Battle b, Thing o) { for (int k = 0; k < 600; k++) { var d = o.At - b.Hero.Pos; d.y = 0; bool ready = b.Hero.Phrase == 0 && b.Hero.Mode == HeroMode.Free && !o.Hot && o.At.y < 1.8f; if (ready && d.magnitude < 2.4f) return; if (!ready) b.Hero.Pos = new Vector3(o.At.x, 0, o.At.z - 6); b.Events.Clear(); b.Step(default); Assert.IsFalse(o.Gone); } Assert.Fail("the orb did not come"); }

        [Test] public void AnOrbNeedsEveryColourItIsMadeOf()
        {
            var (b, d) = Meet(); var o = Orb(b, d, 5); Assert.AreEqual(2, Pigments.Parts(o.All)); int missing = 7 & ~o.All, first = o.All & -o.All, second = o.All & ~first; InputFrame Press(int bit) => new() { R = bit == 1, Y = bit == 2, B = bit == 4 };
            Stroke(b, o, Press(missing), 14); Assert.IsFalse(o.Gone); Assert.AreEqual(o.All, o.Mask, "a colour it does not hold takes nothing"); Await(b, o);
            Stroke(b, o, Press(first)); Assert.AreEqual(second, o.Mask); Assert.IsFalse(o.On); Assert.IsFalse(o.Gone, "after the first"); float shell = d.Shell; Await(b, o); Stroke(b, o, Press(second), 20); Assert.IsTrue(o.On, "it goes home"); for (int k = 0; k < 90; k++) { b.Events.Clear(); b.Step(default); } Assert.Less(d.Shell, shell);
        }

        [Test] public void TheDollRepeatsABlowUntilItIsAnswered()
        {
            var (b, d) = Meet(); for (int t = 0; t < 60 * 30; t++) { b.Events.Clear(); b.Step(default); b.Hero.Hp = b.Hero.MaxHp; } Assert.AreEqual(0, d.Lesson); Assert.Greater(d.Tries, 2); Assert.AreEqual(1, d.Shell);
        }

        [Test] public void TheDollFallsToEveryAutomatedPlayer([Values(1u, 2u, 3u, 4u)] uint seed)
        {
            var (b, d) = Meet(seed); var bot = new Bot(); int t = 0, opened = 0; for (; t < 60 * 60 * 8 && !d.Dead; t++) { b.Events.Clear(); b.Step(bot.Next(b, b.Hero.Yaw)); b.Hero.Hp = Mathf.Max(b.Hero.Hp, 500); foreach (var e in b.Events) if (e.Kind == EventKind.Blight && e.Count == 4) opened++; } Debug.Log($"fell after {t / 60} s, opened {opened} times"); Assert.IsTrue(d.Dead, $"lesson {d.Lesson}, shell {d.Shell}, hp {d.Hp}"); Assert.GreaterOrEqual(opened, 2);
        }
    }
}
