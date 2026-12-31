using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>Small paintings on a hanging scroll: a guardian the way one last stroke would show it. Built like every other painting, so they paint themselves in.</summary>
    public static class Vignette
    {
        public const float Aspect = .64f;

        /// <summary>Guardian: "general", "serpent", "wolf" or "deer".</summary>
        public static Painting Make(FinaleDef way, string guardian, Pigment colour, IReadOnlyList<ArtInfo> images, uint seed, float aspect = Aspect)
        {
            var r = new Rng(seed); var p = new Painting { seed = seed, composition = "scroll " + way.id, paper = "Paper", aspect = aspect, horizon = .34f, covered = 1 }; Pictures(p, way.scene, images, 0, aspect, ref r, colour, char.ToUpperInvariant(guardian[0]) + guardian[1..]);
            const int rows = 8; for (int k = 0; k < rows; k++) Sweep(p, r.Range(-.02f, .05f), aspect - r.Range(-.02f, .05f), 1 - (k + .5f) / rows + r.Range(-.015f, .015f), r.Range(.092f, .112f), colour, k < 5 ? r.Range(.62f, .86f) : r.Range(.40f, .60f), k * .085f, .20f, k % 2 == 1, ref r);      // from the top down, each running the other way, with torn paper left at the edges
            Order(p); return p;
        }

        /// <summary>Puts pictures into a part of a painting that begins at left. Their places are counted in shares of that part.</summary>
        public static void Pictures(Painting p, SceneArt[] scene, IReadOnlyList<ArtInfo> images, float left, float wide, ref Rng r, Pigment colour = Pigment.K, string guardian = "")
        {
            foreach (var s in scene)
            {
                bool drawn = s.art[0] == '@', top = s.art is "@Rain" or "@Snow" or "@Bolt"; string id = s.art == "Guardian" ? guardian : s.art, file = ""; float h = s.h, w = h;
                if (!drawn) { file = Find(images, id, ref r, out float shape); if (file == "") continue; w = h * shape; float room = s.art == "Guardian" ? wide * 1.02f : wide * 1.5f; if (w > room) { h *= room / w; w = room; } } else if (s.art is not ("@Sun" or "@Moon" or "@Bolt")) w = wide * 1.1f;
                p.ops.Add(new PaintOp { subject = id, art = file, recipe = drawn ? id[1..] : "", pos = new Vector2(left + s.x * wide, s.y), size = new Vector2(w, h), flip = s.flip, pigment = s.tint != "" ? Pigments.Parse(s.tint) : s.art == "@Moon" ? Pigment.W : colour, tint = s.art == "Guardian" ? colour : Pigment.None, alpha = 1, layer = p.ops.Count, at = top ? .72f : 0, span = top ? .28f : 0, seed = r.Next(), stage = top ? Stage.Top : Stage.Picture });
            }
        }

        /// <summary>One broad stroke across the paper.</summary>
        public static void Sweep(Painting p, float a, float b, float y, float size, Pigment colour, float alpha, float at, float span, bool back, ref Rng r)
        {
            float tilt = r.Range(.01f, .05f); var path = new[] { new Vector2(a, y - tilt), new Vector2(Mathf.Lerp(a, b, .35f), y + tilt * .6f), new Vector2(Mathf.Lerp(a, b, .7f), y + tilt * .2f), new Vector2(b, y + tilt) }; if (back) Array.Reverse(path);
            p.ops.Add(new PaintOp { subject = "Stroke", art = "", recipe = "Brush", path = path, pos = path[0], size = Vector2.one * size, pigment = colour, alpha = alpha, at = at, span = span, seed = r.Next(), stage = Stage.Stroke });
        }

        public static void Order(Painting p) => p.ops.Sort((a, b) => a.stage != b.stage ? a.stage.CompareTo(b.stage) : a.stage == Stage.Stroke && a.at != b.at ? a.at.CompareTo(b.at) : a.layer != b.layer ? a.layer.CompareTo(b.layer) : a.seed.CompareTo(b.seed));

        /// <summary>One of the pictures of a subject: Pine, Pine_2 or Pine_Ink3, but not Pine_Maple.</summary>
        static string Find(IReadOnlyList<ArtInfo> images, string id, ref Rng r, out float aspect)
        {
            var fit = new List<ArtInfo>(); foreach (var i in images) if (i.Name == id || i.Name.Length > id.Length + 1 && i.Name.StartsWith(id + "_", StringComparison.Ordinal) && Numbered(i.Name[(id.Length + 1)..])) fit.Add(i);
            if (fit.Count == 0) { aspect = 1; return ""; } var pick = fit[r.Range(0, fit.Count)]; aspect = pick.Aspect; return pick.Name;
        }
        static bool Numbered(string end) => char.IsDigit(end[^1]) && (char.IsDigit(end[0]) || end.StartsWith("Ink", StringComparison.Ordinal));
    }
}
