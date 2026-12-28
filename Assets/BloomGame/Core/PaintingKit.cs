using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>What can appear in a painting and where. Loaded from Data/Painting.json; see Share/Engineering/Painting.md.</summary>
    [Serializable] public sealed class PaintingKit
    {
        /// <summary>One look of a subject. Images called Peaks_Snow.png and Peaks_Snow_2.png are the variant "Snow" of "Peaks", which needs an entry here only to add rules.</summary>
        [Serializable] public sealed class Variant { public string id = "", tint = "", recipe = ""; public string[] when; public float weight = 1, scale = 1; }

        [Serializable] public sealed class Subject
        {
            public string id, slot = "", grows = "", recipe = "", tint = "", follow = "", foe = "", from = "", brush = "", shares = "";      // shares: also uses the pictures of this subject.      // brush: the colour that paints it, for pictures no deed belongs to. foe: the boss whose defeat brings out this hard part. from: a deed that leaves this picture where and when it happened
            public float least;                                  // deeds smaller than this leave nothing
            public string[] when; public Variant[] variants;
            public float weight = 1, drawn, scale = 1, alpha = 1; public int priority, max = 1; public bool flip = true, sky, hang, figure; public float mist;     // drawn: chance of the coded drawing where pictures exist. hang: grows down from the top edge. figure: a memory as large as a person. mist: a bank of fog this wide hides its feet
            public bool hard;                                    // stays blank paper until a heavy foe is beaten; the strokes that beat it paint it
            public bool body; public int close = 3, detail = 1024; public float hole;     // image import: keep white areas inside the drawing opaque, closing gaps of this many pixels. hole: enclosed white wider than this share of the picture is a gap, such as the inside of a coil. detail: longest side in pixels
        }

        [Serializable] public sealed class Slot { public string name, only = "", follow = ""; public float[] x, y, size; public float layer = -1, chance = 1; public int repeat = 1; public bool edge, end; }      // x is a share of the scroll; with end it counts from where the paint stops, with follow from that subject, both in canvas heights
        [Serializable] public sealed class Composition { public string id; public string[] when; public float weight = 1, aspect; public float[] ground; public Slot[] slots; }

        public float aspect = 1.7778f, faithful = 1.35f;      // faithful: how strongly a stroke wants to stay where it was struck
        public int strokes = 60, currents = 4, drops = 70, captions = 7; public int[] plants = { 7, 17 };
        public Composition[] compositions; public Subject[] subjects;

        public static PaintingKit Parse(string json) => JsonUtility.FromJson<PaintingKit>(json);

        /// <summary>The subject an image belongs to: the longest id its name starts with.</summary>
        public Subject Owner(string image) { Subject best = null; foreach (var s in subjects) if (image.StartsWith(s.id, StringComparison.Ordinal) && (best == null || s.id.Length > best.id.Length)) best = s; return best; }

        /// <summary>The variant an image belongs to: Snow for Temple_Snow and Temple_Snow_2, none for Temple and Temple_Ink3.</summary>
        public static string VariantOf(string image, Subject owner)
        {
            string id = image[owner.id.Length..].Trim('_', ' ', '-'); int cut = id.LastIndexOf('_'); string end = id[(cut + 1)..], number = end.StartsWith("Ink", StringComparison.Ordinal) ? end[3..] : cut >= 0 ? end : ""; return number != "" && int.TryParse(number, out _) ? id[..Mathf.Max(0, cut)] : id;
        }

        /// <summary>True when any line holds. A line is terms that must all hold, such as "kills>=50 surfing>.2".</summary>
        public static bool Holds(string[] when, Chronicle c)
        {
            if (when == null || when.Length == 0) return true;
            foreach (var line in when) { bool all = true; foreach (var t in line.Split(' ', StringSplitOptions.RemoveEmptyEntries)) all &= Term(t, c); if (all) return true; }
            return false;
        }

        public static string StatOf(string term) => term[..term.IndexOfAny(new[] { '>', '<' })];

        static bool Term(string t, Chronicle c)
        {
            int i = t.IndexOfAny(new[] { '>', '<' }); bool eq = t[i + 1] == '='; float have = c[t[..i]], want = float.Parse(t[(i + (eq ? 2 : 1))..], System.Globalization.CultureInfo.InvariantCulture);
            return eq && have == want || (t[i] == '>' ? have > want : have < want);
        }
    }

    public struct ArtInfo { public string Name; public float Aspect; }

    /// <summary>The picture waits in the paper; strokes bring it out; the seal goes on top.</summary>
    public enum Stage : byte { Picture, Stroke, Top }

    /// <summary>One resolved thing in a painting. Units: the canvas is 1 high and `aspect` wide, origin bottom left.</summary>
    [Serializable] public struct PaintOp
    {
        public string subject, art, recipe; public Vector2 pos, size; public Vector2[] path; public bool flip; public Pigment pigment, tint; public float alpha, layer, at, span; public uint seed; public Stage stage;
        public int part;      // picture: 1, 2 or 3 for a hard part. Stroke: bit mask of the hard parts it may bring out
    }

    /// <summary>A line shown while the timelapse passes a deed. Seconds: when it happened in the battle.</summary>
    [Serializable] public struct Caption { public string key; public float count, seconds, at; public Vector2 pos; }

    /// <summary>A finished composition. Saved whole, so later additions to the kit never change old paintings.</summary>
    [Serializable] public sealed class Painting
    {
        public int version = 2; public uint seed; public string composition, paper; public float aspect, horizon, covered; public List<PaintOp> ops = new(); public List<Caption> captions = new();

        public string ToJson() => JsonUtility.ToJson(this);
        public static Painting FromJson(string s) => JsonUtility.FromJson<Painting>(s);

        public uint Digest()
        {
            uint h = 2166136261; void I(int v) { h = (h ^ (uint)v) * 16777619; } void F(float v) => I(Mathf.RoundToInt(v * 10000)); void S(string s) { foreach (char c in s ?? "") I(c); I(0); }
            S(composition); S(paper); foreach (var o in ops) { S(o.subject); S(o.art); S(o.recipe); F(o.pos.x); F(o.pos.y); F(o.size.x); F(o.size.y); foreach (var p in o.path ?? Array.Empty<Vector2>()) { F(p.x); F(p.y); } I(o.flip ? 1 : 2); I((int)o.pigment); I((int)o.tint); F(o.alpha); F(o.layer); F(o.at); F(o.span); I((int)o.seed); I((int)o.stage); I(o.part); } foreach (var c in captions) { S(c.key); F(c.count); F(c.at); F(c.pos.x); F(c.pos.y); } return h;
        }
    }
}
