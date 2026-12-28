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
        readonly ArtCatalog art; readonly PaintingKit kit; readonly Sfx sfx; readonly Ui ui = new("Painting", 5); readonly PaintingView view; readonly RenderTexture canvas; readonly Text keys, label, note; readonly Text[] memory = new Text[2]; const float Read = .13f;      // share of the timelapse a caption stays
        Chronicle log; Painting painting; uint seed; bool old; string name = ""; float now, noteT, speed = 1 / Seconds; int heard;
        public bool Open { get; private set; } public bool Again;      // Again: offers another free fight
        public PaintingView View => view;

        public PaintingScreen(ArtCatalog a, Sfx s)
        {
            art = a; sfx = s; kit = PaintingKit.Parse(Resources.Load<TextAsset>("Data/Painting").text); view = new PaintingView(a); canvas = PaintingView.Canvas(1920, kit.aspect); var c = new Vector2(.5f, .5f);
            ui.Img(null, c, Vector2.zero, new Vector2(4000, 4000), new Color(.16f, .13f, .17f)); ui.Img(null, c, new Vector2(0, 22), new Vector2(1084, 620), new Color(.70f, .53f, .26f)); ui.Img(null, c, new Vector2(0, 22), new Vector2(1076, 612), Look.Ink);
            var raw = new GameObject("Canvas", typeof(RawImage)).GetComponent<RawImage>(); raw.transform.SetParent(ui.Root, false); raw.texture = canvas; raw.raycastTarget = false; Ui.Place(raw.rectTransform, c, new Vector2(0, 22), new Vector2(1060, 596));
            keys = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 44), 19, TextAnchor.MiddleCenter, Look.Paper, FontStyle.Normal); label = ui.Txt(new Vector2(.5f, 1), new Vector2(0, -22), 16, TextAnchor.MiddleCenter, Look.Paper, FontStyle.Italic); note = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 76), 18, TextAnchor.MiddleCenter, new Color(1, .85f, .5f), FontStyle.Bold); for (int k = 0; k < memory.Length; k++) memory[k] = ui.Txt(c, Vector2.zero, 21, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); ui.Show(false);
        }

        public void Dispose() { view.Dispose(); canvas.Release(); }
        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public Painting Compose(Chronicle c, uint s) => Composer.Compose(c, kit, art.PaintingList(), s);

        public void Show(Chronicle c, uint s, string title) { log = c; old = false; name = title; Open = true; ui.Show(true); Arrange(s, 0); }

        /// <summary>Replays a painting from the gallery exactly as it was saved.</summary>
        public void Show(Painting p, string title) { log = null; old = true; name = title; Open = true; ui.Show(true); painting = p; view.Build(p); now = 0; speed = 1 / Seconds; heard = 0; label.text = title; }

        /// <summary>Puts the current painting in the gallery.</summary>
        public void Hang() { var t = view.Capture(640); Store.Hang(painting, t, name); UnityEngine.Object.Destroy(t); }

        public void Hide() { Open = false; ui.Show(false); }

        void Arrange(uint s, float from) { seed = s; painting = Compose(log, s); view.Build(painting); now = from; speed = 1 / Seconds; heard = 0; label.text = $"{name}   {painting.composition}   {Loc.Get("painting.arrangement")} {seed % 1000}   {Loc.Get("painting.covered")} {painting.covered * 100:0}%"; }

        public void Update(Controls input, float dt)
        {
            bool done = now >= 1; if (input.Again.WasPressedThisFrame()) { if (done) { now = 0; heard = 0; speed = 1 / Seconds; } else speed = Mathf.Max(speed, (1.02f - now) / Hurry); }
            if (!old && input.Next.WasPressedThisFrame()) Arrange(seed + 1, 1); if (!old && input.Previous.WasPressedThisFrame()) Arrange(seed - 1, 1);
            if (input.Save.WasPressedThisFrame()) Say(Loc.Get("painting.saved") + " " + Save());
            Advance(dt); noteT -= dt; note.enabled = noteT > 0; keys.text = (input.Gamepad ? "A  " : "Space  ") + Loc.Get(done ? "painting.again" : "painting.skip") + "      " + (old ? "" : "< >  " + Loc.Get("painting.other") + "      ") + input.Label("Save") + "  " + Loc.Get("painting.save") + "      " + input.Label("Back") + "  " + Loc.Get("common.back") + (Again ? "      " + input.Label("Fresh") + "  " + Loc.Get("painting.fresh") : "");
        }

        /// <summary>Moves the timelapse on and redraws it.</summary>
        public void Advance(float dt)
        {
            float before = now; now = Mathf.Min(1.02f, now + dt * speed); int n = 0; foreach (var o in painting.ops) if (o.stage != Stage.Picture && o.at <= now) n++;
            if (n > heard && before < 1) { if (now > .97f) sfx.Play("charge", .7f); else sfx.Play("swing_blue", .30f, .8f, .16f); heard = n; }
            view.Render(canvas, now); Remember();
        }

        /// <summary>Names a deed beside its picture while the timelapse passes it.</summary>
        void Remember()
        {
            foreach (var m in memory) m.enabled = false; if (now >= 1 || speed > 1.5f / Seconds) return; int n = 0;
            for (int k = 0; k < painting.captions.Count; k++)
            {
                var c = painting.captions[k]; float t = (now - c.at) / Read; if (t < 0 || t > 1) continue; var m = memory[n++ % memory.Length]; m.enabled = true; m.text = $"{(int)c.seconds / 60}:{(int)c.seconds % 60:00}  {Loc.Get(c.key).Replace("{count}", c.count.ToString("0"))}";
                float half = m.preferredWidth * .5f + 14; var at = new Vector2(Mathf.Clamp((c.pos.x / painting.aspect - .5f) * 1060, half - 530, 530 - half), Mathf.Clamp((c.pos.y - .5f) * 596 + 22 + 16, -240, 294)); m.rectTransform.anchoredPosition = at + Vector2.up * (6 * Mathf.SmoothStep(0, 1, t)); float a = Mathf.Clamp01(t * 8) * Mathf.Clamp01((1 - t) * 5); m.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, a);
            }
        }

        void Say(string s) { note.text = s; noteT = 5; }

        /// <summary>Writes a 4K picture, and the composition itself so that it can be replayed later exactly as it was.</summary>
        string Save()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Bloom"); Directory.CreateDirectory(dir); var name = Path.Combine(dir, "Bloom_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            var t = view.Capture(3840); File.WriteAllBytes(name + ".png", t.EncodeToPNG()); UnityEngine.Object.Destroy(t); File.WriteAllText(name + ".json", painting.ToJson()); return name + ".png";
        }
    }
}
