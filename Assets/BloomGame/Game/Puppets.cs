using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Bodies for the guardians that have no model yet, put together from simple shapes. They only have to be read: where it is, what it does, how black it is.</summary>
    public sealed partial class BossView
    {
        Mesh ball, lump, limb, wing, robe, hat, bowl, tube, box, leaf, blade, gem, disc, bell, horn; readonly Chain warm = new("w"), cool = new("c"); readonly string[] names = new string[220];

        void Carve()
        {
            Vector2 P(float x, float y) => new(x, y); ball = Shapes.Ball(12, d => (.96f + .08f * Mathf.PerlinNoise(d.x * 2 + 5, d.y * 2 + d.z + 5), new Color(.72f, .72f, .72f) * (.75f + .4f * Mathf.PerlinNoise(d.x * 4 + 9, d.z * 4 + d.y * 3 + 9))), "Ball"); lump = Shapes.Ball(14, d => { float r = .84f + .32f * Mathf.PerlinNoise(d.x * 1.7f + 7, d.y * 1.7f + d.z * 1.3f + 7), l = .5f + .3f * r; return (r, new Color(l, l, l)); }, "Pale lump"); limb = Shapes.Limb("Limb", .45f); tube = Shapes.Limb("Tube", 1); wing = Shapes.Wing();
            robe = Shapes.Turned("Robe", new[] { P(0, 0), P(1.25f, .02f), P(1.18f, .25f), P(.98f, .9f), P(.82f, 1.5f), P(.90f, 1.95f), P(.62f, 2.35f), P(0, 2.5f) }, 22, (h, a) => .45f + .35f * Mathf.Abs(Mathf.Sin(a * 34)) * (1 - h) + .25f * h); hat = Shapes.Turned("Hat", new[] { P(0, .12f), P(1.05f, 0), P(1.1f, .06f), P(.6f, .42f), P(.12f, .72f), P(0, .74f) }, 24, (h, a) => .5f + .3f * Mathf.Abs(Mathf.Sin(a * 60))); bowl = Shapes.Turned("Bowl", new[] { P(0, 0), P(.45f, .06f), P(.86f, .42f), P(1, .85f), P(.92f, .85f), P(.78f, .45f), P(0, .16f) }, 20, (h, a) => .75f);
            box = Shapes.Box(); leaf = Shapes.Petal("Leaf", .42f, .30f); blade = Shapes.Petal("Blade", .16f, .12f); horn = Shapes.Limb("Horn", .06f); gem = Shapes.Turned("Gem", new[] { P(0, -1), P(.52f, -.35f), P(.60f, .15f), P(.34f, .62f), P(0, 1) }, 6, (h, a) => .55f + .4f * Mathf.Abs(Mathf.Sin(a * 9.42f)) + .1f * h); disc = Shapes.Turned("Drum", new[] { P(0, -.5f), P(1, -.5f), P(1, .5f), P(0, .5f) }, 24, (h, a) => .5f + .3f * h + .1f * Mathf.Sin(a * 50)); bell = Shapes.Turned("Bell", new[] { P(.86f, .10f), P(1.04f, 0), P(1.06f, .16f), P(.94f, .5f), P(.88f, 1.2f), P(.80f, 1.6f), P(.52f, 1.9f), P(.16f, 2.0f), P(0, 2.02f) }, 28, (h, a) => h is > .3f and < .42f ? .35f : .62f + .12f * Mathf.Sin(a * 75) * (1 - h));
            for (int k = 0; k < names.Length; k++) names[k] = "x" + k;
        }

        static Color Pale(Pigment p, float a) { var c = Color.Lerp(Look.Of(p), Look.Paper, .15f); c.a = a; return c; }
        void Rod(string key, Vector3 a, Vector3 b, float thick, Mesh m = null) { var d = b - a; if (d.sqrMagnitude < .0001f) return; Put(key, m ? m : limb, a, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .95f ? Vector3.forward : Vector3.up), new Vector3(thick, thick, d.magnitude), false, 2); }

        /// <summary>A leg of two parts whose joint points away from the body and up.</summary>
        void Step(int key, Vector3 hip, Vector3 foot, float rise, float thick) { var mid = Vector3.Lerp(hip, foot, .45f) + Vector3.up * rise; Rod(names[key], hip, mid, thick); Rod(names[key + 1], mid, foot, thick * .72f); }

        // ------------------------------------------------------------ jade dragon
        void Draw(Jade j, float time)
        {
            for (int k = 0; k < 2; k++) { var w = j.Dragon[k]; rest = Pale(k == 0 ? Pigment.V : Pigment.T, .82f); black = Mathf.Clamp01(j.Black(k) * (k == j.Holder && j.Passing < 0 ? 1 - .35f * j.Drive : 1)); Long(w.Spine, w.Girth, w.Low, 0, k == 0 ? warm : cool, j, j.Doing == "cross" && j.T > k * 34, time); }
        }

        // ------------------------------------------------------------ moth
        void Draw(Moth m, float time)
        {
            float fall = m.Dead ? Mathf.Min(1, m.Fallen / 40f) : 0, y = Mathf.Lerp(m.High, .6f, fall); bool low = m.High < 2.2f; var o = m.Pos + Vector3.up * y; var body = Quaternion.Euler(m.Doing == "dive" ? 14 : low ? 4 : -12, m.Yaw, 0); rest = Pale(Pigment.P, .55f);
            Put("thorax", ball, o, body, new Vector3(.95f, .9f, 1.2f), false, 9); Put("belly", ball, o + body * new Vector3(0, -.15f, -1.7f), body * Quaternion.Euler(-14, 0, 0), new Vector3(.8f, .78f, 1.5f), false, 7); Put("face", ball, o + body * new Vector3(0, .2f, 1.35f), body, Vector3.one * .62f, true, 2); rest = Pale(Pigment.A, .8f); foreach (int x in Sides) Rod(x < 0 ? "horn0" : "horn1", o + body * new Vector3(x * .25f, .6f, 1.5f), o + body * new Vector3(x * 1.3f, 1.9f + .1f * Mathf.Sin(time * 3), 2.6f), .09f);
            float beat = Mathf.Sin(m.Flap * 1.4f), flap = low && m.Doing != "dive" ? 8 + 5 * Mathf.Sin(time * 1.7f) : 14 + 38 * beat; rest = Pale(m.Phase == 2 ? Pigment.M : m.Phase == 1 ? Pigment.I : Pigment.P, .75f);
            foreach (int x in Sides) { var side = body * Quaternion.Euler(0, x < 0 ? 180 : 0, 0); Put(x < 0 ? "wing0" : "wing1", wing, o + body * new Vector3(x * .5f, .35f, .3f), side * Quaternion.Euler(0, x * -16, flap), new Vector3(5.4f, 5.4f, x * 4.4f), false, 7, flat); Put(x < 0 ? "wing2" : "wing3", wing, o + body * new Vector3(x * .5f, .2f, -.7f), side * Quaternion.Euler(0, x * 24, flap * .8f - 6), new Vector3(3.9f, 3.9f, x * 3.6f), false, 5, flat); }
        }

        // ------------------------------------------------------------ weaver
        void Draw(Weaver w, float time)
        {
            float fall = w.Dead ? Mathf.Min(1, w.Fallen / 40f) : 0, y = Mathf.Lerp(w.Height, .9f, fall); var o = w.Pos + Vector3.up * y; bool calm = w.Stunned; float shake = w.Doing == "drum" && w.Beat < 1 ? .18f * Mathf.Sin(time * 34) : 0; o.y += shake; var body = Quaternion.Euler(w.Bare > 0 ? 24 : 8, w.Yaw, 0); rest = Pale(Pigment.M, .6f);
            Put("belly", lump, o + body * new Vector3(0, .75f, -1.9f), body * Quaternion.Euler(-22, 0, Mathf.Sin(time) * 3), new Vector3(1.55f, 1.4f, 1.9f), false, 13); Put("thorax", ball, o, body, new Vector3(.95f, .85f, 1.1f), false, 6); rest = Pale(Pigment.W, .9f); Put("face", ball, o + body * new Vector3(0, .35f, 1.15f), body, new Vector3(.52f, .68f, .45f), true, 2); rest = Pale(Pigment.R, .9f); foreach (int x in Sides) Rod(x < 0 ? "horn0" : "horn1", o + body * new Vector3(x * .2f, .85f, 1.05f), o + body * new Vector3(x * .75f, 1.55f, .8f), .07f);
            rest = Pale(Pigment.I, .6f); for (int k = 0; k < 8; k++) { int x = k % 2 == 0 ? 1 : -1, row = k / 2; float a = w.Yaw + x * (38 + row * 34), reach = 3.4f + .3f * (row % 2), up = Mathf.Max(0, y - 2.4f); var hip = o + body * new Vector3(x * .6f, 0, .7f - row * .45f); var foot = w.Pos + Hero.Dir(a) * (reach + shake) + Vector3.up * (up + (calm ? 0 : .25f * Mathf.Max(0, Mathf.Sin(time * 2.4f + k * 1.9f)))); if (w.Doing == "needles" && row == 0) foot = o + Hero.Dir(w.Yaw + x * 24) * (w.Beat < 1 ? 2 + w.Beat : 4.6f) + Vector3.up * (w.Beat < 1 ? 1.4f : -y + .3f); Step(k * 2, hip, foot, 1.5f + .4f * up, .20f); }
        }

        // ------------------------------------------------------------ monk
        void Draw(Monk m, float time)
        {
            float fall = m.Dead ? Mathf.Min(1, m.Fallen / 40f) : m.Stunned ? .12f : 0; var o = m.Pos + Vector3.up * m.Float; var body = Quaternion.Euler(fall * 70 + (m.Doing == "palm" ? m.Beat < 1 ? -10 * m.Beat : 16 : 2 * Mathf.Sin(time)), m.Yaw, 0); rest = Pale(Pigment.A, .75f); float big = 1.25f; Put("robe", robe, o, body, Vector3.one * big, false, 12);
            rest = Pale(Pigment.O, .35f); Put("face", ball, o + body * new Vector3(0, 2.85f, .05f) * big, body, new Vector3(.46f, .52f, .46f) * big, true, 2); rest = Pale(Pigment.Y, .5f); Put("hat", hat, o + body * new Vector3(0, 3.1f, 0) * big, body * Quaternion.Euler(4, 0, 0), Vector3.one * (1.05f * big), true, 4);
            var hold = body * new Vector3(0, 1.75f + .25f * m.Bowl, 1.25f); rest = Pale(Pigment.A, .85f); foreach (int x in Sides) { var hand = o + hold * big + body * new Vector3(x * .42f, 0, -.1f); if (m.Doing is "palm" && x > 0) hand = o + body * new Vector3(.7f, 2.1f, m.Beat < 1 ? -.4f : 2.6f) * big; else if (m.Doing is "bell" or "scatter" or "pilgrims") hand = o + body * new Vector3(x * 1.5f, 2.9f, .4f) * big; Rod(x < 0 ? "arm0" : "arm1", o + body * new Vector3(x * .75f, 2.05f, 0) * big, hand, .34f); }
            rest = Pale(Pigment.T, .7f); Put("bowl", bowl, o + hold * big, body, Vector3.one * (.55f + .16f * m.Bowl), true, 3); rest = Pale(Pigment.R, .95f); for (int k = 0; k < 10; k++) { var d = Quaternion.Euler(0, k * 36 + time * 14, 0) * Vector3.forward; Put(names[k], ball, o + body * new Vector3(d.x * 1.15f, 2.0f - .28f * Mathf.Max(0, d.z), d.z * 1.0f) * big, body, Vector3.one * .2f, true, 1); }
        }

        // ------------------------------------------------------------ walking mountain
        void Draw(Mountain m, float time)
        {
            float down = m.Sunk * 11 + (m.Dead ? Mathf.Min(1, m.Fallen / 60f) * 2.4f : m.Bare > 0 ? 1.6f : 0); var f = Quaternion.Euler(0, m.Yaw, 0); var body = Quaternion.Euler(m.Lean * 6, m.Yaw, 1.5f * Mathf.Sin(m.Walk * 1.3f)); var o = m.Pos + Vector3.up * (4.7f - down + .12f * Mathf.Sin(time * 1.2f)); if (down > 9.5f) return; rest = new Color(.55f, .55f, .60f, .7f);
            black = .35f * m.Shell; Put("back", meshes["RockA"], o + body * new Vector3(0, 0, -.3f), body, new Vector3(4.1f, 3.5f, 5.4f), false, 12); Put("top", meshes["RockB"], o + body * new Vector3(.4f, 2.9f, -1.6f), body * Quaternion.Euler(0, 50, 0), new Vector3(2.4f, 2.3f, 2.6f), false, 6);
            Put("face", meshes["RockB"], o + body * new Vector3(0, -.4f, 5.4f + .3f * m.Lean), body * Quaternion.Euler(m.Lean * 12, 0, 0), new Vector3(1.7f, 1.5f, 1.8f), true, 4); black = 0; rest = Pale(Pigment.Y, .9f); foreach (int x in Sides) Put(x < 0 ? "eye0" : "eye1", ball, o + body * new Vector3(x * .95f, .15f, 6.9f + .3f * m.Lean), body, Vector3.one * (m.Stunned ? .16f : .34f), true, 1);
            rest = grey; rest.a = 0; Put("gate", "Torii", o + body * new Vector3(0, 3.0f, 1.9f), body, .62f, true); Put("house", "Shrine", o + body * new Vector3(.3f, 5.1f, -1.6f), body, 1, true); Put("tree0", "Pine", o + body * new Vector3(-2.6f, 2.3f, -1.4f), body * Quaternion.Euler(0, 30, 8), .85f, true); Put("tree1", "Pine", o + body * new Vector3(2.9f, 2.0f, -3.1f), body * Quaternion.Euler(0, 160, -10), .7f, true);
            for (int k = 0; k < Mountain.Legs; k++)
            {
                float lift = k == (int)(m.Walk / 2.4f) % 4 && m.Doing == "" ? Mathf.Sin(Mathf.Repeat(m.Walk / 2.4f, 1) * Mathf.PI) * .9f : 0; if (m.Doing == "stomp" && k == 0) lift = m.Beat < 1 ? 2.6f * m.Beat : 0; var foot = m.Foot(k) + Vector3.up * (lift - down); var hip = o + body * new Vector3(k % 2 == 0 ? 2.7f : -2.7f, -.6f, k < 2 ? 2.8f : -2.7f); bool wet = m.Wet[k] > 0; rest = wet ? Pale(Pigment.B, .85f) : m.Mud[k] <= 0 ? Pale(Pigment.G, .55f) : new Color(.55f, .52f, .52f, .7f); black = m.Mud[k] / Mathf.Max(.05f, foul) * (wet ? .62f : 1);
                Rod(names[k], hip, foot + Vector3.up * .5f, 1.25f, tube); Put(names[k + 4], meshes["RockB"], foot + Vector3.up * .45f, f * Quaternion.Euler(0, k * 70, 0), new Vector3(1.55f, .95f, 1.55f), false, 6);
            }
        }

        // ------------------------------------------------------------ eraser
        void Draw(Eraser e, Vector3 hero, float time)
        {
            float fall = e.Dead ? Mathf.Min(1, e.Fallen / 50f) : 0, s = Mathf.Clamp(e.Squash - fall * .5f, -.6f, .5f), wide = 1 - .45f * s + .1f * e.Swell; var o = e.Pos + Vector3.up * (2.7f * (1 + s)); var turn = Quaternion.Euler(0, e.Yaw + time * 6, 0); rest = Pale(Pigment.W, .8f); var size = new Vector3(3.1f * wide, 2.9f * (1 + s) + .12f * Mathf.Sin(time * 2.1f), 3.1f * wide);
            Put("all", lump, o, turn, size, false, 26); black = 0; float gape = e.Doing == "inhale" && e.Beat is >= 1 and < 2 ? 1 : 0;      // what it has swallowed shows through
            for (int k = 0; k < e.Lacks; k++) { var p = e.Lack(k); float full = e.Fed[(int)p]; if (full <= .02f) continue; var d = Quaternion.Euler(0, e.Yaw + (k - (e.Lacks - 1) * .5f) * (300f / e.Lacks), 0) * new Vector3(0, .34f + .3f * (k % 2), 1).normalized; rest = Look.Of(p); rest.a = .95f; Put(names[k], ball, o + Vector3.Scale(d, size) * .80f, turn, Vector3.one * ((.35f + .95f * full) * (1 + .06f * Mathf.Sin(time * 4 + k))), full >= 1, 1); }
            if (gape > 0) { rest = new Color(.02f, .015f, .03f, 1); var f = Quaternion.Euler(0, e.Yaw, 0); Put("mouth", ball, o + f * new Vector3(0, -.2f, size.z * .82f), f, new Vector3(1.5f, 1.2f + .15f * Mathf.Sin(time * 21), .5f), true, 1); }
        }
    }
}
