using System;
using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    public sealed class Row { public Func<string> Label, Value; public Action Go; public Action<int> Adjust; }
    public sealed class Page { public string Title = "", Text = ""; public List<Row> Rows = new(); public Action Back; public bool Bare, Big; public int At; }

    /// <summary>Menu pages, the choice of a reward, and the gallery. Works with a controller, a keyboard or a mouse.</summary>
    public sealed class Screens
    {
        const int Max = 14, Cards = 3, Shelf = 6;
        readonly Ui ui = new("Screens", 3); readonly Sfx sfx; readonly Butterfly tabi; readonly Image dim, wash, panel, border, bar; readonly Text title, text, foot; readonly Text[] label = new Text[Max], value = new Text[Max]; readonly Stack<Page> pages = new(); readonly Vector2 mid = new(.5f, .5f), left = new(0, .5f);
        sealed class Card { public Image Back, Edge, Blob; public RawImage Picture; public Text Kind, Name, Body; }
        readonly Card[] cards = new Card[Shelf]; string[] offer; Action<string> chosen; Func<string, (Pigment, string, string, string)> describe; List<Work> works; readonly List<Texture2D> previews = new(); Action<Work> watch; Action leave; int at, first; float wait, shown;

        public bool Open => pages.Count > 0 || offer != null || works != null;
        public bool Choosing => offer != null;

        public Screens(ArtCatalog a, Sfx s)
        {
            sfx = s; dim = ui.Img(null, mid, Vector2.zero, new Vector2(4000, 4000), Color.clear); wash = ui.Img(Fade(), left, new Vector2(330, 0), new Vector2(660, 1700), Look.Paper); border = ui.Img(null, mid, Vector2.zero, Vector2.one, Look.Ink); panel = ui.Img(null, mid, Vector2.zero, Vector2.one, Look.Paper); bar = ui.Img(a.uiBar, mid, Vector2.zero, new Vector2(420, 50), Look.Of(Pigment.R));
            title = ui.Txt(mid, Vector2.zero, 40, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); text = ui.Para(mid, Vector2.zero, new Vector2(700, 420), 22, TextAnchor.UpperLeft, Look.Ink); foot = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 40), 18, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Normal);
            for (int k = 0; k < Max; k++) { label[k] = ui.Txt(mid, Vector2.zero, 27, TextAnchor.MiddleLeft, Look.Ink, FontStyle.Bold); value[k] = ui.Txt(mid, Vector2.zero, 25, TextAnchor.MiddleRight, Look.Ink, FontStyle.Normal); value[k].GetComponent<Outline>().enabled = false; }
            for (int k = 0; k < Shelf; k++)
            {
                var c = cards[k] = new Card { Edge = ui.Img(null, mid, Vector2.zero, Vector2.one, Look.Ink), Back = ui.Img(null, mid, Vector2.zero, Vector2.one, Look.Paper), Blob = ui.Img(a.uiBlob, mid, Vector2.zero, Vector2.one, Color.white) }; var ring = c.Blob.gameObject.AddComponent<Outline>(); ring.effectColor = Look.Ink; ring.effectDistance = Vector2.one * 2.5f; c.Picture = new GameObject("Preview", typeof(RawImage)).GetComponent<RawImage>(); c.Picture.transform.SetParent(ui.Root, false); c.Picture.raycastTarget = false;
                c.Kind = ui.Txt(mid, Vector2.zero, 19, TextAnchor.MiddleCenter, Look.Of(Pigment.R), FontStyle.BoldAndItalic); c.Kind.GetComponent<Outline>().enabled = false; c.Name = ui.Para(mid, Vector2.zero, new Vector2(270, 70), 27, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold); c.Body = ui.Para(mid, Vector2.zero, new Vector2(268, 150), 22, TextAnchor.UpperCenter, Look.Ink);
            }
            tabi = new Butterfly(a, ui, sfx); Layout();
        }

        public void Dispose() => tabi.Dispose();
        /// <summary>Tabi flutters to the selected card.</summary>
        public void Fly(float dt) { if (offer != null) tabi.Update(new Vector2((at - 1) * 340 + 96, 212), dt); else tabi.Hide(); }

        static Texture2D Fade() { var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int k = 0; k < 64; k++) { float u = k / 63f; t.SetPixel(k, 0, new Color(1, 1, 1, .94f * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - .45f) / .55f))))); } t.Apply(); return t; }

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Push(Page p) { pages.Push(p); shown = 0; Layout(); }
        public void Pop() { if (pages.Count > 0) pages.Pop(); Layout(); }
        public void Clear() { pages.Clear(); offer = null; Close(); Layout(); }

        /// <summary>Asks for one of three cards. Describe turns a card id into its colour, kind, name and text.</summary>
        public void Choose(string[] ids, Func<string, (Pigment, string, string, string)> d, Action<string> done) { offer = ids; describe = d; chosen = done; at = 1; wait = .35f; shown = 0; Layout(); }

        public void Point(int card) { at = card; Layout(); }
        public void Take(int card) { var id = offer[card]; var f = chosen; offer = null; Layout(); f(id); }

        public void Browse(List<Work> list, Action<Work> open, Action back) { Close(); works = list; watch = open; leave = back; at = first = 0; shown = 0; Fetch(); Layout(); }
        void Close() { works = null; foreach (var t in previews) UnityEngine.Object.Destroy(t); previews.Clear(); }
        void Fetch() { foreach (var t in previews) UnityEngine.Object.Destroy(t); previews.Clear(); for (int k = first; k < Mathf.Min(works.Count, first + Shelf); k++) previews.Add(Store.Preview(works[k])); }

        // ------------------------------------------------------------ input
        public void Update(Controls c, float dt)
        {
            shown += dt; wait -= dt; var nav = c.Nav(dt); bool go = c.Confirm.WasPressedThisFrame(), back = c.Cancel.WasPressedThisFrame(), click = c.Click.WasPressedThisFrame(); int step = nav.x != 0 ? nav.x : 0;
            if (offer != null) { Turn(step, Cards); Hover(c, Cards, ref go, click); if (go && wait <= 0) { var id = offer[at]; var f = chosen; offer = null; sfx.Play("charge"); Layout(); f(id); return; } Layout(c); return; }
            if (works != null)
            {
                if (back) { sfx.Play("ui_back"); var f = leave; Close(); Layout(); f(); return; }
                int page = previews.Count; if (page > 0) { int to = first + at + nav.x - nav.y * Cards; if (nav != Vector2Int.zero && to >= 0 && to < works.Count) { sfx.Play("ui_move"); int f = to / Shelf * Shelf; at = to - f; if (f != first) { first = f; Fetch(); } } Hover(c, previews.Count, ref go, click); if (go) { sfx.Play("ui_go"); watch(works[first + at]); return; } }
                Layout(c); return;
            }
            if (pages.Count == 0) return; var p = pages.Peek(); int n = p.Rows.Count; bool hit = go;
            if (nav.y != 0 && n > 0) { p.At = (p.At - nav.y + n) % n; sfx.Play("ui_move"); } if (nav.x != 0 && n > 0 && p.Rows[p.At].Adjust is { } turn) { turn(nav.x); sfx.Play("ui_move"); }
            if (c.PointerMoved || click) for (int k = 0; k < n; k++) if (ui.Over(label[k].rectTransform, c.Pointer)) { if (p.At != k) { p.At = k; sfx.Play("ui_move"); } if (click) hit = true; }
            if (back && p.Back != null) { sfx.Play("ui_back"); p.Back(); return; }
            if (hit && n > 0) { var r = p.Rows[p.At]; if (r.Go != null) { sfx.Play("ui_go"); r.Go(); return; } if (r.Adjust != null) { r.Adjust(1); sfx.Play("ui_move"); } }
            Layout(c);
        }

        void Turn(int step, int n) { if (step == 0) return; at = (at + step + n) % n; sfx.Play("ui_move"); }
        void Hover(Controls c, int n, ref bool go, bool click) { if (!c.PointerMoved && !click) return; for (int k = 0; k < n; k++) if (ui.Over(cards[k].Edge.rectTransform, c.Pointer)) { if (at != k) sfx.Play("ui_move"); at = k; if (click) go = true; } }

        // ------------------------------------------------------------ drawing
        void Layout(Controls c = null)
        {
            ui.Show(Open); if (!Open) return; bool choosing = offer != null, hall = works != null && !choosing; var p = !choosing && !hall ? pages.Peek() : null; float rise = 1 - Mathf.Clamp01(shown * 5); rise *= rise;
            dim.color = choosing ? new Color(.12f, .09f, .14f, .62f) : hall ? new Color(.16f, .13f, .17f, 1) : p.Bare ? Color.clear : new Color(.12f, .09f, .14f, .45f);
            for (int k = 0; k < Shelf; k++) { bool on = choosing && k < Cards || hall && k < previews.Count; var q = cards[k]; q.Edge.enabled = q.Back.enabled = on; q.Blob.enabled = q.Kind.enabled = q.Body.enabled = on && choosing; q.Name.enabled = on; q.Picture.enabled = on && hall; }
            for (int k = 0; k < Max; k++) label[k].enabled = value[k].enabled = p != null && k < p.Rows.Count; text.enabled = p != null && p.Text != ""; wash.enabled = p is { Bare: true }; panel.enabled = border.enabled = p != null && !p.Bare; bar.enabled = p != null && p.Rows.Count > 0; title.enabled = true; foot.enabled = c != null;
            if (choosing) { Choosing3(rise, c); return; } if (hall) { Hall(c); return; }

            int n = p.Rows.Count; float body = p.Text != "" ? text.preferredHeight + 26 : 0, line = Mathf.Min(52, (590 - body) / n), tall = n * line, wide = p.Big ? 860 : 620, high = tall + body + 170, top = p.Bare ? -30 : high * .5f - 60; var anchor = p.Bare ? left : mid; float x = p.Bare ? 300 : 0;
            Ui.Place(border.rectTransform, mid, new Vector2(0, -rise * 30), new Vector2(wide + 10, high + 10)); Ui.Place(panel.rectTransform, mid, new Vector2(0, -rise * 30), new Vector2(wide, high)); title.text = p.Title; Ui.Tone(title, Look.Ink); title.fontSize = p.Bare ? 104 : 38; Ui.Place(title.rectTransform, anchor, new Vector2(x, p.Bare ? 170 : top - rise * 30), new Vector2(400, 60));
            text.text = p.Text; text.rectTransform.sizeDelta = new Vector2(wide - 90, 460); text.rectTransform.pivot = new Vector2(.5f, 1); Ui.Place(text.rectTransform, mid, new Vector2(0, top - 44 - rise * 30), new Vector2(wide - 90, 460)); float y0 = p.Bare ? 50 : top - 68 - body;
            for (int k = 0; k < n; k++)
            {
                var r = p.Rows[k]; bool sel = k == p.At; float y = y0 - k * line - (p.Bare ? 0 : rise * 30), w = p.Bare ? 380 : 470; label[k].text = r.Label(); value[k].text = r.Value?.Invoke() ?? ""; if (sel && r.Adjust != null) value[k].text = "<  " + value[k].text + "  >"; label[k].alignment = r.Value == null && !p.Bare ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
                Ui.Place(label[k].rectTransform, anchor, new Vector2(x, y), new Vector2(w, 50)); Ui.Place(value[k].rectTransform, anchor, new Vector2(x, y), new Vector2(w, 50)); label[k].color = sel ? Look.Paper : Look.Ink; value[k].fontStyle = sel ? FontStyle.Bold : FontStyle.Normal; label[k].GetComponent<Outline>().enabled = !sel && p.Bare;
                if (sel) Ui.Place(bar.rectTransform, anchor, new Vector2(x - (p.Bare ? 14 : 0) - (r.Value != null ? 60 : 0), y - 1), new Vector2(r.Value != null ? w - 60 : Mathf.Max(w + 60, label[k].preferredWidth * 1.6f), Mathf.Min(48, line)));
            }
            Ui.Tone(foot, Look.Ink); Ui.Place(foot.rectTransform, new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(260, 60)); foot.text = c != null && p.Bare ? $"{c.Label("Confirm")}  {Loc.Get("common.select")}" : "";
        }

        void Choosing3(float rise, Controls c)
        {
            title.text = Loc.Get("reward.choose"); Ui.Tone(title, Look.Paper); title.fontSize = 40; Ui.Place(title.rectTransform, mid, new Vector2(0, 268), new Vector2(600, 60)); Ui.Tone(foot, Look.Paper); Ui.Place(foot.rectTransform, new Vector2(.5f, 0), new Vector2(0, 150), new Vector2(260, 60)); foot.text = c != null ? $"{c.Label("Confirm")}  {Loc.Get("common.confirm")}" : "";
            for (int k = 0; k < Cards; k++)
            {
                var q = cards[k]; var (pig, kind, name, body) = describe(offer[k]); bool sel = k == at; float x = (k - 1) * 340, y = (sel ? 16 : 0) - rise * (80 + k * 50), s = sel ? 1.05f : 1; var col = Look.Of(pig);
                Ui.Place(q.Edge.rectTransform, mid, new Vector2(x, y), new Vector2(sel ? 322 : 312, sel ? 432 : 422)); q.Edge.color = sel ? col : Look.Ink; Ui.Place(q.Back.rectTransform, mid, new Vector2(x, y), new Vector2(304, 414)); q.Back.color = sel ? new Color(.98f, .95f, .87f) : Look.Paper; Ui.Place(q.Blob.rectTransform, mid, new Vector2(x, y + 112), Vector2.one * 116 * s); q.Blob.color = pig == Pigment.None ? Look.Ink : col;
                q.Kind.text = kind; q.Kind.color = pig is Pigment.None or Pigment.W or Pigment.Y ? Look.Ink : col; Ui.Place(q.Kind.rectTransform, mid, new Vector2(x, y + 34), new Vector2(280, 24)); q.Name.text = name; q.Name.fontSize = 27; q.Name.color = Look.Ink; Ui.Place(q.Name.rectTransform, mid, new Vector2(x, y - 10), new Vector2(280, 64)); q.Body.text = body; Ui.Place(q.Body.rectTransform, mid, new Vector2(x, y - 122), new Vector2(268, 150));
            }
        }

        void Hall(Controls c)
        {
            title.text = Loc.Get("work.gallery"); Ui.Tone(title, Look.Paper); title.fontSize = 40; Ui.Place(title.rectTransform, mid, new Vector2(0, 340), new Vector2(600, 60)); Ui.Tone(foot, Look.Paper); Ui.Place(foot.rectTransform, new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(260, 60)); foot.text = c == null ? "" : works.Count == 0 ? $"{Loc.Get("gallery.empty")}      {c.Label("Cancel")}  {Loc.Get("common.back")}" : $"{c.Label("Confirm")}  {Loc.Get("gallery.play")}      {c.Label("Cancel")}  {Loc.Get("common.back")}      {first + at + 1} / {works.Count}";
            for (int k = 0; k < previews.Count; k++)
            {
                var q = cards[k]; bool sel = k == at; var o = new Vector2((k % Cards - 1) * 390, k < Cards ? 160 : -140); Ui.Place(q.Edge.rectTransform, mid, o, sel ? new Vector2(376, 216) : new Vector2(364, 206)); q.Edge.color = sel ? Look.Of(Pigment.R) : new Color(.70f, .53f, .26f); Ui.Place(q.Back.rectTransform, mid, o, new Vector2(360, 202)); var pic = previews[k]; Ui.Place(q.Picture.rectTransform, mid, o, pic && pic.width * 200f / pic.height > 360 ? new Vector2(356, 356f * pic.height / pic.width) : new Vector2(356, 200)); q.Picture.texture = pic;
                q.Name.text = works[first + k].title + "   " + works[first + k].date; q.Name.fontSize = 17; q.Name.color = Look.Paper; Ui.Place(q.Name.rectTransform, mid, o + new Vector2(0, -124), new Vector2(370, 30));
            }
        }
    }

    /// <summary>A sheet of paper that covers the screen while the scene behind it changes.</summary>
    public sealed class Veil
    {
        readonly Ui ui = new("Veil", 9); readonly Image sheet; Action mid; float t; bool closing;
        public bool Busy => mid != null || t > .35f && hold > 0 || t > .35f && tone == Look.Paper;
        public Veil() { sheet = ui.Img(null, new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000), Look.Paper); t = 1; }
        public void CaptureWith(Camera c) => ui.CaptureWith(c); Color tone = Look.Paper; float hold;
        /// <summary>The next cover has this colour. It goes back to paper when it has lifted.</summary>
        public void Tone(Color c) => tone = c;
        /// <summary>Covers everything now and stays for a while.</summary>
        public void Hold(Color c, float seconds) { tone = c; t = 1; hold = seconds; }
        public void Through(Action a) { if (mid != null) return; mid = a; closing = true; }
        public void Update(float dt) { if (closing) { t = Mathf.MoveTowards(t, 1, dt * 3); if (t >= 1) { closing = false; var a = mid; mid = null; a(); } } else if ((hold -= dt) <= 0) t = Mathf.MoveTowards(t, 0, dt * (tone == Look.Paper ? 1.8f : .7f)); sheet.enabled = t > 0; sheet.color = new Color(tone.r, tone.g, tone.b, Mathf.SmoothStep(0, 1, t)); if (t <= 0 && !closing) tone = Look.Paper; }
    }
}
