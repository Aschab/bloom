using System;
using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>What Tabi says, letter by letter at the foot of the screen, the bars of a scene, and one quiet hint with its button.</summary>
    public sealed class Caption
    {
        readonly Ui ui = new("Caption", 6); readonly Image top, low, band, plate; readonly Text line, more, hint, title; readonly KeyRow keys; string now = "", shownHint = ""; float t, bars, hintIn, titleIn; public bool Letters { get; private set; }      // Letters: some are still being written
        const float Pace = 34; static readonly Color pale = new(.96f, .94f, .89f);
        /// <summary>Moments that show the button rather than explain: hint, actions to press.</summary>
        static readonly Dictionary<string, string> buttons = new() { ["move"] = "Move", ["take"] = "Jump", ["swing"] = "Blue Yellow Red", ["blue"] = "Blue", ["surf"] = "Dodge+", ["yellow"] = "Yellow", ["hold"] = "Red+", ["mix"] = "Blue Yellow Red", ["dodge"] = "Dodge", ["black"] = "Blue Yellow Red", ["three"] = "Blue Yellow Red", ["white"] = "White+ Red", ["final"] = "Blue Yellow Red" };

        public Caption(ArtCatalog a)
        {
            var foot = new Vector2(.5f, 0); var head = new Vector2(.5f, 1); top = ui.Img(null, head, Vector2.zero, new Vector2(4000, 0), new Color(.02f, .018f, .025f)); low = ui.Img(null, foot, Vector2.zero, new Vector2(4000, 0), top.color); band = ui.Img(a.uiBar, foot, new Vector2(0, 104), new Vector2(700, 78), Color.clear);
            plate = ui.Img(a.uiBar, foot, new Vector2(0, 176), new Vector2(300, 40), Color.clear); line = ui.Para(foot, new Vector2(0, 104), new Vector2(820, 90), 30, TextAnchor.MiddleCenter, pale, FontStyle.Italic); more = ui.Txt(foot, new Vector2(0, 62), 16, TextAnchor.MiddleCenter, pale, FontStyle.Normal); hint = ui.Txt(foot, new Vector2(0, 168), 23, TextAnchor.MiddleCenter, pale, FontStyle.Bold); keys = new KeyRow(ui, a, ui.Root); title = ui.Txt(new Vector2(.5f, .5f), new Vector2(-190, 40), 132, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); foreach (var x in new[] { line, more, hint, title }) x.enabled = false; keys.Hide(); band.enabled = plate.enabled = false;
        }

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Clear() { now = shownHint = called = ""; callA = 0; t = bars = hintIn = titleIn = 0; line.enabled = more.enabled = hint.enabled = band.enabled = plate.enabled = title.enabled = false; keys.Hide(); Bars(); }
        void Bars() { float h = Mathf.SmoothStep(0, 1, bars) * 74; Ui.Place(top.rectTransform, new Vector2(.5f, 1), new Vector2(0, -h * .5f), new Vector2(4000, h)); Ui.Place(low.rectTransform, new Vector2(.5f, 0), new Vector2(0, h * .5f), new Vector2(4000, h)); top.enabled = low.enabled = h > .5f; }

        /// <summary>Shows the first line that waits. True when it has been read or its time is over. Scene: the player may go on by pressing, because nothing else listens.</summary>
        public bool Say(Queue<string> lines, bool scene, bool dark, Controls c, float dt, bool alone)
        {
            string key = lines.Count > 0 ? lines.Peek() : ""; if (key != now) { now = key; t = 0; } bars = Mathf.MoveTowards(bars, scene ? 1 : 0, dt * 1.3f); Bars(); line.enabled = key != ""; more.enabled = false; band.enabled = false; Letters = false; if (key == "") return false;
            var s = Loc.Get(key); float written = s.Length / (Pace * Store.Settings.text), hold = (1.5f + s.Length * .045f) / Store.Settings.text, left = written + hold - t; Write(s, Mathf.Clamp01(left * 4), scene || dark, scene ? 37 : 104, !scene, dt);
            bool pressed = !alone && scene && (c.Confirm.WasPressedThisFrame() || c.Click.WasPressedThisFrame()); if (pressed && Letters) { t = written; return false; } if (pressed || left <= 0) { now = ""; return true; } return false;
        }

        void Write(string s, float a, bool dark, float y, bool strip, float dt)
        {
            t += dt; int n = Mathf.Min(s.Length, Mathf.FloorToInt(t * Pace * Store.Settings.text)); Letters = n < s.Length; line.enabled = true; line.text = n < s.Length ? s[..n] + "<color=#00000000>" + s[n..] + "</color>" : s; var ink = dark ? pale : Look.Ink; ink.a = a; line.color = ink; line.rectTransform.anchoredPosition = band.rectTransform.anchoredPosition = new Vector2(0, y);
            band.enabled = strip; if (!strip) return; band.rectTransform.sizeDelta = new Vector2(Mathf.Min(900, line.preferredWidth) * 1.18f + 90, line.preferredHeight > 50 ? 104 : 66); band.color = dark ? new Color(0, 0, 0, .45f * a) : new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, .92f * a);
        }

        string called = ""; float callA;
        /// <summary>Something Tabi calls out in the middle of a fight. It writes itself, stays as long as the rules want it and asks for nothing. An empty key lets it fade.</summary>
        public void Call(string key, Controls c, float dt)
        {
            if (key != "" && key != called) { called = key; t = 0; } callA = Mathf.MoveTowards(callA, key != "" ? 1 : 0, dt * 4); if (callA > 0) { Write(c.Fill(Loc.Get(called)), callA, false, 62, true, dt); return; } if (called != "") { called = ""; Letters = line.enabled = band.enabled = false; }
        }

        /// <summary>The button that matters now, with a few words, and how much is done. Empty hides it.</summary>
        public void Hint(string id, string count, bool dark, Controls c, float dt)
        {
            bool on = id != "" && Store.Settings.hints; if (on && id != shownHint) { shownHint = id; hintIn = 0; } hintIn = Mathf.MoveTowards(hintIn, on ? 1 : 0, dt * 3); if (hintIn <= 0 || shownHint == "") { hint.enabled = plate.enabled = false; keys.Hide(); return; }
            hint.enabled = true; hint.text = c.Fill(Loc.Get("intro.hint." + shownHint)) + (count == "" ? "" : "    " + count); Ui.Tone(hint, dark ? pale : Look.Ink); var k = hint.color; k.a = hintIn; hint.color = k; hint.rectTransform.anchoredPosition = new Vector2(0, 176); plate.enabled = !dark; plate.rectTransform.sizeDelta = new Vector2(hint.preferredWidth + 90, 42); plate.color = new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, .82f * hintIn); float beat = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5); if (buttons.TryGetValue(shownHint, out var b) && hintIn > .5f) keys.Show(b, new Vector2(0, -ui.Size.y * .5f + 222), c, _ => beat * .6f); else keys.Hide();
        }

        /// <summary>The name of the game over the first painting.</summary>
        public void Title(bool on, float dt) { titleIn = Mathf.MoveTowards(titleIn, on ? 1 : 0, dt * .6f); title.enabled = titleIn > 0; if (titleIn <= 0) return; title.text = Loc.Get("title.game"); Ui.Tone(title, Look.Ink); var c = title.color; c.a = Mathf.SmoothStep(0, 1, titleIn); title.color = c; title.rectTransform.localScale = Vector3.one * (1.06f - .06f * Mathf.SmoothStep(0, 1, titleIn)); }
    }
}
