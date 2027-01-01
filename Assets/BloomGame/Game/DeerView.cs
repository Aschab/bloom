using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>What a deer does with its body right now. Head: 0 up, 1 at the ground. Kneel, Rear and Scrape from 0 to 1.</summary>
    public struct DeerPose { public float Speed, Head, Kneel, Rear, Scrape, Turn, Shake; }

    /// <summary>One deer: a small skeleton posed by code and a picture of its skin, painted by hand, on which strokes stay where they landed.</summary>
    public sealed class DeerBody
    {
        GooView goo; GooView.Skin ooze; Material wet; Matrix4x4[] bind; Transform[] joints;      // only the shell has them
        const int W = 256, H = 160; static readonly string[] legs = { "FL", "FR", "HL", "HR" }; static readonly float[] beat = { 0, .45f, 2.7f, 3.15f };
        readonly GameObject go; readonly Transform root; readonly Dictionary<string, Transform> bone = new(); readonly Dictionary<Transform, Quaternion> rest = new(); readonly Material mat; readonly SkinnedMeshRenderer skin; readonly Texture2D picture; readonly Color32[] px = new Color32[W * H]; readonly float[] crack = new float[W * H]; float phase; DeerPose now; bool fresh;

        public DeerBody(ArtCatalog a, string name, GooView g = null)
        {
            go = Object.Instantiate(a.deer); go.name = name; root = go.transform; root.SetPositionAndRotation(Vector3.zero, Quaternion.identity); root.localScale = Vector3.one; if (go.GetComponent<Animator>() is { } an) an.enabled = false; foreach (var t in go.GetComponentsInChildren<Transform>()) { bone[t.name] = t; rest[t] = t.rotation; }
            skin = go.GetComponentInChildren<SkinnedMeshRenderer>(); var m = Object.Instantiate(skin.sharedMesh); var c = m.colors; for (int k = 0; k < c.Length; k++) c[k] = new Color(1, 1, 1, c[k].a); m.colors = c; skin.sharedMesh = m; skin.updateWhenOffscreen = true; mat = new Material(a.inkGirl); picture = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; mat.SetTexture("_Paint", picture); skin.sharedMaterial = mat; if (g != null) { goo = g; ooze = g.Of(m, 13); bind = m.bindposes; joints = skin.bones; m.SetUVs(2, m.vertices); wet = g.Body(); wet.SetFloat("_Rested", 1); wet.SetFloat("_Grain", 2.6f / ooze.Size); wet.SetFloat("_Thick", .11f); skin.sharedMaterials = new[] { mat, wet }; }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) crack[y * W + x] = Crack(x * .055f, y * .062f); Ink(0); Show(false);
        }

        public Vector3 Nose => bone["Head"].TransformPoint(Vector3.zero) + root.forward * (.25f * root.localScale.x); public Vector3 Heart => bone["Chest"].position; public Vector3 Skull => bone["Head"].position; public Quaternion Gaze => bone["Head"].rotation * Quaternion.Inverse(rest[bone["Head"]]); public bool On => go.activeSelf;
        public void Show(bool on) { if (go.activeSelf != on) go.SetActive(on); }
        /// <summary>The ooze on it, from 0 to 1.</summary>
        public void Smear(float amount, float fury, Vector3 drag) { wet.SetFloat("_Amount", amount * .8f); if (amount <= .01f || !On) return; for (int k = 0; k < ooze.At.Length; k++) { int b = ooze.Bone[k]; goo.Sprout(ooze, k, joints[b].localToWorldMatrix * bind[b], amount, 5.3f, root.localScale.x * .46f, .11f, fury, drag, true); } }
        public float Dissolve { set => mat.SetFloat("_Dissolve", value); }
        public void Flash(Color c, float a) { c.a = a; mat.SetColor("_Flash", c); }

        /// <summary>Distance to the edge between two shards.</summary>
        static float Crack(float x, float y)
        {
            float a = 9, b = 9; int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y); for (int j = -1; j < 2; j++) for (int i = -1; i < 2; i++) { float u = cx + i + Mathf.PerlinNoise((cx + i) * 3.71f + 9, (cy + j) * 2.93f + 4), v = cy + j + Mathf.PerlinNoise((cx + i) * 1.87f + 31, (cy + j) * 4.19f + 17), d = Mathf.Sqrt((u - x) * (u - x) + (v - y) * (v - y)); if (d < a) { b = a; a = d; } else if (d < b) b = d; } return b - a;
        }

        /// <summary>The black shell, with pale cracks as wide as asked for.</summary>
        public void Ink(float open)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float n = Mathf.PerlinNoise(x * .05f, y * .21f), line = Mathf.Clamp01(1 - crack[y * W + x] / (.035f + .10f * open)) * Mathf.Clamp01(Mathf.PerlinNoise(x * .021f + 7, y * .03f + 3) * 2.6f - 1.25f + open * 1.3f); px[y * W + x] = Color.Lerp(Color.Lerp(new Color(.085f, .075f, .105f), new Color(.21f, .19f, .24f), n * n), new Color(.90f, .87f, .80f), line); } Send();
        }

        /// <summary>A stroke of paint on its side, at a place in the resting body.</summary>
        public void Blot(Vector2 at, float size, Color c, float seed)
        {
            int cx = (int)(at.x * W), cy = (int)(at.y * H), rx = (int)(size * W), ry = (int)(size * W * .62f); for (int y = Mathf.Max(0, cy - ry); y < Mathf.Min(H, cy + ry); y++) for (int x = Mathf.Max(0, cx - rx); x < Mathf.Min(W, cx + rx); x++)
            {
                float u = (x - cx) / (float)rx, v = (y - cy) / (float)ry, slant = v + u * .35f, streak = Mathf.PerlinNoise(x * .035f + seed, slant * 7 + seed * 3), a = Mathf.Clamp01((1.05f - Mathf.Sqrt(u * u + slant * slant) - streak * .45f) * 6) * Mathf.Clamp01(streak * 3.2f - .35f); if (a <= 0) continue; px[y * W + x] = Color.Lerp(px[y * W + x], Color.Lerp(c * .72f, c, streak * 1.3f), a);
            }
            Send();
        }

        /// <summary>The coat of the great stag: every colour runs along it from the tail to the throat, and the chosen one leads.</summary>
        public void Regal(Color main, List<(Vector2 at, Color c)> older)
        {
            var cream = new Color(.97f, .92f, .82f); var run = new Color[7]; for (int k = 0; k < 6; k++) run[k] = Look.Of(new[] { Pigment.P, Pigment.B, Pigment.G, Pigment.Y, Pigment.O, Pigment.R }[k]); run[6] = main;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H, n = Mathf.PerlinNoise(x * .040f, y * .07f), fine = Mathf.PerlinNoise(x * .15f + 5, y * .05f), at = Mathf.Clamp((u - .06f) * 8.6f + (n - .5f) * 2.2f + (v - .5f) * 2.6f, 0, 5.99f); int i = (int)at; float f = Mathf.SmoothStep(0, 1, at - i);
                var c = Color.Lerp(Color.Lerp(run[i], run[i + 1], f), main, .22f + .5f * Mathf.Clamp01((u - .62f) * 5)); float flank = Mathf.Clamp01((v - .43f + (n - .5f) * .14f) * 9) * Mathf.Clamp01((fine - .10f) * 5), sock = Mathf.Clamp01((.24f - v + (n - .5f) * .12f) * 9); c = Color.Lerp(cream, Color.Lerp(c, main, sock), Mathf.Max(flank, sock) * .90f);
                float sx = x * .085f + (y / 9 % 2) * .5f, sy = y * .11f, dx = Mathf.Repeat(sx, 1) - .5f, dy = Mathf.Repeat(sy, 1) - .5f; if (v is > .50f and < .60f && u is > .10f and < .64f && dx * dx + dy * dy < .05f) c = Color.Lerp(c, new Color(1, .97f, .86f), .92f); px[y * W + x] = c;
            }
            float s = 2; foreach (var (at, c) in older) Blot(at, .035f, c, s += 5.3f); Send();
        }

        void Send() => fresh = true;

        /// <summary>Where on the resting skin a point of the world is.</summary>
        public Vector2 On2(Vector3 world) { var p = root.InverseTransformPoint(world); return new Vector2(Mathf.Clamp((p.z + .75f) / 1.75f, .12f, .80f), Mathf.Clamp(p.y / 1.8f, .42f, .60f)); }

        public void Update(Vector3 at, float yaw, float size, in DeerPose want, float time, float dt)
        {
            if (fresh) { fresh = false; picture.SetPixels32(px); picture.Apply(true); } float k = 1 - Mathf.Exp(-dt * 6); now.Speed = Mathf.Lerp(now.Speed, want.Speed, k * 1.6f); now.Head = Mathf.Lerp(now.Head, want.Head, k * .6f); now.Kneel = Mathf.Lerp(now.Kneel, want.Kneel, k * .55f); now.Rear = Mathf.Lerp(now.Rear, want.Rear, k); now.Scrape = Mathf.Lerp(now.Scrape, want.Scrape, k); now.Turn = Mathf.Lerp(now.Turn, want.Turn, k * .6f); now.Shake = want.Shake;
            float go01 = Mathf.Clamp01(now.Speed / 2), run = Mathf.InverseLerp(5, 13, now.Speed), step = Mathf.Lerp(1.5f, 3.1f, run) * size; phase += now.Speed * dt / Mathf.Max(.1f, step) * Mathf.PI * 2; float swing = Mathf.Lerp(20, 46, run) * go01, bob = Mathf.Sin(phase * (run > .5f ? 1 : 2)) * go01, pitch = -now.Rear * 24 + bob * Mathf.Lerp(1, 9, run) + now.Kneel * 7;
            float y = (Mathf.Lerp(.012f, .10f, run) * bob - now.Kneel * .44f + now.Rear * .16f + .006f * Mathf.Sin(time * 1.9f)) * size; root.SetPositionAndRotation(at + Vector3.up * y, Quaternion.Euler(0, yaw + Mathf.Sin(time * 47) * now.Shake * 3, Mathf.Sin(time * 39) * now.Shake * 2)); root.localScale = Vector3.one * size;
            var body = X(pitch); Set("Hips", body); Set("Chest", body * X(now.Kneel * 6)); float sway = Mathf.Sin(time * .9f) * 5; var neck = body * Quaternion.Euler(now.Head * 104 + 20 * now.Rear + Mathf.Sin(time * 1.9f) * 1.5f - bob * 6 * run + 22 * now.Kneel, now.Turn * .5f + sway * (1 - now.Head), 0); Set("Neck", neck); Set("Head", body * Quaternion.Euler(now.Head * 74 + 10 * now.Kneel + Mathf.Sin(time * 5) * 7 * now.Scrape, now.Turn + sway + Mathf.Sin(time * 3.4f) * 16 * now.Scrape, 0));
            float flick = Mathf.Pow(Mathf.Max(0, Mathf.Sin(time * 1.3f)), 20) * 26; Set("EarL", body * Quaternion.Euler(now.Head * 74, now.Turn - flick, 0)); Set("EarR", body * Quaternion.Euler(now.Head * 74, now.Turn + flick * .6f, 0)); Set("Tail", body * X(Mathf.Sin(time * 4) * 8 - 30 * run));
            for (int n = 0; n < 4; n++)
            {
                bool front = n < 2; float a = phase + (run > .5f ? beat[n] : n is 0 or 3 ? 0 : Mathf.PI), s = Mathf.Sin(a), bend = Mathf.Max(0, Mathf.Cos(a)) * Mathf.Lerp(30, 70, run) * go01; float upper = s * swing, lower = bend, foot = bend * .7f; if (front) { upper += -58 * now.Kneel - 46 * now.Rear; lower += 128 * now.Kneel + 80 * now.Rear; foot += 40 * now.Kneel; if (n == 1) { float q = Mathf.Sin(time * 5.2f); upper += now.Scrape * (-26 + 18 * q); lower += now.Scrape * (24 - 16 * q); } }
                else { upper += -34 * now.Kneel; lower = -bend * .55f + 62 * now.Kneel; foot = bend * .9f - 30 * now.Kneel; lower *= 1; } var l = legs[n]; Set(l + "Up", X(upper)); Set(l + "Low", X(upper + lower)); Set(l + "Foot", X(upper + lower + foot * (front ? 1 : -1)));
            }
            void Set(string b, Quaternion q) { if (bone.TryGetValue(b, out var t)) t.rotation = root.rotation * q * rest[t]; }
        }
        static Quaternion X(float a) => Quaternion.Euler(a, 0, 0);
    }

    /// <summary>The deer of the prologue: the small one that rubs itself out, the shell of shadow it hides in, and the living one that steps out of it.</summary>
    public sealed class DeerView
    {
        readonly DeerBody young, shell; readonly Antlers crown; readonly List<(Vector2 at, Color c)> strokes = new(); Rng rng = new(12); float seed, foul = 1; bool painted; public Color Chosen = Color.white; Deer last;
        public DeerView(ArtCatalog a, GooView g) { young = new DeerBody(a, "Deer"); shell = new DeerBody(a, "Shell", g); crown = new Antlers(a); }

        public const float Small = .82f, Large = 1.85f, Great = 2.5f;      // as it was, as its shadow, and as it remembers itself
        public Vector3 Nose => young.Nose;
        public void Reset() { strokes.Clear(); foul = 1; young.Show(false); shell.Show(false); painted = false; last = null; young.Dissolve = shell.Dissolve = 0; young.Ink(.25f); shell.Ink(0); }

        /// <summary>A stroke landed on the shell and stays there.</summary>
        public void Paint(Vector3 at, Color c) { if (!shell.On) return; var spot = shell.On2(at) + new Vector2(rng.Range(-.16f, .16f), rng.Range(-.05f, .05f)); spot.x = Mathf.Clamp(spot.x, .14f, .78f); shell.Blot(spot, rng.Range(.07f, .12f), c, seed += 3.7f); if (strokes.Count < 9) strokes.Add((new Vector2(spot.x, Mathf.Clamp(spot.y, .47f, .57f)), c)); }

        /// <summary>The small deer, black as long as it has not been painted.</summary>
        public void Young(Vector3 at, float yaw, in DeerPose p, float time, float dt, bool show) { young.Show(show); if (show) young.Update(at, yaw, Small, p, time, dt); }

        /// <summary>The great stag. Grown: 0 as large as the shell it steps out of, 1 with its whole crown.</summary>
        public void Stag(Vector3 at, float yaw, in DeerPose p, float grown, float time, float dt) { young.Show(true); float size = Mathf.Lerp(Large * .93f, Great, Mathf.SmoothStep(0, 1, grown * 1.4f)); young.Update(at, yaw, size, p, time, dt); crown.Draw(young.Skull, young.Gaze, size, Mathf.InverseLerp(.15f, 1, grown), time); }

        /// <summary>The shell grows out of the small deer. To: 0 to 1.</summary>
        public void Shell(Vector3 at, float yaw, float to, in DeerPose p, float time, float dt) { shell.Show(to > .01f); if (to > .01f) shell.Update(at, yaw, Mathf.Lerp(Small, Large, Mathf.SmoothStep(0, 1, to)), p, time, dt); shell.Smear(foul * to, p.Rear, Hero.Dir(yaw) * p.Speed); }

        public void Fight(Deer d, float time, float dt)
        {
            if (d == null) return; if (d != last) { last = d; shell.Ink(.1f); foul = 1; } foul = Mathf.MoveTowards(foul, d.Foul, dt * (d.Covered ? 1.4f : .35f));
            if (!d.Dead)
            {
                var p = new DeerPose { Speed = d.Speed, Kneel = d.Covered ? 1 : 0, Head = d.Covered ? .35f : d.Doing == "rush" && d.Beat < 1 ? .55f : 0, Rear = d.Doing == "wave" ? Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(d.Beat) * Mathf.PI) * 1.5f) : 0, Shake = d.Covered ? .4f : d.Doing == "rush" && d.Beat < 1 ? d.Beat * .6f : d.Stunned ? .8f : 0 }; shell.Flash(d.Tint == Pigment.None ? Color.white : Look.Of(d.Tint), d.Flash / 7f * .35f); shell.Dissolve = 0; Shell(d.Pos, d.Yaw, 1, p, time, dt); young.Show(false); return;
            }
            if (!painted) { painted = true; young.Regal(Chosen, strokes); young.Dissolve = 0; }      // the shell peels away like wet paper, and what it really is rises out of it
            float u = Mathf.Clamp01((d.Fallen - 24) / 110f); shell.Dissolve = u; shell.Smear(0, 0, default); shell.Flash(Chosen, Mathf.Clamp01(1 - u * 1.4f) * .8f); shell.Show(u < .98f); if (shell.On) shell.Update(d.Pos, d.Yaw, Mathf.Lerp(Large, Large * .86f, u), new DeerPose { Kneel = 1, Head = .2f }, time, dt); if (d.Fallen > 20) Stag(d.Pos, d.Yaw, new DeerPose { Kneel = 1 - Mathf.Clamp01((d.Fallen - 50) / 60f), Head = d.Fallen < 90 ? .2f : -.12f }, Mathf.Clamp01((d.Fallen - 40) / 150f), time, dt);
        }
    }
}
