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
        readonly Ui ui = new("Caption", 6); readonly Image top, low; readonly Inked band, plate, titleWet, titleLine; readonly Text line, more, hint, title; readonly KeyRow keys; string now = "", shownHint = ""; float t, bars, hintIn, titleIn; public bool Letters { get; private set; }      // Letters: some are still being written
        const float Pace = 34, Wide = 530; bool tall;      // Wide: a longer line is broken, because the pots of ink stand on its left
        static readonly Color pale = new(.96f, .94f, .89f);
        /// <summary>Moments that show the button rather than explain: hint, actions to press.</summary>
        static readonly Dictionary<string, string> buttons = new() { ["move"] = "Move", ["take"] = "Jump", ["swing"] = "Blue Yellow Red", ["blue"] = "Blue", ["surf"] = "Dodge+", ["yellow"] = "Yellow", ["hold"] = "Red+", ["mix"] = "Blue Yellow Red", ["dodge"] = "Dodge", ["black"] = "Blue Yellow Red", ["white"] = "Blue Yellow Red", ["third"] = "Red Red Yellow", ["meet"] = "Dodge", ["dodge2"] = "Dodge", ["leap"] = "Jump", ["all"] = "Blue Yellow Red" };

        public Caption(ArtCatalog a)
        {
            var foot = new Vector2(.5f, 0); var head = new Vector2(.5f, 1); top = ui.Img("", head, Vector2.zero, new Vector2(4000, 0), new Color(.02f, .018f, .025f)); low = ui.Img("", foot, Vector2.zero, new Vector2(4000, 0), top.color); band = ui.Paint("Bar", foot, new Vector2(0, 104), new Vector2(700, 78), Color.clear, 60);
            plate = ui.Paint("Bar", foot, new Vector2(0, 176), new Vector2(300, 44), Color.clear, 40); line = ui.Para(foot, new Vector2(0, 104), new Vector2(820, 90), 30, TextAnchor.MiddleCenter, pale, Face.Slant); more = ui.Txt(foot, new Vector2(0, 62), 16, TextAnchor.MiddleCenter, pale); hint = ui.Txt(foot, new Vector2(0, 168), 24, TextAnchor.MiddleCenter, pale, Face.Strong); keys = new KeyRow(ui, ui.Root, foot); title = ui.Txt(new Vector2(.5f, .5f), new Vector2(0, 40), 190, TextAnchor.MiddleCenter, Look.Ink, Face.Name); titleWet = Ui.Wetten(title, 160); titleLine = ui.Paint("Line", new Vector2(.5f, .5f), new Vector2(0, -56), new Vector2(620, 20), Look.Ink, 160); foreach (var x in new[] { line, more, hint, title }) x.enabled = false; keys.Hide(); band.Shown = plate.Shown = titleLine.Shown = false;
        }

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Clear() { now = shownHint = called = ""; callA = 0; t = bars = hintIn = titleIn = 0; line.enabled = more.enabled = hint.enabled = band.Shown = plate.Shown = title.enabled = titleLine.Shown = false; keys.Hide(); Bars(); }
        void Bars() { float h = Mathf.SmoothStep(0, 1, bars) * 74; Ui.Place(top.rectTransform, new Vector2(.5f, 1), new Vector2(0, -h * .5f), new Vector2(4000, h)); Ui.Place(low.rectTransform, new Vector2(.5f, 0), new Vector2(0, h * .5f), new Vector2(4000, h)); top.enabled = low.enabled = h > .5f; }

        /// <summary>Shows the first line that waits. True when it has been read or its time is over. Scene: the player may go on by pressing, because nothing else listens.</summary>
        public bool Say(Queue<string> lines, bool scene, bool dark, Controls c, float dt, bool alone)
        {
            string key = lines.Count > 0 ? lines.Peek() : ""; if (key != now) { now = key; t = 0; } bars = Mathf.MoveTowards(bars, scene ? 1 : 0, dt * 1.3f); Bars(); line.enabled = key != ""; more.enabled = false; band.Shown = false; Letters = false; if (key == "") return false;
            var s = Loc.Get(key); float written = s.Length / (Pace * Store.Settings.text), hold = (1.5f + s.Length * .045f) / Store.Settings.text, left = written + hold - t; Write(s, Mathf.Clamp01(left * 4), scene || dark, scene ? 37 : 104, !scene, dt);
            bool pressed = !alone && scene && (c.Confirm.WasPressedThisFrame() || c.Click.WasPressedThisFrame()); if (pressed && Letters) { t = written; return false; } if (pressed || left <= 0) { now = ""; return true; } return false;
        }

        void Write(string s, float a, bool dark, float y, bool strip, float dt)
        {
            t += dt; int n = Mathf.Min(s.Length, Mathf.FloorToInt(t * Pace * Store.Settings.text)); Letters = n < s.Length; line.enabled = true; line.text = n < s.Length ? s[..n] + "<color=#00000000>" + s[n..] + "</color>" : s; var ink = dark ? pale : Look.Ink; ink.a = a; line.color = ink; line.rectTransform.sizeDelta = new Vector2(strip ? Wide : 1500, 90); tall = strip && line.preferredHeight > 50; line.rectTransform.anchoredPosition = band.Rect.anchoredPosition = new Vector2(0, tall ? y - 6 : y);
            band.Shown = strip; if (!strip) return; band.Rect.sizeDelta = new Vector2(Mathf.Min(Wide, line.preferredWidth) * 1.10f + 130, tall ? 108 : 72); band.Fill = Ui.Out(t / .4f); band.Color = dark ? new Color(0, 0, 0, .45f * a) : new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, .92f * a);
        }

        string called = ""; float callA, rise;
        /// <summary>Something Tabi calls out in the middle of a fight. It writes itself, stays as long as the rules want it and asks for nothing. An empty key lets it fade.</summary>
        public void Call(string key, Controls c, float dt)
        {
            if (key != "" && key != called) { called = key; t = 0; } callA = Mathf.MoveTowards(callA, key != "" ? 1 : 0, dt * 4); if (callA > 0) { Write(c.Fill(Loc.Get(called)), callA, false, 62, true, dt); return; } if (called != "") { called = ""; Letters = line.enabled = band.Shown = false; }
        }

        /// <summary>The button that matters now, with a few words, and how much is done. Empty hides it.</summary>
        public void Hint(string id, string count, bool dark, Controls c, float dt, string press = "")
        {
            bool on = id != "" && Store.Settings.hints; if (on && id != shownHint) { shownHint = id; hintIn = 0; } hintIn = Mathf.MoveTowards(hintIn, on ? 1 : 0, dt * 3); if (hintIn <= 0 || shownHint == "") { hint.enabled = plate.Shown = false; keys.Hide(); return; }
            hint.enabled = true; hint.text = c.Fill(Loc.Get("intro.hint." + shownHint)) + (count == "" ? "" : "    " + count); Ui.Tone(hint, dark ? pale : Look.Ink); var k = hint.color; k.a = hintIn; hint.color = k; rise = Mathf.MoveTowards(rise, tall && line.enabled ? 14 : 0, dt * 90); hint.rectTransform.anchoredPosition = plate.Rect.anchoredPosition = new Vector2(0, 176 + rise); plate.Shown = !dark; plate.Rect.sizeDelta = new Vector2(hint.preferredWidth + 120, 48); plate.Fill = Ui.Out(hintIn); plate.Color = new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, .82f * hintIn); float beat = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5); if ((press != "" ? press : buttons.GetValueOrDefault(shownHint)) is { } b && hintIn > .5f) keys.Show(b, new Vector2(0, 226 + rise), 42, c, _ => beat * .6f); else keys.Hide();
        }

        /// <summary>The name of the game over the first painting.</summary>
        public void Title(bool on, float dt) { titleIn = Mathf.MoveTowards(titleIn, on ? 1 : 0, dt * .6f); title.enabled = titleLine.Shown = titleIn > 0; if (titleIn <= 0) return; titleWet.Fill = Mathf.SmoothStep(0, 1, titleIn); titleLine.Fill = Mathf.SmoothStep(0, 1, titleIn * 1.6f - .6f); title.text = Loc.Get("title.game"); Ui.Tone(title, Look.Ink); }
    }
}
