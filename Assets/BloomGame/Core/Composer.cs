using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Turns a battle into a painting. Same battle, kit and seed give the same painting.
    /// Every choice draws from its own random stream, so adding a variant to one subject does not reshuffle the rest.
    /// </summary>
    public sealed class Composer
    {
        const int GX = 32, GY = 18;
        struct Part { public Rect Area; public bool Flip; public string Foe; }
        readonly Chronicle log; readonly PaintingKit kit; readonly ArtInfo[] art; readonly Painting p; readonly Pigment[] rank;
        readonly List<Rect> occupied = new(), aloft = new(); readonly List<float> occupiedBase = new(); readonly List<Part> parts = new(); readonly PaintingKit.Composition comp; readonly bool mirror; readonly uint seed;
        readonly float[] cover = new float[GX * GY], want = new float[GX * GY]; readonly Pigment[] owner = new Pigment[GX * GY]; readonly List<(int tick, float sum)> clock = new(); float[] xs, zs;

        public static Painting Compose(Chronicle log, PaintingKit kit, ArtInfo[] art, uint seed) => new Composer(log, kit, art, seed).p;

        Composer(Chronicle c, PaintingKit k, ArtInfo[] a, uint s)
        {
            log = c; kit = k; art = a; seed = s; log.Weigh(); rank = log.Ranking(); Measure(); p = new Painting { seed = s, aspect = k.aspect };
            var r = Stream("composition"); comp = Pick(kit.compositions.Where(x => PaintingKit.Holds(x.when, log)).ToList(), x => x.weight, ref r); mirror = Mirrored(r.Value < .5f); p.composition = comp.id + (mirror ? " mirrored" : "");
            p.horizon = comp.ground[1]; Slots(); Memories(); Plants(); Brush(); Captions();
            var order = p.ops.Select((o, i) => (o, i)).OrderBy(x => x.o.stage).ThenBy(x => x.o.stage == Stage.Stroke ? x.o.at : x.o.layer).ThenBy(x => x.i).Select(x => x.o).ToList(); p.ops.Clear(); p.ops.AddRange(order);
        }

        Rng Stream(string name) { uint h = 2166136261 ^ seed; foreach (char ch in name) h = (h ^ ch) * 16777619; h ^= h >> 15; h *= 2246822519; h ^= h >> 13; return new Rng(h); }

        static T Pick<T>(List<T> from, System.Func<T, float> weight, ref Rng r)
        {
            float w = r.Value * from.Sum(weight); foreach (var x in from) if ((w -= weight(x)) <= 0) return x; return from.Count > 0 ? from[^1] : default;
        }

        Pigment Resolve(string tint) => tint switch { "" => Pigment.None, "Main" => rank[0], "Second" => rank[1], "Third" => rank[2], _ => Pigments.Parse(tint) };

        // ------------------------------------------------------------ battlefield to canvas
        void Measure()
        {
            var all = log.Marks.Concat(log.Surfs).OrderBy(m => m.Tick).ToList(); xs = all.Select(m => m.Pos.x).OrderBy(v => v).ToArray(); zs = all.Select(m => m.Pos.y).OrderBy(v => v).ToArray();
            float sum = 0; foreach (var m in all) { sum += m.Weight; clock.Add((m.Tick, sum)); }
        }

        /// <summary>The arena seen from above is the canvas. Crowded areas are spread out a little so that a fight in one corner still uses the sheet.</summary>
        Vector2 Place(Vector2 world)
        {
            return new Vector2(Axis(xs, world.x) * kit.aspect, Axis(zs, world.y));
            static float Axis(float[] sorted, float v)
            {
                if (sorted.Length == 0) return .5f; int cut = sorted.Length * 3 / 100; float a = sorted[cut], b = sorted[^(cut + 1)], mid = (a + b) / 2, half = Mathf.Max((b - a) / 2, 12); int lo = 0, hi = sorted.Length; while (lo < hi) { int m = (lo + hi) / 2; if (sorted[m] < v) lo = m + 1; else hi = m; }
                return .04f + .92f * Mathf.Clamp01(.5f * Mathf.Clamp01((v - mid) / half * .5f + .5f) + .5f * lo / sorted.Length);
            }
        }

        static bool Giant(Deed d) => d.Name is "oni" or "general" or "serpent" or "wolf";
        bool Story => log["chapter"] > 0;

        /// <summary>How far across the sheet a boss was fought, or -1. In a free fight the giants take turns.</summary>
        float Fought(string foe, int turn) { var d = log.Deeds.Where(q => Story ? q.Name == foe : Giant(q)).Skip(Story ? 0 : turn).Take(1).ToList(); return d.Count == 0 ? -1 : Place(d[0].Pos).x / kit.aspect; }

        /// <summary>Of a layout and its mirror image, the one that puts the bosses closer to where they were beaten.</summary>
        bool Mirrored(bool chance)
        {
            float plain = 0, turned = 0; int turn = 0; foreach (var s in comp.slots) { if (s.only == "" && s.name != "beast") continue; float x = Fought(kit.subjects.FirstOrDefault(q => q.id == s.only)?.foe ?? "", turn++), mid = (s.x[0] + s.x[1]) / 2; if (x < 0) continue; plain += Mathf.Abs(mid - x); turned += Mathf.Abs(1 - mid - x); }
            return Mathf.Abs(plain - turned) < .1f ? chance : turned < plain;
        }

        /// <summary>Things standing in the landscape shrink towards the horizon.</summary>
        float Near(float y) => Mathf.Lerp(1.15f, .42f, Mathf.InverseLerp(comp.ground[0], comp.ground[1], y));

        /// <summary>When a battle tick happens in the timelapse, 0 to 1 whatever the length of the fight. Busy moments take longer, empty ones are skipped.</summary>
        float When(int tick)
        {
            if (clock.Count == 0) return .5f; int lo = 0, hi = clock.Count - 1; while (lo < hi) { int m = (lo + hi) / 2; if (clock[m].tick < tick) lo = m + 1; else hi = m; }
            return .05f + .85f * clock[lo].sum / clock[^1].sum;
        }

        // ------------------------------------------------------------ the hidden picture
        struct Look { public PaintingKit.Subject Subject; public PaintingKit.Variant Variant; public string Art; public float Aspect, Weight; }

        List<Look> Looks(PaintingKit.Subject s)
        {
            var list = new List<Look>(); var used = new HashSet<string>();
            foreach (var a in art)
            {
                if (kit.Owner(a.Name) != s) continue; string id = a.Name[s.id.Length..].Trim('_', ' ', '-'); var v = s.variants?.FirstOrDefault(x => x.id == id) ?? new PaintingKit.Variant { id = id }; used.Add(id);
                if (PaintingKit.Holds(v.when, log)) list.Add(new Look { Subject = s, Variant = v, Art = a.Name, Aspect = a.Aspect, Weight = v.weight });
            }
            if (s.recipe == "") return list;
            var own = s.variants?.Where(v => !used.Contains(v.id)).ToArray(); if (own == null || own.Length == 0) own = new[] { new PaintingKit.Variant() };
            foreach (var v in own) if (PaintingKit.Holds(v.when, log)) list.Add(new Look { Subject = s, Variant = v, Art = "", Aspect = 1, Weight = v.weight * s.drawn });
            return list;
        }

        void Slots()
        {
            var uses = new Dictionary<string, int>(); var where = new Dictionary<string, float>(); int n = 0;
            var paper = kit.subjects.First(s => s.id == "Paper"); var pr = Stream("Paper"); p.paper = Pick(Looks(paper), l => l.Weight, ref pr).Art;
            foreach (var slot in comp.slots)
            {
                var r = Stream(slot.name + n++); if (r.Value > slot.chance) continue;
                var fit = kit.subjects.Where(s => s.slot == slot.name && (slot.only == "" || s.id == slot.only) && uses.GetValueOrDefault(s.id) < s.max && PaintingKit.Holds(s.when, log) && Looks(s).Count > 0).ToList(); if (fit.Count == 0) continue;
                int top = fit.Max(s => s.priority); var sub = Pick(fit.Where(s => s.priority == top).ToList(), s => s.weight, ref r); var look = Pick(Looks(sub), l => l.Weight, ref r); uses[sub.id] = uses.GetValueOrDefault(sub.id) + 1;
                float size = r.Range(slot.size[0], slot.size[1]) * sub.scale * look.Variant.scale, x = r.Range(slot.x[0], slot.x[1]), y = r.Range(slot.y[0], slot.y[1]); bool flip = sub.flip && r.Value < .5f;
                float h = look.Art == "" ? size : size / Mathf.Sqrt(look.Aspect), w = look.Art == "" ? size : h * look.Aspect; if (look.Art == "" && sub.recipe is "Sky" or "Water" or "Mist") w = kit.aspect;
                if (mirror) x = 1 - x; float real = sub.hard ? Fought(sub.foe, parts.Count) : slot.name == "figure" && log.Marks.Count > 0 ? Place(log.Marks[^1].Pos).x / kit.aspect : -1; if (real >= 0) x += Mathf.Clamp(Mathf.Clamp(real, .14f, .86f) - x, -.13f, .13f); float px = x * kit.aspect; if (slot.name == "beast") y = Mathf.Min(y, .95f - h); if (slot.edge) { px = mirror ? kit.aspect - w * .5f + .02f : w * .5f - .02f; flip = mirror; } if (sub.follow != "" && where.TryGetValue(sub.follow, out var fx)) px = fx; where[sub.id] = px;
                var tint = Resolve(look.Variant.tint != "" ? look.Variant.tint : sub.tint);
                bool onTop = slot.name == "seal"; var area = new Rect(px - w * .5f, y, w, h); int part = sub.hard && parts.Count < 3 ? parts.Count + 1 : 0; if (part > 0) parts.Add(new Part { Area = area, Flip = flip, Foe = sub.foe });
                p.ops.Add(new PaintOp { subject = sub.id, art = look.Art, recipe = look.Art == "" ? Drawn(look) : "", pos = new Vector2(px, y), size = new Vector2(w, h), flip = flip, pigment = tint, tint = tint, alpha = sub.alpha, layer = slot.layer >= 0 ? slot.layer : Depth(y), at = .94f, span = .05f, seed = r.Next(), stage = onTop ? Stage.Top : Stage.Picture, part = part });
                if (sub.mist > 0) p.ops.Add(new PaintOp { subject = "Mist", art = "", recipe = "Bank", pos = new Vector2(px, y + h * .06f), size = new Vector2(w * sub.mist, h * .42f), alpha = 1, layer = p.ops[^1].layer + .5f, seed = r.Next() });
                if (slot.name == "figure") girl = new Rect(px - w * .3f, y, w * .6f, h);
                if (onTop) seal = area; if (slot.name is "beast" or "moon" or "frame") aloft.Add(area);
                if (slot.name is "figure" or "landmark" or "moon" or "frame") Each(area, c => want[c] += slot.name == "figure" ? .5f : .25f);
                if (slot.layer < 0 || slot.edge) { occupied.Add(new Rect(px - w * .42f, y, w * .84f, h * .85f)); occupiedBase.Add(y); }
            }
        }

        static float Depth(float y) => 50 + (1 - y) * 30;
        static string Drawn(in Look l) => l.Variant.recipe != "" ? l.Variant.recipe : l.Subject.recipe;

        // ------------------------------------------------------------ what the player did, where and when it was done
        readonly List<(Mark mark, Rect area)> memories = new(); Rect girl, seal;

        /// <summary>Every deed worth remembering leaves its own picture at its place on the battlefield. The brush that did it paints it, at that moment of the timelapse.</summary>
        void Memories()
        {
            foreach (var d in log.Deeds.Where(q => q.Name == "goddess" && p.ops.Any(o => o.subject == "Goddess")).Take(1)) memories.Add((new Mark { Tick = d.Tick, Pigment = Pigment.Y, Weight = 155 }, girl));      // she appears in gold when the girl became her
            var taken = new List<Rect>(occupied); taken.AddRange(aloft);
            foreach (var sub in kit.subjects)
            {
                if (sub.from == "" || !PaintingKit.Holds(sub.when, log)) continue; var looks = Looks(sub); if (looks.Count == 0) continue; int n = 0; var r = Stream("memory " + sub.id); var same = new List<Vector2>();
                foreach (var d in log.Deeds.Where(q => q.Name == sub.from && q.Size >= sub.least).OrderByDescending(q => q.Size).ThenBy(q => q.Tick))
                {
                    if (n >= sub.max) break; var look = Pick(looks, l => l.Weight, ref r); var home = Place(d.Pos); float y = sub.sky ? Mathf.Lerp(comp.ground[1] + .16f, .86f, home.y) : Mathf.Lerp(comp.ground[0], comp.ground[1], home.y * .92f);
                    float h = .22f * sub.scale * look.Variant.scale * (sub.sky ? .9f : Near(y)) * (.85f + .35f * Mathf.Clamp01(d.Size / 25)) * r.Range(.92f, 1.08f), w = h * (look.Art == "" ? 1.1f : look.Aspect), x = 0, best = 1.2f; Rect area = default;
                    for (int k = 0; k < 36 && best > 0; k++)      // where the place is taken: beside it, then smaller, then nearer or further
                    {
                        int side = k % 9; if (k is 9 or 18 or 27) { h *= .84f; w *= .84f; } float up = sub.sky ? 0 : k < 18 ? 0 : k < 27 ? -.07f : .07f; x = Mathf.Clamp(home.x + (side % 2 == 0 ? 1 : -1) * ((side + 1) / 2) * .11f, w * .5f + .02f, kit.aspect - w * .5f - .02f);
                        var a = new Rect(x - w * .5f, Mathf.Clamp(y + up, .02f, .96f - h), w, h); float cost = girl.Overlaps(a) || seal.Overlaps(a) ? 1 : 0; foreach (var o in same) cost += .6f * Mathf.Max(0, 1 - (o - a.center).magnitude / .45f); foreach (var t in taken) cost += Mathf.Max(0, Mathf.Min(a.xMax, t.xMax) - Mathf.Max(a.xMin, t.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, t.yMax) - Mathf.Max(a.yMin, t.yMin)) / (w * h); if (cost < best) { best = cost; area = a; }
                    }
                    if (area.width == 0) continue; n++; same.Add(area.center); x = area.center.x; (w, h) = (area.width, area.height); taken.Add(area); occupied.Add(area); occupiedBase.Add(area.y); if (sub.sky) aloft.Add(area); var pig = d.Pigment == Pigment.None ? Pigment.K : d.Pigment; var tint = Resolve(look.Variant.tint != "" ? look.Variant.tint : sub.tint);
                    p.ops.Add(new PaintOp { subject = sub.id, art = look.Art, recipe = look.Art == "" ? Drawn(look) : "", pos = new Vector2(x, area.y), size = new Vector2(w, h), flip = sub.flip && r.Value < .5f, pigment = tint == Pigment.None ? pig : tint, tint = look.Art != "" && tint == Pigment.None ? pig : tint, alpha = sub.alpha, layer = sub.sky ? 33 : Depth(area.y), seed = r.Next() }); memories.Add((new Mark { Tick = d.Tick, Pigment = pig, Weight = 155 }, area)); Note(d, area);
                }
            }
        }

        readonly List<(float worth, Caption c)> notes = new();
        void Note(Deed d, Rect area) => notes.Add((d.Name switch { "wolf" or "serpent" or "general" => 1000, "goddess" => 90, "well" => 80, "oni" => 40, _ => 20 } + d.Size, new Caption { key = "memory." + d.Name, count = d.Size, seconds = d.Tick / 60f, at = When(d.Tick), pos = new Vector2(area.center.x, area.yMax) }));

        /// <summary>The best moments, far enough apart in the timelapse to be read.</summary>
        void Captions()
        {
            foreach (var d in log.Deeds) { int k = p.ops.FindIndex(o => o.stage == Stage.Picture && (d.Name == "goddess" ? o.subject == "Goddess" : Story && o.part > 0 && kit.Owner(o.subject)?.foe == d.Name)); if (k >= 0) { var o = p.ops[k]; Note(d, new Rect(o.pos.x - o.size.x * .5f, o.pos.y, o.size.x, o.size.y)); } }
            foreach (var (_, c) in notes.OrderByDescending(q => q.worth).ThenBy(q => q.c.at)) if (p.captions.Count < kit.captions && p.captions.All(q => Mathf.Abs(q.at - c.at) > .085f)) p.captions.Add(c); p.captions.Sort((a, b) => a.at.CompareTo(b.at));
        }

        // ------------------------------------------------------------ the player's strokes bring it out
        void Each(Rect area, System.Action<int> act)
        {
            for (int y = 0; y < GY; y++) for (int x = 0; x < GX; x++) if (area.Contains(Middle(y * GX + x))) act(y * GX + x);
        }

        Vector2 Middle(int cell) => new((cell % GX + .5f) / GX * kit.aspect, (cell / GX + .5f) / GY);
        int Cell(Vector2 at) => Mathf.Clamp((int)(at.x / kit.aspect * GX), 0, GX - 1) + Mathf.Clamp((int)(at.y * GY), 0, GY - 1) * GX;

        void Brush()
        {
            var left = new List<Mark>(log.Marks.Count); var open = new List<(int tick, int bit)>(); HardParts(left, open); int Mask(int tick) => open.Where(o => o.tick <= tick).Sum(o => o.bit);
            var r = Stream("strokes"); if (left.Count > kit.strokes) left = left.Select((m, i) => (m, i)).OrderByDescending(x => x.m.Weight).ThenBy(x => Hash(x.i)).Take(kit.strokes).OrderBy(x => x.i).Select(x => x.m).ToList();
            float bold = Mathf.Clamp(Mathf.Sqrt(2.3f * kit.aspect / Mathf.Max(.01f, left.Sum(m => .0165f * Mathf.Clamp(m.Reach / 6, .75f, 1.4f) * (m.Weight < 60 ? .7f : 1)))), 1, 3);      // few strokes are big strokes: the sheet is always covered about twice
            foreach (var run in log.Surfs.GroupBy(s => s.Run).Where(g => g.Count() >= 5).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Take(kit.currents))
            {
                var pts = Smooth(run.Select(s => Place(s.Pos)).ToList()); var f = run.First(); if (pts.Count >= 3) Stroke("Brush", f, pts, .03f * Mathf.Min(bold, 1.8f), When(f.Tick), Mathf.Clamp(When(run.Last().Tick) - When(f.Tick), .02f, .06f), .85f, Mask(f.Tick), ref r);
            }
            foreach (var (m, a) in memories)
            {
                int rows = Mathf.Max(1, Mathf.RoundToInt(a.height / .13f)); float wide = a.height / rows * .62f + .012f, side = r.Value < .5f ? 1 : -1;
                for (int k = 0; k < rows; k++) { float y = a.yMin + a.height * (k + .5f) / rows, s = k % 2 == 0 ? side : -side; var pts = new List<Vector2>(); for (int q = 0; q <= 4; q++) { float u = q / 2f - 1; pts.Add(new Vector2(a.center.x + s * u * (a.width * .5f + .05f), y + (1 - u * u) * .018f + u * r.Range(-.012f, .012f))); } Stroke("Brush", m, pts, wide, When(m.Tick), .02f, 1.05f, Mask(m.Tick), ref r); }
            }
            void Lay(Mark m, float pull)
            {
                float big = Mathf.Lerp(.62f, 1.3f, r.Value); float len = .27f * bold * big * Mathf.Clamp(m.Reach / 6, .75f, 1.4f) * r.Range(.85f, 1.15f), wide = .036f * bold * big * (m.Weight < 60 ? .7f : 1) * r.Range(.85f, 1.2f); var home = Place(m.Pos); int best = 0; float cost = 1e9f;
                for (int c = 0; c < GX * GY; c++) { float k = (Middle(c) - home).magnitude * pull + cover[c] * .24f - (cover[c] < 1 ? .55f + want[c] : 0) + Clash(c, m.Pigment); if (k < cost) { cost = k; best = c; } }
                var at = Middle(best) + new Vector2(r.Range(-.02f, .02f), r.Range(-.02f, .02f)); Vector2 On(Vector2 from, float yaw, float d) { var f = Hero.Dir(yaw); return from + new Vector2(f.x, f.z) * d; } var pts = new List<Vector2>(); string recipe = "Brush";
                switch (m.Shape)
                {
                    case Shape.Arc: float span = Mathf.Clamp(m.Angle, 80, 230), rad = len / (span * Mathf.Deg2Rad), side = r.Value < .5f ? 1 : -1; var hub = On(at, m.Yaw, -rad * .8f); for (int k = 0; k <= 8; k++) pts.Add(On(hub, m.Yaw + side * span * (.5f - k / 8f), rad)); break;
                    case Shape.Disc: for (int k = 0; k <= 16; k++) pts.Add(On(at, m.Yaw + k * 36, len * (.06f + .022f * k))); wide *= .8f; break;
                    case Shape.Fan: pts.Add(On(at, m.Yaw, -len * .4f)); pts.Add(On(at, m.Yaw, len * .5f)); recipe = "Fan"; break;
                    default: for (int k = 0; k <= 8; k++) pts.Add(On(On(at, m.Yaw, len * 1.25f * (k / 8f - .5f)), m.Yaw + 90, Mathf.Sin(k * .8f) * len * .07f)); break;
                }
                Stroke(recipe, m, pts, wide, When(m.Tick), .022f, m.Weight < 60 ? .68f : m.Weight > 150 ? 1 : .88f, Mask(m.Tick), ref r);
            }
            foreach (var m in left) Lay(m, kit.faithful);
            // A short fight still paints the whole sheet: its strokes are laid again, heaviest first, where paper is left.
            var again = left.OrderByDescending(m => m.Weight).ThenBy(m => m.Tick).ToList();
            for (int k = 0; k < again.Count * 3 && k < 90 && (Covered() < .985f || Bare()); k++) Lay(again[k % again.Count], kit.faithful * .3f);
            foreach (var m in log.Falls.Select((m, i) => (m, i)).OrderBy(x => Hash(x.i)).Take(kit.drops).OrderBy(x => x.i).Select(x => x.m)) p.ops.Add(new PaintOp { subject = "Fall", art = "", recipe = "Splash", pos = Place(m.Pos) + new Vector2(r.Range(-.05f, .05f), r.Range(-.05f, .05f)), size = Vector2.one * r.Range(.007f, .022f), pigment = m.Pigment, alpha = .95f, at = When(m.Tick), span = .012f, seed = r.Next(), stage = Stage.Stroke, part = Mask(m.Tick) });
            p.covered = Covered();
        }

        /// <summary>The girl is never left half painted.</summary>
        bool Bare() { for (int c = 0; c < cover.Length; c++) if (want[c] >= .5f && cover[c] < 1) return true; return false; }

        float Covered() => cover.Count(c => c >= 1) / (float)cover.Length;

        static uint Hash(int i) { uint h = (uint)i * 2654435761; return h ^ h >> 15; }

        void Stroke(string recipe, Mark m, List<Vector2> pts, float wide, float at, float span, float tone, int mask, ref Rng r)
        {
            p.ops.Add(new PaintOp { subject = "Stroke", art = "", recipe = recipe, path = pts.ToArray(), pos = pts[0], size = new Vector2(wide, wide), pigment = m.Pigment, alpha = tone, at = at, span = span, seed = r.Next(), stage = Stage.Stroke, part = mask });
            var hit = new HashSet<int>(); float reach = wide * .7f;      // the outer bristles and the dry tail do not count as covered
            for (int k = 0; k < pts.Count - 1; k++)
            {
                Vector2 f = pts[k], d = (pts[k + 1] - f) * (k == pts.Count - 2 ? .7f : 1); float l = Mathf.Max(1e-6f, d.sqrMagnitude);
                for (int c = 0; c < GX * GY; c++) { var q = Middle(c); if ((q - f - d * Mathf.Clamp01(Vector2.Dot(q - f, d) / l)).sqrMagnitude < reach * reach) hit.Add(c); }
            }
            foreach (int c in hit) { cover[c]++; owner[c] = m.Pigment; }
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
        /// The strokes that landed on a heavy foe paint one hard part from tail to head, in the colours that were used.
        /// Beating the foe finishes the part. Otherwise it stays a white shape with only its first strokes. Marks used here leave the rest of the canvas.
        /// </summary>
        void HardParts(List<Mark> left, List<(int, int)> open)
        {
            var used = new HashSet<int>(); int from = 0; bool story = parts.Any(q => q.Foe != "" && (log.Deeds.Any(d => d.Name == q.Foe) || log.Marks.Any(m => m.Foe == q.Foe))) || Story;      // in a chapter each boss has its own part; in a free fight the giants take turns
            for (int n = 0; n < parts.Count; n++)
            {
                string foe = parts[n].Foe; var foes = log.Deeds.Where(d => story ? d.Name == foe : Giant(d)).ToList(); int at = story ? 0 : n; bool beaten = at < foes.Count; int until = beaten ? foes[at].Tick : int.MaxValue; var hits = new List<Mark>(); if (story) from = 0;
                for (int k = 0; k < log.Marks.Count; k++) { var m = log.Marks[k]; if ((story ? m.Foe == foe : !string.IsNullOrEmpty(m.Foe)) && m.Tick >= from && m.Tick <= until) { hits.Add(m); used.Add(k); } }
                if (beaten) { from = until + 1; open.Add((until, 1 << n)); if (hits.Count == 0) hits.Add(new Mark { Tick = until, Pigment = foes[at].Pigment, Weight = 155 }); }
                var a = parts[n].Area; Each(a, c => { if (want[c] < .5f) cover[c] += 3; });      // other strokes keep away, except where the girl stands
                if (hits.Count == 0) continue;
                var r = Stream("part" + n); int count = Mathf.Clamp(hits.Count, 7, 20); float share = beaten ? 1 : Mathf.Min(.6f, hits.Count / 14f); int draw = beaten ? count : Mathf.Max(1, Mathf.RoundToInt(count * share)); float step = a.width / count; hits = Fields(hits, draw);
                for (int k = 0; k < draw; k++)
                {
                    var m = hits[k]; float u = (k + .5f) / count, x = parts[n].Flip ? a.xMin + u * a.width : a.xMax - u * a.width, lean = r.Range(-.5f, .5f) * step, up = k % 2 == 0 ? 1 : -1, tall = a.height * .5f + .035f; var mid = new Vector2(x, a.center.y); var pts = new List<Vector2>();
                    for (int q = 0; q <= 4; q++) { float v = q / 2f - 1; pts.Add(mid + new Vector2(lean * v + (1 - v * v) * step * .4f * up, tall * v * up)); }
                    Stroke("Brush", m, pts, step * .98f + .02f, When(m.Tick), .03f, 1.2f, 1 << n, ref r);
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

        // ------------------------------------------------------------ plants grow where the colour is thickest
        void Plants()
        {
            var weight = new float[GX * GY, 9]; var spot = new Vector2[GX * GY]; var sum = new float[GX * GY];
            foreach (var m in log.Marks) { var at = Place(m.Pos + new Vector2(Hero.Dir(m.Yaw).x, Hero.Dir(m.Yaw).z) * (m.Reach * .6f)); int c = Cell(at); weight[c, (int)m.Pigment] += m.Weight; spot[c] += at * m.Weight; sum[c] += m.Weight; }
            int want = Mathf.RoundToInt(Mathf.Lerp(kit.plants[0], kit.plants[1], log.Marks.Count / 150f)); var r = Stream("plants"); var grown = new List<Vector3>();
            foreach (int c in Enumerable.Range(0, GX * GY).Where(c => sum[c] >= 90).OrderByDescending(c => sum[c]).ThenBy(c => c))
            {
                if (grown.Count >= want) break; var share = new Rng(seed ^ (uint)(c * 7919 + 13)); var list = Enumerable.Range(1, 8).Where(k => weight[c, k] > 0).ToList(); var pig = (Pigment)Pick(list, k => weight[c, k], ref share);
                var kinds = kit.subjects.Where(s => s.grows.Contains(pig.ToString()) && PaintingKit.Holds(s.when, log) && Looks(s).Count > 0).ToList(); if (kinds.Count == 0) continue;
                var sub = Pick(kinds, s => s.weight, ref share); var look = Pick(Looks(sub), l => l.Weight, ref share); var at = spot[c] / sum[c] + new Vector2(share.Range(-.02f, .02f), 0); if (!sub.sky) at.y = Mathf.Lerp(comp.ground[0], comp.ground[1], at.y * .92f); 
                float big = .8f + .5f * Mathf.Clamp01(sum[c] / 900), h = .20f * sub.scale * look.Variant.scale * big * (sub.sky ? .8f : Near(at.y)) * share.Range(.85f, 1.15f), w = h * (look.Art == "" ? 1 : look.Aspect);
                if (!sub.sky && grown.Any(g => Mathf.Abs(g.x - at.x) < (g.z + h) * .32f && Mathf.Abs(g.y - at.y) < (g.z + h) * .22f)) continue;
                if (sub.sky)
                {
                    bool free = false; for (int k = 0; k < 8 && !free; k++) { at = new Vector2(share.Range(.08f, .92f) * kit.aspect, share.Range(.60f, .84f)); var body = new Rect(at.x - w * .6f, at.y, w * 1.2f, h); free = !aloft.Any(a => a.Overlaps(body)); }
                    if (!free) continue; aloft.Add(new Rect(at.x - w * .6f, at.y, w * 1.2f, h));
                }
                bool hides = false; for (int k = 0; k < occupied.Count; k++) hides |= at.y < occupiedBase[k] + .02f && occupied[k].Overlaps(new Rect(at.x - w * .4f, at.y, w * .8f, h)); if (hides) continue;
                grown.Add(new Vector3(at.x, at.y, h));
                p.ops.Add(new PaintOp { subject = sub.id, art = look.Art, recipe = look.Art == "" ? Drawn(look) : "", pos = at, size = new Vector2(w, h), flip = share.Value < .5f, pigment = pig, tint = Resolve(look.Variant.tint), alpha = sub.alpha, layer = sub.sky ? 32 : Depth(at.y), seed = share.Next() });
            }
        }
    }
}
