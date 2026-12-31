using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>
    /// Poses the River Serpent and the Moon Wolf from rigid parts. They arrive pale, like a first wash of ink; every hit washes the nearest parts in the colour of the brush, so the player paints them.
    /// The Wolf keeps its paint where it was put; the Serpent shows the colour it rushes with and the one its scales are used to.
    /// Black ooze (GooView) covers what has not been painted yet.
    /// The General is a soldier model and is drawn by CrowdView, only his cage is drawn here.
    /// </summary>
    public sealed class BossView
    {
        sealed class Part { public readonly MaterialPropertyBlock Block = new(), Goo = new(); public Vector3 At, Drag; public float Clean, Seed; public Color Wash, Want; public float Painted = -100; }

        static readonly Color grey = new(.62f, .60f, .66f, .82f), river = new(.62f, .64f, .72f, .30f);
        readonly ArtCatalog art; readonly Dictionary<string, Part> parts = new(); readonly Dictionary<string, Mesh> meshes = new(); readonly string[] link = new string[Serpent.Links], tail = { "t0", "t1", "t2" }; Boss last; public float Roar; readonly CageView cage; readonly GooView goo; float foul, fury; Color cover, call; float covered, calling, wet; float now, dt, dissolve, flash, stride, walked, glow; Color flashTint;

        public BossView(ArtCatalog a, GooView g) { art = a; goo = g; cage = new CageView(a); for (int k = 0; k < link.Length; k++) link[k] = "b" + k; foreach (var n in new[] { "SerpentHead", "SerpentJaw", "SerpentBody", "SerpentClaw", "SerpentTail", "WolfChest", "WolfHips", "WolfHead", "WolfJaw", "WolfThigh", "WolfShin", "WolfPaw", "WolfTail" }) meshes[n] = a.Prop(n); }

        /// <summary>A brush landed here: the parts closest to it take its colour.</summary>
        public void Paint(Vector3 at, Pigment p)
        {
            var c = Look.Of(p); c.a = .92f; for (int n = 0; n < 2; n++) { Part best = null; float d = 1e9f; foreach (var q in parts.Values) { float m = (q.At - at).magnitude + (q.Painted < 0 ? 0 : 6); if (m < d && now - q.Painted > 7) { d = m; best = q; } } if (best == null) return; best.Want = c; best.Painted = now; best.Clean = Mathf.Min(1, best.Clean + .45f); }      // a fresh colour stays for a while, so the body becomes a patchwork of the fight
        }

        void Put(string key, string mesh, Vector3 at, Quaternion rot, float scale = 1)
        {
            if (!parts.TryGetValue(key, out var p)) parts[key] = p = new Part { Wash = last is Serpent ? river : new Color(grey.r, grey.g, grey.b, .25f), Want = last is Serpent ? river : new Color(grey.r, grey.g, grey.b, .25f) };
            if (dt > 0) p.Drag = Vector3.Lerp(p.Drag, Vector3.ClampMagnitude((at - p.At) / dt, 30), 1 - Mathf.Exp(-dt * 8)); bool face = key is "head" or "jaw"; var want = p.Want; if (!face && covered > 0) want = Color.Lerp(want, cover, covered); if (face && last is Serpent) want.a *= .5f;      // eyes, teeth and antlers must survive the paint
           
            if (last is Wolf dog) { int r = Region(key); float full = dog.Soak[r]; if (p.Painted < 0 && full > 0 && dog.Dye[r] != Pigment.None) want = Look.Of(dog.Dye[r]); want.a = Mathf.Lerp(.25f, .93f, full); }
            p.At = at; p.Wash = Color.Lerp(p.Wash, want, 1 - Mathf.Exp(-dt * 7)); var w = p.Wash.linear; w.a = p.Wash.a; var f = flashTint.linear; f.a = Mathf.Max(flash, key == "chest" ? glow : 0); if (key == "chest" && glow > flash) { f = new Color(1, .72f, .28f, glow); } if (face && calling > 0) { f = call.linear; f.a = calling; }
            p.Block.SetColor("_Wash", w); p.Block.SetVector("_Flash", f); p.Block.SetFloat("_Dissolve", dissolve);
            Graphics.RenderMesh(new RenderParams(art.ink) { matProps = p.Block, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }, meshes[mesh], 0, Matrix4x4.TRS(at, rot, Vector3.one * scale)); Ooze(p, key, meshes[mesh], Matrix4x4.TRS(at, rot, Vector3.one * scale), scale, w, f);
        }

        /// <summary>The parts that were painted most are the first to come out of the ooze. A face keeps its eyes, an open heart and hardened scales must be seen.</summary>
        void Ooze(Part p, string key, Mesh m, in Matrix4x4 at, float scale, Color wash, Color light)
        {
            bool worm = last is Serpent, face = key is "head" or "jaw"; float amount = foul * (1 - dissolve) * (1 - .65f * p.Clean) * (face ? .62f : .92f) * (key == "chest" ? 1 - Mathf.Clamp01(glow * 1.7f) : 1) * (worm && !face ? 1 - .55f * covered : 1); if (amount <= .01f) return; if (p.Seed == 0) p.Seed = 1 + parts.Count * 1.37f;
            int places = m == meshes["WolfChest"] ? 18 : m == meshes["WolfHips"] ? 13 : m == meshes["WolfHead"] ? 11 : m == meshes["SerpentHead"] ? 12 : m == meshes["SerpentBody"] ? 6 : m == meshes["WolfTail"] ? 5 : face ? 2 : 3; var s = goo.Of(m, places); float size = Mathf.Clamp(s.Size * .42f, .5f, 1.5f) * scale;
            float thick = Mathf.Clamp(s.Size * .065f, .08f, .22f); goo.Coat(s, at, amount, p.Seed, thick, light, p.Goo); bool stare = !face && (!worm || p.Seed % 3 < 1.2f); for (int k = 0; k < s.At.Length; k++) goo.Sprout(s, k, at, amount, p.Seed, size, thick, fury, p.Drag, stare);
        }

        /// <summary>Claws, legs, eyes, tail, back: the order of Wolf.Soak.</summary>
        static int Region(string key) => key is "head" or "jaw" ? 2 : key[0] == 't' ? 3 : key is "chest" or "hips" ? 4 : key[1] is '0' or '1' ? 0 : 1;

        public void Draw(Boss b, Vector3 hero, float time, float delta)
        {
            cage.Draw(b as General, time, delta);
            if (b != last) { last = b; foul = b?.Foul ?? 0; parts.Clear(); stride = walked = glow = covered = calling = wet = 0; } if (b == null || b is General) return;
            dt = delta; now = time; foul = Mathf.MoveTowards(foul, b.Foul, dt * (b.Dying ? 1.4f : .35f)); fury = Mathf.MoveTowards(fury, Mathf.Max(Roar, b.Attacking ? 1 : b.Stunned ? .15f : .25f), dt * 3); dissolve = b.Dead ? Mathf.Clamp01((b.Fallen - 40) / 130f) : b.Melt; flash = b.Dead ? Mathf.Clamp01(b.Fallen / 30f) * .75f : b.Flash / 7f * .15f; flashTint = b.Melt > 0 && !b.Dead ? Look.Ink : b.Dead || b.Tint != Pigment.K ? Look.Of(b.Tint) : Color.white; if (dissolve >= 1) return;
            if (b is Serpent worm) { covered = Mathf.MoveTowards(covered, worm.Scale != Pigment.None && !b.Dead ? .9f : 0, dt * 2); if (worm.Scale != Pigment.None) cover = Look.Of(worm.Scale); if (b.Calls.Count > 0) call = Look.Of(b.Calls[0]); calling = Mathf.MoveTowards(calling, b.Calls.Count > 0 ? .62f + .22f * Mathf.Sin(time * 14) : 0, dt * 6); }
            if (b is Wolf dog) { float sum = 0; foreach (float x in dog.Soak) sum += x; if (sum < wet - 1) foreach (var p in parts.Values) { p.Painted = -100; p.Want = new Color(grey.r, grey.g, grey.b, .25f); } wet = sum; }
            if (b is Serpent s) Draw(s, time); else if (b is Wolf w) Draw(w, hero, time);
        }

        // ------------------------------------------------------------ serpent
        void Draw(Serpent s, float time)
        {
            Vector3 P(int k) { var q = s.Spine[Mathf.Clamp(k, 0, Serpent.Links - 1)]; return new Vector3(q.x, q.y + .55f - 2.6f * s.Melt, q.z); }      // it sinks into the ground as it becomes the river
            for (int k = Serpent.Links - 1; k > 0; k--)
            {
                var f = P(k - 1) - P(k + 1); if (k == Serpent.Links - 1) f = P(k - 1) - P(k); var rot = Quaternion.LookRotation(f.sqrMagnitude > .001f ? f : Vector3.forward, Vector3.up) * Quaternion.Euler(0, 0, Mathf.Sin(time * 1.7f - k * .5f) * 9); float size = Serpent.Girth[k];
                if (s.Dead && s.Fallen > k * 2 && parts.TryGetValue(k == Serpent.Links - 1 ? "tail" : link[k], out var done)) { done.Want = Look.Of(s.Tint); done.Want.a = .95f; }      // the last stroke runs down its whole body
                if (k == Serpent.Links - 1) { Put("tail", "SerpentTail", P(k) - rot * Vector3.back * .3f, rot * Quaternion.Euler(Mathf.Sin(time * 3) * 10, Mathf.Sin(time * 2.3f) * 16, 0), size); continue; }
                Put(link[k], "SerpentBody", P(k), rot, size);
                if (k is 4 or 18) foreach (int x in Sides) Put(k == 4 ? x < 0 ? "c0" : "c1" : x < 0 ? "c2" : "c3", "SerpentClaw", P(k) + rot * new Vector3(x * .85f, -.35f, 0) * size, rot * Quaternion.Euler(Mathf.Sin(time * 3.4f + k + x) * 24, 0, x * 24), size);
            }
            var h = s.Spine[0]; float beat = s.Beat, open = s.Stunned ? 10 + Mathf.Sin(time * 5) * 5 : Roar > 0 ? 7 + 30 * Roar : s.Doing is "rush" or "mirror" ? beat < 1 ? 30 * beat : beat < 2 ? 34 : 8 : 7 + Mathf.Sin(time * 2) * 4, rear = s.Doing is "rush" or "mirror" && beat < 1 ? Mathf.Sin(beat * Mathf.PI) : Roar * 1.6f;
            var at = new Vector3(h.x, h.y + .75f + rear * .9f - 2.6f * s.Melt, h.z); var look = Quaternion.Euler(s.Low * 14 - rear * 16 + Mathf.Sin(time * 1.9f) * 3, h.w, Mathf.Sin(time * 1.3f) * 4);
            Put("head", "SerpentHead", at, look, 1.12f); Put("jaw", "SerpentJaw", at + look * new Vector3(0, -.30f, 1.25f) * 1.12f, look * Quaternion.Euler(open, 0, 0), 1.12f);
        }

        static readonly int[] Sides = { -1, 1 };

        // ------------------------------------------------------------ wolf
        void Draw(Wolf w, Vector3 hero, float time)
        {
            var f = Hero.Dir(w.Yaw); var r = Hero.Dir(w.Yaw + 90); string doing = w.Doing; float beat = w.Beat, wind = Mathf.Clamp01(beat), hit = Mathf.Clamp01((beat - 1) * 3); bool on = doing != "" && beat < 2;
            stride = Mathf.Lerp(stride, dt > 0 && Mathf.Abs(w.Walk - walked) > .001f ? 1 : 0, 1 - Mathf.Exp(-dt * 6)); walked = w.Walk; glow = Mathf.MoveTowards(glow, doing == "heart" && beat > 1 ? .55f + .3f * Mathf.Sin(time * 9) : 0, dt * 3);
            float shake = doing == "shake" ? Mathf.Sin(time * 40) * 13 * (beat < 1 ? wind * wind : Mathf.Clamp01(1.7f - beat) * 1.4f) : 0, twist = shake + (doing == "sweep" ? Mathf.Lerp(-38 * Ease(wind), 46, hit) * (beat < 2 ? 1 : 3 - beat) : 0), lunge = doing is "paw" or "reflection" && on ? -1 * Ease(wind) + 3.2f * hit : doing == "bite" && beat < 1 ? -1.2f * Ease(wind) : 0, fall = w.Dead ? Mathf.Clamp01(w.Fallen / 50f) : w.Dying ? .7f : 0;
            float crouch = Mathf.Max(w.Crouch, fall), y = Mathf.Lerp(4.6f, 2.75f, crouch) + Mathf.Sin(time * 1.6f) * .06f + Mathf.Abs(Mathf.Sin(w.Walk * 1.9f)) * .12f * stride; var body = Quaternion.Euler(crouch * 7 + (doing == "howl" ? -6 : 0), w.Yaw + twist, shake * 1.2f); var chest = w.Pos + f * (1.6f + lunge) + Vector3.up * y;
            var hips = w.Pos + f * (-1.4f + lunge * .4f) + Vector3.up * (y - .1f + crouch * .45f); var rear = Quaternion.Slerp(body, Quaternion.Euler(0, w.Yaw, 0), .6f);
            Put("chest", "WolfChest", chest, body); Put("hips", "WolfHips", hips, rear);

            var to = hero - chest; float turn = Mathf.Clamp(Mathf.DeltaAngle(w.Yaw + twist, Hero.YawOf(new Vector3(to.x, 0, to.z))), -38, 38), nod = Mathf.Lerp(8, w.HeadLow >= 0 ? 44 : -52, Mathf.Abs(w.HeadLow)) + fall * 20 - Roar * 50, open = Roar > 0 ? 5 + 24 * Roar : doing == "howl" ? 26 * Mathf.Clamp01(beat * 1.5f) : doing == "bite" ? beat < 1 ? 34 * wind : beat < 1.4f ? 34 * (1 - hit) : 6 : 5 + Mathf.Sin(time * 2.4f) * 4;
            var neck = chest + body * new Vector3(0, .70f, 1.45f); var look = Quaternion.Euler(nod, w.Yaw + twist + turn * (1 - Mathf.Abs(w.HeadLow) * .7f), Mathf.Sin(time * 1.1f) * 3); Put("head", "WolfHead", neck, look); Put("jaw", "WolfJaw", neck + look * new Vector3(0, .02f, 1.95f), look * Quaternion.Euler(open, 0, 0));

            for (int k = 0; k < 4; k++)
            {
                bool front = k < 2; int x = k % 2 == 0 ? 1 : -1; var foot = w.Foot(k); float u = Mathf.Repeat(w.Walk / 3.4f + (k is 0 or 3 ? 0 : .5f), 1), swing = u < .6f ? Mathf.Lerp(.9f, -.9f, u / .6f) : Mathf.Lerp(-.9f, .9f, (u - .6f) / .4f), lift = u < .6f ? 0 : Mathf.Sin((u - .6f) / .4f * Mathf.PI) * .8f; foot += f * (swing * stride) + Vector3.up * (lift * stride); float paw = lift * 20 * stride;
                if (front && on)
                {
                    int use = w.Paw; float p = wind, h = hit; if (doing == "reflection" && beat >= 1) { float n = (w.T - w.Move.W) / 51f; use = (w.Paw + (int)n) % 2; float q = n - (int)n; p = Mathf.Clamp01(q * 1.6f); h = q < .3f ? 1 : 0; if (n >= 2.6f) p = 0; }
                    if (doing is "paw" or "reflection" && k == use) { var up = foot + f * 1.6f + Vector3.up * 3.6f; var land = w.Target; land.y = 0; foot = h > 0 ? Vector3.Lerp(up, chest + Vector3.ClampMagnitude(land - chest, 6), h) : Vector3.Lerp(foot, up, Ease(p)); foot.y = Mathf.Max(0, foot.y); paw = h > 0 ? 0 : 40 * p; }
                    if (doing == "sweep" && k == 1) { float a = w.Yaw + Mathf.Lerp(-80, 85, h); foot = Vector3.Lerp(foot, w.Pos + Hero.Dir(a) * 6.2f + Vector3.up * .5f, h > 0 ? 1 : Ease(p)); }
                }
                var hip = front ? chest + body * new Vector3(x * .92f, -.60f, .80f) : hips + rear * new Vector3(x * .78f, -.25f, -.55f); Leg(k, hip, foot, f, r, front ? 1 : -1, paw);
            }
            var at = hips + rear * new Vector3(0, .55f, -1.25f); var q3 = rear * Quaternion.Euler(28 - crouch * 20, 0, 0); float size = 1; for (int k = 0; k < 3; k++) { q3 *= Quaternion.Euler(Mathf.Sin(time * 1.7f - k) * 6 - 8, Mathf.Sin(time * 2.1f - k * .8f) * 13, 0); Put(tail[k], "WolfTail", at, q3, size); at += q3 * new Vector3(0, .10f, -2) * size; size *= k == 0 ? .86f : .8f; }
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
