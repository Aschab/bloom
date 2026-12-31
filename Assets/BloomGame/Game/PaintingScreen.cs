using System;
using System.IO;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>Shows a battle as a finished painting: plays the timelapse, saves it, and lets you browse other arrangements of the same battle.</summary>
    public sealed class PaintingScreen
    {
        const float Seconds = 10, Hurry = 1.2f;      // the timelapse takes this long whatever the length of the fight
        readonly ArtCatalog art; readonly PaintingKit kit; readonly Sfx sfx; readonly Ui ui = new("Painting", 5); readonly PaintingView view; RenderTexture canvas; readonly RawImage sheet; readonly Image rim; readonly Image[] rods = new Image[2]; readonly Hints keys; readonly Text label, note; readonly Text[] memory = new Text[2]; const float Read = .13f;      // share of the timelapse a caption stays
        Chronicle log; Painting painting; uint seed; bool old; string name = ""; float now, noteT, speed = 1 / Seconds; int heard; readonly float[] front = new float[65]; float unrolled, span, centre; Vector2 size;      // front: where the brush is along the timelapse. unrolled: 0 follows the brush, 1 shows the whole scroll
        public bool Open { get; private set; } public bool Again;      // Again: offers another free fight
        public PaintingView View => view; public bool Done => Open && now >= 1 && unrolled >= 1;

        public PaintingScreen(ArtCatalog a, Sfx s)
        {
            art = a; sfx = s; kit = PaintingKit.Parse(Resources.Load<TextAsset>("Data/Painting").text); view = new PaintingView(a); var c = new Vector2(.5f, .5f);
            ui.Img("", c, Vector2.zero, new Vector2(4000, 4000), Ui.Night); rim = ui.Img("Sheet", c, new Vector2(0, 22), new Vector2(1076, 612), Color.white);
            var raw = new GameObject("Canvas", typeof(RawImage)).GetComponent<RawImage>(); raw.transform.SetParent(ui.Root, false); raw.raycastTarget = false; sheet = raw; for (int k = 0; k < 2; k++) { rods[k] = ui.Img("Roller", c, Vector2.zero, new Vector2(700, 56), Color.white); rods[k].rectTransform.localRotation = Quaternion.Euler(0, 0, 90); }
            keys = new Hints(ui, Look.Paper, 34); label = ui.Txt(new Vector2(.5f, 1), new Vector2(0, -24), 25, TextAnchor.MiddleCenter, Look.Paper, Face.Name); note = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 74), 18, TextAnchor.MiddleCenter, new Color(1, .85f, .5f), Face.Strong); for (int k = 0; k < memory.Length; k++) memory[k] = ui.Txt(c, Vector2.zero, 25, TextAnchor.MiddleCenter, Look.Ink, Face.Name); foreach (var m in memory) foreach (float d in new[] { 1.2f, 2.4f }) { var o = m.gameObject.AddComponent<Outline>(); o.effectColor = Look.Paper; o.effectDistance = new Vector2(d, d); } ui.Show(false);
        }

        public void Dispose() { view.Dispose(); if (canvas) canvas.Release(); }
        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public Painting Compose(Chronicle c, uint s) => Composer.Compose(c, kit, art.PaintingList(), s);

        public void Show(Chronicle c, uint s, string title) { log = c; old = false; name = title; Open = true; ui.Show(true); Arrange(s, 0); }

        /// <summary>Replays a painting from the gallery exactly as it was saved.</summary>
        public void Show(Painting p, string title) { log = null; old = true; name = title; Open = true; ui.Show(true); Load(p); now = unrolled = 0; speed = 1 / Seconds; heard = 0; label.text = title; }

        /// <summary>Puts the current painting in the gallery.</summary>
        public void Hang() { var t = view.Capture(640); Store.Hang(painting, t, name); UnityEngine.Object.Destroy(t); }

        public void Hide() { Open = false; ui.Show(false); view.Clear(); }

        void Load(Painting p)
        {
            painting = p; view.Build(p); int w = PaintingView.Wide(1920, p.aspect); if (!canvas || canvas.width != w || canvas.height != Mathf.RoundToInt(w / p.aspect)) { if (canvas) { canvas.Release(); UnityEngine.Object.Destroy(canvas); } canvas = PaintingView.Canvas(w, p.aspect); sheet.texture = canvas; }
            float far = 0; for (int k = 0; k < front.Length; k++) { float t = k / (front.Length - 1f), sum = 0, x = 0; foreach (var o in p.ops) if (o.stage == Stage.Stroke) { float near = 1 - Mathf.Abs(o.at - t) / .05f; if (near <= 0) continue; var at = o.path is { Length: > 1 } ? (o.path[0] + o.path[^1]) * .5f : o.pos; sum += near; x += at.x * near; } far = front[k] = Mathf.Max(far, sum > 0 ? x / sum : far); }
        }

        /// <summary>The window slides along the paper with the brush, then draws back until the whole scroll is in sight.</summary>
        void Unroll(float dt)
        {
            float a = painting.aspect, near = Mathf.Min(Look16, a); unrolled = Mathf.MoveTowards(unrolled, now > .955f || speed > 1.5f / Seconds ? 1 : 0, dt * (speed > 1.5f / Seconds ? 2.2f : .8f)); float z = Mathf.SmoothStep(0, 1, unrolled), at = Mathf.Clamp01(now + .02f) * (front.Length - 1); int k = Mathf.Min((int)at, front.Length - 2);
            span = Mathf.Lerp(near, a, z); centre = Mathf.Clamp(Mathf.Lerp(front[k], front[k + 1], at - k) - .12f, span * .5f, a - span * .5f); float w = Mathf.Lerp(1060, a > Look16 + .1f ? 1196 : 1060, z); size = new Vector2(w, w / span); var c = new Vector2(.5f, .5f); var o = new Vector2(0, 22);
            sheet.uvRect = new Rect((centre - span * .5f) / a, 0, span / a, 1); Ui.Place(sheet.rectTransform, c, o, size); Ui.Place(rim.rectTransform, c, o, size + Vector2.one * 26); for (int r = 0; r < 2; r++) { rods[r].rectTransform.localScale = Vector3.one * .8f; Ui.Place(rods[r].rectTransform, c, o + new Vector2((r == 0 ? -1 : 1) * (size.x * .5f + 20), 0), new Vector2((size.y + 74) / .8f, 56)); }
        }
        const float Look16 = 1.7778f;

        void Arrange(uint s, float from) { seed = s; Load(Compose(log, s)); now = from; unrolled = from; speed = 1 / Seconds; heard = 0; label.text = name; }

        public void Update(Controls input, float dt)
        {
            bool done = now >= 1; if (input.Again.WasPressedThisFrame()) { if (done) { now = unrolled = 0; heard = 0; speed = 1 / Seconds; } else speed = Mathf.Max(speed, (1.02f - now) / Hurry); }
            if (!old && input.Next.WasPressedThisFrame()) Arrange(seed + 1, 1); if (!old && input.Previous.WasPressedThisFrame()) Arrange(seed - 1, 1);
            if (input.Save.WasPressedThisFrame()) Say(Loc.Get("painting.saved") + " " + Save());
            Advance(dt); noteT -= dt; note.enabled = noteT > 0; var all = new System.Collections.Generic.List<(string, string)> { ("Again", Loc.Get(done ? "painting.again" : "painting.skip")) }; if (!old) all.Add(("Next", Loc.Get("painting.other"))); all.Add(("Save", Loc.Get("painting.save"))); if (Again) all.Add(("Fresh", Loc.Get("painting.fresh"))); all.Add(("Back", Loc.Get("common.back"))); keys.Show(input, all.ToArray());
        }

        /// <summary>Moves the timelapse on and redraws it.</summary>
        public void Advance(float dt)
        {
            float before = now; now = Mathf.Min(1.02f, now + dt * speed); int n = 0; foreach (var o in painting.ops) if (o.stage != Stage.Picture && o.at <= now) n++;
            if (n > heard && before < 1) { if (now > .97f) sfx.Play("charge", .7f); else sfx.Play("swing_blue", .30f, .8f, .16f); heard = n; }
            view.Render(canvas, now); Unroll(dt); Remember();
        }

        /// <summary>Names a deed beside its picture while the timelapse passes it.</summary>
        void Remember()
        {
            foreach (var m in memory) m.enabled = false; if (now >= 1 || unrolled > .3f || speed > 1.5f / Seconds) return; int n = 0;
            for (int k = 0; k < painting.captions.Count; k++)
            {
                var c = painting.captions[k]; float t = (now - c.at) / Read; if (t < 0 || t > 1 || Mathf.Abs(c.pos.x - centre) > span * .5f) continue; var m = memory[n++ % memory.Length]; m.enabled = true; m.text = $"{(int)c.seconds / 60}:{(int)c.seconds % 60:00}  {Loc.Get(c.key).Replace("{count}", c.count.ToString("0"))}";
                float half = m.preferredWidth * .5f + 14; var at = new Vector2(Mathf.Clamp((c.pos.x - centre) / span * size.x, half - size.x * .5f, size.x * .5f - half), Mathf.Clamp((c.pos.y - .5f) * size.y + 22 + 16, 48 - size.y * .5f, size.y * .5f - 4)); m.rectTransform.anchoredPosition = at + Vector2.up * (6 * Mathf.SmoothStep(0, 1, t)); float a = Mathf.Clamp01(t * 8) * Mathf.Clamp01((1 - t) * 5); m.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, a);
            }
        }

        void Say(string s) { note.text = s; noteT = 5; }

        /// <summary>Writes a picture with as many pixels as 4K, and the composition itself so that it can be replayed later exactly as it was.</summary>
        string Save()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Bloom"); Directory.CreateDirectory(dir); var name = Path.Combine(dir, "Bloom_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            var t = view.Capture(PaintingView.Wide(3840, painting.aspect)); File.WriteAllBytes(name + ".png", t.EncodeToPNG()); UnityEngine.Object.Destroy(t); File.WriteAllText(name + ".json", painting.ToJson()); return name + ".png";
        }
    }
}
