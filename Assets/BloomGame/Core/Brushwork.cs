using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>How paint behaves. Reveal and Splash bring out the hidden picture. The numbers match Painting.shader.</summary>
    public enum Wet : byte { Dry, Wash, Line, Mist, Disc, Reveal = 7, Splash = 8 }

    /// <summary>One movement of the brush. Points are x, y and half width in canvas units. T0..T1 is its share of the subject's drawing time.</summary>
    public struct Stroke { public Vector3[] Points; public Wet Kind; public Pigment Pigment; public float Shade, Alpha, T0, T1, Length; public uint Seed; }

    /// <summary>
    /// Draws subjects that have no image, stroke by stroke. Local space: the base of the subject is (0,0) and it is about 1 high.
    /// To add a recipe, write a method and name it in Draw.
    /// </summary>
    public sealed class Brushwork
    {
        public readonly List<Stroke> Out = new(256);
        PaintOp op; Rng r; float sx, sy; readonly List<Vector3> pts = new();

        static Vector2 V(float x, float y) => new(x, y);
        static Vector2 Polar(float deg, float d) => new(Mathf.Cos(deg * Mathf.Deg2Rad) * d, Mathf.Sin(deg * Mathf.Deg2Rad) * d);

        public void Draw(in PaintOp o)
        {
            op = o; r = new Rng(o.seed); Out.Clear(); sx = sy = o.size.y;
            switch (o.recipe)
            {
                case "Brush": Along(op.size.y); Spray(); break; case "Fan": Fan(); break; case "Splash": Splash(); break;
                case "Moon": Moon(); break; case "Mist": Mist(); break; case "Bank": Bank(); break; case "Water": Water(); break; case "Seal": Seal(); break;
                case "Lily": Lily(); break; case "Bamboo": Bamboo(); break; case "Wave": Wave(); break; case "Wisteria": Wisteria(); break;
                case "Lotus": Lotus(); break; case "Chrysanthemum": Chrysanthemum(); break; case "Branch": Branch(); break; case "Crane": Crane(); break; case "Reeds": Reeds(); break;
                case "Crescent": Crescent(); break; case "Butterflies": Butterflies(); break; case "Crows": Crows(); break; case "Lanterns": Lanterns(); break; case "Parasol": Parasol(); break; case "Koi": Koi(); break; case "Mask": Mask(); break; case "Tree": Tree(); break; case "Leaves": Leaves(); break;
                case "Spill": Spill(); break; case "Planted": Planted(); break; case "Rain": Rain(); break; case "Gold": Gold(); break;
                case "Sun": Dot(op.pigment, 0, 1, V(0, 0), .5f); break; case "Snow": Snow(); break; case "Bolt": Bolt(); break;
                default: Debug.LogError("Unknown painting recipe " + o.recipe); break;
            }
            float sum = 0, at = 0; foreach (var s in Out) sum += s.Length + .02f; for (int k = 0; k < Out.Count; k++) { var s = Out[k]; s.T0 = at / sum; at += s.Length + .02f; s.T1 = at / sum; Out[k] = s; }
        }

        // ------------------------------------------------------------ the brush
        void Add(Wet kind, Pigment p, float shade, float alpha, Vector3[] points)
        {
            float len = 0; for (int k = 1; k < points.Length; k++) len += ((Vector2)points[k] - (Vector2)points[k - 1]).magnitude;
            Out.Add(new Stroke { Points = points, Kind = kind, Pigment = p, Shade = shade, Alpha = alpha * op.alpha, Length = len, Seed = r.Next() % 1000 });
        }

        Vector2 Canvas(Vector2 q) => op.pos + new Vector2((op.flip ? -q.x : q.x) * sx, q.y * sy);

        /// <summary>A smooth stroke through local points. Widths are half widths at the start, middle and end.</summary>
        void Line(Wet kind, Pigment p, float shade, float alpha, float w0, float w1, float w2, params Vector2[] q)
        {
            pts.Clear(); int n = q.Length - 1, sub = Mathf.Max(3, 14 / n);
            for (int s = 0; s < n; s++) for (int k = 0; k < sub + (s == n - 1 ? 1 : 0); k++)
                {
                    float t = (float)k / sub, u = (s + t) / n; Vector2 a = q[Mathf.Max(0, s - 1)], b = q[s], c = q[s + 1], d = q[Mathf.Min(n, s + 2)];
                    var at = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t)); float w = u < .5f ? Mathf.Lerp(w0, w1, Mathf.SmoothStep(0, 1, u * 2)) : Mathf.Lerp(w1, w2, Mathf.SmoothStep(0, 1, u * 2 - 1));
                    var o = Canvas(at); pts.Add(new Vector3(o.x, o.y, w * sy));
                }
            Add(kind, p, shade, alpha, pts.ToArray());
        }

        void Dot(Pigment p, float shade, float alpha, Vector2 at, float radius) { var c = Canvas(at); Add(Wet.Disc, p, shade, alpha, new[] { new Vector3(c.x, c.y, radius * sy) }); }

        // ------------------------------------------------------------ battle marks
        void Along(float width)
        {
            var path = op.path; var o = new Vector3[Mathf.Clamp(path.Length * 4, 12, 160)];
            for (int k = 0; k < o.Length; k++)
            {
                float u = k / (o.Length - 1f), f = u * (path.Length - 1); int i = Mathf.Min((int)f, path.Length - 2); float t = f - i; Vector2 a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Length - 1, i + 2)];
                var at = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t)); o[k] = new Vector3(at.x, at.y, width * (.45f + .55f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, .7f) * .9f + .15f)));
            }
            Add(Wet.Reveal, op.pigment, 0, 1, o);
        }

        void Drop(Vector2 at, float radius) => Add(Wet.Splash, op.pigment, 0, 1, new[] { new Vector3(at.x, at.y, radius) });

        /// <summary>Paint thrown off the end of a swing.</summary>
        void Spray()
        {
            var end = op.path[^1]; var dir = (end - op.path[^2]).normalized; int n = r.Range(2, 7); float w = op.size.y;
            for (int k = 0; k < n; k++) { float d = r.Range(.3f, 2.4f) * w, a = r.Range(-.6f, .6f); Drop(end + new Vector2(dir.x - dir.y * a, dir.y + dir.x * a) * d, w * r.Range(.05f, .22f)); }
        }

        void Fan()
        {
            var a = op.path[0]; var v = op.path[^1] - a; var path = op.path; for (int q = -1; q <= 1; q++) { float ang = q * r.Range(20f, 30f) * Mathf.Deg2Rad, l = q == 0 ? 1 : .85f; var d = new Vector2(v.x * Mathf.Cos(ang) - v.y * Mathf.Sin(ang), v.x * Mathf.Sin(ang) + v.y * Mathf.Cos(ang)) * l; op.path = new[] { a + d * .05f, a + d * .4f + new Vector2(-d.y, d.x) * (q * .05f), a + d * .75f, a + d }; Along(op.size.y * .72f); } op.path = path;
        }

        void Splash() { Drop(op.pos, op.size.y); int n = r.Range(3, 7); for (int k = 0; k < n; k++) Drop(op.pos + Polar(r.Range(0f, 360f), op.size.y * r.Range(1f, 2.6f)), op.size.y * r.Range(.12f, .4f)); }

        /// <summary>The inkwell tipped over: a heavy blot, drops around it and a few runs down the paper.</summary>
        void Spill()
        {
            float s = op.size.y; Drop(op.pos, s); int n = r.Range(10, 17); for (int k = 0; k < n; k++) { float d = r.Range(1f, 3.4f); Drop(op.pos + Polar(r.Range(0f, 360f), s * d), s * r.Range(.10f, .5f) / d); }
            for (int k = 0; k < 3; k++) { var a = op.pos + new Vector2(r.Range(-.6f, .6f) * s, -s * .5f); float l = s * r.Range(1.5f, 4.5f); op.path = new[] { a, a + new Vector2(s * .04f, -l * .5f), a + new Vector2(0, -l) }; Along(s * r.Range(.07f, .15f)); }
        }

        // ------------------------------------------------------------ setting
        /// <summary>Bare paper inside a loose ring, so that whatever is painted around it makes it shine. An eclipse is the reverse.</summary>
        void Moon()
        {
            float a0 = r.Range(0f, 360f), dir = r.Value < .5f ? 1 : -1; bool eclipse = op.pigment == Pigment.K; Vector2[] Ring(float rad, float span, float off) { var q = new Vector2[13]; for (int k = 0; k < 13; k++) q[k] = Polar(a0 + off + dir * span * k / 12, rad * (1 + .012f * Mathf.Sin(k))); return q; }
            Dot(Pigment.W, 0, 1, V(0, 0), eclipse ? .52f : .47f); if (eclipse) Dot(Pigment.K, 0, 1, V(.03f, .02f), .42f);
            Line(Wet.Dry, Pigment.K, 0, eclipse ? .5f : .9f, .02f, .035f, .006f, Ring(.47f, 340, 0)); Line(Wet.Dry, Pigment.K, 0, .5f, .006f, .012f, .002f, Ring(.54f, 200, 40));
        }

        void Mist()
        {
            sx = op.size.x; for (int k = 0; k < 4; k++) { float y = r.Range(-.35f, .45f), x = r.Range(-.35f, .35f), l = r.Range(.28f, .55f), w = r.Range(.2f, .4f); Line(Wet.Mist, Pigment.None, 0, .8f, w * .5f, w, w * .5f, V(x - l, y), V(x, y + r.Range(-.1f, .1f)), V(x + l, y)); }
        }

        /// <summary>Fog at the feet of something large.</summary>
        void Bank()
        {
            sx = op.size.x; for (int k = 0; k < 3; k++) { float y = (k - 1) * .22f, x = r.Range(-.08f, .08f), l = r.Range(.5f, .62f); Line(Wet.Mist, Pigment.None, 0, .95f, .30f, .5f, .30f, V(x - l, y), V(x, y + r.Range(-.1f, .1f)), V(x + l, y)); }
        }

        /// <summary>Still water from the horizon down. The horizon is at y 0 and op.pos.x is under the moon.</summary>
        void Water()
        {
            var p = op.pigment == Pigment.None ? Pigment.K : op.pigment; float mid = op.pos.x; op.pos.x = 0; sx = 1; float a = op.size.x;
            for (int k = 0; k < Mathf.RoundToInt(26 * a); k++)
            {
                float v = Mathf.Pow(r.Value, 1.5f), y = -.015f - v * .85f, l = Mathf.Lerp(.05f, .24f, v) * r.Range(.4f, 1.3f), x = r.Range(0f, a), w = Mathf.Lerp(.0016f, .007f, v) * r.Range(.6f, 1.5f);
                Line(Wet.Dry, r.Value < .2f ? Pigment.W : p, r.Range(-.5f, .2f), .65f, w * .2f, w, w * .2f, V(x - l, y), V(x - l * .3f, y + w * 2), V(x + l * .3f, y - w), V(x + l, y + w));
            }
        }

        void Seal()
        {
            Line(Wet.Line, Pigment.R, -.12f, 1, .46f, .48f, .46f, V(-.46f, .5f), V(0, .5f), V(.46f, .5f));
            for (int k = 0; k < 5; k++) { float a = 90 + k * 72; Line(Wet.Line, Pigment.W, 0, 1, .02f, .085f, .015f, V(0, .5f) + Polar(a, .07f), V(0, .5f) + Polar(a, .2f), V(0, .5f) + Polar(a, .34f)); }
        }

        // ------------------------------------------------------------ plants and birds
        void Stem(Vector2 a, Vector2 b, float bend, float w) => Line(Wet.Dry, Pigment.G, -.45f, .95f, w, w * .8f, w * .6f, a, Vector2.Lerp(a, b, .5f) + V(bend, 0), b);

        void Leaf(Vector2 at, float deg, float len, float w, float shade = -.15f, Pigment p = Pigment.G) => Line(Wet.Dry, p, shade + r.Range(-.12f, .12f), .92f, w * .25f, w, w * .04f, at, at + Polar(deg, len * .5f) + V(0, len * .05f), at + Polar(deg - (deg > 90 ? -9 : 9), len));

        /// <summary>A few dabs of ink so that a plant stands on something.</summary>
        void Ground() { for (int k = 0; k < 3; k++) { float x = r.Range(-.14f, .14f), l = r.Range(.10f, .26f), y = r.Range(-.03f, .01f); Line(Wet.Dry, k == 0 ? op.pigment : Pigment.K, -.2f, .6f, .003f, r.Range(.010f, .022f), .002f, V(x - l, y), V(x, y + .012f), V(x + l, y - .004f)); } }

        /// <summary>Red spider lily: petals that spring out and curl back, with long stamens.</summary>
        void Lily()
        {
            Ground(); int heads = r.Range(1, 4); for (int h = 0; h < heads; h++)
            {
                float x = (h - (heads - 1) * .5f) * .46f + r.Range(-.06f, .06f), top = r.Range(.5f, .76f); var c = V(x * 1.35f + r.Range(-.05f, .05f), top); Stem(V(x * .35f, 0), c, r.Range(-.05f, .05f), .017f); int n = r.Range(9, 13); float R = r.Range(.25f, .33f);
                for (int k = 0; k < 7; k++) { float a = 90 + (k - 3) * 25 + r.Range(-6f, 6f), s = a > 90 ? 1 : -1, l = R * r.Range(1.25f, 1.65f); Line(Wet.Line, op.pigment, -.35f, .85f, .004f, .004f, .003f, c, c + Polar(a - s * 6, l * .6f), c + Polar(a + s * 10, l)); Dot(Pigment.K, 0, .9f, c + Polar(a + s * 10, l), .012f); }
                for (int k = 0; k < n; k++) { float a = 90 + (k - (n - 1) * .5f) * (255f / n) + r.Range(-7f, 7f), s = a > 90 ? 1 : -1, l = R * r.Range(.8f, 1.12f); Line(Wet.Dry, op.pigment, r.Range(-.28f, .12f), 1, .012f, .029f, .004f, c, c + Polar(a, l * .6f), c + Polar(a + s * 14, l), c + Polar(a + s * 40, l * 1.04f), c + Polar(a + s * 56, l * .8f)); }
            }
        }

        void Bamboo()
        {
            Ground(); int culms = r.Range(2, 4); for (int c = 0; c < culms; c++)
            {
                float x = (c - (culms - 1) * .5f) * .24f + r.Range(-.04f, .04f), lean = r.Range(-.10f, .10f), h = r.Range(.8f, 1.25f), w = r.Range(.018f, .028f); int seg = r.Range(5, 7); Vector2 At(float t) => V(x + lean * t * t, h * t);
                for (int k = 0; k < seg; k++) { Vector2 a = At((k + .05f) / seg), b = At((k + .95f) / seg); Line(Wet.Dry, op.pigment, r.Range(-.25f, .1f), .95f, w * 1.15f, w * .92f, w * 1.15f, a, (a + b) / 2, b); Line(Wet.Line, Pigment.K, 0, .75f, .002f, .005f, .002f, b + V(-w * 1.3f, h * .05f / seg), b + V(0, h * .06f / seg), b + V(w * 1.3f, h * .05f / seg)); }
                for (int k = seg / 2; k <= seg; k++) { float s = r.Value < .5f ? -1 : 1; var n = At((float)k / seg); var tip = n + V(s * r.Range(.08f, .18f), r.Range(.0f, .08f)); Line(Wet.Line, op.pigment, -.4f, .9f, .004f, .003f, .002f, n, tip); int leaves = r.Range(3, 6); for (int q = 0; q < leaves; q++) Leaf(tip, 270 + s * (62 - q * 26) + r.Range(-8f, 8f), r.Range(.16f, .27f), .019f, q % 2 == 0 ? -.3f : .05f, op.pigment); }
            }
        }

        void Wave()
        {
            int crests = r.Range(2, 4); for (int c = 0; c < crests; c++)
            {
                float x = (c - (crests - 1) * .5f) * .75f, h = r.Range(.42f, .72f) * (c == crests / 2 ? 1.15f : .8f), y = -c * .05f;
                for (int k = 0; k < 4; k++) { float s = 1 - k * .19f; Line(k == 0 ? Wet.Dry : Wet.Line, op.pigment, k == 0 ? 0 : k % 2 == 0 ? .75f : -.35f, .92f, .01f, k == 0 ? .075f : .014f, .006f, V(x - .62f * s, y), V(x - .28f * s, y + h * .28f * s), V(x - .02f, y + h * .82f * s), V(x + .22f * s, y + h * s), V(x + .36f * s, y + h * .78f * s), V(x + .26f * s, y + h * .62f * s)); }
                for (int k = 0; k < 9; k++) Dot(k % 3 == 0 ? op.pigment : Pigment.W, .3f, .9f, V(x + .28f + r.Range(-.16f, .26f), y + h * r.Range(.72f, 1.22f)), r.Range(.008f, .026f));
            }
            for (int k = 0; k < 4; k++) { float y = -.03f - k * .045f, l = r.Range(.4f, .85f), x = r.Range(-.25f, .25f); Line(Wet.Line, op.pigment, r.Range(-.3f, .5f), .75f, .002f, .011f, .002f, V(x - l, y), V(x - l * .3f, y + .025f), V(x + l * .3f, y - .015f), V(x + l, y + .01f)); }
        }

        void Wisteria()
        {
            Ground(); float reach = r.Range(.5f, .75f), sway = r.Range(-.10f, .10f); Vector2 a = V(0, 0), b = V(.05f + sway, .5f), c = V(reach * .45f, .96f), d = V(reach, .90f), e = V(-.38f, .92f);
            Line(Wet.Dry, Pigment.K, 0, .95f, .046f, .020f, .005f, a, V(sway * .2f + .05f, .22f), b, c, d); Line(Wet.Dry, Pigment.K, .05f, .95f, .018f, .012f, .004f, b, V(-.10f + sway, .82f), e);
            int n = r.Range(8, 12); for (int k = 0; k < n; k++)
            {
                float t = (k + r.Range(.2f, .8f)) / n; var top = t < .3f ? Vector2.Lerp(e, V(-.08f, .84f), t / .3f) : Vector2.Lerp(V(.12f, .86f), d, (t - .3f) / .7f) + V(0, .05f * Mathf.Sin((t - .3f) * 4.4f)); float len = r.Range(.26f, .52f);
                for (int q = 0; q < 11; q++) { float u = q / 11f, w = .046f * (1 - u) + .006f; for (int s = -1; s <= 1; s++) Dot(op.pigment, r.Range(-.35f, .5f), .92f, top + V(s * w * r.Range(.7f, 1.1f) + u * .03f, -u * len + r.Range(-.01f, .01f)), .029f * (1 - u * .6f) * r.Range(.8f, 1.2f)); }
            }
            for (int k = 0; k < 9; k++) Leaf(Vector2.Lerp(e, d, r.Value) + V(0, r.Range(-.04f, .06f)), r.Value < .5f ? r.Range(190f, 235f) : r.Range(305f, 350f), .15f, .024f);
        }

        void Lotus()
        {
            for (int k = 0; k < 3; k++) { float x = (k - 1) * .42f + r.Range(-.08f, .08f), y = r.Range(-.02f, .12f), w = r.Range(.2f, .3f); Line(Wet.Wash, Pigment.G, -.2f, .85f, .025f, .062f, .02f, V(x - w, y), V(x, y + .01f), V(x + w, y)); for (int q = -2; q <= 2; q++) Line(Wet.Line, Pigment.G, -.55f, .6f, .003f, .003f, .001f, V(x, y + .01f), V(x + q * w * .38f, y + (2 - Mathf.Abs(q)) * .018f - .01f)); }
            int flowers = r.Range(1, 3); for (int f = 0; f < flowers; f++)
            {
                var c = V(f == 0 ? r.Range(-.1f, .1f) : r.Range(.24f, .4f), f == 0 ? r.Range(.45f, .6f) : r.Range(.28f, .4f)); float s = f == 0 ? 1 : .72f; Stem(V(c.x * .5f, 0), c, .03f, .011f);
                for (int ring = 0; ring < 2; ring++) for (int k = 0; k < 5 - ring; k++) { float a = 90 + (k - (4 - ring) * .5f) * (ring == 0 ? 36 : 25), l = (ring == 0 ? .25f : .27f) * s; Line(Wet.Dry, op.pigment, ring == 0 ? -.05f : .5f, .96f, .012f, .043f * s, .004f, c, c + Polar(a, l * .5f), c + Polar(a, l)); }
                Dot(Pigment.Y, 0, .9f, c + V(0, .035f), .022f * s);
            }
        }

        void Chrysanthemum()
        {
            Ground(); int heads = r.Range(2, 4); for (int h = 0; h < heads; h++)
            {
                float x = (h - (heads - 1) * .5f) * .46f; var c = V(x + r.Range(-.05f, .05f), r.Range(.45f, .82f)); float R = r.Range(.19f, .26f); Stem(V(x * .3f, 0), c, r.Range(-.04f, .04f), .011f); for (int k = 0; k < 3; k++) Leaf(Vector2.Lerp(V(x * .3f, 0), c, .25f + k * .18f), k % 2 == 0 ? r.Range(15f, 40f) : r.Range(140f, 165f), .13f, .024f);
                for (int ring = 0; ring < 3; ring++) { int n = 17 - ring * 4; float l = R * (1 - ring * .27f); for (int k = 0; k < n; k++) { float a = k * 360f / n + ring * 11 + r.Range(-5f, 5f); var o = Polar(a, l); o.y *= .78f; var b = Polar(a, l * .2f); b.y *= .78f; Line(Wet.Line, op.pigment, ring * .22f - .22f + r.Range(-.1f, .1f), .98f, .007f, .021f, .007f, c + b, c + (o + b) * .55f, c + o); } }
                Dot(op.pigment, -.35f, .9f, c, .022f);
            }
        }

        /// <summary>Bare ink branch with a few blossoms.</summary>
        void Branch()
        {
            Ground(); Grow(V(0, 0), r.Range(62f, 86f), .42f, .034f, 0);
            void Grow(Vector2 a, float deg, float len, float w, int depth)
            {
                var m = a + Polar(deg + r.Range(-14f, 14f), len * .5f); var b = m + Polar(deg + r.Range(-22f, 22f), len * .5f); Line(Wet.Dry, Pigment.K, 0, .95f, w, w * .8f, w * .5f, a, m, b);
                if (depth >= 3) { if (r.Value < .5f) Blossom(b); return; }
                Grow(b, deg + r.Range(12f, 38f), len * r.Range(.6f, .8f), w * .56f, depth + 1); Grow(r.Value < .5f ? m : b, deg - r.Range(18f, 48f), len * r.Range(.5f, .75f), w * .5f, depth + 1);
            }
            void Blossom(Vector2 c) { float a0 = r.Range(0f, 72f); for (int k = 0; k < 5; k++) Dot(Pigment.R, r.Range(.1f, .5f), .9f, c + Polar(a0 + k * 72, .021f), .017f); Dot(Pigment.Y, 0, .95f, c, .007f); }
        }

        /// <summary>Crane in flight: white feathers over ink, black wing tips, red crown.</summary>
        void Crane()
        {
            float tilt = r.Range(-6f, 14f), beat = r.Range(-.5f, 1f); Vector2 T(float x, float y) { float a = tilt * Mathf.Deg2Rad; return V(x * Mathf.Cos(a) - y * Mathf.Sin(a), x * Mathf.Sin(a) + y * Mathf.Cos(a) + .4f); }
            foreach (int side in new[] { -1, 1 }) for (int k = 0; k < 8; k++)
                {
                    float u = k / 7f; Vector2 root = T(-.10f + u * .2f, .02f), tip = side < 0 ? T(-.42f + u * .30f, .40f + beat * .14f - u * .10f) : T(-.10f + u * .46f, .52f + beat * .16f - u * .16f); var mid = Vector2.Lerp(root, tip, .55f) + V(.05f, .06f);
                    Line(Wet.Line, Pigment.K, 0, .92f, .012f, .036f, .004f, root, mid, tip); Line(Wet.Line, Pigment.W, 0, 1, .008f, .024f, .001f, root, mid, Vector2.Lerp(mid, tip, .62f));
                }
            Line(Wet.Line, Pigment.K, 0, .92f, .016f, .070f, .016f, T(-.24f, -.02f), T(0, 0), T(.22f, .05f)); Line(Wet.Line, Pigment.W, 0, 1, .009f, .053f, .010f, T(-.23f, -.02f), T(0, 0), T(.22f, .05f));
            Line(Wet.Line, Pigment.K, 0, .95f, .019f, .013f, .009f, T(.20f, .05f), T(.33f, .10f), T(.45f, .07f), T(.55f, .11f)); Line(Wet.Line, Pigment.K, 0, .95f, .006f, .004f, .001f, T(.55f, .11f), T(.65f, .11f)); Dot(Pigment.R, 0, 1, T(.545f, .125f), .014f);
            foreach (float y in new[] { -.02f, -.05f }) Line(Wet.Line, Pigment.K, 0, .9f, .006f, .004f, .003f, T(-.22f, y), T(-.42f, y - .02f), T(-.60f, y + .01f));
        }

        // ------------------------------------------------------------ memories of what the player did
        /// <summary>A young moon, for a short fight.</summary>
        void Crescent()
        {
            var q = new Vector2[11]; for (int k = 0; k < 11; k++) q[k] = Polar(200 + k * 19, .40f); Line(Wet.Line, Pigment.K, 0, .8f, .004f, .112f, .004f, q); Line(Wet.Line, Pigment.W, 0, 1, .002f, .098f, .002f, q); var g = new Vector2[13]; for (int k = 0; k < 13; k++) g[k] = Polar(30 + k * 13, .47f); Line(Wet.Dry, Pigment.K, 0, .4f, .003f, .010f, .002f, g);
        }

        void Butterflies()
        {
            int n = r.Range(3, 6); for (int k = 0; k < n; k++)
            {
                float s = k == 0 ? .46f : r.Range(.20f, .30f), a = r.Range(-32f, 32f) * Mathf.Deg2Rad, fold = r.Range(.62f, 1f), near = r.Range(.45f, 1f); var c = k == 0 ? V(0, .48f) : V((k % 2 == 0 ? 1 : -1) * r.Range(.30f, .50f), k < 3 ? r.Range(.72f, .95f) : r.Range(.05f, .25f));
                foreach (int side in new[] { -1, 1 })
                {
                    float open = side > 0 ? fold : fold * near; Vector2 W(float deg, float d) { var q = Polar(deg, d * s); q.x *= side * open; return c + V(q.x * Mathf.Cos(a) - q.y * Mathf.Sin(a), q.x * Mathf.Sin(a) + q.y * Mathf.Cos(a)); }
                    void Wing(Pigment p, float shade, float grow, float w) { for (int q = 0; q < 4; q++) Line(Wet.Line, p, shade, 1, .03f * s, w * .95f * s, w * .22f * s, c, W(-32 - q * 13, .40f * grow), W(-30 - q * 15, (.70f - Mathf.Abs(q - 1.5f) * .05f) * grow)); for (int q = 0; q < 6; q++) Line(Wet.Line, p, shade, 1, .03f * s, w * 1.05f * s, w * .22f * s, c, W(56 - q * 11, .60f * grow), W(58 - q * 12.5f, (1.04f - q * .062f) * grow)); }
                    Wing(Pigment.K, 0, 1.08f, .150f); Wing(op.pigment, .08f, .90f, .120f); for (int q = 0; q < 4; q++) Line(Wet.Line, Pigment.K, 0, .75f, .012f * s, .014f * s, .022f * s, W(50 - q * 13, .16f), W(52 - q * 14, .5f), W(53 - q * 15, .86f - q * .07f)); for (int q = 0; q < 3; q++) Dot(Pigment.W, 0, .95f, W(56 - q * 17, .93f - q * .07f), .024f * s);
                    Line(Wet.Line, Pigment.K, 0, .9f, .012f * s, .010f * s, .018f * s, W(88, .24f), W(80, .46f), W(68, .62f));
                }
                Line(Wet.Line, Pigment.K, 0, 1, .035f * s, .060f * s, .015f * s, c + V(-Mathf.Sin(a), Mathf.Cos(a)) * (.26f * s), c, c - V(-Mathf.Sin(a), Mathf.Cos(a)) * (.42f * s));
            }
        }

        /// <summary>A flock of black birds leaving at once.</summary>
        void Crows()
        {
            int n = r.Range(6, 10); for (int k = 0; k < n; k++)
            {
                float u = k / (n - 1f), s = Mathf.Lerp(.34f, .13f, u) * r.Range(.85f, 1.15f), beat = r.Range(-.35f, .75f), t = r.Range(-14f, 22f) * Mathf.Deg2Rad; var c = V(Mathf.Lerp(-.36f, .44f, u) + r.Range(-.07f, .07f), Mathf.Lerp(.18f, .88f, u) + r.Range(-.09f, .09f)); Vector2 P(float x, float y) => c + V(x * Mathf.Cos(t) - y * Mathf.Sin(t), x * Mathf.Sin(t) + y * Mathf.Cos(t)) * s;
                Line(Wet.Dry, Pigment.K, 0, 1, .10f * s, .16f * s, .01f * s, P(.04f, 0), P(-.34f, .30f + beat * .4f), P(-.95f, .10f + beat * .6f)); Line(Wet.Dry, Pigment.K, 0, 1, .10f * s, .15f * s, .01f * s, P(.04f, 0), P(.38f, .32f + beat * .4f), P(.86f, .16f + beat * .6f)); Line(Wet.Line, Pigment.K, 0, 1, .03f * s, .11f * s, .02f * s, P(-.42f, -.14f), P(0, 0), P(.44f, .07f));
            }
        }

        /// <summary>Paper lanterns rising.</summary>
        void Lanterns()
        {
            int n = r.Range(4, 7); for (int k = 0; k < n; k++)
            {
                float s = k == 0 ? .30f : r.Range(.13f, .22f); var c = k == 0 ? V(0, .42f) : V(r.Range(-.45f, .45f), r.Range(.05f, .95f)); Line(Wet.Line, Pigment.K, 0, .95f, .30f * s, .40f * s, .28f * s, c + V(0, -.42f * s), c, c + V(0, .46f * s)); Line(Wet.Line, op.pigment, .18f, 1, .25f * s, .35f * s, .23f * s, c + V(0, -.36f * s), c, c + V(0, .40f * s)); Line(Wet.Line, Pigment.W, 0, .85f, .04f * s, .17f * s, .04f * s, c + V(0, -.28f * s), c + V(0, -.06f * s), c + V(0, .16f * s));
                for (int q = -1; q <= 1; q++) Line(Wet.Line, Pigment.K, 0, .6f, .008f * s, .016f * s, .008f * s, c + V(-.34f * s, q * .21f * s), c + V(0, (q * .21f - .05f) * s), c + V(.34f * s, q * .21f * s)); Line(Wet.Line, Pigment.R, 0, 1, .02f * s, .03f * s, .005f * s, c + V(0, -.44f * s), c + V(.03f * s, -.66f * s), c + V(-.02f * s, -.9f * s));
            }
        }

        /// <summary>Oiled paper umbrellas dropped by a beaten line of soldiers.</summary>
        void Parasol()
        {
            int n = r.Range(2, 4); for (int k = 0; k < n; k++)
            {
                float s = k == 0 ? .40f : r.Range(.22f, .30f), x = k == 0 ? 0 : (k == 1 ? -.44f : .42f), tilt = r.Range(20f, 60f) * (k == 1 ? -1 : 1), flat = r.Range(.55f, .8f); var c = V(x, s * .75f); Vector2 E(float deg, float d) { var q = Polar(deg, d * s); q.y *= flat; float t = tilt * Mathf.Deg2Rad; return c + V(q.x * Mathf.Cos(t) - q.y * Mathf.Sin(t), q.x * Mathf.Sin(t) + q.y * Mathf.Cos(t)); } var pole = Polar(tilt - 90, s * 1.35f);
                Line(Wet.Line, Pigment.K, 0, .95f, .02f * s, .035f * s, .03f * s, c, c + pole * .5f, c + pole); int ribs = 12; for (int q = 0; q < ribs; q++) { float a = q * 360f / ribs; Line(Wet.Dry, op.pigment, q % 2 == 0 ? -.05f : -.30f, 1, .05f * s, .17f * s, .24f * s, c, E(a, .5f), E(a, .92f)); } for (int q = 0; q < ribs; q++) Line(Wet.Line, Pigment.K, 0, .8f, .012f * s, .010f * s, .020f * s, c, E(q * 30 + 15, .5f), E(q * 30 + 15, 1.04f));
                var ring = new Vector2[13]; for (int q = 0; q < 13; q++) ring[q] = E(q * 30, .55f); Line(Wet.Line, Pigment.W, 0, .9f, .03f * s, .04f * s, .03f * s, ring); Dot(Pigment.K, 0, 1, c, .08f * s);
            }
        }

        void Koi()
        {
            int n = r.Range(2, 4); for (int k = 0; k < n; k++)
            {
                float s = k == 0 ? .5f : r.Range(.30f, .38f), a = (k == 0 ? r.Range(-20f, 20f) : r.Range(-60f, 60f)) * Mathf.Deg2Rad, bend = r.Range(-.22f, .22f); var c = V(k == 0 ? -.05f : k == 1 ? .32f : -.36f, k == 0 ? .42f : k == 1 ? .74f : .16f); Vector2 P(float x, float y) { y += bend * (x * x * 2 - .3f); return c + V(x * Mathf.Cos(a) - y * Mathf.Sin(a), x * Mathf.Sin(a) + y * Mathf.Cos(a)) * s; }
                foreach (int side in new[] { -1, 1 }) { Line(Wet.Dry, op.pigment, .25f, .8f, .02f * s, .09f * s, .01f * s, P(.16f, side * .12f), P(.10f, side * .32f), P(-.06f, side * .44f)); Line(Wet.Dry, op.pigment, .1f, .85f, .03f * s, .09f * s, .01f * s, P(-.56f, 0), P(-.80f, side * .16f), P(-1.04f, side * .30f)); }
                Line(Wet.Line, Pigment.K, 0, .95f, .05f * s, .20f * s, .05f * s, P(-.62f, 0), P(.02f, 0), P(.60f, 0)); Line(Wet.Line, Pigment.W, 0, 1, .035f * s, .175f * s, .035f * s, P(-.60f, 0), P(.02f, 0), P(.57f, 0)); for (int q = 0; q < 3; q++) { float x = -.34f + q * .32f; Line(Wet.Dry, op.pigment, -.05f, 1, .05f * s, .13f * s, .04f * s, P(x - .11f, .02f), P(x, r.Range(-.05f, .05f)), P(x + .12f, 0)); } foreach (int side in new[] { -1, 1 }) Dot(Pigment.K, 0, 1, P(.47f, side * .055f), .020f * s);
            }
            for (int k = 0; k < 3; k++) { float w = r.Range(.3f, .5f), y = r.Range(.05f, .95f); Line(Wet.Line, Pigment.K, 0, .45f, .002f, .007f, .002f, V(-w, y), V(0, y + .02f), V(w, y - .01f)); }
        }

        /// <summary>The mask of a fallen Oni, half sunk in grass.</summary>
        void Mask()
        {
            foreach (int s in new[] { -1, 1 }) { Line(Wet.Dry, Pigment.K, .05f, 1, .075f, .055f, .006f, V(s * .16f, .66f), V(s * .33f, .84f), V(s * .27f, 1.08f)); Line(Wet.Dry, Pigment.Y, .2f, .9f, .04f, .03f, .003f, V(s * .17f, .68f), V(s * .32f, .84f), V(s * .27f, 1.04f)); }
            Line(Wet.Line, Pigment.K, 0, 1, .20f, .345f, .17f, V(0, .80f), V(0, .46f), V(0, .10f)); Line(Wet.Dry, op.pigment, -.02f, 1, .18f, .315f, .14f, V(0, .78f), V(0, .46f), V(0, .13f));
            foreach (int s in new[] { -1, 1 }) { Line(Wet.Dry, Pigment.K, 0, 1, .012f, .042f, .008f, V(s * .05f, .54f), V(s * .15f, .60f), V(s * .28f, .70f)); Line(Wet.Line, Pigment.W, 0, 1, .006f, .045f, .006f, V(s * .06f, .48f), V(s * .15f, .505f), V(s * .24f, .52f)); Dot(Pigment.K, 0, 1, V(s * .13f, .49f), .020f); Line(Wet.Line, Pigment.W, 0, 1, .030f, .020f, .002f, V(s * .13f, .21f), V(s * .15f, .29f), V(s * .13f, .38f)); }
            Line(Wet.Dry, Pigment.K, 0, 1, .02f, .062f, .02f, V(-.19f, .24f), V(0, .20f), V(.19f, .24f)); Line(Wet.Line, Pigment.K, 0, .9f, .03f, .045f, .02f, V(0, .46f), V(0, .38f), V(0, .33f)); for (int k = 0; k < 13; k++) { float x = (k - 6) * .07f; Line(Wet.Dry, Pigment.G, r.Range(-.4f, .1f), .95f, .010f, .014f, .002f, V(x, -.02f), V(x + r.Range(-.03f, .03f), .10f), V(x + r.Range(-.12f, .12f), r.Range(.16f, .32f))); }
        }

        /// <summary>A tree in full bloom, for an inkwell brought back.</summary>
        void Tree()
        {
            Ground(); float lean = r.Range(-.12f, .12f); Vector2 a = V(0, 0), b = V(lean, .34f), c = V(lean * 1.6f, .56f); Line(Wet.Dry, Pigment.K, 0, 1, .075f, .050f, .034f, a, b, c); var tips = new List<Vector2>();
            for (int k = 0; k < 7; k++) { float deg = 90 + (k - 3) * 27 + r.Range(-8f, 8f); var from = Vector2.Lerp(b, c, r.Range(.2f, 1f)); var tip = from + Polar(deg, r.Range(.32f, .50f)); Line(Wet.Dry, Pigment.K, 0, .95f, .026f, .015f, .004f, from, Vector2.Lerp(from, tip, .5f) + V(r.Range(-.04f, .04f), .03f), tip); tips.Add(tip); tips.Add(Vector2.Lerp(from, tip, .62f)); }
            foreach (var t in tips) { for (int k = 0; k < 3; k++) { var q = t + Polar(r.Range(0f, 360f), r.Range(0f, .07f)); Line(Wet.Wash, op.pigment, r.Range(0f, .45f), .75f, .04f, r.Range(.055f, .085f), .03f, q - V(.055f, 0), q, q + V(.055f, .01f)); } for (int k = 0; k < 7; k++) Dot(op.pigment, r.Range(-.25f, .6f), .95f, t + Polar(r.Range(0f, 360f), r.Range(.02f, .13f)), r.Range(.012f, .026f)); }
            for (int k = 0; k < 12; k++) Dot(op.pigment, r.Range(0f, .5f), .85f, V(r.Range(-.55f, .55f), r.Range(-.02f, .4f)), r.Range(.008f, .015f));
        }

        /// <summary>Red leaves where she fell.</summary>
        void Leaves()
        {
            int n = r.Range(9, 14); for (int k = 0; k < n; k++)
            {
                float low = k < n * .6f ? 0 : 1, s = r.Range(.055f, .11f), a0 = r.Range(0f, 360f); var c = V(r.Range(-.48f, .48f), low > 0 ? r.Range(.2f, .95f) : r.Range(-.02f, .14f)); for (int q = -2; q <= 2; q++) Line(Wet.Line, Pigment.R, r.Range(-.3f, .15f), 1, .10f * s, .19f * s, .01f * s, c, c + Polar(a0 + q * 40, s * .55f), c + Polar(a0 + q * 40, s * (1.2f - .18f * Mathf.Abs(q)))); Line(Wet.Line, Pigment.K, 0, .8f, .05f * s, .04f * s, .02f * s, c, c + Polar(a0 + 180, s * .4f), c + Polar(a0 + 190, s * .8f));
            }
        }

        /// <summary>Where she fell: the great brush stands in the ground with her ribbon tied to it.</summary>
        void Planted()
        {
            Vector2 foot = V(-.02f, .02f), neck = V(.045f, .30f), top = V(.17f, 1); for (int k = 0; k < 4; k++) { float y = -.02f - k * .018f, l = r.Range(.22f, .44f), x = r.Range(-.08f, .08f); Line(Wet.Dry, Pigment.K, 0, .9f, .004f, r.Range(.012f, .024f), .002f, V(x - l, y), V(x, y + .01f), V(x + l, y - .005f)); }
            var belly = Vector2.Lerp(neck, foot, .38f); Line(Wet.Line, Pigment.K, 0, 1, .030f, .066f, .056f, neck, Vector2.Lerp(neck, belly, .5f), belly); Line(Wet.Line, Pigment.K, 0, 1, .064f, .040f, .003f, belly + V(.004f, .02f), Vector2.Lerp(belly, foot, .5f), foot + V(-.03f, -.02f)); for (int k = -1; k <= 1; k++) Line(Wet.Line, Pigment.W, 0, .75f, .001f, .004f, .001f, neck + V(k * .012f, -.03f), belly + V(k * .034f + .008f, 0), Vector2.Lerp(belly, foot, .6f) + V(k * .014f, 0));
            Line(Wet.Line, Pigment.K, 0, 1, .024f, .021f, .016f, neck, Vector2.Lerp(neck, top, .5f), top); Line(Wet.Line, Pigment.R, -.45f, 1, .012f, .010f, .007f, neck + V(.004f, .05f), Vector2.Lerp(neck, top, .5f), top - V(.004f, .03f)); Line(Wet.Line, Pigment.Y, 0, 1, .030f, .032f, .028f, neck - V(.004f, .02f), neck, neck + V(.005f, .03f));
            var knot = Vector2.Lerp(neck, top, .74f); Line(Wet.Line, Pigment.R, 0, 1, .030f, .040f, .030f, knot - V(.006f, .025f), knot, knot + V(.006f, .025f)); for (int k = 0; k < 3; k++) { float l = r.Range(.50f, .95f), d = r.Range(-.20f, .14f); Line(Wet.Dry, Pigment.R, r.Range(-.25f, .1f), 1, .012f, .030f, .008f, knot, knot + V(l * .3f, .07f + d * .3f), knot + V(l * .65f, -.03f + d * .7f), knot + V(l, .04f + d)); }
        }

        /// <summary>Slanting rain, dark on pale paint and pale on dark.</summary>
        void Rain()
        {
            sx = op.size.x; for (int k = 0; k < 90; k++) { float x = r.Range(-.5f, .5f), y = r.Range(0f, 1f), l = r.Range(.06f, .20f), w = r.Range(.0014f, .0032f); Line(Wet.Line, k % 3 == 0 ? Pigment.K : Pigment.W, 0, .8f, w * .4f, w, w * .3f, V(x, y), V(x - l * .11f, y - l * .5f), V(x - l * .22f, y - l)); }
        }

        void Snow()
        {
            sx = op.size.x; for (int k = 0; k < 90; k++) Dot(Pigment.W, 0, r.Range(.7f, 1f), V(r.Range(-.5f, .5f), r.Range(0f, 1f)), r.Range(.002f, .0085f));
        }

        void Bolt()
        {
            var a = V(r.Range(-.1f, .1f), 1); float side = 1; for (int k = 0; k < 6; k++) { var b = a + V(side * r.Range(.06f, .16f), -r.Range(.12f, .2f)); Line(Wet.Line, Pigment.W, 0, 1, .016f - k * .002f, .012f - k * .0015f, .008f - k * .001f, a, b); if (k is 1 or 3) Line(Wet.Line, Pigment.W, 0, .9f, .007f, .004f, .001f, b, b + V(side * .16f, -.10f), b + V(side * .20f, -.24f)); a = b; side = -side; }
        }

        /// <summary>Bands of golden cloud, the way old scrolls close a scene.</summary>
        void Gold()
        {
            sx = op.size.x; for (int k = 0; k < 4; k++)
            {
                float y = .50f + k * .14f, x = (k % 2 == 0 ? -.20f : .16f) + r.Range(-.08f, .08f), l = r.Range(.20f, .34f); for (int e = 0; e < 2; e++) for (int q = 0; q < 3; q++) { float g = e == 0 ? .008f : 0, w = r.Range(.020f, .034f) + g, a = l * (1 - q * .22f), at = y + (q - .7f) * .034f, off = x + (q % 2 == 0 ? .04f : -.05f); Line(Wet.Line, e == 0 ? Pigment.K : Pigment.Y, e == 0 ? 0 : .10f + q * .10f, e == 0 ? .55f : 1, w * .5f, w, w * .5f, V(off - a, at), V(off - a * .82f, at + .002f), V(off + a * .82f, at - .002f), V(off + a, at)); } for (int q = 0; q < 9; q++) Dot(Pigment.Y, r.Range(-.1f, .5f), .95f, V(x + r.Range(-.4f, .4f), y + r.Range(-.08f, .08f)), r.Range(.003f, .009f));
            }
        }

        void Reeds()
        {
            Ground(); int n = r.Range(12, 20); for (int k = 0; k < n; k++) { float x = r.Range(-.25f, .25f), h = r.Range(.35f, .85f), b = r.Range(-.28f, .28f); Line(Wet.Dry, op.pigment, r.Range(-.4f, .2f), .9f, .009f, .012f, .002f, V(x, 0), V(x + b * .3f, h * .6f), V(x + b, h)); }
        }
    }
}
