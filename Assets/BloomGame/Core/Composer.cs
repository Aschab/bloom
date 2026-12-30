using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Turns a battle into a handscroll that is read from left to right: x is when something happened, y where on the battlefield. Same battle, kit and seed give the same painting.
    /// Every choice draws from its own random stream, so adding a variant to one subject does not reshuffle the rest.
    /// </summary>
    public sealed class Composer
    {
        const int GY = 18; const float Epilogue = .56f, Full = .975f, Begun = .46f, Usual = 1.7778f;      // Epilogue: the last stretch of paper, which shows how it ended. Begun: how far a chapter's scroll reaches before anything is won
        struct Part { public Rect Area; public string Foe; }
        struct Memory { public Mark Mark; public Rect Area; public float At; }

        readonly Chronicle log; readonly PaintingKit kit; readonly (ArtInfo Info, PaintingKit.Subject Owner, string Variant)[] art; readonly Painting p; readonly Pigment[] rank; readonly PaintingKit.Composition comp; readonly uint seed;
        readonly bool story, lost, over; readonly float wide, last, end; readonly int GX;      // canvas width, where the battle stops, where the paint stops
        readonly List<Rect> occupied = new(), aloft = new(); readonly List<float> occupiedBase = new(); readonly List<Part> parts = new(); readonly List<Memory> memories = new(); Rect girl, seal;
        readonly float[] cover, want; readonly Pigment[] owner; int[] ticks = System.Array.Empty<int>(); float[] sums, depth;

        public static Painting Compose(Chronicle log, PaintingKit kit, ArtInfo[] art, uint seed) => new Composer(log, kit, art, seed).p;

        Composer(Chronicle c, PaintingKit k, ArtInfo[] a, uint s)
        {
            log = c; kit = k; seed = s; art = a.Select(x => (x, kit.Owner(x.Name))).Where(x => x.Item2 != null).Select(x => (x.x, x.Item2, PaintingKit.VariantOf(x.x.Name, x.Item2))).ToArray(); log.Weigh(); rank = log.Ranking(); story = log["chapter"] > 0; lost = log["lost"] > 0; bool won = log["won"] > 0; over = !story || lost || won;
            var r = Stream("composition"); comp = Pick(kit.compositions.Where(x => PaintingKit.Holds(x.when, log)).ToList(), x => x.weight, ref r); wide = comp.aspect > 0 ? comp.aspect : kit.aspect; GX = Mathf.RoundToInt(wide * GY); cover = new float[GX * GY]; want = new float[GX * GY]; owner = new Pigment[GX * GY];
            float won5 = !story || won ? 1 : Mathf.Clamp01(log.Deeds.Count(d => d.Name is "general" or "well" or "serpent") / 5f); end = wide * Mathf.Lerp(Begun, Full, won5); last = over ? end - Epilogue : end;
            p = new Painting { seed = s, aspect = wide, composition = comp.id, horizon = comp.ground[1] }; Measure(); Slots(); Memories(); Plants(); Brush(); Captions();
            var order = p.ops.Select((o, i) => (o, i)).OrderBy(x => x.o.stage).ThenBy(x => x.o.stage == Stage.Stroke ? x.o.at : x.o.layer).ThenBy(x => x.i).Select(x => x.o).ToList(); p.ops.Clear(); p.ops.AddRange(order);
        }

        Rng Stream(string name) { uint h = 2166136261 ^ seed; foreach (char ch in name) h = (h ^ ch) * 16777619; h ^= h >> 15; h *= 2246822519; h ^= h >> 13; return new Rng(h); }

        static T Pick<T>(List<T> from, System.Func<T, float> weight, ref Rng r)
        {
            float w = r.Value * from.Sum(weight); foreach (var x in from) if ((w -= weight(x)) <= 0) return x; return from.Count > 0 ? from[^1] : default;
        }

        Pigment Resolve(string tint) => tint switch { "" => Pigment.None, "Main" => rank[0], "Second" => rank[1], "Third" => rank[2], "Chosen" => log.Deeds.Where(d => d.Name == "deer").Select(d => d.Pigment).Append(rank[0]).First(), _ => Pigments.Parse(tint) };
        /// <summary>Numbers in the kit are meant for a 16:9 sheet; a longer scroll takes more.</summary>
        int Scaled(int n) => Mathf.CeilToInt(n * end / Usual - .01f);

        // ------------------------------------------------------------ time and battlefield to canvas
        static bool Guardian(string foe) => foe is "general" or "serpent" or "wolf";

        void Measure()
        {
            var all = log.Marks.Concat(log.Surfs).OrderBy(m => m.Tick).ToList(); ticks = all.Select(m => m.Tick).ToArray(); depth = all.Select(m => m.Pos.y).ToArray(); sums = new float[all.Count]; float sum = 0; for (int k = 0; k < all.Count; k++) sums[k] = sum += all[k].Weight * (Guardian(all[k].Foe) ? 2.2f : 1);      // a guardian needs room on the scroll
        }

        int Near(int tick) { int lo = 0, hi = ticks.Length - 1; while (lo < hi) { int m = (lo + hi) / 2; if (ticks[m] < tick) lo = m + 1; else hi = m; } return lo; }

        /// <summary>How much of the battle's brushwork was done by then, 0 to 1. Busy moments take more room, empty ones none.</summary>
        float Share(int tick) => ticks.Length == 0 ? .5f : tick > ticks[^1] ? 1 : sums[Near(tick)] / sums[^1];
        const float Edge = .07f; float X(int tick) => Mathf.Lerp(Edge, last - .05f, Share(tick));
        float When(int tick) => .04f + .84f * Share(tick);
        /// <summary>When the brush passes this place.</summary>
        float Passing(float x) => x < last ? .04f + .84f * Mathf.InverseLerp(Edge, last - .05f, x) : .89f + .05f * Mathf.InverseLerp(last, end, x);

        /// <summary>Height on the scroll: how far up the battlefield something happened, compared with the fighting around that moment.</summary>
        float Y(int tick, float z)
        {
            if (ticks.Length == 0) return .5f; int at = Near(tick), a = Mathf.Max(0, at - 14), b = Mathf.Min(ticks.Length - 1, at + 14); float mean = 0, spread = 0; for (int k = a; k <= b; k++) mean += depth[k] / (b - a + 1); for (int k = a; k <= b; k++) spread += Mathf.Abs(depth[k] - mean) / (b - a + 1);
            return .5f + .44f * Mathf.Clamp((z - mean) / (2 * Mathf.Max(spread, 3)), -1, 1);
        }

        Vector2 Place(int tick, Vector2 world) => new(X(tick), Y(tick, world.y));

        /// <summary>Things standing in the landscape shrink towards the horizon.</summary>
        float Size(float y) => Mathf.Lerp(1.15f, .42f, Mathf.InverseLerp(comp.ground[0], comp.ground[1], y));
        static float Depth(float y) => 50 + (1 - y) * 30;

        // ------------------------------------------------------------ the hidden picture
        struct Look { public PaintingKit.Subject Subject; public PaintingKit.Variant Variant; public string Art; public float Aspect, Weight; public string Recipe => Art != "" ? "" : Variant.recipe != "" ? Variant.recipe : Subject.recipe; }
        readonly HashSet<string> shown = new();      // pictures already in this painting
        Look Choose(PaintingKit.Subject s, ref Rng r) { var l = Pick(Looks(s), x => x.Weight, ref r); if (l.Art != "") shown.Add(l.Art); return l; }
        sealed class Set { public PaintingKit.Slot Slot; public PaintingKit.Subject Sub; public Look Look; public float X, Y, W, H; public bool Flip; public Rng R; }

        List<Look> Looks(PaintingKit.Subject s)
        {
            var list = new List<Look>(); var used = new List<string>();
            foreach (var (a, owner, id) in art)
            {
                if (owner.id != s.id && owner.id != s.shares) continue; var v = s.variants?.FirstOrDefault(x => x.id == id) ?? new PaintingKit.Variant { id = id }; used.Add(id);
                if (PaintingKit.Holds(v.when, log)) list.Add(new Look { Subject = s, Variant = v, Art = a.Name, Aspect = a.Aspect, Weight = v.weight * (shown.Contains(a.Name) ? .04f : 1) });
            }
            for (int k = 0; k < list.Count; k++) { var l = list[k]; l.Weight /= used.Count(u => u == l.Variant.id); list[k] = l; }      // three pictures of one variant share its chance
            if (s.recipe == "" || list.Count > 0 && s.drawn <= 0) return list;
            var own = s.variants?.Where(v => !used.Contains(v.id)).ToArray(); if (own == null || own.Length == 0) own = new[] { new PaintingKit.Variant() };
            foreach (var v in own) if (PaintingKit.Holds(v.when, log)) list.Add(new Look { Subject = s, Variant = v, Art = "", Aspect = 1, Weight = v.weight * (list.Count > 0 ? s.drawn : 1) });
            return list;
        }

        void Slots()
        {
            var uses = new Dictionary<string, int>(); var sets = new List<Set>(); int n = 0; bool waiting = false; var paper = kit.subjects.First(s => s.id == "Paper"); var pr = Stream("Paper"); p.paper = Pick(Looks(paper), l => l.Weight, ref pr).Art;
            foreach (var slot in comp.slots) for (int q = 0; q < slot.repeat; q++)
                {
                    var r = Stream(slot.name + n++); if (r.Value > slot.chance) continue;
                    var fit = kit.subjects.Where(s => s.slot == slot.name && (slot.only == "" || s.id == slot.only) && uses.GetValueOrDefault(s.id) < s.max && PaintingKit.Holds(s.when, log) && Looks(s).Count > 0).ToList(); if (fit.Count == 0) continue;
                    int top = fit.Max(s => s.priority); var sub = Pick(fit.Where(s => s.priority == top).ToList(), s => s.weight, ref r); var look = Choose(sub, ref r); uses[sub.id] = uses.GetValueOrDefault(sub.id) + 1; bool drawn = look.Art == "";
                    float size = r.Range(slot.size[0], slot.size[1]) * sub.scale * look.Variant.scale, x = Mathf.Lerp(slot.x[0], slot.x[1], (q + r.Value) / slot.repeat), y = r.Range(slot.y[0], slot.y[1]), h = drawn ? size : size / Mathf.Sqrt(look.Aspect), w = drawn ? size : h * look.Aspect; if (look.Recipe is "Mist" or "Water") w = wide;
                    var set = new Set { Slot = slot, Sub = sub, Look = look, Y = slot.name == "beast" ? Mathf.Min(y, .96f - h) : y, W = w, H = h, Flip = sub.flip && r.Value < .5f, R = r }; string by = slot.follow != "" ? slot.follow : sub.follow; var lead = sets.Find(o => o.Sub.id == by); if (story && sub.hard && !Beaten(sub.foe)) { if (waiting || !Met(sub.foe) && end + w * .9f > wide) continue; waiting = true; }      // beyond the paint only the next guardian waits
                    set.X = slot.end ? end + x : slot.follow != "" ? lead == null ? last - w * .4f + x : lead.X + x : lead != null ? lead.X : x * wide; if (slot.edge) { set.X = x < .5f ? w * .5f - .02f : wide - w * .5f + .02f; set.Flip = x >= .5f; } if (sub.hard) Date(set, sets.Count(o => o.Sub.hard)); sets.Add(set);
                }
            // Two hard parts never stand in each other: the later one moves on, or the row is pushed back from the end of the paper.
            var hard = sets.Where(o => o.Sub.hard).OrderBy(o => o.X).ToList(); for (int k = 1; k < hard.Count; k++) if (!story || Beaten(hard[k].Sub.foe)) hard[k].X = Mathf.Max(hard[k].X, hard[k - 1].X + Apart(hard[k - 1], hard[k])); float limit = wide - .03f; for (int k = hard.Count - 1; k >= 0; k--) { if (story && !Beaten(hard[k].Sub.foe)) { limit = Mathf.Min(limit, hard[k].X - hard[k].W * .34f); continue; } hard[k].X = Mathf.Min(hard[k].X, limit - hard[k].W * .5f); if (k > 0) limit = hard[k].X - Apart(hard[k - 1], hard[k]) + hard[k - 1].W * .5f; }
            static float Apart(Set a, Set b) => (a.W + b.W) * .5f * .84f;
            foreach (var gate in sets.Where(o => o.Slot.name == "landmark" && !o.Sub.hard)) foreach (var h in hard.Where(o => o.Slot.name == "landmark"))
                { float room = (gate.W + h.W) * .5f * .92f, near = gate.X - h.X; if (Mathf.Abs(near) >= room) continue; float before = h.X - room; gate.X = before > gate.W * .4f && (near < 0 || h.X + room > last) ? before : h.X + room; }
            foreach (var set in sets) Hang(set, set.Slot.follow != "" ? sets.Find(o => o.Sub.id == set.Slot.follow) : null);
        }

        /// <summary>A guardian stands where the fight against it ended. One that was not beaten waits further on, where the paper is still bare.</summary>
        void Date(Set s, int turn)
        {
            var kills = log.Deeds.Where(d => story ? d.Name == s.Sub.foe : Giant(d)).Skip(story ? 0 : turn).ToList(); if (kills.Count > 0) { s.X = Mathf.Clamp(X(kills[0].Tick) - s.W * .22f, s.W * .5f + .03f, last - s.W * .2f); return; }
            if (story) s.X = Met(s.Sub.foe) ? end + s.W * .10f : end + s.W * .5f;
        }

        bool Beaten(string foe) => log.Deeds.Any(d => d.Name == foe);
        bool Met(string foe) => log.Marks.Any(m => m.Foe == foe);

        void Hang(Set s, Set lead)
        {
            var (sub, look, slot, r) = (s.Sub, s.Look, s.Slot, s.R); if (lead != null) s.X = lead.X + Mathf.Lerp(slot.x[0], slot.x[1], .5f); if (slot.name == "moon" || slot.end) s.X = Mathf.Clamp(s.X, s.W * .5f, wide - s.W * .5f + (slot.name == "seal" ? .02f : .06f)); float px = s.X, y = s.Y, w = s.W, h = s.H; var tint = Resolve(look.Variant.tint != "" ? look.Variant.tint : sub.tint); var area = new Rect(px - w * .5f, y, w, h);
            if (look.Recipe is "Mist" or "Water" && sub.follow == "") px = wide * .5f; bool top = slot.name == "seal"; int part = sub.hard && parts.Count < 3 ? parts.Count + 1 : 0; if (part > 0) parts.Add(new Part { Area = area, Foe = sub.foe });
            p.ops.Add(new PaintOp { subject = sub.id, art = look.Art, recipe = look.Recipe, pos = new Vector2(px, y), size = new Vector2(w, h), flip = s.Flip, pigment = tint, tint = tint, alpha = sub.alpha, layer = slot.layer >= 0 ? slot.layer : Depth(y), at = .945f, span = .045f, seed = r.Next(), stage = top ? Stage.Top : Stage.Picture, part = part });
            if (sub.mist > 0) p.ops.Add(new PaintOp { subject = "Mist", art = "", recipe = "Bank", pos = new Vector2(px, y + h * .06f), size = new Vector2(w * sub.mist, h * .42f), alpha = 1, layer = p.ops[^1].layer + .5f, seed = r.Next() });
            if (slot.name == "figure") girl = new Rect(px - w * .3f, y, w * .6f, h); if (top) seal = area; if (slot.name is "beast" or "moon" or "frame" || slot.end && y > comp.ground[1]) aloft.Add(area); if (sub.brush != "" && !top) memories.Add(new Memory { Mark = new Mark { Pigment = Resolve(sub.brush), Weight = 155 }, Area = Rect.MinMaxRect(Mathf.Max(area.xMin, .02f), Mathf.Max(area.yMin, .02f), Mathf.Min(area.xMax, wide - .02f), Mathf.Min(area.yMax, .98f)), At = Passing(px) });
            if (slot.name is "figure" or "landmark" or "moon" or "frame" or "ending" or "opening") Each(area, c => want[c] += slot.name is "figure" or "ending" ? .5f : .25f);
            bool low = sub.hard && y < comp.ground[1]; if (!top && (slot.layer < 0 || slot.edge || low)) { occupied.Add(new Rect(px - w * .42f, y, w * .84f, h * .85f)); occupiedBase.Add(low ? 1 : y); }      // nothing grows over a guardian, in front or behind
        }

        static bool Giant(Deed d) => d.Name is "oni" or "general" or "serpent" or "wolf";

        // ------------------------------------------------------------ what the player did, where and when it was done
        /// <summary>Every deed worth remembering leaves its own picture at its moment of the scroll. The brush that did it paints it.</summary>
        void Memories()
        {
            var taken = new List<Rect>(occupied); taken.AddRange(aloft); if (over) taken.Add(new Rect(last, 0, wide - last, comp.ground[1]));
            foreach (var sub in kit.subjects)
            {
                if (sub.from == "" || !PaintingKit.Holds(sub.when, log)) continue; var looks = Looks(sub); if (looks.Count == 0) continue; int n = 0, max = sub.figure ? sub.max : Scaled(sub.max); var r = Stream("memory " + sub.id); var same = new List<Vector2>();
                foreach (var d in log.Deeds.Where(q => q.Name == sub.from && q.Size >= sub.least).OrderByDescending(q => q.Size).ThenBy(q => q.Tick))
                {
                    if (n >= max) break; if (lost && d.Name == "falls" && d.Tick >= Final) continue; var look = Choose(sub, ref r); var home = Place(d.Tick, d.Pos); float y = sub.sky ? Mathf.Lerp(comp.ground[1] + .16f, .86f, home.y) : Mathf.Lerp(comp.ground[0], comp.ground[1], home.y * .92f);
                    float h = .22f * sub.scale * look.Variant.scale * (sub.sky ? .9f : sub.figure ? 1 : Size(y)) * (.85f + .35f * Mathf.Clamp01(d.Size / 25)) * r.Range(.92f, 1.08f), w = h * (look.Art == "" ? 1.1f : look.Aspect), best = 1.1f; Rect area = default; if (sub.figure) y = Mathf.Min(y, comp.ground[0] + .12f);
                    for (int k = 0; k < 84 && best > .02f; k++)      // where the place is taken: above or below it, then a little earlier or later, then smaller
                    {
                        if (k is 28 or 56) { h *= .84f; w *= .84f; } int up = k % 7, along = k / 7 % 4; float dy = (up % 2 == 0 ? -1 : 1) * ((up + 1) / 2) * .07f, dx = (along % 2 == 0 ? -1 : 1) * ((along + 1) / 2) * .10f, low = sub.sky ? comp.ground[1] + .06f : comp.ground[0] - .02f, high = sub.sky ? .97f - h : comp.ground[1];
                        var a = new Rect(Mathf.Clamp(home.x + dx, w * .5f + .02f, end - w * .5f) - w * .5f, Mathf.Clamp(y + dy, low, Mathf.Max(low, high)), w, h); float cost = Mathf.Abs(dx) * .8f + (girl.Overlaps(a) || seal.Overlaps(a) ? 1 : 0); foreach (var o in same) cost += .6f * Mathf.Max(0, 1 - (o - a.center).magnitude / .5f);
                        foreach (var t in taken) cost += Mathf.Max(0, Mathf.Min(a.xMax, t.xMax) - Mathf.Max(a.xMin, t.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, t.yMax) - Mathf.Max(a.yMin, t.yMin)) / (w * h); if (cost < best) { best = cost; area = a; }
                    }
                    if (area.width == 0) continue; n++; same.Add(area.center); taken.Add(area); occupied.Add(area); occupiedBase.Add(area.y); if (sub.sky) aloft.Add(area); var pig = d.Name == "goddess" ? Pigment.Y : d.Pigment == Pigment.None ? Pigment.K : d.Pigment; var tint = Resolve(look.Variant.tint != "" ? look.Variant.tint : sub.tint); if (sub.figure) Each(area, c => want[c] += .5f);
                    p.ops.Add(new PaintOp { subject = sub.id, art = look.Art, recipe = look.Recipe, pos = new Vector2(area.center.x, area.y), size = area.size, flip = sub.flip && r.Value < .5f, pigment = tint == Pigment.None ? pig : tint, tint = look.Art != "" && tint == Pigment.None && !sub.figure ? pig : tint, alpha = sub.alpha, layer = sub.sky ? 33 : Depth(area.y), seed = r.Next() }); memories.Add(new Memory { Mark = new Mark { Tick = d.Tick, Pigment = pig, Weight = 155 }, Area = area, At = When(d.Tick) }); Note(d, area);
                }
            }
        }

        int Final => log.Deeds.Where(d => d.Name == "falls").Select(d => d.Tick).DefaultIfEmpty(-1).Max();
        readonly List<(float worth, Caption c)> notes = new();
        void Note(Deed d, Rect area) => notes.Add((d.Name switch { "wolf" or "serpent" or "general" => 1000, "goddess" => 90, "well" or "river" or "lanterns" or "grove" => 80, "oni" => 40, _ => 20 } + d.Size, new Caption { key = "memory." + d.Name, count = d.Size, seconds = d.Tick / 60f, at = When(d.Tick), pos = new Vector2(area.center.x, area.yMax) }));

        /// <summary>The best moments, far enough apart in the timelapse to be read.</summary>
        void Captions()
        {
            foreach (var d in log.Deeds.Where(d => story && Guardian(d.Name))) { int k = p.ops.FindIndex(o => o.part > 0 && o.stage == Stage.Picture && kit.Owner(o.subject)?.foe == d.Name); if (k >= 0) { var o = p.ops[k]; Note(d, new Rect(o.pos.x - o.size.x * .5f, o.pos.y, o.size.x, o.size.y)); } }
            if (lost) notes.Add((900, new Caption { key = "memory.end", seconds = log.Ticks / 60f, at = .885f, pos = new Vector2(last + Epilogue * .5f, .46f) }));
            foreach (var (_, c) in notes.OrderByDescending(q => q.worth).ThenBy(q => q.c.at)) if (p.captions.Count < kit.captions && p.captions.All(q => Mathf.Abs(q.at - c.at) > .085f)) p.captions.Add(c); p.captions.Sort((a, b) => a.at.CompareTo(b.at));
        }

        // ------------------------------------------------------------ the player's strokes bring it out, from left to right
        void Each(Rect area, System.Action<int> act) { for (int c = 0; c < GX * GY; c++) if (area.Contains(Middle(c))) act(c); }
        Vector2 Middle(int cell) => new((cell % GX + .5f) / GX * wide, (cell / GX + .5f) / GY);
        int Cell(Vector2 at) => Mathf.Clamp((int)(at.x / wide * GX), 0, GX - 1) + Mathf.Clamp((int)(at.y * GY), 0, GY - 1) * GX;
        bool Inside(int cell) => Middle(cell).x < end - .04f;

        void Brush()
        {
            var left = new List<Mark>(log.Marks.Count); var open = new List<(int tick, int bit)>(); HardParts(left, open); int Mask(float at) => open.Where(o => When(o.tick) <= at + .001f).Sum(o => o.bit);
            var r = Stream("strokes"); int most = Scaled(kit.strokes); if (left.Count > most) left = left.Select((m, i) => (m, i)).OrderByDescending(x => x.m.Weight + 6 * Crowd(x.m)).ThenBy(x => Hash(x.i)).Take(most).OrderBy(x => x.i).Select(x => x.m).ToList();
            float bold = Mathf.Clamp(Mathf.Sqrt(2.3f * last / Mathf.Max(.01f, left.Sum(m => .0165f * Mathf.Clamp(m.Reach / 6, .75f, 1.4f) * Long(m) * Wide(m)))), .8f, 2.2f);      // few strokes are big strokes: the sheet is always covered about twice
            foreach (var run in log.Surfs.GroupBy(s => s.Run).Where(g => g.Count() >= 5).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Take(Scaled(kit.currents)))      // a ride is one long current. Its bends come from the path, its length from the time spent
            {
                var pts = Smooth(run.Select(s => s.Pos).ToList()); if (pts.Count < 3) continue; var f = run.First(); float mid = X(f.Tick), span = Mathf.Clamp(run.Count() * .012f, .3f, .9f), low = pts.Min(q => q.y), high = Mathf.Max(pts.Max(q => q.y), low + 1), y = Y(f.Tick, f.Pos.y); float left0 = Mathf.Clamp(mid - span * .4f, .03f, Mathf.Max(.03f, last - span));
                Stroke("Brush", f.Pigment, pts.Select((q, i) => new Vector2(left0 + span * i / (pts.Count - 1), Mathf.Clamp(y + ((q.y - low) / (high - low) - .5f) * .22f, .05f, .95f))).ToList(), .03f * Mathf.Min(bold, 1.8f), When(f.Tick), .03f, .85f, Mask(When(f.Tick)), ref r);
            }
            foreach (var m in memories)
            {
                var a = m.Area; int rows = Mathf.Max(1, Mathf.RoundToInt(a.height / .13f)); float thick = a.height / rows * .62f + .012f;
                for (int k = 0; k < rows; k++) { float y = a.yMin + a.height * (k + .5f) / rows; var pts = new List<Vector2>(); for (int q = 0; q <= 4; q++) { float u = q / 2f - 1; pts.Add(new Vector2(a.center.x + u * (a.width * .5f + .05f), y + (1 - u * u) * .018f + u * r.Range(-.012f, .012f))); } Stroke("Brush", m.Mark.Pigment, pts, thick, m.At, .022f, 1.05f, Mask(m.At), ref r); }
            }
            foreach (var m in left)
            {
                var pig = Fading(m, ref r); var home = Place(m.Tick, m.Pos); int best = 0; float cost = 1e9f;
                for (int c = 0; c < GX * GY; c++) { if (!Inside(c)) continue; var d = Middle(c) - home; float k = Mathf.Abs(d.x) * kit.faithful + Mathf.Abs(d.y) * .8f + cover[c] * .24f - (cover[c] < 1 ? .55f + want[c] : 0) + Clash(c, pig); if (k < cost) { cost = k; best = c; } }
                Lay(m, pig, Middle(best), When(m.Tick));
            }
            // Where paper is still bare the nearest strokes in time are laid again, so that a short fight fills its sheet too. The ending gets its own colours.
            var source = left.Count > 0 ? left : log.Marks.Count > 0 ? log.Marks : new List<Mark>();
            for (int k = 0; k < Scaled(110) && source.Count > 0; k++)
            {
                int bare = -1; float need = 0; for (int c = 0; c < GX * GY; c++) if (Inside(c) && cover[c] < 1 && 1 + want[c] - Middle(c).x * .05f is var q && q > need) { need = q; bare = c; } if (bare < 0) break;
                var at = Middle(bare); var m = source.OrderBy(q => Mathf.Abs(X(q.Tick) - at.x)).ThenBy(q => q.Tick).Take(5).OrderBy(q => Clash(bare, q.Pigment)).ThenBy(q => q.Tick).First(); Lay(m, at.x > last ? Closing(at, ref r) : Fading(m, ref r), at, Passing(at.x));
            }
            if (lost) for (int k = 0; k < 3; k++) p.ops.Add(new PaintOp { subject = "Spill", art = "", recipe = "Spill", pos = new Vector2(end - .10f - k * .15f + r.Range(-.03f, .03f), r.Range(.52f, .74f)), size = Vector2.one * r.Range(.045f, .075f), pigment = Pigment.K, alpha = 1.1f, at = .90f + k * .012f, span = .05f, seed = r.Next(), stage = Stage.Stroke, part = Mask(1) });
            foreach (var m in log.Falls.Select((m, i) => (m, i)).OrderBy(x => Hash(x.i)).Take(Scaled(kit.drops)).OrderBy(x => x.i).Select(x => x.m)) p.ops.Add(new PaintOp { subject = "Fall", art = "", recipe = "Splash", pos = Place(m.Tick, m.Pos) + new Vector2(r.Range(-.06f, .06f), r.Range(-.08f, .08f)), size = Vector2.one * r.Range(.007f, .022f), pigment = m.Pigment, alpha = .95f, at = When(m.Tick), span = .012f, seed = r.Next(), stage = Stage.Stroke, part = Mask(When(m.Tick)) });
            p.covered = Covered();

            void Lay(Mark m, Pigment pig, Vector2 at, float when)
            {
                float len = .27f * bold * Long(m) * Mathf.Clamp(m.Reach / 6, .75f, 1.4f) * r.Range(.88f, 1.14f), thick = .036f * bold * Wide(m) * r.Range(.88f, 1.14f); at += new Vector2(r.Range(-.02f, .02f), r.Range(-.02f, .02f)); Vector2 On(Vector2 from, float yaw, float d) { var f = Hero.Dir(yaw); return from + new Vector2(f.x, f.z) * d; } var pts = new List<Vector2>(); string recipe = "Brush";
                switch (m.Shape)
                {
                    case Shape.Arc: float span = Mathf.Clamp(m.Angle, 80, 230), rad = len / (span * Mathf.Deg2Rad), side = r.Value < .5f ? 1 : -1; var hub = On(at, m.Yaw, -rad * .8f); for (int k = 0; k <= 8; k++) pts.Add(On(hub, m.Yaw + side * span * (.5f - k / 8f), rad)); break;
                    case Shape.Disc: for (int k = 0; k <= 16; k++) pts.Add(On(at, m.Yaw + k * 36, len * (.06f + .022f * k))); thick *= .8f; break;
                    case Shape.Fan: pts.Add(On(at, m.Yaw, -len * .4f)); pts.Add(On(at, m.Yaw, len * .5f)); recipe = "Fan"; break;
                    default: for (int k = 0; k <= 8; k++) pts.Add(On(On(at, m.Yaw, len * 1.25f * (k / 8f - .5f)), m.Yaw + 90, Mathf.Sin(k * .8f) * len * .07f)); break;
                }
                if (recipe == "Brush" && pts[0].x > pts[^1].x) pts.Reverse(); Stroke(recipe, pig, pts, thick, when, .022f, m.Weight < 60 ? .68f : m.Weight > 150 ? 1 : .88f, Mask(when), ref r);      // the hand moves with the scroll
            }
        }

        /// <summary>How many a stroke struck, 0 to 250. Scrolls from before this was remembered count as a handful.</summary>
        static int Crowd(Mark m) => m.Hits > 0 || m.Weight < 60 ? m.Hits : 5;
        /// <summary>A stroke that hit nothing is a dry flick, one through a crowd crosses the paper. 30 or more give the largest.</summary>
        static float Much(Mark m) => Mathf.Clamp01(Mathf.Log(1 + Crowd(m)) / Mathf.Log(31));
        static float Long(Mark m) => Mathf.Lerp(.42f, 1.75f, Mathf.Pow(Much(m), 1.2f));
        static float Wide(Mark m) => Mathf.Lerp(.34f, 1.38f, Mathf.Pow(Much(m), 1.35f));

        /// <summary>Before she falls the colours run out and only ink is left.</summary>
        Pigment Fading(Mark m, ref Rng r) => lost && r.Value < Mathf.InverseLerp(.72f, 1, Share(m.Tick)) ? Pigment.K : m.Pigment;
        Pigment Closing(Vector2 at, ref Rng r) => lost ? Pigment.K : at.y > comp.ground[1] ? Pigment.Y : r.Value < .5f ? rank[0] : Pigment.Y;

        float Covered() { int n = 0, all = 0; for (int c = 0; c < GX * GY; c++) if (Inside(c)) { all++; if (cover[c] >= 1) n++; } return n / (float)Mathf.Max(1, all); }

        static uint Hash(int i) { uint h = (uint)i * 2654435761; return h ^ h >> 15; }

        void Stroke(string recipe, Pigment pigment, List<Vector2> pts, float thick, float at, float span, float tone, int mask, ref Rng r)
        {
            p.ops.Add(new PaintOp { subject = "Stroke", art = "", recipe = recipe, path = pts.ToArray(), pos = pts[0], size = new Vector2(thick, thick), pigment = pigment, alpha = tone, at = at, span = span, seed = r.Next(), stage = Stage.Stroke, part = mask });
            float reach = thick * .7f, x0 = pts.Min(q => q.x) - reach, x1 = pts.Max(q => q.x) + reach; int from = Mathf.Max(0, (int)(x0 / wide * GX)), to = Mathf.Min(GX - 1, (int)(x1 / wide * GX));      // the outer bristles and the dry tail do not count as covered
            for (int y = 0; y < GY; y++) for (int x = from; x <= to; x++)
                {
                    int c = y * GX + x; var q = Middle(c); for (int k = 0; k < pts.Count - 1; k++) { Vector2 f = pts[k], d = (pts[k + 1] - f) * (k == pts.Count - 2 ? .7f : 1); if ((q - f - d * Mathf.Clamp01(Vector2.Dot(q - f, d) / Mathf.Max(1e-6f, d.sqrMagnitude))).sqrMagnitude < reach * reach) { cover[c]++; owner[c] = pigment; break; } }
                }
        }

        /// <summary>Colours gather into fields: a stroke would rather lie beside its own colour than on top of another.</summary>
        float Clash(int cell, Pigment pigment)
        {
            float k = 0; int x = cell % GX, y = cell / GX;
            for (int dy = -3; dy <= 3; dy += 3) for (int dx = -3; dx <= 3; dx += 3)
                {
                    int cx = x + dx, cy = y + dy; if (cx < 0 || cy < 0 || cx >= GX || cy >= GY) continue; var o = owner[cy * GX + cx]; if (o != Pigment.None) k += o == pigment ? -.055f : .06f;
                }
            return k;
        }

        /// <summary>
        /// The strokes that landed on a heavy foe paint one hard part from left to right, in the colours that were used.
        /// Beating the foe finishes the part. Otherwise it stays a white shape with only its first strokes. Marks used here leave the rest of the canvas.
        /// </summary>
        void HardParts(List<Mark> left, List<(int, int)> open)
        {
            var used = new HashSet<int>(); int from = 0; bool own = story || parts.Any(q => q.Foe != "" && (log.Deeds.Any(d => d.Name == q.Foe) || log.Marks.Any(m => m.Foe == q.Foe)));      // in a chapter each boss has its own part; in a free fight the giants take turns
            for (int n = 0; n < parts.Count; n++)
            {
                string foe = parts[n].Foe; var foes = log.Deeds.Where(d => own ? d.Name == foe : Giant(d)).ToList(); int at = own ? 0 : n; bool beaten = at < foes.Count; int until = beaten ? foes[at].Tick : int.MaxValue; var hits = new List<Mark>(); if (own) from = 0;
                for (int k = 0; k < log.Marks.Count; k++) { var m = log.Marks[k]; if ((own ? m.Foe == foe : !string.IsNullOrEmpty(m.Foe)) && m.Tick >= from && m.Tick <= until) { hits.Add(m); used.Add(k); } }
                if (beaten) { from = until + 1; open.Add((until, 1 << n)); if (hits.Count == 0) hits.Add(new Mark { Tick = until, Pigment = foes[at].Pigment, Weight = 155 }); }
                var a = parts[n].Area; Each(a, c => { if (want[c] < .5f) cover[c] += 3; });      // other strokes keep away, except where the girl stands
                if (hits.Count == 0) continue;
                var r = Stream("part" + n); int count = Mathf.Clamp(hits.Count, 7, 20); float share = beaten ? 1 : Mathf.Min(.6f, hits.Count / 14f); int draw = beaten ? count : Mathf.Max(1, Mathf.RoundToInt(count * share)); float step = a.width / count; hits = Fields(hits, draw); var times = hits.Select(m => When(m.Tick)).OrderBy(t => t).ToList();
                for (int k = 0; k < draw; k++)
                {
                    float x = a.xMin + (k + .5f) / count * a.width, lean = r.Range(-.5f, .5f) * step, up = k % 2 == 0 ? 1 : -1, tall = a.height * .5f + .035f; var mid = new Vector2(x, a.center.y); var pts = new List<Vector2>();
                    for (int q = 0; q <= 4; q++) { float v = q / 2f - 1; pts.Add(mid + new Vector2(lean * v + (1 - v * v) * step * .4f * up, tall * v * up)); }
                    Stroke("Brush", hits[k].Pigment, pts, step * .98f + .02f, times[k], .03f, 1.2f, 1 << n, ref r);
                }
            }
            for (int k = 0; k < log.Marks.Count; k++) if (!used.Contains(k)) left.Add(log.Marks[k]);
        }

        /// <summary>Picks n marks so that a part shows its three strongest colours as broad fields instead of stripes. Within a field the strokes keep their order in time.</summary>
        static List<Mark> Fields(List<Mark> hits, int n)
        {
            var top = hits.GroupBy(m => m.Pigment).Select(g => (list: g.OrderBy(m => m.Tick).ToList(), weight: g.Sum(m => (float)m.Weight))).OrderByDescending(g => g.weight).Take(3).ToList(); float all = top.Sum(g => g.weight); var order = top.OrderBy(g => g.list.Average(m => (float)m.Tick)).ToList(); var pick = new List<Mark>(); float sum = 0;
            foreach (var g in order) { sum += g.weight; int until = g.list == order[^1].list ? n : Mathf.RoundToInt(n * sum / all), from = pick.Count; for (int k = from; k < until; k++) pick.Add(g.list[(k - from) * g.list.Count / Mathf.Max(1, until - from)]); }
            return pick;
        }

        static List<Vector2> Smooth(List<Vector2> p)
        {
            for (int pass = 0; pass < 14; pass++) { var q = new List<Vector2>(p); for (int k = 1; k < p.Count - 1; k++) q[k] = (p[k - 1] + 2 * p[k] + p[k + 1]) / 4; p = q; }
            return p.Where((_, i) => i % 3 == 0 || i == p.Count - 1).ToList();
        }

        /// <summary>The red of a picture takes the colour of the brush, unless the kit says otherwise.</summary>
        Pigment Dye(Look l, PaintingKit.Subject s, Pigment brush) { var t = Resolve(l.Variant.tint != "" ? l.Variant.tint : s.tint); return t == Pigment.None && l.Art != "" ? brush : t; }

        // ------------------------------------------------------------ plants grow where the colour is thickest
        void Plants()
        {
            var weight = new float[GX * GY, Pigments.Count]; var spot = new Vector2[GX * GY]; var sum = new float[GX * GY];
            foreach (var m in log.Marks) { var at = Place(m.Tick, m.Pos); int c = Cell(at); weight[c, (int)m.Pigment] += m.Weight; spot[c] += at * m.Weight; sum[c] += m.Weight; }
            int most = Scaled(Mathf.RoundToInt(Mathf.Lerp(kit.plants[0], kit.plants[1], log.Marks.Count / 150f))); var grown = new List<Vector3>();
            foreach (int c in Enumerable.Range(0, GX * GY).Where(c => sum[c] >= 90).OrderByDescending(c => sum[c]).ThenBy(c => c))
            {
                if (grown.Count >= most) break; var share = new Rng(seed ^ (uint)(c * 7919 + 13)); var list = Enumerable.Range(1, Pigments.Count - 1).Where(k => weight[c, k] > 0).ToList(); var pig = (Pigment)Pick(list, k => weight[c, k], ref share);
                var kinds = kit.subjects.Where(s => s.grows.Contains(pig.ToString()) && PaintingKit.Holds(s.when, log) && Looks(s).Count > 0).ToList(); if (kinds.Count == 0) continue;
                var sub = Pick(kinds, s => s.weight, ref share); var look = Choose(sub, ref share); var at = spot[c] / sum[c] + new Vector2(share.Range(-.02f, .02f), 0); if (!sub.sky && !sub.hang) at.y = Mathf.Lerp(comp.ground[0], comp.ground[1], at.y * .92f);
                float big = .8f + .5f * Mathf.Clamp01(sum[c] / 900), h = .20f * sub.scale * look.Variant.scale * big * (sub.sky ? .8f : sub.hang ? 1 : Size(at.y)) * share.Range(.85f, 1.15f), w = h * (look.Art == "" ? 1 : look.Aspect);
                if (!sub.sky && !sub.hang && grown.Any(g => Mathf.Abs(g.x - at.x) < (g.z + h) * .32f && Mathf.Abs(g.y - at.y) < (g.z + h) * .22f)) continue;
                if (sub.sky || sub.hang)
                {
                    bool free = false; float home = at.x; for (int k = 0; k < 8 && !free; k++) { at = new Vector2(Mathf.Clamp(home + share.Range(-.2f, .2f), w * .6f, last), sub.hang ? 1.01f - h : share.Range(.60f, .84f)); var body = new Rect(at.x - w * .6f, at.y, w * 1.2f, h); free = !aloft.Any(a => a.Overlaps(body)); }
                    if (!free) continue; aloft.Add(new Rect(at.x - w * .6f, at.y, w * 1.2f, h));
                }
                bool hides = false; for (int k = 0; k < occupied.Count; k++) hides |= at.y < occupiedBase[k] + .02f && occupied[k].Overlaps(new Rect(at.x - w * .4f, at.y, w * .8f, h)); if (hides) continue;
                grown.Add(new Vector3(at.x, at.y, h));
                p.ops.Add(new PaintOp { subject = sub.id, art = look.Art, recipe = look.Recipe, pos = at, size = new Vector2(w, h), flip = share.Value < .5f, pigment = pig, tint = Dye(look, sub, pig), alpha = sub.alpha, layer = sub.sky || sub.hang ? 32 : Depth(at.y), seed = share.Next() });
            }
        }
    }
}
