using System.Linq;
using BloomGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace BloomGame.Tests
{
    public sealed class RiverTests
    {
        static string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n);
        static readonly GameData data = GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"), Load("Wheel.json"));
        static readonly Plan[] plans = WorldDef.Parse(Load("World.json")).chapters.Select(c => new Plan(c, 3, data)).ToArray();

        /// <summary>She stands two metres from the first river of a map and looks across it.</summary>
        static (Battle b, Vector3 way) AtTheBank(int map, int part = 0)
        {
            var p = plans[map]; var b = new Battle(data, 5) { Population = 0, Peaceful = true }; p.Shape(b); var l = p.Water[0]; int k = part > 0 ? part : l.Length / 3; var mid = new Vector3(l[k].x, 0, l[k].y); var flow = (l[k + 1] - l[k]).normalized; var way = new Vector3(-flow.y, 0, flow.x); b.Hero.Pos = mid - way * (p.Def.water[0].width + 2); b.Hero.Yaw = Hero.YawOf(way); return (b, way);
        }
        static bool Across(Battle b, Vector3 start, Vector3 way) => Vector3.Dot(b.Hero.Pos - start, way) > 9 && b.Banks.Dry(b.Hero.Pos) > 0;

        [Test] public void OnlyTheBrushCarriesHerAcross([Values(0, 1, 2)] int map, [Values("walk", "jump", "leap", "dodge", "strike", "brush")] string how)
        {
            var (b, way) = AtTheBank(map); var start = b.Hero.Pos; bool crossed = false;
            for (int t = 0; t < 400 && !crossed; t++)
            {
                var i = new InputFrame { Move = way }; switch (how) { case "jump": i.Jump = t % 40 == 5; break; case "leap": i.Jump = t % 90 == 5; i.Dodge = t % 90 == 25; i.B = t % 90 is 35 or 60; break; case "dodge": i.Dodge = t % 14 == 5; break; case "strike": i.B = t % 9 == 0; break; case "brush": i.Dodge = t == 5; i.HoldDodge = t < 120; break; }
                b.Events.Clear(); b.Step(i); crossed |= Across(b, start, way); if (how != "brush" && b.Hero.Grounded && b.Hero.Mode == HeroMode.Free) Assert.Greater(b.Banks.Dry(b.Hero.Pos), -1.5f, "she stands in the river");
            }
            Assert.AreEqual(how == "brush", crossed, $"{how}: {b.Hero.Pos}");
        }

        [Test] public void LettingGoInTheMiddlePutsHerBackOnTheBank()
        {
            var (b, way) = AtTheBank(1); var start = b.Hero.Pos; bool splash = false; for (int t = 0; t < 90; t++) { b.Events.Clear(); b.Step(new InputFrame { Move = t < 40 ? way : Vector3.zero, Dodge = t == 5, HoldDodge = t < 28 }); splash |= b.Events.Exists(e => e.Kind == EventKind.Splash); }
            Assert.IsTrue(splash); Assert.Greater(b.Banks.Dry(b.Hero.Pos), .2f); Assert.Less((b.Hero.Pos - start).magnitude, 5); Assert.AreEqual(b.Hero.MaxHp, b.Hero.Hp, "water does not hurt");
        }

        [Test] public void SoldiersStopAtTheBankButKappasSwim()
        {
            var (b, way) = AtTheBank(0); var far = b.Hero.Pos + way * 22; b.SpawnBlock(far, 0, "Ashigaru 16", 1, false); b.SpawnBlock(far + Hero.Dir(Hero.YawOf(way) + 90) * 9, 0, "Kappa 2", 2, false); b.Peaceful = false; int swam = 0;
            for (int t = 0; t < 900; t++) { b.Events.Clear(); b.Hero.Hp = b.Hero.MaxHp; b.Step(default); for (int k = 0; k < b.Count; k++) { bool here = Vector3.Dot(b.Agents[k].Pos - b.Hero.Pos, way) < 4; if (b.Agents[k].Group == 1) { Assert.IsFalse(here, "a soldier crossed"); Assert.Greater(b.Banks.Dry(b.Agents[k].Pos), 0); } else if (here) swam++; } } Assert.Greater(swam, 0); Assert.AreEqual(16, b.Left(1));
        }

        [Test] public void WhoeverIsThrownIntoTheRiverIsBeaten()
        {
            var (b, way) = AtTheBank(0); b.SpawnBlock(b.Hero.Pos + way * 1.5f, 180 + Hero.YawOf(way), "Ashigaru 8", 1, false); b.Hero.White = 3; for (int t = 0; t < 200; t++) { b.Events.Clear(); b.Step(new InputFrame { Move = way * .3f, White = true, R = t % 60 == 5, B = t % 60 == 35 }); } Assert.Greater(b.Kills, 0); for (int k = 0; k < b.Count; k++) Assert.Greater(b.Banks.Dry(b.Agents[k].Pos), 0);
        }

        [Test] public void EveryRoadThatMeetsARiverHasABrokenBridge([Values(0, 1, 2)] int map)
        {
            var p = plans[map]; foreach (var l in p.Roads) for (int k = 1; k < l.Length; k++) for (float u = 0; u < 1; u += .1f) { var at = Vector2.Lerp(l[k - 1], l[k], u); var pos = new Vector3(at.x, 0, at.y); if (p.Banks.Shore(pos) < 0) Assert.IsTrue(p.Def.props.Any(o => o.id == "BridgeBroken" && (new Vector2(o.x, o.z) - at).magnitude < 9 * o.s), $"no bridge at {at}"); }
        }

        [Test] public void TheArmyComesFromHerOwnSide()
        {
            var (b, _) = AtTheBank(0); b.Population = 80; b.Rank = 0; int most = 0; for (int t = 0; t < 1200; t++) { b.Events.Clear(); b.Step(new InputFrame { CameraYaw = t * .4f }); b.Hero.Hp = 900; int same = 0; for (int k = 0; k < b.Count; k++) if (!b.Banks.Between(b.Agents[k].Pos, b.Hero.Pos)) same++; most = Mathf.Max(most, same); } Assert.Greater(most, 60);
        }

        [Test] public void TheBrushForgetsItsColoursAfterAMoment([Values(30, 60)] int wait)
        {
            var b = new Battle(data, 3) { Population = 0, Peaceful = true }; Pigment last = Pigment.None; int swung = -1; for (int t = 0; t < 300; t++) { b.Events.Clear(); if (swung < 0 && t > 5 && b.Hero.Mode == HeroMode.Free) swung = t; b.Step(new InputFrame { R = t == 1, B = swung > 0 && t == swung + wait - 20 }); foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive) last = e.Pigment; } Assert.AreEqual(wait < 42 ? Pigment.P : Pigment.B, last);
        }
    }
}
