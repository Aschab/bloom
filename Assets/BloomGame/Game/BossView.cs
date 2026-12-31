using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>
    /// Poses guardians from rigid parts: the Serpent and the Wolf from their models, the others from simple shapes until they have one (Puppets.cs). They arrive pale, like a first wash of ink. The Blight (GooView) covers them until it bursts; while they lie open every hit paints another part, so the player colours them.
    /// The General is a soldier model and is drawn by CrowdView, only his cage is drawn here.
    /// </summary>
    public sealed partial class BossView
    {
        sealed class Part { public readonly MaterialPropertyBlock Block = new(), Goo = new(); public Vector3 At, Drag; public float Seed; public Color Wash, Want; public float Painted = -100; }
        /// <summary>The names of the parts of one long body.</summary>
        sealed class Chain { public string Head, Jaw, Tail; public string[] Link, Claw; public Chain(string p) { Head = p + "head"; Jaw = p + "jaw"; Tail = p + "tail"; Link = new string[Serpent.Links]; for (int k = 0; k < Link.Length; k++) Link[k] = p + "b" + k; Claw = new[] { p + "c0", p + "c1", p + "c2", p + "c3" }; } }

        static readonly Color grey = new(.62f, .60f, .66f, .25f), river = new(.62f, .64f, .72f, .30f);
        readonly ArtCatalog art; readonly Dictionary<string, Part> parts = new(); readonly Dictionary<string, Mesh> meshes = new(); readonly Material flat; readonly string[] tail = { "t0", "t1", "t2" }; readonly Chain chain = new(""); Boss last; public float Roar; readonly CageView cage; readonly GooView goo; float foul, fury; Color rest, call; float black = 1, calling, stride, walked, glow; float now, dt, dissolve, flash; Color flashTint; int volley; Rng rng = new(17);

        public BossView(ArtCatalog a, GooView g)
        {
            art = a; goo = g; cage = new CageView(a); flat = new Material(a.ink); flat.SetFloat("_Cull", 0); foreach (var n in new[] { "SerpentHead", "SerpentJaw", "SerpentBody", "SerpentClaw", "SerpentTail", "WolfChest", "WolfHips", "WolfHead", "WolfJaw", "WolfThigh", "WolfShin", "WolfPaw", "WolfTail", "RockA", "RockB", "Pine", "Torii", "Shrine", "Lantern" }) meshes[n] = a.Prop(n); Carve();
        }

        /// <summary>A brush landed here: the parts closest to it take its colour. A fresh colour stays for a while, so the body becomes a patchwork.</summary>
        public void Paint(Vector3 at, Pigment p, int most = 2)
        {
            var c = Look.Of(p); c.a = .92f; for (int n = 0; n < most; n++) { Part best = null; float d = 1e9f; foreach (var q in parts.Values) { float m = (q.At - at).magnitude + (q.Painted < 0 ? 0 : 6); if (m < d && now - q.Painted > 1.2f) { d = m; best = q; } } if (best == null) return; best.Want = c; best.Painted = now; }
        }

        void Put(string key, string mesh, Vector3 at, Quaternion rot, float scale = 1, bool face = false) => Put(key, meshes[mesh], at, rot, Vector3.one * scale, face);

        /// <summary>One piece of a body. Rest is its colour while nobody has painted it, black how much of the Blight sits on it.</summary>
        void Put(string key, Mesh mesh, Vector3 at, Quaternion rot, Vector3 size, bool face = false, int places = 0, Material ink = null)
        {
            if (!parts.TryGetValue(key, out var p)) parts[key] = p = new Part { Wash = rest, Want = rest, Seed = 1 + parts.Count * 1.37f }; if (p.Painted < 0) p.Want = rest;
            if (dt > 0) p.Drag = Vector3.Lerp(p.Drag, Vector3.ClampMagnitude((at - p.At) / dt, 30), 1 - Mathf.Exp(-dt * 8)); var want = p.Want; if (face && p.Painted >= 0) want.a *= .5f;      // eyes, teeth and antlers must survive the paint
            p.At = at; p.Wash = Color.Lerp(p.Wash, want, 1 - Mathf.Exp(-dt * 7)); var w = p.Wash.linear; w.a = p.Wash.a; var f = flashTint.linear; f.a = Mathf.Max(flash, key == "chest" ? glow : 0); if (key == "chest" && glow > flash) f = new Color(1, .72f, .28f, glow); if (face && calling > 0) { f = call.linear; f.a = calling; }
            p.Block.SetColor("_Wash", w); p.Block.SetVector("_Flash", f); p.Block.SetFloat("_Dissolve", dissolve); var m = Matrix4x4.TRS(at, rot, size); if (lies) m = lie * m; Graphics.RenderMesh(new RenderParams(ink ? ink : art.ink) { matProps = p.Block, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }, mesh, 0, m);
            float amount = foul * black * (1 - dissolve) * (face ? .72f : 1) * (key == "chest" ? 1 - Mathf.Clamp01(glow * 1.7f) : 1); if (amount <= .01f) return; float big = (size.x + size.y + size.z) / 3; if (places == 0) places = mesh == meshes["WolfChest"] ? 18 : mesh == meshes["WolfHips"] ? 13 : mesh == meshes["WolfHead"] ? 11 : mesh == meshes["SerpentHead"] ? 12 : mesh == meshes["SerpentBody"] ? 6 : mesh == meshes["WolfTail"] ? 5 : face ? 2 : 3;
            var s = goo.Of(mesh, places); float grown = Mathf.Clamp(s.Size * big * .42f, .5f, 1.6f), thick = Mathf.Clamp(s.Size * .065f, .08f / big, .22f); goo.Coat(s, m, amount, p.Seed, thick, f, p.Goo); bool stare = !face && (last is not Serpent || p.Seed % 3 < 1.2f); for (int k = 0; k < s.At.Length; k++) goo.Sprout(s, k, m, amount, p.Seed, grown, thick * big, fury, p.Drag, stare);
        }

        bool lies; Matrix4x4 lie;      // a body that only lies on the water as its image
        /// <summary>From here on everything is drawn as a reflection around this place, its head towards somebody.</summary>
        void Mirror(Vector3 at, Vector3 her, float high) { var d = her - at; d.y = 0; d = d.normalized * .95f; lie = Matrix4x4.identity; lie.SetColumn(1, new Vector4(d.x, .012f, d.z, 0)); lie.SetColumn(3, new Vector4(-d.x * high * .5f, .07f, -d.z * high * .5f, 1)); lies = true; }

        /// <summary>Claws, legs, eyes, tail, back: the order of Wolf.Soak.</summary>
        static int Region(string key) => key is "head" or "jaw" ? 2 : key[0] == 't' ? 3 : key is "chest" or "hips" ? 4 : key[1] is '0' or '1' ? 0 : 1;

        public void Draw(Battle battle, float time, float delta)
        {
            var b = battle.Boss; var hero = battle.Hero.Pos; cage.Draw(b as General, time, delta); if (b != last) { last = b; seen = 1; foul = b?.Foul ?? 0; parts.Clear(); stride = walked = glow = calling = 0; volley = 0; } if (b == null || b is General or Deer) return;
            dt = delta; now = time; foul = Mathf.MoveTowards(foul, b.Foul, dt * (b.Bare > 0 || b.Dying ? 9 : 1.4f)); fury = Mathf.MoveTowards(fury, Mathf.Max(Roar, b.Attacking || b.Growing > 0 ? 1 : b.Stunned ? .15f : .25f), dt * 3); bool melts = b is not Mountain; dissolve = b.Dead ? Mathf.Clamp01((b.Fallen - 40) / 130f) : melts ? b.Melt : 0; flash = b.Dead ? Mathf.Clamp01(b.Fallen / 30f) * .75f : b.Flash / 7f * .22f; flashTint = dissolve > 0 && !b.Dead ? Look.Ink : b.Dead || b.Tint != Pigment.K ? Look.Of(b.Tint) : Color.white; if (dissolve >= 1) return;
            if (b.Volley != volley) { volley = b.Volley; if (b.Bare > 0) { var p = b.Body.Count > 0 ? (Vector3)b.Body[rng.Range(0, b.Body.Count)] : b.Pos; Paint(p + new Vector3(rng.Range(-2f, 2f), rng.Range(0, 3f), rng.Range(-2f, 2f)), b.Tint, 1); } } if (b.Growing > 0) foreach (var p in parts.Values) p.Painted = -100;
            if (b is Serpent && b.Calls.Count > 0) call = Look.Of(b.Calls[0]); calling = Mathf.MoveTowards(calling, b is Serpent && b.Calls.Count > 0 ? .62f + .22f * Mathf.Sin(time * 14) : 0, dt * 6); goo.Cracks = b.Cracks; black = 1; rest = grey;
            switch (b) { case Serpent s: rest = river; Long(s.Spine, s.Girth, s.Low, s.Melt, chain, s, s.Doing is "rush" or "mirror", time); break; case Wolf w: Draw(w, hero, time); break; case Jade j: Draw(j, time); break; case Moth m: Draw(m, time); break; case Weaver v: Draw(v, time); break; case Monk k: Draw(k, time); break; case Mountain x: Draw(x, time); break; case Eraser e: Draw(e, hero, time); break; case Warden q: Perform(q, battle, time); break; } goo.Cracks = 0;
        }

        // ------------------------------------------------------------ long bodies
        void Long(Vector4[] spine, float[] girth, float low, float sunk, Chain c, Boss s, bool charges, float time)
        {
            int n = spine.Length; Vector3 P(int k) { var q = spine[Mathf.Clamp(k, 0, n - 1)]; return new Vector3(q.x, q.y + .55f - 2.6f * sunk, q.z); }      // it sinks into the ground as it becomes the river
            for (int k = n - 1; k > 0; k--)
            {
                var f = P(k - 1) - P(k + 1); if (k == n - 1) f = P(k - 1) - P(k); var rot = Quaternion.LookRotation(f.sqrMagnitude > .001f ? f : Vector3.forward, Vector3.up) * Quaternion.Euler(0, 0, Mathf.Sin(time * 1.7f - k * .5f) * 9); float size = girth[k];
                if (s.Dead && s.Fallen > k * 2 && parts.TryGetValue(k == n - 1 ? c.Tail : c.Link[k], out var done)) { done.Want = Look.Of(s.Tint); done.Want.a = .95f; done.Painted = now; }      // the last stroke runs down its whole body
                if (k == n - 1) { Put(c.Tail, "SerpentTail", P(k) - rot * Vector3.back * .3f, rot * Quaternion.Euler(Mathf.Sin(time * 3) * 10, Mathf.Sin(time * 2.3f) * 16, 0), size); continue; }
                Put(c.Link[k], "SerpentBody", P(k), rot, size); int back = Mathf.Min(18, n - 7); if (k == 4 || k == back) foreach (int x in Sides) Put(c.Claw[(k == 4 ? 0 : 2) + (x < 0 ? 0 : 1)], "SerpentClaw", P(k) + rot * new Vector3(x * .85f, -.35f, 0) * size, rot * Quaternion.Euler(Mathf.Sin(time * 3.4f + k + x) * 24, 0, x * 24), size);
            }
            var h = spine[0]; float beat = s.Beat, big = 1.06f * girth[0], open = s.Stunned ? 10 + Mathf.Sin(time * 5) * 5 : Roar > 0 ? 7 + 30 * Roar : charges ? beat < 1 ? 30 * beat : beat < 2 ? 34 : 8 : 7 + Mathf.Sin(time * 2) * 4, rear = charges && beat < 1 ? Mathf.Sin(beat * Mathf.PI) : Roar * 1.6f;
            var at = new Vector3(h.x, h.y + .75f + rear * .9f - 2.6f * sunk, h.z); var look = Quaternion.Euler(low * 14 - rear * 16 + Mathf.Sin(time * 1.9f) * 3, h.w, Mathf.Sin(time * 1.3f) * 4);
            Put(c.Head, "SerpentHead", at, look, big, true); Put(c.Jaw, "SerpentJaw", at + look * new Vector3(0, -.30f, 1.25f) * big, look * Quaternion.Euler(open, 0, 0), big, true);
        }

        static readonly int[] Sides = { -1, 1 };

        // ------------------------------------------------------------ wolf
        void Draw(Wolf w, Vector3 hero, float time)
        {
            var f = Hero.Dir(w.Yaw); var r = Hero.Dir(w.Yaw + 90); string doing = w.Doing; float beat = w.Beat, wind = Mathf.Clamp01(beat), hit = Mathf.Clamp01((beat - 1) * 3); bool on = doing != "" && beat < 2;
            stride = Mathf.Lerp(stride, dt > 0 && Mathf.Abs(w.Walk - walked) > .001f ? 1 : 0, 1 - Mathf.Exp(-dt * 6)); walked = w.Walk; glow = Mathf.MoveTowards(glow, doing == "heart" && beat > 1 ? .55f + .3f * Mathf.Sin(time * 9) : doing == "moon" && w.T >= Wolf.Gulp ? .95f : 0, dt * 3);
            float shake = doing == "shake" ? Mathf.Sin(time * 40) * 13 * (beat < 1 ? wind * wind : Mathf.Clamp01(1.7f - beat) * 1.4f) : 0, twist = shake + (doing == "sweep" ? Mathf.Lerp(-38 * Ease(wind), 46, hit) * (beat < 2 ? 1 : 3 - beat) : 0), lunge = doing is "paw" or "reflection" && on ? -1 * Ease(wind) + 3.2f * hit : doing == "bite" && beat < 1 ? -1.2f * Ease(wind) : 0, fall = w.Dead ? Mathf.Clamp01(w.Fallen / 50f) : w.Dying ? .7f : 0;
            float crouch = Mathf.Max(w.Crouch, fall), y = Mathf.Lerp(4.6f, 2.75f, crouch) + Mathf.Sin(time * 1.6f) * .06f + Mathf.Abs(Mathf.Sin(w.Walk * 1.9f)) * .12f * stride + w.Leap; var body = Quaternion.Euler(crouch * 7 + (doing == "howl" ? -6 : 0), w.Yaw + twist, shake * 1.2f); var chest = w.Pos + f * (1.6f + lunge) + Vector3.up * y;
            var hips = w.Pos + f * (-1.4f + lunge * .4f) + Vector3.up * (y - .1f + crouch * .45f); var rear = Quaternion.Slerp(body, Quaternion.Euler(0, w.Yaw, 0), .6f);
            void Coat(string key) { int p = Region(key); bool clean = w.Clean[p]; rest = clean || w.Soak[p] > 0 && !w.Out[p] ? Look.Of(w.Dye[p]) : grey; rest.a = clean ? .93f : w.Out[p] ? .3f : Mathf.Lerp(.25f, .9f, w.Soak[p]); black = clean ? 0 : w.Out[p] ? .12f : 1 - .55f * w.Soak[p]; }
            void Fur(string key, string mesh, Vector3 at, Quaternion rot, float scale = 1, bool face = false) { Coat(key); Put(key, mesh, at, rot, scale, face); }
            Fur("chest", "WolfChest", chest, body); Fur("hips", "WolfHips", hips, rear);

            var to = hero - chest; float turn = Mathf.Clamp(Mathf.DeltaAngle(w.Yaw + twist, Hero.YawOf(new Vector3(to.x, 0, to.z))), -38, 38), nod = Mathf.Lerp(8, w.HeadLow >= 0 ? 44 : -52, Mathf.Abs(w.HeadLow)) + fall * 20 - Roar * 50, open = Roar > 0 ? 5 + 24 * Roar : doing == "moon" && w.T is > 60 and < Wolf.Gulp ? 44 : doing == "howl" ? 26 * Mathf.Clamp01(beat * 1.5f) : doing == "bite" ? beat < 1 ? 34 * wind : beat < 1.4f ? 34 * (1 - hit) : 6 : 5 + Mathf.Sin(time * 2.4f) * 4;
            var neck = chest + body * new Vector3(0, .70f, 1.45f); var look = Quaternion.Euler(nod, w.Yaw + twist + turn * (1 - Mathf.Abs(w.HeadLow) * .7f), Mathf.Sin(time * 1.1f) * 3); Fur("head", "WolfHead", neck, look, 1, true); Fur("jaw", "WolfJaw", neck + look * new Vector3(0, .02f, 1.95f), look * Quaternion.Euler(open, 0, 0), 1, true);

            for (int k = 0; k < 4; k++)
            {
                bool front = k < 2; int x = k % 2 == 0 ? 1 : -1; var foot = w.Foot(k); float u = Mathf.Repeat(w.Walk / 3.4f + (k is 0 or 3 ? 0 : .5f), 1), swing = u < .6f ? Mathf.Lerp(.9f, -.9f, u / .6f) : Mathf.Lerp(-.9f, .9f, (u - .6f) / .4f), lift = u < .6f ? 0 : Mathf.Sin((u - .6f) / .4f * Mathf.PI) * .8f; foot += f * (swing * stride) + Vector3.up * (lift * stride); float paw = lift * 20 * stride; if (w.Leap > .05f) { foot += Vector3.up * (w.Leap * 1.12f) + f * (front ? .8f : -1.5f) * Mathf.Min(1, w.Leap); paw = front ? -30 : 50; }
                if (front && on)
                {
                    int use = w.Paw; float p = wind, h = hit; if (doing == "reflection" && beat >= 1) { float n = (w.T - w.Move.W) / 51f; use = (w.Paw + (int)n) % 2; float q = n - (int)n; p = Mathf.Clamp01(q * 1.6f); h = q < .3f ? 1 : 0; if (n >= 2.6f) p = 0; }
                    if (doing is "paw" or "reflection" && k == use) { var up = foot + f * 1.6f + Vector3.up * 3.6f; var land = w.Target; land.y = 0; foot = h > 0 ? Vector3.Lerp(up, chest + Vector3.ClampMagnitude(land - chest, 6), h) : Vector3.Lerp(foot, up, Ease(p)); foot.y = Mathf.Max(0, foot.y); paw = h > 0 ? 0 : 40 * p; }
                    if (doing == "sweep" && k == 1) { float a = w.Yaw + Mathf.Lerp(-80, 85, h); foot = Vector3.Lerp(foot, w.Pos + Hero.Dir(a) * 6.2f + Vector3.up * .5f, h > 0 ? 1 : Ease(p)); }
                }
                Coat(thighs[k]); var hip = front ? chest + body * new Vector3(x * .92f, -.60f, .80f) : hips + rear * new Vector3(x * .78f, -.25f, -.55f); Leg(k, hip, foot, f, r, front ? 1 : -1, paw);
            }
            var at = hips + rear * new Vector3(0, .55f, -1.25f); var q3 = rear * Quaternion.Euler(28 - crouch * 20, 0, 0); float size = 1; for (int k = 0; k < 3; k++) { q3 *= Quaternion.Euler(Mathf.Sin(time * 1.7f - k) * 6 - 8, Mathf.Sin(time * 2.1f - k * .8f) * 13, 0); Fur(tail[k], "WolfTail", at, q3, size); at += q3 * new Vector3(0, .10f, -2) * size; size *= k == 0 ? .86f : .8f; }
        }

        static readonly string[] thighs = { "h0", "h1", "h2", "h3" }, shins = { "s0", "s1", "s2", "s3" }, paws = { "p0", "p1", "p2", "p3" };

        /// <summary>Two bones from hip to foot. Bend 1 puts the joint behind the leg, -1 in front.</summary>
        void Leg(int k, Vector3 hip, Vector3 foot, Vector3 f, Vector3 r, float bend, float pitch)
        {
            const float A = 2.15f, B = 2.2f; var d = foot + Vector3.up * .55f - hip; float len = Mathf.Clamp(d.magnitude, .8f, A + B - .02f); var n = d.normalized; float a = Mathf.Acos(Mathf.Clamp((A * A + len * len - B * B) / (2 * A * len), -1, 1)) * Mathf.Rad2Deg;
            var thigh = Quaternion.AngleAxis(a * bend, r) * n; var knee = hip + thigh * A; var shin = (hip + n * len - knee).normalized; Put(thighs[k], "WolfThigh", hip, Along(thigh, f)); Put(shins[k], "WolfShin", knee, Along(shin, f)); Put(paws[k], "WolfPaw", knee + shin * B, Quaternion.LookRotation(f) * Quaternion.Euler(pitch, 0, 0));
        }

        static Quaternion Along(Vector3 down, Vector3 f) => Quaternion.LookRotation(Vector3.ProjectOnPlane(f, down), -down);
        static float Ease(float t) => 1 - (1 - t) * (1 - t);
    }
}
