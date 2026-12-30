using System.Linq;
using BloomGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace BloomGame.Tests
{
    public class PaintingTests
    {
        static readonly ArtInfo[] Art = new[] { "Paper", "Peaks", "Peaks2", "Torii", "Temple", "Girl_Back", "Girl_Surf", "Goddess", "Serpent", "Wolf", "Pine" }.Select(n => new ArtInfo { Name = n, Aspect = 1.5f }).ToArray();
        static PaintingKit Kit() => PaintingKit.Parse(System.IO.File.ReadAllText("Assets/BloomGame/Resources/Data/Painting.json"));

        static Chronicle Battle(int marks)
        {
            var c = new Chronicle { Ticks = marks * 30 }; var r = new Rng(5);
            for (int k = 0; k < marks; k++) c.Marks.Add(new Mark { Tick = k * 30, Pigment = (Pigment)(1 + r.Range(0, Pigments.Count - 1)), Shape = (Shape)r.Range(0, 4), Pos = new Vector2(r.Range(-30f, 30f), r.Range(-30f, 30f)), Yaw = r.Range(0f, 360f), Reach = 6, Angle = 120, Weight = 155 });
            for (int k = 0; k < 30; k++) c.Surfs.Add(new Mark { Tick = k * 8, Run = 1, Pigment = Pigment.B, Pos = new Vector2(k, k * .5f), Weight = 40 });
            return c;
        }

        [Test] public void SameBattleAndSeedGiveTheSamePainting() => Assert.AreEqual(Composer.Compose(Battle(90), Kit(), Art, 4).Digest(), Composer.Compose(Battle(90), Kit(), Art, 4).Digest());
        [Test] public void SeedsGiveDifferentPaintings() => Assert.AreEqual(12, Enumerable.Range(1, 12).Select(s => Composer.Compose(Battle(90), Kit(), Art, (uint)s).Digest()).Distinct().Count());
        [Test] public void SavedPaintingComesBackIdentical() { var p = Composer.Compose(Battle(90), Kit(), Art, 4); Assert.AreEqual(p.Digest(), Painting.FromJson(p.ToJson()).Digest()); }
        [Test] public void AnEmptyBattleStillMakesAPainting() => Assert.IsTrue(Composer.Compose(new Chronicle(), Kit(), Art, 1).ops.Any(o => o.subject == "Girl"));

        [Test] public void NewVariantLeavesEverythingElseInPlace()
        {
            string Rest(ArtInfo[] art) => string.Join("|", Composer.Compose(Battle(90), Kit(), art, 9).ops.Where(o => o.subject != "Torii").Select(o => o.subject + o.art + o.pos + o.seed)); var more = Art.Append(new ArtInfo { Name = "Torii_Snow", Aspect = 1.5f }).ToArray();
            Assert.AreEqual(Rest(Art), Rest(more));
        }

        /// <summary>Pictures arrive as Girl_Surf_Ink2 or Temple_Snow_3. Each must follow the rule of its variant, and many pictures of one must not crowd out the others.</summary>
        [Test] public void NumberedPicturesFollowTheirVariant()
        {
            var kit = Kit(); string Of(string n) => PaintingKit.VariantOf(n, kit.Owner(n)); foreach (var (name, id) in new[] { ("Girl_Surf_Ink2", "Surf"), ("Temple_Snow_3", "Snow"), ("Temple_Ink3", ""), ("Temple", ""), ("Serpent3_2", "3"), ("Peaks2", "2"), ("Bamboo_2", "2"), ("Goddess2_3", "2"), ("Wolf_Howling", "Howling") }) Assert.AreEqual(id, Of(name), name);
            var art = Art.Concat(new[] { "Girl_Leap", "Girl_Leap_2", "Girl_Leap_3", "Girl_Leap_4" }.Select(n => new ArtInfo { Name = n, Aspect = 1 })).ToArray(); int Leaps(Chronicle c) => Enumerable.Range(1, 60).Count(s => Composer.Compose(c, kit, art, (uint)s).ops.Any(o => o.art.StartsWith("Girl_Leap"))); var jumpy = Battle(40); jumpy.Count("jumps", 20); Assert.AreEqual(0, Leaps(Battle(40))); Assert.That(Leaps(jumpy), Is.InRange(8, 45));
        }

        [Test] public void PlayingDecidesWhatIsPainted()
        {
            var c = Battle(60); c.Do("goddess", Pigment.W, Vector3.zero); var p = Composer.Compose(c, Kit(), Art, 2);
            Assert.IsTrue(p.ops.Any(o => o.art == "Goddess")); Assert.IsFalse(Composer.Compose(Battle(60), Kit(), Art, 2).ops.Any(o => o.art == "Goddess"));
        }

        [Test] public void StrokesCoverTheCanvasAndFitTheTimelapse()
        {
            foreach (int marks in new[] { 40, 60, 300, 2000 }) { var p = Composer.Compose(Battle(marks), Kit(), Art, 3); Assert.Greater(p.covered, .97f, marks + " strokes"); Assert.IsTrue(p.ops.Where(o => o.stage != Stage.Picture).All(o => o.at >= 0 && o.at + o.span <= 1), marks + " strokes"); }
        }

        [Test] public void OnlyABeatenFoeOpensItsPart()
        {
            var c = Battle(60); for (int k = 20; k < 26; k++) { var m = c.Marks[k]; m.Foe = "oni"; c.Marks[k] = m; }
            Assert.IsFalse(Composer.Compose(c, Kit(), Art, 2).ops.Any(o => o.subject == "Stroke" && o.at > .9f && o.part != 0)); c.Ticks = 26 * 30; c.Do("oni", Pigment.R, Vector3.zero);
            Assert.IsTrue(Composer.Compose(c, Kit(), Art, 2).ops.Where(o => o.subject == "Stroke").OrderBy(o => o.at).Last().part == 1);
        }

        [Test] public void DeedsArePaintedWhereAndWhenTheyHappened()
        {
            var early = Battle(90); early.Deeds.Add(new Deed { Name = "perfect", Tick = 300, Pigment = Pigment.R, Pos = new Vector2(-24, 0), Size = 1 }); early.Deeds.Add(new Deed { Name = "perfect", Tick = 2400, Pigment = Pigment.B, Pos = new Vector2(24, 0), Size = 1 });
            for (uint seed = 1; seed < 8; seed++)
            {
                var p = Composer.Compose(early, Kit(), Art, seed); var at = p.captions.Where(c => c.key == "memory.perfect").ToList(); Assert.AreEqual(2, at.Count, "seed " + seed); Assert.Less(at[0].pos.x, at[1].pos.x, "seed " + seed); Assert.Less(at[0].at, at[1].at, "seed " + seed);
                foreach (var o in p.ops.Where(o => o.subject == "Butterflies")) Assert.IsTrue(p.ops.Any(s => s.stage == Stage.Stroke && s.pigment == o.pigment && s.path is { Length: 5 } && Mathf.Abs(s.path[2].x - o.pos.x) < .05f), "its own brush paints it");
            }
        }

        /// <summary>The scroll is read like the battle: what happened later stands further right and is painted later.</summary>
        [Test] public void TheScrollRunsFromLeftToRight()
        {
            foreach (var end in new[] { "", "won", "lost" }) for (uint seed = 1; seed < 5; seed++)
                {
                    var c = Battle(200); if (end != "") { c.Count("chapter"); c.Count(end); } var p = Composer.Compose(c, Kit(), Art, seed); var strokes = p.ops.Where(o => o.stage == Stage.Stroke && o.subject == "Stroke").OrderBy(o => o.at).Select(o => o.path.Average(q => q.x)).ToArray(); int fifth = strokes.Length / 5; float before = -1;
                    for (int k = 0; k < 5; k++) { float x = strokes.Skip(k * fifth).Take(fifth).Average(); Assert.Greater(x, before + .05f, $"{end} seed {seed} part {k}"); before = x; }
                }
        }

        [Test] public void WinningAndFallingEndDifferently()
        {
            Painting End(string how) { var c = Battle(120); c.Count("chapter"); c.Do("general", Pigment.R, Vector3.zero); if (how == "lost") c.Do("falls", Pigment.K, Vector3.zero); c.Count(how); return Composer.Compose(c, Kit(), Art, 3); } var won = End("won"); var lost = End("lost");
            Assert.IsTrue(won.ops.Any(o => o.subject == "Girl")); Assert.IsTrue(won.ops.Any(o => o.subject == "Seal")); Assert.IsFalse(lost.ops.Any(o => o.subject is "Girl" or "Seal")); Assert.IsTrue(lost.ops.Any(o => o.subject == "Fallen"));
            float Reach(Painting p) => p.ops.Where(o => o.subject == "Stroke").Max(o => o.path.Max(q => q.x)) / p.aspect; Assert.Greater(Reach(won), .93f); Assert.Less(Reach(lost), .75f);
        }

        /// <summary>A typo in the data would silently drop a subject from every painting.</summary>
        [Test] public void KitHasNoTypos()
        {
            var kit = Kit(); var stats = new[] { "kills", "combo", "seconds", "goddess", "perfect", "white", "hurt", "falls", "surf", "surfing", "counter", "great", "flow", "ride", "well", "prologue", "river", "lanterns", "grove", "minutes", "pace", "hour", "month", "oni", "general", "serpent", "wolf", "chapter", "won", "lost", "jumps", "r", "g", "b", "m", "y", "c", "w", "k" }; var slots = kit.compositions.SelectMany(c => c.slots).Select(s => s.name).ToHashSet();
            var lines = kit.subjects.SelectMany(s => (s.when ?? new string[0]).Concat((s.variants ?? new PaintingKit.Variant[0]).SelectMany(v => v.when ?? new string[0]))).Concat(kit.compositions.SelectMany(c => c.when ?? new string[0]));
            foreach (var t in lines.SelectMany(l => l.Split(' '))) CollectionAssert.Contains(stats, PaintingKit.StatOf(t)); foreach (var s in kit.subjects) { Assert.Greater(s.weight, 0, s.id); Assert.IsTrue(s.id == "Paper" || s.grows != "" || stats.Contains(s.from) || slots.Contains(s.slot), s.id); }
            foreach (var p in "RYBOGPVAHTIMWK") Assert.IsTrue(kit.subjects.Any(s => s.grows.Contains(p)), "nothing grows from " + p);
        }
    }
}
