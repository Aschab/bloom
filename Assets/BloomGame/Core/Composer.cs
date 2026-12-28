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
        readonly Chronicle log; readonly PaintingKit kit; readonly ArtInfo[] art; readonly Painting p; readonly Pigment[] rank;
        readonly List<Rect> occupied = new(), aloft = new(); readonly List<float> occupiedBase = new(); readonly PaintingKit.Composition comp; readonly bool mirror; readonly uint seed;
        Vector2 min, max; float metre; readonly List<(int tick, float sum)> clock = new();

        public static Painting Compose(Chronicle log, PaintingKit kit, ArtInfo[] art, uint seed) => new Composer(log, kit, art, seed).p;

        Composer(Chronicle c, PaintingKit k, ArtInfo[] a, uint s)
        {
            log = c; kit = k; art = a; seed = s; log.Weigh(); rank = log.Ranking(); p = new Painting { seed = s, aspect = k.aspect };
            var r = Stream("composition"); comp = Pick(kit.compositions.Where(x => PaintingKit.Holds(x.when, log)).ToList(), x => x.weight, ref r); mirror = r.Value < .5f; p.composition = comp.id + (mirror ? " mirrored" : "");
            Measure(); Slots(); Strokes(); Currents(); Plants();
            var order = p.ops.Select((o, i) => (o, i)).OrderBy(x => x.o.layer).ThenBy(x => x.i).Select(x => x.o).ToList(); p.ops.Clear(); p.ops.AddRange(order);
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
            var all = log.Marks.Concat(log.Surfs).ToList(); min = Vector2.one * -14; max = Vector2.one * 14; float sum = 0;
            if (all.Count > 0)
            {
                // Trim the outer 3% so one stray stroke does not shrink the whole picture.
                var xs = all.Select(m => m.Pos.x).OrderBy(v => v).ToList(); var zs = all.Select(m => m.Pos.y).OrderBy(v => v).ToList(); int cut = all.Count * 3 / 100;
                min = new Vector2(xs[cut] - 5, zs[cut] - 5); max = new Vector2(xs[^(cut + 1)] + 5, zs[^(cut + 1)] + 5); var mid = (min + max) / 2; var half = Vector2.Max((max - min) / 2, Vector2.one * 14); min = mid - half; max = mid + half;
            }
            metre = kit.aspect * .92f / (max.x - min.x);
            foreach (var m in all.OrderBy(m => m.Tick)) { sum += m.Weight; clock.Add((m.Tick, sum)); }
        }

        Vector2 Place(Vector2 world)
        {
            float u = (world.x - min.x) / (max.x - min.x), v = (world.y - min.y) / (max.y - min.y); u = Mathf.Clamp01(u); v = Mathf.Clamp01(v);
            float depth = 1 - Mathf.Pow(1 - v, 1.5f), squeeze = Mathf.Lerp(1.06f, .84f, depth); return new Vector2((.5f + (u - .5f) * .92f * squeeze) * kit.aspect, Mathf.Lerp(comp.ground[0], comp.ground[1], depth));
        }

        /// <summary>Things shrink towards the horizon.</summary>
        float Near(float y) => Mathf.Lerp(1.15f, .42f, Mathf.InverseLerp(comp.ground[0], comp.ground[1], y));

        /// <summary>When a battle tick happens in the timelapse. Busy moments take longer, empty ones are skipped.</summary>
        float When(int tick)
        {
            if (clock.Count == 0) return .5f; int lo = 0, hi = clock.Count - 1; while (lo < hi) { int m = (lo + hi) / 2; if (clock[m].tick < tick) lo = m + 1; else hi = m; }
            return .10f + .76f * clock[lo].sum / clock[^1].sum;
        }

        // ------------------------------------------------------------ landmarks, sky, figure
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
                var fit = kit.subjects.Where(s => s.slot == slot.name && uses.GetValueOrDefault(s.id) < s.max && PaintingKit.Holds(s.when, log) && Looks(s).Count > 0).ToList(); if (fit.Count == 0) continue;
                int top = fit.Max(s => s.priority); var sub = Pick(fit.Where(s => s.priority == top).ToList(), s => s.weight, ref r); var look = Pick(Looks(sub), l => l.Weight, ref r); uses[sub.id] = uses.GetValueOrDefault(sub.id) + 1;
                float size = r.Range(slot.size[0], slot.size[1]) * sub.scale * look.Variant.scale, x = r.Range(slot.x[0], slot.x[1]), y = r.Range(slot.y[0], slot.y[1]); bool flip = sub.flip && r.Value < .5f;
                float h = look.Art == "" ? size : size / Mathf.Sqrt(look.Aspect), w = look.Art == "" ? size : h * look.Aspect; if (look.Art == "" && sub.recipe is "Sky" or "Water" or "Mist") w = kit.aspect;
                if (mirror) x = 1 - x; float px = x * kit.aspect; if (slot.edge) { px = mirror ? kit.aspect - w * .5f + .02f : w * .5f - .02f; flip = mirror; } if (sub.follow != "" && where.TryGetValue(sub.follow, out var fx)) px = fx; where[sub.id] = px;
                var tint = Resolve(look.Variant.tint != "" ? look.Variant.tint : sub.tint);
                p.ops.Add(new PaintOp { subject = sub.id, art = look.Art, recipe = look.Art == "" ? sub.recipe : "", pos = new Vector2(px, y), size = new Vector2(w, h), flip = flip, pigment = tint, tint = tint, alpha = sub.alpha, layer = slot.layer >= 0 ? slot.layer : Depth(y), at = Reveal(sub), span = look.Art != "" ? .07f : .05f, seed = r.Next() });
                if (sub.mist > 0) p.ops.Add(new PaintOp { subject = "Mist", art = "", recipe = "Bank", pos = new Vector2(px, y + h * .06f), size = new Vector2(w * sub.mist, h * .42f), alpha = 1, layer = p.ops[^1].layer + .5f, at = p.ops[^1].at + .05f, span = .03f, seed = r.Next() });
                if (slot.name is "beast" or "moon" or "frame") aloft.Add(new Rect(px - w * .5f, y, w, h));
                if (slot.layer < 0 || slot.edge) { occupied.Add(new Rect(px - w * .42f, y, w * .84f, h * .85f)); occupiedBase.Add(y); }
            }
        }

        static float Depth(float y) => 50 + (1 - y) * 30;

        /// <summary>A subject earned by a deed is painted at the moment of that deed.</summary>
        float Reveal(PaintingKit.Subject s)
        {
            if (s.when != null) foreach (var line in s.when) foreach (var t in line.Split(' ')) { string stat = PaintingKit.StatOf(t); foreach (var d in log.Deeds) if (d.Name == stat) return When(d.Tick); }
            return s.at >= 0 ? s.at : .5f;
        }

        // ------------------------------------------------------------ the player's own strokes
        void Strokes()
        {
            var taken = new List<Vector2>(); var r = Stream("strokes"); int left = kit.strokes;
            foreach (var (m, i) in log.Marks.Select((m, i) => (m, i)).OrderByDescending(x => x.m.Weight).ThenBy(x => x.i))
            {
                if (left == 0) break; var at = Place(m.Pos); float near = Near(at.y); if (taken.Any(q => new Vector2(q.x - at.x, (q.y - at.y) * 2.2f).magnitude < .125f * near)) continue; float reach = Mathf.Min(m.Reach * metre * near, .24f); var pts = new List<Vector2>();
                Vector2 On(float yaw, float d) { var f = Hero.Dir(yaw); return at + new Vector2(f.x, f.z * .36f) * d; }
                switch (m.Shape)
                {
                    case Shape.Arc: case Shape.Disc: float span = m.Shape == Shape.Disc ? 330 : Mathf.Min(m.Angle, 300), start = m.Yaw + (r.Value < .5f ? span : -span) * .5f, dir = start > m.Yaw ? -1 : 1; for (int k = 0; k <= 10; k++) pts.Add(On(start + dir * span * k / 10, reach * (.86f + .02f * k))); break;
                    default: for (int k = 0; k <= 6; k++) pts.Add(On(m.Yaw + Mathf.Sin(k * 1.1f + i) * (m.Shape == Shape.Lane ? 7 : 3), reach * (.1f + k / 6f))); break;
                }
                p.ops.Add(new PaintOp { subject = "Stroke", art = "", recipe = "Stroke", path = pts.ToArray(), pos = at, size = new Vector2(reach, reach * (m.Shape == Shape.Lane ? .32f : .23f)), pigment = m.Pigment, alpha = m.Weight < 60 ? .4f : .85f, layer = 40 + (1 - at.y), at = When(m.Tick), span = .02f, seed = r.Next() });
                taken.Add(at); left--;
            }
        }

        int Cell(Vector2 at) => Mathf.Clamp((int)(at.x / kit.aspect * GX), 0, GX - 1) + Mathf.Clamp((int)(at.y * GY), 0, GY - 1) * GX;

        void Currents()
        {
            var r = Stream("currents");
            foreach (var run in log.Surfs.GroupBy(s => s.Run).Where(g => g.Count() >= 5).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Take(kit.currents))
            {
                var pts = Smooth(run.Select(s => Place(s.Pos)).ToList()); var f = run.First(); float len = 0; for (int k = 1; k < pts.Count; k++) len += (pts[k] - pts[k - 1]).magnitude; if (len < .12f) continue;
                p.ops.Add(new PaintOp { subject = "Current", art = "", recipe = "Current", path = pts.ToArray(), pos = pts[0], size = new Vector2(len, .062f), pigment = f.Pigment, alpha = .85f, layer = 42, at = When(f.Tick), span = Mathf.Max(.03f, When(run.Last().Tick) - When(f.Tick)), seed = r.Next() });
            }
        }

        static List<Vector2> Smooth(List<Vector2> p)
        {
            for (int pass = 0; pass < 5; pass++) { var q = new List<Vector2>(p); for (int k = 1; k < p.Count - 1; k++) q[k] = (p[k - 1] + 2 * p[k] + p[k + 1]) / 4; p = q; }
            return p.Where((_, i) => i % 3 == 0 || i == p.Count - 1).ToList();
        }

        // ------------------------------------------------------------ plants grow where the colour is thickest
        void Plants()
        {
            var weight = new float[GX * GY, 9]; var spot = new Vector2[GX * GY]; var first = new int[GX * GY]; var sum = new float[GX * GY];
            foreach (var m in log.Marks) { var at = Place(m.Pos + new Vector2(Hero.Dir(m.Yaw).x, Hero.Dir(m.Yaw).z) * (m.Reach * .6f)); int c = Cell(at); weight[c, (int)m.Pigment] += m.Weight; spot[c] += at * m.Weight; if (sum[c] == 0) first[c] = m.Tick; sum[c] += m.Weight; }
            int want = Mathf.RoundToInt(Mathf.Lerp(kit.plants[0], kit.plants[1], log.Marks.Count / 150f)); var r = Stream("plants"); var grown = new List<Vector3>();
            foreach (int c in Enumerable.Range(0, GX * GY).Where(c => sum[c] >= 90).OrderByDescending(c => sum[c]).ThenBy(c => c))
            {
                if (grown.Count >= want) break; var share = new Rng(seed ^ (uint)(c * 7919 + 13)); var list = Enumerable.Range(1, 8).Where(k => weight[c, k] > 0).ToList(); var pig = (Pigment)Pick(list, k => weight[c, k], ref share);
                var kinds = kit.subjects.Where(s => s.grows.Contains(pig.ToString()) && PaintingKit.Holds(s.when, log) && Looks(s).Count > 0).ToList(); if (kinds.Count == 0) continue;
                var sub = Pick(kinds, s => s.weight, ref share); var look = Pick(Looks(sub), l => l.Weight, ref share); var at = spot[c] / sum[c] + new Vector2(share.Range(-.02f, .02f), share.Range(-.015f, .015f)); 
                float big = .8f + .5f * Mathf.Clamp01(sum[c] / 900), h = .20f * sub.scale * look.Variant.scale * big * (sub.sky ? .8f : Near(at.y)) * share.Range(.85f, 1.15f), w = h * (look.Art == "" ? 1 : look.Aspect);
                if (!sub.sky && grown.Any(g => Mathf.Abs(g.x - at.x) < (g.z + h) * .32f && Mathf.Abs(g.y - at.y) < (g.z + h) * .22f)) continue;
                if (sub.sky)
                {
                    bool free = false; for (int k = 0; k < 8 && !free; k++) { at = new Vector2(share.Range(.08f, .92f) * kit.aspect, share.Range(.60f, .84f)); var body = new Rect(at.x - w * .6f, at.y, w * 1.2f, h); free = !aloft.Any(a => a.Overlaps(body)); }
                    if (!free) continue; aloft.Add(new Rect(at.x - w * .6f, at.y, w * 1.2f, h));
                }
                bool hides = false; for (int k = 0; k < occupied.Count; k++) hides |= at.y < occupiedBase[k] + .02f && occupied[k].Overlaps(new Rect(at.x - w * .4f, at.y, w * .8f, h)); if (hides) continue;
                grown.Add(new Vector3(at.x, at.y, h));
                p.ops.Add(new PaintOp { subject = sub.id, art = look.Art, recipe = look.Art == "" ? sub.recipe : "", pos = at, size = new Vector2(w, h), flip = share.Value < .5f, pigment = pig, tint = Resolve(look.Variant.tint), alpha = sub.alpha, layer = sub.sky ? 32 : Depth(at.y), at = Mathf.Min(.9f, When(first[c]) + .03f), span = .06f, seed = share.Next() });
            }
        }
    }
}
