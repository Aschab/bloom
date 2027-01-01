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

        const string All = "general wolf serpent jade moth weaver monk mountain eraser heron peony carp lions wave bell lantern mother captain stag fox hill falcon sundial scarab prism caravan bride brothers wind empress dance hand gambler";
        static IEnumerable<string> Each => All.Split(' ');

        /// <summary>What the automated player lived through in one fight.</summary>
        sealed class Tale { public readonly Dictionary<string, int> Seen = new(); public readonly List<float> Opened = new(), Damage = new(); public int Hurt, Most, Kills, Partial, Right, Nothing; public float Time, Stuck; public bool Won; }

        static Tale Fight(string id, uint seed, int tier, int wash = 0, float minutes = 8)
        {
            var b = Meet(id, seed, tier, wash); var bot = new Bot(); var o = b.Boss; var tale = new Tale(); float yaw = 0, open = -1; int t = 0;
            for (; t < 60 * 60 * minutes && !o.Dead; t++)
            {
                b.Events.Clear(); yaw = Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f); float hp = o.Hp; bool sealed_ = o.Sealed; b.Step(bot.Next(b, yaw)); b.Hero.Hp = Mathf.Max(b.Hero.Hp, 500); if (sealed_ && o.Sealed) Assert.AreEqual(hp, o.Hp, id + " loses strength behind its shell"); if (o.Away) Assert.AreEqual(0, o.Body.Count); if (!float.IsFinite(o.Pos.x + b.Hero.Pos.x)) Assert.Fail(id + " left the world");
                if (o.Sealed) tale.Stuck = Mathf.Max(tale.Stuck, o.Stuck / 60f); if (open >= 0 && (o.Bare == 0 || o.Dying)) { tale.Damage.Add(open - o.Share); open = -1; } tale.Most = Mathf.Max(tale.Most, o.Volley);
                foreach (var e in b.Events) switch (e.Kind) { case EventKind.Blight: if (e.Count == 0) tale.Nothing++; else if (e.Count == 1) tale.Partial++; else if (e.Count == 2) tale.Right++; else if (e.Count == 4) { tale.Opened.Add(t / 60f); open = o.Share; } break; case EventKind.BossPart when e.Foe != "": tale.Seen[e.Foe] = tale.Seen.GetValueOrDefault(e.Foe) + 1; break; case EventKind.HeroHurt: tale.Hurt++; break; }
            }
            tale.Time = t / 60f; tale.Won = o.Dead; tale.Kills = b.Kills; return tale;
        }

        /// <summary>Twice in the first wash and once in the darkest.</summary>
        [Test] public void EveryGuardianFallsOnceItsRiddleIsSolved([ValueSource(nameof(Each))] string id)
        {
            var tales = new List<Tale>(); for (uint seed = 1; seed < 4; seed++) tales.Add(Fight(id, seed, id == "general" ? 1 : id == "serpent" ? 2 : 3, seed == 3 ? 2 : 0, 10)); var seen = new Dictionary<string, int>(); foreach (var t in tales) foreach (var x in t.Seen) seen[x.Key] = seen.GetValueOrDefault(x.Key) + x.Value;
            string text = ""; foreach (var t in tales) text += $"\n   {(t.Won ? "fell" : "STANDS")} after {t.Time:0} s, opened at {string.Join(" ", t.Opened.Select(x => x.ToString("0")))}, lost {string.Join(" ", t.Damage.Select(x => (x * 100).ToString("0") + "%"))}, longest wait {t.Stuck:0} s, {t.Most} small hits at most, hurt {t.Hurt}, soldiers {t.Kills}, strokes on the shell: {t.Nothing} nothing {t.Partial} little {t.Right} right"; Debug.Log($"TALE {id}{text}\n   {string.Join(", ", seen.Select(x => x.Key + " " + x.Value))}");
            foreach (var t in tales) { Assert.IsTrue(t.Won, id + " still stands"); Assert.GreaterOrEqual(t.Opened.Count, 2, "it must have changed before it falls"); Assert.Greater(t.Most, 100); }
        }

        /// <summary>A bug report has to bring back every guardian in any of its forms.</summary>
        [Test] public void AReportBringsEveryGuardianBack([ValueSource(nameof(Each))] string id)
        {
            string Load(string n) => System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/" + n); var world = WorldDef.Parse(Load("World.json"));
            for (int form = 0; form < 3; form++)
            {
                var place = new Plan(world.chapters[0], 9, data); var b = Meet(id, 21, 3, 2); b.Boss.Round = b.Boss.Phase = form; var rec = new Recorder(data, place); var bot = new Bot(); for (int k = 0; k < 2600; k++) { b.Hero.Hp = b.Hero.MaxHp; var i = bot.Next(b, 0); b.Events.Clear(); rec.Before(b, null, i); b.Step(i); Assert.IsNull(rec.After(b), id + " does what the game reports as impossible"); if (b.Hero.Hp < b.Hero.MaxHp) rec.Cut(); }
                var file = new System.IO.MemoryStream(); rec.Save(file); var (b2, c2, inputs, there) = Recorder.Load(new System.IO.MemoryStream(file.ToArray()), data, world); foreach (var i in inputs) { b2.Events.Clear(); b2.Step(i); }
                byte[] Bytes(Battle x) { var m = new System.IO.MemoryStream(); new State(x.Data, x == b ? place : there).Write(new System.IO.BinaryWriter(m), x, null); return m.ToArray(); } Assert.AreEqual(b.Boss.Pos, b2.Boss.Pos, id + form); CollectionAssert.AreEqual(Bytes(b), Bytes(b2), id + " in form " + form);
            }
        }

        /// <summary>Whoever only strikes at the guardian must never get through, or there is nothing to discover.</summary>
        [Test] public void StrokesAloneNeverOpenAShell([ValueSource(nameof(Each))] string id)
        {
            var b = Meet(id, 5, 3); var o = b.Boss; Run(b, 200); for (int k = 0; k < 400 && o.Sealed; k++) { var p = Pigments.Primaries[k % 3]; for (int part = 0; part < 7; part++) if (id != "wolf" && id != "eraser" || k % 40 == 0) o.Hurt(b, 200, 50, p, p, Mathf.Min(part, Mathf.Max(0, o.Body.Count - 1))); if (id is "general" or "monk" or "moth" or "mountain") Run(b, 1); if (id == "mountain") break; }
            Assert.AreEqual(o.Def.hp, o.Hp); Assert.AreEqual(0, o.Round); Assert.IsFalse(o.Bare > 0, id);
        }

        [Test] public void AnOpenGuardianClosesAgainAndHasChanged([ValueSource(nameof(Each))] string id)
        {
            var b = Meet(id, 9, 3); var o = b.Boss; Run(b, 60); typeof(Boss).GetMethod("Crack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(o, new object[] { b, 2f, Pigment.R, o.Pos, true }); Assert.Greater(o.Bare, 400); Assert.AreEqual(0, b.Hazards.Count); int t = 0; while (o.Bare > 0) { Run(b, 1); t++; Assert.AreEqual(0, b.Hero.Hp - b.Hero.MaxHp, "nobody strikes her now"); } Assert.AreEqual(o.Def.window * 60, t, 2); Assert.AreEqual(1, o.Round); Assert.AreEqual(1, o.Phase); Run(b, Boss.Growth + 2); Assert.AreEqual(1, o.Shell, .02f); Assert.IsTrue(o.Sealed);
        }

        /// <summary>Hurries it into its other shape and waits until that shape begins to attack.</summary>
        static Battle Changed(string id, string shape, int wash) { var b = Meet(id, 11, 3, wash); int t = 0; b.Boss.Phase = 1; while (!(b.Boss.Guise == shape && b.Boss.Away) && t++ < 60 * 60) Run(b, 1); Assert.AreEqual(shape, b.Boss.Guise); return b; }

        [Test] public void AShapeOfPaintCannotBeTouchedAndEndsByItself([Values("general:edict", "serpent:flood", "wolf:moon")] string who, [Values(0, 1, 2)] int wash)
        {
            var w = who.Split(':'); var b = Changed(w[0], w[1], wash); var o = b.Boss; float hp = o.Hp; int most = 0, hurt = 0, t = 0; for (; o.Away && t < 60 * 30; t++) { o.Hurt(b, 500, 500, Pigment.R, Pigment.R, 0); o.Reel(b, Pigment.K); Run(b, 1); most = Mathf.Max(most, b.Hazards.Count); foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt) hurt++; }
            Assert.AreEqual(hp, o.Hp); Assert.IsFalse(o.Stunned); Assert.Less(t, 60 * 15); Assert.Greater(most, 1); Assert.Greater(hurt, 2, "standing still is no answer"); Assert.IsTrue(o.Resting); Assert.Greater(o.Body.Count, 0); Debug.Log($"{who} {wash + 1}: {t / 60f:0.0} s, up to {most} attacks at once, someone who stands still is hurt {hurt} times");
        }

        [Test] public void DodgingWellWearsAShapeOut([Values("general:edict", "serpent:flood", "wolf:moon")] string who)
        {
            var w = who.Split(':'); var b = Changed(w[0], w[1], 0); var o = b.Boss; float shell = o.Shell; int t = 0; while (o.Away && t++ < 60 * 20) { var i = new InputFrame(); foreach (var x in b.Threats) if (x.Sure && x.Left is > 0 and < 6) { i.Dodge = b.Hero.Mode is HeroMode.Free or HeroMode.Strike; i.Move = b.Hero.Pos.x > 0 ? Vector3.left : Vector3.right; } if (b.Hero.Ink > 0 && b.Hero.Mode == HeroMode.Free && t % 7 == 0) i.R = true; Run(b, 1, () => i); }
            Debug.Log($"{who}: worn out after {t / 60f:0.0} s"); Assert.Less(o.Shell, shell - .3f);
        }

        [Test] public void AWaveIsRiddenOrLeaptOver()
        {
            var h = new Hazard { Shape = Zone.Wave, Pos = new Vector3(0, 0, -20), Size = 40, Width = 15, Windup = 10, Active = 80, T = 50 }; Assert.IsTrue(h.Hits(Vector3.zero)); Assert.IsFalse(h.Hits(Vector3.up * 2.5f)); Assert.IsFalse(h.Hits(Vector3.forward * 3)); Assert.IsTrue(h.Covers(Vector3.forward * 3)); Assert.IsFalse(h.Covers(Vector3.back * 3)); int first = 0; for (h.T = 0; h.T < 90; h.T++) if (h.Hits(Vector3.zero)) { first = h.T; break; } Assert.AreEqual(first, h.Lands(Vector3.zero), 1, "the signal must not come later than the water");
        }

        /// <summary>From where it stops following her there is time to run out of everything no dodge helps in, with a moment to notice it.</summary>
        [Test] public void EveryAreaLeavesAWayOut([ValueSource(nameof(Each))] string id)
        {
            const int Notice = 14; var b = Meet(id, 5, 3); var o = b.Boss; var bot = new Bot(); var seen = new Dictionary<Hazard, (Vector4 at, int slack)>(); float yaw = 0; int tight = 0, all = 0; string names = "";
            for (int t = 0; t < 60 * 150 && !o.Dead; t++)
            {
                b.Events.Clear(); b.Hero.Hp = b.Hero.MaxHp; yaw = Mathf.LerpAngle(yaw, b.Hero.Yaw, .02f); b.Step(bot.Next(b, yaw)); var me = b.Hero.Pos; me.y = 0;
                foreach (var h in b.Hazards)
                {
                    if (h.Ask != Ask.Leave || h.T < 1 || h.T >= h.Windup) continue; var now = new Vector4(h.Pos.x, h.Pos.z, h.Yaw, h.Size); if (!seen.TryGetValue(h, out var s) || (s.at - now).sqrMagnitude > .0004f)
                    {
                        bool Bad(Vector3 q) => b.Hazards.Exists(x => x.Ask == Ask.Leave && !x.Done && x.T >= 0 && x.T < x.Windup + x.Active && x.Covers(q)); float need = h.Covers(me) ? 99 : 0; for (float m = .5f; m < 24 && need > 90; m += .5f) for (int k = 0; k < 24; k++) if (!Bad(me + Hero.Dir(k * 15) * (m + .3f))) { need = m / b.Data.Hero.run * 60; break; } seen[h] = (now, (int)(h.Lands(me) - h.T - need) - Notice);
                    }
                    if (h.T == h.Windup - 1) { all++; if (seen[h].slack < 0) { tight++; names += $" {o.Phase} {o.Move?.id} {h.Shape} {seen[h].slack}"; } }
                }
            }
            Assert.AreEqual(0, tight, $"{tight} of {all}: {names}");
        }

        [Test] public void AWrongStrokeIsAnsweredAndNothingHelps()
        {
            var b = Meet("heron", 4, 3); var o = b.Boss; int t = 0; Run(b, 30); while (o.Wrath == 0 && t++ < 60 * 20) { b.Hero.Pos = o.Pos + Vector3.back * 2; Run(b, 1, () => new InputFrame { R = b.Tick % 20 == 0 }); } Assert.Greater(o.Wrath, 0); bool struck = false; for (int k = 0; k < Boss.Wind + 2; k++) { Run(b, 1, () => new InputFrame { Dodge = true, Jump = b.Tick % 2 == 0, Move = Vector3.back }); struck |= b.Events.Exists(e => e.Kind == EventKind.Spite && e.Count == -1) && b.Events.Exists(e => e.Kind == EventKind.HeroHurt); } Assert.IsTrue(struck);
        }

        [Test] public void HarderWashesKnowMore()
        {
            foreach (var d in data.Bosses) { if (d.id is "deer" or "daruma") continue; Assert.IsTrue(d.window > 0 && d.army > 0 && d.patterns.Length == 3, d.id); int Moves(int w) => string.Join(" ", d.In(w).patterns).Split(' ').Length; Assert.AreEqual(d.hp, d.In(0).hp); Assert.Greater(d.In(1).hp, d.hp); Assert.Greater(d.In(2).hp, d.In(1).hp); Assert.Greater(Moves(1), Moves(0)); Assert.Greater(Moves(2), Moves(1)); for (int w = 0; w < 3; w++) foreach (var p in d.In(w).patterns) foreach (var m in p.Split(' ')) Assert.IsNotNull(d.In(w).Move(m), m); }
        }

        [Test] public void TheRightColourStopsTheRush()
        {
            var b = Meet("serpent", 2, 2); var s = (Serpent)b.Boss; int t = 0; while (!(s.Move?.id == "rush" && s.T == s.Move.W - 5) && t++ < 3000) Run(b, 1); var c = s.Calls[0]; float shell = s.Shell; s.Hurt(b, 10, 0, c, c, 0); Assert.IsTrue(s.Stunned); Assert.AreEqual(0, b.Hazards.Count); Assert.Less(s.Shell, shell - .1f);
        }

        [Test] public void ACompanyWhoseChargeIsDodgedRunsIntoItsMaster()
        {
            var b = Meet("general", 4, 3); var g = (General)b.Boss; g.Round = g.Phase = 2; int t = 0, turned = 0; while (turned == 0 && t++ < 60 * 60) { var i = new InputFrame(); foreach (var x in b.Threats) if (x.Sure && x.Left is > 0 and < 6) { i.Dodge = b.Hero.Mode is HeroMode.Free or HeroMode.Strike; i.Move = Vector3.left; } Run(b, 1, () => i); foreach (var e in b.Events) if (e.Kind == EventKind.BossPart && e.Foe == "turned") turned++; }
            Assert.AreEqual(1, turned); float shell = g.Shell; Run(b, 60 * 5); Assert.Less(g.Shell, shell - .1f);
        }
    }
}
