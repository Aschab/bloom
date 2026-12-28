using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum Wet : byte { Dry, Wash, Line, Mist, Disc }

    /// <summary>One movement of the brush. Points are x, y and half width in canvas units. Flat squashes the width vertically, for paint lying on the ground. T0..T1 is its share of the subject's drawing time.</summary>
    public struct Stroke { public Vector3[] Points; public Wet Kind; public Pigment Pigment; public float Shade, Alpha, T0, T1, Length, Flat; public uint Seed; }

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
                case "Stroke": Strike(); break; case "Current": Current(); break;
                case "Sky": Sky(); break; case "Moon": Moon(); break; case "Mist": Mist(); break; case "Bank": Bank(); break; case "Water": Water(); break; case "Petals": Petals(); break; case "Seal": Seal(); break;
                case "Lily": Lily(); break; case "Bamboo": Bamboo(); break; case "Wave": Wave(); break; case "Wisteria": Wisteria(); break;
                case "Lotus": Lotus(); break; case "Chrysanthemum": Chrysanthemum(); break; case "Branch": Branch(); break; case "Crane": Crane(); break; case "Reeds": Reeds(); break;
                default: Debug.LogError("Unknown painting recipe " + o.recipe); break;
            }
            float sum = 0, at = 0; foreach (var s in Out) sum += s.Length + .02f; for (int k = 0; k < Out.Count; k++) { var s = Out[k]; s.T0 = at / sum; at += s.Length + .02f; s.T1 = at / sum; Out[k] = s; }
        }

        // ------------------------------------------------------------ the brush
        void Add(Wet kind, Pigment p, float shade, float alpha, Vector3[] points, float flat = 1)
        {
            float len = 0; for (int k = 1; k < points.Length; k++) len += ((Vector2)points[k] - (Vector2)points[k - 1]).magnitude;
            Out.Add(new Stroke { Points = points, Kind = kind, Pigment = p, Shade = shade, Alpha = alpha * op.alpha, Length = len, Flat = flat, Seed = r.Next() % 1000 });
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
        void Along(Wet kind, float shade, float alpha, float width, float wobble, float from = 0, float to = 1)
        {
            var path = op.path; var o = new Vector3[Mathf.Clamp(path.Length * 4, 8, 160)]; float ph = r.Range(0f, 6f);
            for (int k = 0; k < o.Length; k++)
            {
                float u = Mathf.Lerp(from, to, k / (o.Length - 1f)), f = u * (path.Length - 1); int i = Mathf.Min((int)f, path.Length - 2); float t = f - i; Vector2 a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Length - 1, i + 2)];
                var at = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t)); var n = (c - b).normalized; at += new Vector2(-n.y, n.x * .42f) * (wobble + Mathf.Sin(u * 9 + ph) * wobble * .25f);
                o[k] = new Vector3(at.x, at.y, width * (.12f + .88f * Mathf.Sin(Mathf.PI * Mathf.Pow(k / (o.Length - 1f), .75f) * .92f + .1f)));
            }
            Add(kind, op.pigment, shade, alpha, o, .42f);
        }

        void Strike()
        {
            float w = op.size.y; bool white = op.pigment == Pigment.W; Along(white ? Wet.Mist : Wet.Wash, .2f, .24f, w * 1.6f, 0); Along(Wet.Dry, 0, .92f, w, w * .1f); Along(Wet.Dry, white ? -.2f : -.4f, .6f, w * .10f, -w * .7f, r.Range(0f, .2f), r.Range(.7f, 1f));
            var end = op.path[^1]; var dir = (end - op.path[^2]).normalized; int n = r.Range(3, 9);      // ink thrown off the end of the swing
            for (int k = 0; k < n; k++) { float d = r.Range(.2f, 1.6f) * w, a = r.Range(-.7f, .7f); var at = end + new Vector2(dir.x - dir.y * a, (dir.y + dir.x * a) * .5f) * d; Add(Wet.Disc, op.pigment, r.Range(-.4f, .1f), .9f, new[] { new Vector3(at.x, at.y, w * r.Range(.02f, .09f)) }, .6f); }
        }

        void Current()
        {
            float w = op.size.y; Along(Wet.Wash, .15f, .45f, w * 1.5f, 0); Along(Wet.Dry, 0, .9f, w, 0);
            for (int k = -3; k <= 3; k++) Along(Wet.Line, k % 2 == 0 ? .75f : -.4f, .8f, w * r.Range(.025f, .06f), w * .13f * k, r.Range(0f, .3f), r.Range(.6f, 1f));
        }

        // ------------------------------------------------------------ setting
        void Sky()
        {
            if (op.pigment == Pigment.None) return; sx = op.size.x;
            for (int k = 0; k < 3; k++) { float y = .02f - k * .10f; Line(Wet.Mist, op.pigment, .05f + k * .1f, .55f - k * .13f, .20f, .24f, .18f, V(-.7f, y + r.Range(-.03f, .03f)), V(-.2f, y + r.Range(-.05f, .02f)), V(.2f, y + r.Range(-.05f, .02f)), V(.7f, y + r.Range(-.03f, .03f))); }
            for (int k = 0; k < 4; k++) { float x = r.Range(-.45f, .45f), y = r.Range(-.36f, -.08f), l = r.Range(.07f, .2f); Line(Wet.Dry, op.pigment, r.Range(-.1f, .3f), .4f, .002f, r.Range(.008f, .02f), .002f, V(x - l, y), V(x, y + r.Range(-.012f, .018f)), V(x + l, y + r.Range(-.01f, .01f))); }
        }

        void Moon()
        {
            var p = op.pigment == Pigment.None ? Pigment.R : op.pigment; float a0 = r.Range(0f, 360f), dir = r.Value < .5f ? 1 : -1; bool eclipse = p == Pigment.K; var ring = eclipse ? Pigment.R : p;
            Vector2[] Ring(float rad, float span, float off) { var q = new Vector2[13]; for (int k = 0; k < 13; k++) q[k] = Polar(a0 + off + dir * span * k / 12, rad * (1 + .012f * Mathf.Sin(k))); return q; }
            Dot(ring, .5f, .22f, V(0, 0), .56f); Dot(p, eclipse ? 0 : .12f, eclipse ? .92f : .62f, V(0, 0), eclipse ? .40f : .45f);
            Line(Wet.Dry, ring, 0, .95f, .05f, .065f, .012f, Ring(.45f, 345, 0)); Line(Wet.Dry, ring, .25f, .6f, .012f, .02f, .004f, Ring(.53f, 210, 40));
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
            for (int k = 0; k < 2; k++) Line(Wet.Mist, p, .3f, .34f, .13f, .16f, .13f, V(-.25f, -.12f - k * .24f), V(a * .5f, -.14f - k * .24f), V(a + .25f, -.12f - k * .24f));
            for (int k = 0; k < 46; k++)
            {
                float v = Mathf.Pow(r.Value, 1.5f), y = -.015f - v * .85f, l = Mathf.Lerp(.05f, .24f, v) * r.Range(.4f, 1.3f), x = r.Range(0f, a), w = Mathf.Lerp(.0016f, .007f, v) * r.Range(.6f, 1.5f);
                Line(Wet.Dry, r.Value < .2f ? Pigment.W : p, r.Range(-.5f, .2f), .65f, w * .2f, w, w * .2f, V(x - l, y), V(x - l * .3f, y + w * 2), V(x + l * .3f, y - w), V(x + l, y + w));
            }
            for (int k = 0; k < 7; k++) { float y = -.02f - k * .026f, l = .09f * r.Range(.4f, 1f) * (1 - k * .06f), x = mid + r.Range(-.02f, .02f); Line(Wet.Dry, Pigment.W, 0, .9f, .002f, .009f, .002f, V(x - l, y), V(x, y + .004f), V(x + l, y)); }
        }

        void Petals()
        {
            var p = op.pigment == Pigment.None ? Pigment.R : op.pigment; float lean = r.Range(-.35f, .35f);
            for (int k = 0; k < 26; k++) { float x = r.Range(-1f, 1f), y = r.Range(-.5f, .5f) + x * lean, a = r.Range(0f, 360f), l = r.Range(.012f, .028f); Line(Wet.Dry, p, r.Range(-.2f, .35f), .9f, .002f, l * .42f, .001f, V(x, y), V(x, y) + Polar(a, l) + V(0, l * .3f), V(x, y) + Polar(a, l * 2)); }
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

        void Reeds()
        {
            Ground(); int n = r.Range(12, 20); for (int k = 0; k < n; k++) { float x = r.Range(-.25f, .25f), h = r.Range(.35f, .85f), b = r.Range(-.28f, .28f); Line(Wet.Dry, op.pigment, r.Range(-.4f, .2f), .9f, .009f, .012f, .002f, V(x, 0), V(x + b * .3f, h * .6f), V(x + b, h)); }
        }
    }
}
