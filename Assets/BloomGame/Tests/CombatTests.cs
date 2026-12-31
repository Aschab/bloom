using System.Linq;
using BloomGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace BloomGame.Tests
{
    public class CombatTests
    {
        static Battle Arena(int dummies, params string[] bought)
        {
            string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n);
            var b = new Battle(GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"), Load("Wheel.json")).With(bought), 7) { Population = 0, Peaceful = true };
            for (int k = 0; k < dummies; k++) { b.SpawnFile(new Vector3(0, 0, 2.5f), 3, 1); b.Agents[k].Hp = 1e6f; b.Agents[k].Poise = 1e6f; }
            return b;
        }

        static string Play(Battle b, string keys)
        {
            var log = "";
            foreach (char c in keys)
            {
                var i = new InputFrame { R = c == 'R', Y = c == 'Y', B = c == 'B', Jump = c == 'J' };
                for (int t = 0; t < 60; t++)
                {
                    b.Events.Clear(); b.Step(i); i = default;
                    foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive) log += e.Strike.id + e.Pigment + " ";
                    if (b.Hero.Mode == HeroMode.Free && t > 8 && b.Hero.Grounded) break;
                }
                for (int k = 0; k < b.Count; k++) b.Agents[k].Pos = b.Hero.Pos + b.Hero.Forward * 2;   // keep the dummy in reach
            }
            return log.Trim();
        }

        [TestCase(3, "RYYRB", "RR RYO RYYA RR RBP")] [TestCase(3, "RYBYYY", "RR RYO RYBW YY YYY WYW")] [TestCase(2, "RYYBBB", "RR RYO YYYY BB BBB BBBB")] [TestCase(1, "RYBRRR", "RR YYY BBBB RR RRR WRW")]
        public void OrderPicksTheTechniqueAndProportionTheColour(int tier, string keys, string strikes) { var b = Arena(1); b.Hero.Tier = tier; Assert.AreEqual(strikes, Play(b, keys)); }

        [Test] public void EveryPhraseHasItsOwnStrikeAndColour()
        {
            var d = Arena(0).Data; var looks = new System.Collections.Generic.HashSet<string>(); int n = 0;
            foreach (var s in d.Phrases) { if (s == null) continue; n++; Assert.Greater(s.draw.Length, 0, s.id); Assert.IsTrue(looks.Add(JsonUtility.ToJson(s)[(JsonUtility.ToJson(s).IndexOf("shape"))..]), s.id); }
            Assert.AreEqual(39, n); Assert.AreEqual(Pigment.V, d.Phrases[Pigments.Phrase("RYR")].Pigment); Assert.AreEqual(Pigment.T, d.Phrases[Pigments.Phrase("BYB")].Pigment); Assert.AreEqual(Pigment.W, d.Phrases[Pigments.Phrase("BRY")].Pigment);
        }

        [Test] public void InkOfTheBeatenHelpsForAWhileAndNeverMore()
        {
            var b = Arena(0); for (int k = 0; k < 6; k++) { b.SpawnFile(new Vector3(k - 3, 0, 3), 0, 1); b.Agents[b.Count - 1].Hp = 1; }
            int full = GameData.Ticks(b.Data.Buff.ms), top = 0; b.Step(new InputFrame { R = true }); for (int k = 0; k < 200; k++) { b.Step(default); top = Mathf.Max(top, b.Hero.Buff[(int)Pigment.R]); }
            Assert.Greater(b.Harvest, 0); Assert.AreEqual(full, top, 1); for (int k = 0; k < full; k++) b.Step(default); Assert.IsFalse(b.Hero.Buffed(Pigment.R));
        }

        [Test] public void MemoryExpires() { var b = Arena(1); Play(b, "R"); for (int k = 0; k < 200; k++) b.Step(default); Assert.AreEqual("RR", Play(b, "R")); }

        [TestCase("RYBR", 1)] [TestCase("RYBRYB", 0)] [TestCase("RRYB", 1)] [TestCase("RRRYYY", 0)] [TestCase("RYBRYBRYB", 1)]
        public void HarmonyEarnsWhite(string keys, int white) { var b = Arena(1); Play(b, keys); Assert.AreEqual(white, b.Hero.White); }

        [Test] public void AChargeTurnsTheEndOfThePhraseWhite() { var b = Arena(1); b.Hero.White = 2; Assert.AreEqual("BB BBB WRW YY", Play(b, "BBRY")); Assert.AreEqual(1, b.Hero.White); }

        [Test] public void TheGoddessNeedsFiveColoursAtOnce()
        {
            var b = Arena(0); var h = b.Hero; int fill = GameData.Ticks(b.Data.Hero.graceMs); void Run(int n, int colours) { for (int k = 0; k < n; k++) { for (int c = 1; c <= colours; c++) h.Soak((Pigment)c); b.Events.Clear(); b.Step(default); } }
            Run(fill + 5, 6); Assert.AreEqual(0, h.Grace, "before she has met her"); Run(310, 0); h.Blessed = true; Run(fill + 5, 4); Assert.AreEqual(0, h.Grace); Run(fill / 2, 5); Assert.AreEqual(.5f, h.Grace, .02f); Assert.IsFalse(h.Ripe); b.Step(new InputFrame { Goddess = true }); Assert.IsFalse(h.IsDivine);
            Run(fill, 5); Assert.IsTrue(h.Ripe); h.White = 2; Run(GameData.Ticks(b.Data.Hero.graceLossMs + b.Data.Buff.ms), 0); Assert.IsFalse(h.Ripe); Assert.AreEqual(0, h.Grace); Run(fill + 5, 5); b.Step(new InputFrame { Goddess = true }); Assert.IsTrue(h.IsDivine); Assert.AreEqual(2, h.White); Assert.AreEqual(0, h.Grace);
        }

        [Test] public void MissesEarnNothing() { var b = Arena(0); Play(b, "RYBRYB"); Assert.AreEqual(0, b.Hero.White); }
        [Test] public void OneAirStrikePerJump() { var b = Arena(1); var i = new InputFrame { Jump = true }; b.Step(i); for (int k = 0; k < 6; k++) b.Step(default); b.Step(new InputFrame { B = true }); for (int k = 0; k < 20; k++) b.Step(default); int id = b.Hero.StrikeId; b.Step(new InputFrame { B = true }); b.Step(default); Assert.AreEqual(id, b.Hero.StrikeId); }

        /// <summary>Plays one button after another as soon as the last stroke lets go, without waiting for the ground. D dodges, a small letter keeps that button held, P rests.</summary>
        static string Chain(Battle b, string keys)
        {
            var log = ""; int hold = 0; char kept = ' ';
            foreach (char c in keys + "...")
            {
                var i = new InputFrame { R = c is 'R' or 'r', Y = c is 'Y' or 'y', B = c is 'B' or 'b', Jump = c == 'J', Dodge = c == 'D' }; if (char.IsLower(c)) { kept = c; hold = 70; }
                int id = b.Hero.StrikeId; for (int t = 0; t < (hold > 0 ? 75 : c == 'P' ? 30 : c == '.' ? 50 : c is 'J' or 'D' ? 10 : 70); t++)
                {
                    if (hold > 0) { hold--; i.HoldR = kept == 'r'; i.HoldY = kept == 'y'; i.HoldB = kept == 'b'; } b.Events.Clear(); b.Step(i); i = default; foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive) log += e.Strike.id + " "; var h = b.Hero;
                    if (hold == 0 && h.StrikeId != id && (h.Mode != HeroMode.Strike || h.StrikeT > h.S + h.Strike.A)) break;
                }
            }
            return log.Trim();
        }

        [TestCase("", "JYB", "AirY")] [TestCase("wings", "JYBY", "AirY AirB")] [TestCase("wings,wings", "JYYYB", "AirY AirY FallY")] [TestCase("wings,wings", "JYBBY", "AirY AirB FallB Y")] [TestCase("wings,wings", "JYRB", "AirY AirR YRB")]
        public void WingsGiveMoreStrokesInOneJumpAndRedEndsIt(string bought, string keys, string strikes) { var b = Arena(0, bought.Split(',')); Assert.AreEqual(strikes, Chain(b, keys)); Assert.IsTrue(b.Hero.Grounded); }

        [TestCase("", "DR", "R")] [TestCase("R.dash", "DR", "DashR")] [TestCase("R.dash", "DY", "Y")] [TestCase("", "y", "Y")] [TestCase("Y.hold", "y", "Y HY")] [TestCase("", "r", "R HR")] [TestCase("", "RYPB", "R RY RYB")] [TestCase("breath", "RYPB", "R RY RestB")] [TestCase("breath", "RYB", "R RY RYB")]
        public void MovesWorkOnlyOnceTheyAreBought(string bought, string keys, string strikes) { var b = Arena(0, bought.Split(',')); Assert.AreEqual(strikes, Chain(b, keys)); }

        [Test] public void TheCrashHitsHarderAfterEachStrokeInTheAir()
        {
            float Crash(string keys) { var b = Arena(0, "wings", "wings"); Chain(b, keys); return b.Hero.Damage; } float one = Crash("JR"), two = Crash("JYR"), three = Crash("JYYR"); Assert.Greater(two, one * 1.2f); Assert.Greater(three, two * 1.1f);
        }

        [Test] public void PerfectDodgeOnlyEarlyInTheDodge()
        {
            foreach (var (ticks, ink) in new[] { (4, true), (12, false) })
            {
                var b = Arena(0); b.Step(new InputFrame { Dodge = true }); for (int k = 0; k < ticks; k++) b.Step(default);
                Assert.IsFalse(b.Hero.TakeHit(50, Vector3.forward, b)); Assert.AreEqual(ink, b.Hero.Ink > 0);
            }
        }

        /// <summary>Straight dodge away from the only soldier, then a counter with the stick held towards stick, or not at all.</summary>
        static Battle Countered(Vector3 attacker, Vector3 other, Vector3 stick)
        {
            var b = Arena(0); b.Hero.Pos = Vector3.zero; foreach (var p in new[] { attacker, other }) { b.SpawnFile(p, 0, 1); b.Agents[b.Count - 1].Pos = p; b.Agents[b.Count - 1].Hp = 1e6f; } b.Step(new InputFrame { Dodge = true }); b.Hero.TakeHit(50, attacker, b); b.Step(new InputFrame { R = true, Move = stick }); return b;
        }

        [Test] public void CounterGoesBackAtTheAttackerOrWhereThePlayerPoints()
        {
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(90, Countered(Vector3.right * 6, Vector3.left * 6, Vector3.zero).Hero.Yaw)), 25); Assert.Less(Mathf.Abs(Mathf.DeltaAngle(-90, Countered(Vector3.right * 6, Vector3.left * 6, Vector3.left).Hero.Yaw)), 25);
        }

        [Test] public void CounterStunsAndNobodyAttacksUntilItEnds()
        {
            var b = Countered(Vector3.right * 6, Vector3.right * 7, Vector3.zero); bool hit = false; for (int k = 0; k < 40; k++) { b.Events.Clear(); b.Step(default); hit |= b.Events.Any(e => e.Kind == EventKind.CounterHit); } Assert.IsTrue(hit); b.Peaceful = false;
            for (int k = 0; k < 60; k++) { b.Step(default); for (int n = 0; n < b.Count; n++) if (b.Agents[n].Daze > 0) Assert.AreNotEqual(AgentState.Attack, b.Agents[n].State); } Assert.IsTrue(b.Agents.Take(b.Count).All(a => a.Daze > 0));
        }

        [Test] public void EveryBeatenSoldierBurstsOnce()
        {
            var b = Arena(0); for (int k = 0; k < 8; k++) { b.SpawnFile(new Vector3(k - 4, 0, 3), 0, 1); b.Agents[b.Count - 1].Hp = 1; } int n = 0; for (int k = 0; k < 400; k++) { b.Events.Clear(); b.Step(new InputFrame { R = k % 40 == 5, Move = Vector3.zero }); n += b.Events.Count(e => e.Kind == EventKind.Bloom); } Assert.Greater(b.Kills, 3); Assert.AreEqual(b.Kills, n);
        }

        /// <summary>Whatever is pressed, standing means standing on the ground and nothing carries her higher than a jump and a rising stroke.</summary>
        [Test] public void SheNeverFloatsAway()
        {
            float top = 0; var rng = new Rng(11);
            for (int run = 0; run < 24; run++)
            {
                var b = Arena(0); b.Population = 40; b.Peaceful = false;
                for (int k = 0; k < 900; k++)
                {
                    int press = rng.Range(0, 26); if (k % 97 == 0) b.Hero.Ink = 120; if (k % 400 == 0) b.Hero.White = 3; b.Hero.Hp = 1000; b.Events.Clear();
                    b.Step(new InputFrame { R = press == 0, Y = press == 1, B = press == 2, Jump = press is 3 or 4 or 5, Dodge = press == 6, Goddess = press == 7, HoldDodge = k / 40 % 3 == 0, Move = k / 25 % 2 == 0 ? Hero.Dir(k) : Vector3.zero });
                    Assert.IsFalse(b.Hero.Grounded && b.Hero.Pos.y > 0, $"run {run} tick {k}: stands at {b.Hero.Pos.y:0.0} m, {b.Hero.Mode} {b.Hero.Strike?.id}"); top = Mathf.Max(top, b.Hero.Pos.y);
                }
            }
            Assert.Less(top, 3.2f);
        }

        [Test] public void CounterInTheAirComesDown()
        {
            var b = Arena(1); b.Step(new InputFrame { Jump = true }); for (int k = 0; k < 6; k++) b.Step(default); b.Hero.Ink = 100; b.Step(new InputFrame { Y = true }); for (int k = 0; k < 90; k++) b.Step(default); Assert.AreEqual(0, b.Hero.Pos.y);
        }

        [Test] public void DodgeAndYellowStrokeDoNotStretchAJump()
        {
            var b = Arena(1); float top = 0; b.Step(new InputFrame { Jump = true }); b.Step(new InputFrame { Dodge = true }); for (int k = 0; k < 90; k++) { b.Step(new InputFrame { Y = k == 18 }); top = Mathf.Max(top, b.Hero.Pos.y); } Assert.Less(top, 3.2f);
        }

        /// <summary>A plain blow gives ink for a counter, a heavy one only lets her pass, and no dodge gets through a sweep.</summary>
        [Test] public void EveryKindOfBlowHasItsOwnAnswer([Values(Blow.Plain, Blow.Heavy, Blow.Sweep)] Blow blow)
        {
            var b = Arena(1); b.Step(new InputFrame { Dodge = true, Move = Vector3.left }); b.Step(default); b.Hero.Ink = 0; float hp = b.Hero.Hp; bool hit = b.Hero.TakeHit(50, b.Hero.Pos + Vector3.forward, b, null, blow); Assert.AreEqual(blow == Blow.Sweep, hit); Assert.AreEqual(blow == Blow.Sweep, b.Hero.Hp < hp); Assert.AreEqual(blow == Blow.Plain, b.Hero.Ink > 0);
        }

        /// <summary>Dodging all the time must not work: a dodge away from nothing leaves her open and dulls the next one.</summary>
        [Test] public void ADodgeAwayFromNothingLeavesHerOpen()
        {
            var b = Arena(3); Assert.IsTrue(b.Hero.Sharp); b.Step(new InputFrame { Dodge = true, Move = Vector3.left }); int slid = 0; for (int k = 0; k < 60; k++) { b.Step(default); if (b.Hero.Skid > 0) { slid++; Assert.IsFalse(b.Hero.Sharp); } } Assert.Greater(slid, 5); for (int k = 0; k < 120; k++) b.Step(default); Assert.IsTrue(b.Hero.Sharp);
        }

        /// <summary>A bug report is only useful if playing it again gives exactly the same battle.</summary>
        [Test] public void AReportReplaysExactly()
        {
            string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n); var plain = GameData.Parse(Load("Combat.json"), Load("Enemies.csv"), Load("Bosses.json"), Load("Wheel.json")); var d = plain.With(new[] { "wings", "wings", "B.cloud", "R.sun", "Y.hold", "B.dash", "breath", "G.garden", "O.splash" }); var world = WorldDef.Parse(Load("World.json"));
            foreach (var (chapter, cleared) in new[] { (0, new string[0]), (0, new[] { "banner0", "banner1" }), (1, new[] { "well0" }), (1, new[] { "well0", "well1" }), (2, new[] { "tree0", "tree1" }) })
            {
                var place = new Plan(world.chapters[chapter], 9, d);
                var b = new Battle(d, 9); var c = new Chapter(place); c.Load(cleared); c.Enter(b); var rec = new Recorder(d, place); var rng = new Rng(3); foreach (var site in c.Sites) if (site.State == SiteState.Open && !site.Find) b.Hero.Pos = site.Pos + Vector3.back * 6; 
                for (int k = 0; k < 4300; k++) { int p = rng.Range(0, 24); var i = new InputFrame { R = p == 0, Y = p == 1, B = p == 2, Jump = p == 3, Dodge = p == 4, HoldDodge = p > 18, HoldY = k % 200 < 60, Move = Hero.Dir(k), CameraYaw = k % 360 }; b.Hero.Hp = Mathf.Max(b.Hero.Hp, 300); b.Events.Clear(); rec.Before(b, c, i); b.Step(i); c.Step(b); rec.After(b); if (b.Hero.Hp < 300) rec.Cut(); }
                var file = new System.IO.MemoryStream(); rec.Save(file); var (b2, c2, inputs, there) = Recorder.Load(new System.IO.MemoryStream(file.ToArray()), plain, world); Assert.AreEqual(chapter, there.Def.Index); Assert.Greater(inputs.Length, 300); foreach (var i in inputs) { b2.Events.Clear(); b2.Step(i); c2.Step(b2); }
                byte[] Bytes(Battle x, Chapter y) { var m = new System.IO.MemoryStream(); new State(x.Data, x == b ? place : there).Write(new System.IO.BinaryWriter(m), x, y); return m.ToArray(); } Assert.AreEqual(b.Tick, b2.Tick); Assert.AreEqual(b.Hero.Pos, b2.Hero.Pos); CollectionAssert.AreEqual(Bytes(b, c), Bytes(b2, c2), place.Def.id + ", " + cleared.Length + " places cleared");
            }
        }

        [Test] public void SameSeedSameBattle()
        {
            float Run() { var b = Arena(0); b.Population = 60; b.Peaceful = false; for (int k = 0; k < 900; k++) b.Step(new InputFrame { R = k % 30 == 0, Move = Hero.Dir(k) }); return b.Agents.Take(b.Count).Sum(a => a.Pos.x + a.Hp) + b.Kills; }
            Assert.AreEqual(Run(), Run());
        }
    }
}
