using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    [Serializable] public sealed class SiteDef { public string id, kind, pigment = "", guard = ""; public float x, z, radius = 8, clear; public Vector3 Pos => new(x, 0, z); }
    [Serializable] public sealed class PropDef { public string id; public float x, z, yaw, s = 1, r; }      // r: blocks the way
    [Serializable] public sealed class CampDef { public float x, z, yaw; public string who; }
    [Serializable] public sealed class SpotDef { public float x, z; }
    [Serializable] public sealed class LineDef { public float width; public string when = ""; public float[] path; }      // a river or a road: half its width, then x and z of every bend. when: the prologue opens or shuts this road, see Prologue.Open
    [Serializable] public sealed class PoolDef { public float x, z, r; }
    /// <summary>Things strewn over the map. r: how much of the way one of size 1 blocks. gap: free ground kept towards roads and water. where: "shore" and "road" keep close to those, "water" floats on pools, "edge" walls in the ground she can walk on, gap to gap + deep metres outside of it. around: only this far from x and z. apart: free space between two that block. of: only along these roads, after: and only from this share of them on.</summary>
    [Serializable] public sealed class ScatterDef { public string id, where = ""; public int n; public float low = 1, high = 1, r, gap = 2, x, z, around, deep, apart = 2.2f, after; public int[] of = Array.Empty<int>(); }

    /// <summary>One map as written in World.json: what is fixed, and what each run may arrange anew.</summary>
    [Serializable] public sealed class ChapterDef
    {
        public string id, quest, music = "flower"; public float halfX, halfZ, startX, startZ, questInk = 30; public int needed = 2, breath = 25; public string crowd = "", edge = "Pine";
        public string[] colours = Array.Empty<string>(), guards = Array.Empty<string>(), hidden = Array.Empty<string>(), waves = Array.Empty<string>(), arrival = Array.Empty<string>(); public int[] population; public SiteDef gate; public SpotDef[] spots = Array.Empty<SpotDef>(), finds = Array.Empty<SpotDef>(); public CampDef[] camps = Array.Empty<CampDef>(); public SiteDef[] marks = Array.Empty<SiteDef>(); public PropDef[] props = Array.Empty<PropDef>(); public ScatterDef[] scatter = Array.Empty<ScatterDef>(); public LineDef[] water = Array.Empty<LineDef>(), roads = Array.Empty<LineDef>(); public PoolDef[] pools = Array.Empty<PoolDef>(), glades = Array.Empty<PoolDef>();
        public string paper = "F3E6CA", sun = "CB2E31"; public float night, ranks = 1, verge; public int Index { get; set; }      // glades: where they are given, only they and the roads with a verge beside them can be walked on
        public bool Closed => glades.Length > 0;
    }

    /// <summary>A chapter on the scroll that shows the whole journey. X, wide: where on the paper, counted in its height. Built: it can be played. Tint: its colour while no guardian of it is remembered. Next: where its roads lead.</summary>
    [Serializable] public sealed class StopDef { public string id = "", tint = "K"; public float x, y = .5f, wide = 1; public bool built; public string[] guardians = Array.Empty<string>(), next = Array.Empty<string>(); public SceneArt[] scene = Array.Empty<SceneArt>(); }

    [Serializable] public sealed class WorldDef
    {
        public ChapterDef[] chapters; public ChapterDef prologue, blank; public StopDef[] stops;      // blank: the second half of the prologue, a page nobody has painted
        public ChapterDef this[int at] => at == -2 ? blank : at < 0 ? prologue : chapters[at];
        /// <summary>In which order a run comes through the maps.</summary>
        public int[] Route(uint seed) { var r = new Rng(seed * 2654435761 ^ 77); var o = new int[chapters.Length]; for (int k = 0; k < o.Length; k++) o[k] = k; for (int k = o.Length - 1; k > 0; k--) { int j = r.Range(0, k + 1); (o[k], o[j]) = (o[j], o[k]); } return o; }
        public static WorldDef Parse(string json) { var w = JsonUtility.FromJson<WorldDef>(json); for (int k = 0; k < w.chapters.Length; k++) w.chapters[k].Index = k; w.prologue.Index = -1; w.blank.Index = -2; return w; }
    }

    /// <summary>A map as this run finds it. Roads, water and the guardian's place are always the same; the run's seed decides where the side quests and the hidden things are, and how the woods grew.</summary>
    public sealed class Plan
    {
        public readonly ChapterDef Def; public readonly uint Seed; public readonly SiteDef[] Sites; public readonly PropDef[] Props; public readonly Vector2[][] Water, Roads, Veins; public readonly Walls Walls; public readonly Banks Banks; public readonly float[] Weights;      // Banks: null where no river runs
        const float Apart = 62;

        public Plan(ChapterDef d, uint seed, GameData data)
        {
            Def = d; Seed = seed; var r = new Rng(seed * 2654435761 ^ (uint)(d.Index + 1) * 40503); Water = Array.ConvertAll(d.water, l => Bend(l.path)); Roads = Array.ConvertAll(d.roads, l => Bend(l.path)); var sites = new List<SiteDef>(); var taken = new List<Vector2>();
            var places = Choose(d.spots, d.colours.Length, Apart, taken, ref r); for (int k = 0; k < places.Length; k++) sites.Add(new SiteDef { id = d.quest + k, kind = d.quest, pigment = d.colours[k], guard = d.guards[k % d.guards.Length], x = places[k].x, z = places[k].y, radius = d.quest == "well" ? 13 : 8 });
            places = Choose(d.finds, d.hidden.Length, 24, taken, ref r); for (int k = 0; k < places.Length; k++) sites.Add(new SiteDef { id = d.hidden[k] + k, kind = d.hidden[k], x = places[k].x, z = places[k].y, radius = 4 });
            sites.Add(d.gate); Sites = sites.ToArray(); Veins = d.quest == "well" ? Array.ConvertAll(Array.FindAll(Sites, s => s.kind == "well"), s => Vein(new Vector2(s.x, s.z), ref r)) : Array.Empty<Vector2[]>();
            var props = new List<PropDef>(d.props); if (d.Closed) for (int k = 0; k < Roads.Length + d.glades.Length; k++) outline += Rim(k); foreach (var s in d.scatter) Strew(s, props, ref r); Props = props.ToArray(); var blocks = props.FindAll(p => p.r > 0).ConvertAll(p => new Vector3(p.x, p.z, p.r)); foreach (var s in Sites) if (s.kind == "well") blocks.Add(new Vector3(s.x, s.z, 2.3f)); Walls = new Walls(blocks.ToArray()); if (Water.Length > 0) Banks = new Banks(this);
            Weights = new float[data.Enemies.Length]; foreach (var part in d.crowd.Split(',', StringSplitOptions.RemoveEmptyEntries)) { var w = part.Trim().Split(' '); int at = Array.FindIndex(data.Enemies, e => e.Id == w[0]); if (at < 0) throw new ArgumentException(w[0]); Weights[at] = float.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture); }
        }

        /// <summary>Gives a battle the size, the obstacles and the soldiers of this place.</summary>
        public void Shape(Battle b) { b.Half = new Vector2(Def.halfX, Def.halfZ); b.Walls = Walls; b.Banks = Banks; b.Weights = Weights; }

        /// <summary>Picks places in a new order each run, as far apart as the list allows.</summary>
        static Vector2[] Choose(SpotDef[] from, int n, float apart, List<Vector2> taken, ref Rng r)
        {
            var all = Array.ConvertAll(from, s => new Vector2(s.x, s.z)); for (int k = all.Length - 1; k > 0; k--) { int j = r.Range(0, k + 1); (all[k], all[j]) = (all[j], all[k]); }
            var pick = new List<Vector2>(); for (float gap = apart; pick.Count < n; gap *= .8f) foreach (var p in all) if (pick.Count < n && !pick.Contains(p) && !taken.Exists(t => (t - p).magnitude < gap)) { pick.Add(p); taken.Add(p); } return pick.ToArray();
        }

        /// <summary>A smooth line through the given bends.</summary>
        static Vector2[] Bend(float[] path)
        {
            int n = path.Length / 2; Vector2 P(int k) { k = Mathf.Clamp(k, 0, n - 1); return new Vector2(path[k * 2], path[k * 2 + 1]); } var line = new List<Vector2>();
            for (int k = 0; k < n - 1; k++) { Vector2 a = P(k - 1), b = P(k), c = P(k + 1), d = P(k + 2); int parts = Mathf.Max(2, Mathf.CeilToInt((c - b).magnitude / 6)); for (int q = 0; q < parts; q++) { float t = q / (float)parts; line.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t))); } } line.Add(P(n - 1)); return line.ToArray();
        }

        /// <summary>The dry bed between a well and the nearest water, from the water to the well.</summary>
        Vector2[] Vein(Vector2 well, ref Rng r)
        {
            var from = well; float best = 1e9f; foreach (var l in Water) foreach (var p in l) if ((p - well).magnitude is var m && m < best) { best = m; from = p; } foreach (var p in Def.pools) { var o = new Vector2(p.x, p.z); if ((o - well).magnitude - p.r is var m && m < best) { best = m; from = o + (well - o).normalized * p.r * .8f; } }
            var way = well - from; var side = new Vector2(way.y, -way.x).normalized; int n = Mathf.Max(3, Mathf.RoundToInt(way.magnitude / 16)); var path = new float[(n + 1) * 2]; for (int k = 0; k <= n; k++) { float u = k / (float)n; var p = from + way * u + side * (k == 0 || k == n ? 0 : r.Range(4f, 10f) * (k % 2 == 0 ? 1 : -1)); path[k * 2] = p.x; path[k * 2 + 1] = p.y; } return Bend(path);
        }

        void Strew(ScatterDef s, List<PropDef> props, ref Rng r)
        {
            for (int k = 0, tries = 0; k < s.n && tries < s.n * (s.where == "water" ? 60 : 12); tries++)
            {
                var p = s.around > 0 ? Around(s, ref r) : new Vector2(r.Range(-Def.halfX, Def.halfX), r.Range(-Def.halfZ, Def.halfZ)); if (s.where == "water") { if (Pool(p) > -1.2f) continue; } else if (s.where == "edge") { if (!Outline(s, ref r, out p)) continue; } else if (s.where != "") { var lines = s.where == "shore" ? Water : Roads; var l = lines[r.Range(0, lines.Length)]; int i = r.Range(1, l.Length); var dir = (l[i] - l[i - 1]).normalized; float wide = (s.where == "shore" ? Def.water : Def.roads)[Array.IndexOf(lines, l)].width; p = l[i] + new Vector2(dir.y, -dir.x) * ((r.Value < .5f ? 1 : -1) * (wide + r.Range(.3f, s.gap))); if (Mathf.Abs(p.x) > Def.halfX || Mathf.Abs(p.y) > Def.halfZ) continue; if (s.where == "shore" && Wet(p) < 0) continue; }
                else if (Wet(p) < s.gap || Off(p) < s.gap) continue; float size = r.Range(s.low, s.high), block = s.r * size; if (Def.Closed && block > 0 && Room(p) < block * .8f + s.gap || s.where == "edge" && Wet(p) < block + .8f || !Free(p, block)) continue; bool clear = true; if (block > 0) foreach (var o in props) if (o.r > 0 && (new Vector2(o.x, o.z) - p).magnitude < o.r + block + s.apart) { clear = false; break; } if (!clear) continue;
                props.Add(new PropDef { id = s.id, x = p.x, z = p.y, yaw = r.Range(0f, 360f), s = size, r = block }); k++;
            }
        }

        /// <summary>A place just outside the ground she can walk on.</summary>
        bool Outline(ScatterDef s, ref Rng r, out Vector2 p)
        {
            float outside = s.gap + r.Value * s.deep + s.r * s.low; int k; if (s.of.Length > 0) k = s.of[r.Range(0, s.of.Length)]; else { float far = r.Value * outline; for (k = 0; k < Roads.Length + Def.glades.Length - 1; k++) if ((far -= Rim(k)) < 0) break; }
            if (k >= Roads.Length) { var g = Def.glades[k - Roads.Length]; var d = Hero.Dir(r.Range(0f, 360f)) * (g.r + outside); p = new Vector2(g.x + d.x, g.z + d.z); }
            else { var l = Roads[k]; int n = r.Range(Mathf.FloorToInt(s.after * (l.Length - 2)), l.Length - 1); var way = (l[n + 1] - l[n]).normalized; p = Vector2.Lerp(l[n], l[n + 1], r.Value) + new Vector2(way.y, -way.x) * ((r.Value < .5f ? 1 : -1) * (Def.roads[k].width + Def.verge + outside)); }
            return Room(p) >= s.gap && Off(p) > .4f;
        }
        float outline; float Rim(int k) { if (k >= Roads.Length) return Def.glades[k - Roads.Length].r * 6.28f; float m = 0; for (int i = 1; i < Roads[k].Length; i++) m += (Roads[k][i] - Roads[k][i - 1]).magnitude; return m * 2; }

        static Vector2 Around(ScatterDef s, ref Rng r) { var d = Hero.Dir(r.Range(0f, 360f)) * (s.around * Mathf.Sqrt(r.Value)); return new Vector2(s.x + d.x, s.z + d.z); }

        bool Free(Vector2 p, float block)
        {
            foreach (var s in Sites) if ((new Vector2(s.x, s.z) - p).magnitude < (block > 0 ? Mathf.Max(s.radius, s.clear) + block + 2 : 3)) return false;      // clear: how wide the field of a guardian is
            foreach (var m in Def.marks) if ((new Vector2(m.x, m.z) - p).magnitude < m.radius + block) return false; foreach (var c in Def.camps) if (block > 0 && (new Vector2(c.x, c.z) - p).magnitude < 9) return false; return block == 0 || (new Vector2(Def.startX, Def.startZ) - p).magnitude > 12;
        }

        /// <summary>Distance to the water, below zero inside it.</summary>
        public float Wet(Vector2 p) { float d = Along(p, Water, Def.water); return Mathf.Min(d, Pool(p)); }
        float Pool(Vector2 p) { float d = 1e9f; foreach (var o in Def.pools) d = Mathf.Min(d, (new Vector2(o.x, o.z) - p).magnitude - o.r); return d; }
        /// <summary>The same for running water only.</summary>
        public float River(Vector2 p) => Along(p, Water, Def.water);
        /// <summary>Whether feet get wet here: in a pool or at the edge of a river, but not on planks.</summary>
        public bool Wades(Vector3 p) => Banks != null && Wet(new Vector2(p.x, p.z)) < .3f && Banks.Dry(p) < Banks.Shore(p) + .1f;
        /// <summary>Distance to the nearest road, below zero on it.</summary>
        public float Off(Vector2 p) => Along(p, Roads, Def.roads);
        /// <summary>Distance to the ground she can walk on, below zero on it. Shut: roads that are closed, as bits.</summary>
        public float Room(Vector2 p, int shut = 0) { float d = 1e9f; foreach (var g in Def.glades) d = Mathf.Min(d, (new Vector2(g.x, g.z) - p).magnitude - g.r); for (int k = 0; k < Roads.Length; k++) if ((shut >> k & 1) == 0) for (int i = 1; i < Roads[k].Length; i++) d = Mathf.Min(d, Segment(p, Roads[k][i - 1], Roads[k][i], out _) - Def.roads[k].width - Def.verge); return d; }
        static float Along(Vector2 p, Vector2[][] lines, LineDef[] defs) { float d = 1e9f; for (int k = 0; k < lines.Length; k++) for (int i = 1; i < lines[k].Length; i++) d = Mathf.Min(d, Segment(p, lines[k][i - 1], lines[k][i], out _) - defs[k].width); return d; }
        public static float Segment(Vector2 p, Vector2 a, Vector2 b, out float u) { var d = b - a; u = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude)); return (a + d * u - p).magnitude; }
    }
}
