using System;
using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>Level: how far a value is turned up, from 0 to 1, drawn as a line of paint.</summary>
    public sealed class Row { public Func<string> Label, Value; public Func<float> Level; public Action Go; public Action<int> Adjust; }
    public sealed class Page { public string Title = "", Text = ""; public List<Row> Rows = new(); public Action Back; public bool Bare, Big; public int At; }

    /// <summary>Menu pages and the gallery. Works with a controller, a keyboard or a mouse.</summary>
    public sealed class Screens
    {
        const int Max = 14, Across = 3, Shelf = 6;
        readonly Ui ui = new("Screens", 3); readonly Sfx sfx; readonly Image dim, wash, petal; readonly Hanging scroll; readonly Inked bar, line; readonly Text title, text; readonly Inked titleWet; readonly Hints foot, night; readonly RectTransform rows, hallGroup; readonly Text[] label = new Text[Max], value = new Text[Max]; readonly Inked[] track = new Inked[Max], level = new Inked[Max]; readonly Stack<Page> pages = new(); static readonly Vector2 mid = new(.5f, .5f), left = new(0, .5f);
        sealed class Card { public Image Back, Gold; public RawImage Picture; public Text Name; public float Lift; }
        readonly Card[] cards = new Card[Shelf]; readonly Text hallTitle; List<Work> works; readonly List<Texture2D> previews = new(); Action<Work> watch; Action leave; int at, first; float shown, moved, bend;

        public bool Open => pages.Count > 0 || works != null;

        public Screens(ArtCatalog a, Sfx s)
        {
            sfx = s; dim = ui.Img("", mid, Vector2.zero, new Vector2(4000, 4000), Color.clear); wash = ui.Img(Fade(), left, new Vector2(330, 0), new Vector2(660, 1700), Look.Paper); scroll = new Hanging(ui); ui.Into(null); rows = ui.Group("Rows"); ui.Into(rows);
            bar = ui.Paint("Stroke", mid, Vector2.zero, new Vector2(420, 50), Look.Of(Pigment.R), 60); petal = ui.Img("Blossom", mid, Vector2.zero, Vector2.one * 30, Color.white); title = ui.Txt(mid, Vector2.zero, 40, TextAnchor.MiddleCenter, Ui.Night, Face.Name); titleWet = Ui.Wetten(title, 140); line = ui.Paint("Line", mid, Vector2.zero, new Vector2(300, 10), Ui.Night, 60); text = ui.Para(mid, Vector2.zero, new Vector2(700, 420), 21, TextAnchor.UpperLeft, Look.Ink);
            for (int k = 0; k < Max; k++) { label[k] = ui.Txt(mid, Vector2.zero, 29, TextAnchor.MiddleLeft, Look.Ink, Face.Name); value[k] = ui.Txt(mid, Vector2.zero, 22, TextAnchor.MiddleRight, Look.Ink, Face.Strong, false); track[k] = ui.Paint("Line", mid, Vector2.zero, new Vector2(150, 8), Ui.Fade(Look.Ink, .3f), 10); level[k] = ui.Paint("Bar", mid, Vector2.zero, new Vector2(150, 14), Look.Of(Pigment.R), 12); }
            foot = new Hints(ui, Look.Ink); ui.Into(null); hallGroup = ui.Group("Gallery"); ui.Into(hallGroup); hallTitle = ui.Txt(mid, new Vector2(0, 344), 50, TextAnchor.MiddleCenter, Look.Paper, Face.Name);
            for (int k = 0; k < Shelf; k++) cards[k] = new Card { Back = ui.Img("Sheet", mid, Vector2.zero, Vector2.one, Color.white), Picture = ui.Raw(mid, Vector2.zero, Vector2.one), Gold = ui.Img("Gold", mid, Vector2.zero, Vector2.one, Color.white), Name = ui.Txt(mid, Vector2.zero, 19, TextAnchor.MiddleCenter, Look.Paper, Face.Text, false) }; night = new Hints(ui, Look.Paper); ui.Into(null); Layout();
        }

        static Texture2D Fade() { var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int k = 0; k < 64; k++) { float u = k / 63f; t.SetPixel(k, 0, new Color(1, 1, 1, .94f * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - .45f) / .55f))))); } t.Apply(); return t; }

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Push(Page p) { pages.Push(p); shown = moved = 0; Layout(); }
        public void Pop() { if (pages.Count > 0) pages.Pop(); shown = 1; moved = 1; Layout(); }
        public void Clear() { pages.Clear(); Close(); Layout(); }

        public void Browse(List<Work> list, Action<Work> open, Action back) { Close(); works = list; watch = open; leave = back; at = first = 0; shown = 0; Fetch(); Layout(); }
        void Close() { works = null; foreach (var t in previews) UnityEngine.Object.Destroy(t); previews.Clear(); }
        void Fetch() { foreach (var t in previews) UnityEngine.Object.Destroy(t); previews.Clear(); for (int k = first; k < Mathf.Min(works.Count, first + Shelf); k++) previews.Add(Store.Preview(works[k])); }

        // ------------------------------------------------------------ input
        public void Update(Controls c, float dt)
        {
            shown += dt; moved += dt; bend = dt; var nav = c.Nav(dt); bool go = c.Confirm.WasPressedThisFrame(), back = c.Cancel.WasPressedThisFrame(), click = c.Click.WasPressedThisFrame();
            if (works != null)
            {
                if (back) { sfx.Play("ui_back"); var f = leave; Close(); Layout(); f(); return; }
                int page = previews.Count; if (page > 0) { int to = first + at + nav.x - nav.y * Across; if (nav != Vector2Int.zero && to >= 0 && to < works.Count) { sfx.Play("ui_move"); int f = to / Shelf * Shelf; at = to - f; if (f != first) { first = f; Fetch(); } } Hover(c, previews.Count, ref go, click); if (go) { sfx.Play("ui_go"); watch(works[first + at]); return; } }
                Layout(c); return;
            }
            if (pages.Count == 0) return; var p = pages.Peek(); int n = p.Rows.Count, stood = p.At; bool hit = go;
            if (nav.y != 0 && n > 0) { p.At = (p.At - nav.y + n) % n; sfx.Play("ui_move"); } if (nav.x != 0 && n > 0 && p.Rows[p.At].Adjust is { } turn) { turn(nav.x); sfx.Play("ui_move"); }
            if (c.PointerMoved || click) for (int k = 0; k < n; k++) if (ui.Over(label[k].rectTransform, c.Pointer)) { if (p.At != k) { p.At = k; sfx.Play("ui_move"); } if (click) hit = true; }
            if (p.At != stood) moved = 0; if (back && p.Back != null) { sfx.Play("ui_back"); p.Back(); return; }
            if (hit && n > 0) { var r = p.Rows[p.At]; if (r.Go != null) { sfx.Play("ui_go"); r.Go(); return; } if (r.Adjust != null) { r.Adjust(1); sfx.Play("ui_move"); } }
            Layout(c);
        }

        void Hover(Controls c, int n, ref bool go, bool click) { if (!c.PointerMoved && !click) return; for (int k = 0; k < n; k++) if (ui.Over(cards[k].Back.rectTransform, c.Pointer)) { if (at != k) sfx.Play("ui_move"); at = k; if (click) go = true; } }

        // ------------------------------------------------------------ drawing
        void Layout(Controls c = null)
        {
            ui.Show(Open); if (!Open) return; bool hall = works != null; var p = !hall ? pages.Peek() : null; dim.color = hall ? Ui.Night : p.Bare ? Color.clear : Ui.Fade(Ui.Dim, .5f * Mathf.Clamp01(shown * 5)); hallGroup.gameObject.SetActive(hall); rows.gameObject.SetActive(!hall); wash.enabled = p is { Bare: true }; if (hall || p.Bare) scroll.Hide(); if (hall) { Hall(c); return; }

            int n = p.Rows.Count; text.enabled = p.Text != ""; text.text = p.Text; text.alignment = p.Big ? TextAnchor.UpperLeft : TextAnchor.UpperCenter; float wide = p.Big ? 900 : 600; text.rectTransform.sizeDelta = new Vector2(wide - 90, 460); float body = p.Text != "" ? text.preferredHeight + 26 : 0, step = Mathf.Min(p.Bare ? 54 : 48, (470 - body) / Mathf.Max(1, n)), high = n * step + body + 142, top = p.Bare ? -30 : high * .5f - 34; var anchor = p.Bare ? left : mid; float x = p.Bare ? 316 : 0, open = Ui.Out(shown / .34f), words = p.Bare ? 1 : Mathf.Clamp01((open - .55f) / .45f);
            if (!p.Bare) scroll.Show(mid, new Vector2(0, 18), new Vector2(wide, high), open, 0, 54); title.text = p.Title; if (p.Bare) title.fontSize = Mathf.Min(150, 1000 / p.Title.Length); else Ui.Fit(title, 42, wide - 110); title.color = Ui.Fade(Ui.Night, p.Bare ? 1 : words); titleWet.Fill = p.Bare ? Mathf.SmoothStep(0, 1, shown / 1.1f) : 1; Ui.Place(title.rectTransform, anchor, new Vector2(x, p.Bare ? 214 : top), new Vector2(400, 60)); Ui.Place(line.Rect, anchor, new Vector2(x, p.Bare ? 138 : top - 27), new Vector2(p.Bare ? 430 : title.preferredWidth + 100, p.Bare ? 16 : 9)); line.Fill = Ui.Out((shown - (p.Bare ? .7f : .25f)) / .5f);
            text.color = Ui.Fade(Look.Ink, words); text.rectTransform.pivot = new Vector2(.5f, 1); Ui.Place(text.rectTransform, mid, new Vector2(0, top - 44), new Vector2(wide - 90, 460)); float y0 = p.Bare ? 78 : top - 66 - body; if (n == 0) { bar.Shown = petal.enabled = false; }
            for (int k = 0; k < Max; k++)
            {
                bool on = k < n; label[k].enabled = value[k].enabled = on; if (!on) { track[k].Shown = level[k].Shown = false; continue; } var r = p.Rows[k]; bool sel = k == p.At; float y = y0 - k * step, w = p.Bare ? 380 : 470, late = p.Bare ? Mathf.Clamp01((shown - .5f - k * .05f) * 5) : words, slide = sel ? 10 * Ui.Out(moved / .16f) : 0; bool centred = r.Value == null && !p.Bare;
                label[k].text = r.Label(); value[k].text = r.Value?.Invoke() ?? ""; Ui.Fit(label[k], p.Bare ? 34 : 29, value[k].text == "" ? 1000 : w - value[k].preferredWidth - 26); label[k].alignment = centred ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft; Ui.Place(label[k].rectTransform, anchor, new Vector2(x + (centred ? 0 : slide), y), new Vector2(w, 50)); Ui.Place(value[k].rectTransform, anchor, new Vector2(x, y), new Vector2(w, 50)); label[k].color = Ui.Fade(sel ? Look.Paper : Look.Ink, late); value[k].color = Ui.Fade(Look.Ink, late); label[k].GetComponent<Outline>().enabled = !sel && p.Bare;
                bool runs = r.Level != null; track[k].Shown = level[k].Shown = runs; if (runs) { var spot = new Vector2(x + w * .5f - 146, y); Ui.Place(track[k].Rect, anchor, spot, new Vector2(156, 8)); Ui.Place(level[k].Rect, anchor, spot, new Vector2(156, sel ? 18 : 14)); level[k].Fill = r.Level(); level[k].Color = Ui.Fade(sel ? Look.Of(Pigment.R) : Look.Ink, late); track[k].Color = Ui.Fade(Look.Ink, .3f * late); }
                if (!sel) continue; float reach = Mathf.Max(p.Bare ? 320 : r.Value != null ? 0 : 280, label[k].preferredWidth * 1.22f + (r.Value != null ? 84 : 120)), from = centred ? x + reach * .05f : x - w * .5f + reach * .5f - 34; bar.Shown = true; bar.Color = Ui.Fade(Look.Of(Pigment.R), late); bar.Fill = Ui.Out(moved / .20f); Ui.Place(bar.Rect, anchor, new Vector2(from, y - 1), new Vector2(reach, Mathf.Min(54, step + 6)));
                petal.enabled = p.Bare; if (p.Bare) { Ui.Place(petal.rectTransform, anchor, new Vector2(from - reach * .5f - 6, y), Vector2.one * 34 * Ui.Spring(moved / .3f)); petal.rectTransform.localRotation = Quaternion.Euler(0, 0, shown * 20); }
            }
            if (c == null) foot.Hide(); else if (n > 0 && p.Rows[p.At].Adjust != null) foot.Show(c, ("<", ""), (">", Loc.Get("common.change")), ("Cancel", Loc.Get("common.back"))); else if (p.Back != null) foot.Show(c, ("Confirm", Loc.Get("common.select")), ("Cancel", Loc.Get("common.back"))); else foot.Show(c, ("Confirm", Loc.Get("common.select")));
        }

        void Hall(Controls c)
        {
            hallTitle.text = Loc.Get("work.gallery"); if (c == null) night.Hide(); else if (works.Count == 0) night.Show(c, ("", Loc.Get("gallery.empty")), ("Cancel", Loc.Get("common.back"))); else night.Show(c, ("Confirm", Loc.Get("gallery.play")), ("Cancel", Loc.Get("common.back")), ("", $"{first + at + 1} / {works.Count}"));
            for (int k = 0; k < Shelf; k++)
            {
                var q = cards[k]; bool on = k < previews.Count, sel = k == at; q.Back.enabled = q.Picture.enabled = q.Name.enabled = on; q.Gold.enabled = on && q.Lift > 0; if (!on) continue; q.Lift = Mathf.MoveTowards(q.Lift, sel ? 1 : 0, bend * 7); float big = 1 + .05f * Ui.Spring(q.Lift), late = Mathf.Clamp01((shown - k * .05f) * 5); var o = new Vector2((k % Across - 1) * 392, (k < Across ? 158 : -144) - 18 * (1 - Ui.Out(late))); var pic = previews[k]; var size = pic && pic.width * 200f / pic.height > 356 ? new Vector2(356, 356f * pic.height / pic.width) : new Vector2(356, 200);
                Ui.Place(q.Back.rectTransform, mid, o, new Vector2(374, 218) * big); Ui.Place(q.Picture.rectTransform, mid, o, size * big); q.Picture.texture = pic; Ui.Place(q.Gold.rectTransform, mid, o, new Vector2(388, 232) * big); q.Gold.color = new Color(1, 1, 1, q.Lift * late); q.Back.color = q.Picture.color = new Color(1, 1, 1, late); q.Name.color = Ui.Fade(sel ? Ui.Shine : Look.Paper, late); q.Name.text = works[first + k].title + "   " + works[first + k].date; Ui.Place(q.Name.rectTransform, mid, o + new Vector2(0, -130), new Vector2(370, 30));
            }
        }
    }

    /// <summary>A sheet of paper that covers the screen while the scene behind it changes.</summary>
    public sealed class Veil
    {
        readonly Ui ui = new("Veil", 9); readonly Image sheet; Action mid; float t; bool closing;
        public bool Busy => mid != null || t > .35f && hold > 0 || t > .35f && tone == Look.Paper;
        public Veil() { sheet = ui.Img("", new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000), Look.Paper); t = 1; }
        public void CaptureWith(Camera c) => ui.CaptureWith(c); Color tone = Look.Paper; float hold;
        /// <summary>The next cover has this colour. It goes back to paper when it has lifted.</summary>
        public void Tone(Color c) => tone = c;
        /// <summary>Covers everything now and stays for a while.</summary>
        public void Hold(Color c, float seconds) { tone = c; t = 1; hold = seconds; }
        public void Through(Action a) { if (mid != null) return; mid = a; closing = true; }
        public void Update(float dt) { if (closing) { t = Mathf.MoveTowards(t, 1, dt * 3); if (t >= 1) { closing = false; var a = mid; mid = null; a(); } } else if ((hold -= dt) <= 0) t = Mathf.MoveTowards(t, 0, dt * (tone == Look.Paper ? 1.8f : .7f)); sheet.enabled = t > 0; sheet.color = new Color(tone.r, tone.g, tone.b, Mathf.SmoothStep(0, 1, t)); if (t <= 0 && !closing) tone = Look.Paper; }
    }
}
