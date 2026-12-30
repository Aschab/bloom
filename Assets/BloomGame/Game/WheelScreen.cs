using System;
using System.Linq;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>The colour wheel: twelve colours in a ring, white and black in the middle. It starts pale, and every colour bought with ink becomes stronger.</summary>
    public sealed class WheelScreen
    {
        static readonly Pigment[] order = { Pigment.Y, Pigment.A, Pigment.O, Pigment.V, Pigment.R, Pigment.M, Pigment.P, Pigment.I, Pigment.B, Pigment.T, Pigment.G, Pigment.H, Pigment.W, Pigment.K, Pigment.None };      // clockwise from the top, then the middle; the last is what Sumi remembers
        const int Lines = 3; const float Radius = 238; static readonly Vector2 hub = new(-300, -34), mid = new(.5f, .5f);
        sealed class Line { public Image Edge, Back; public Text Name, Body, Cost; public Image Drop; public readonly Image[] Dot = new Image[3]; }

        readonly Ui ui = new("Wheel", 4); readonly Sfx sfx; readonly Butterfly tabi; readonly Image[] blob = new Image[15], ring = new Image[15]; readonly float[] pop = new float[15]; readonly Image wash, circle, drop, ringSel; readonly Text title, purse, name, foes, her, foot, hint; readonly Line[] lines = new Line[Lines];
        GameData data; Profile p; Action done; int at, row; bool inside; float shown, poor;

        public bool Open { get; private set; }

        public WheelScreen(ArtCatalog a, Sfx s)
        {
            sfx = s; ui.Img(null, mid, Vector2.zero, new Vector2(4000, 4000), Look.Paper); wash = ui.Img(a.uiBlob, mid, hub, Vector2.one * 760, Color.clear); circle = ui.Img(a.uiRing, mid, hub, Vector2.one * (Radius * 2 + 34), new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, .22f));
            for (int k = 0; k < order.Length; k++) { ring[k] = ui.Img(a.uiBlob, mid, Spot(k), Vector2.one * (Size(k) + 9), Look.Ink); blob[k] = ui.Img(a.uiBlob, mid, Spot(k), Vector2.one * Size(k), Color.white); } ringSel = ui.Img(a.uiRing, mid, hub, Vector2.one, Look.Ink);
            title = ui.Txt(mid, new Vector2(-300, 338), 42, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); drop = ui.Img(a.uiBlob, mid, new Vector2(596, 338), Vector2.one * 34, Look.Ink); purse = ui.Txt(mid, new Vector2(436, 338), 34, TextAnchor.MiddleRight, Look.Ink, FontStyle.Bold);
            name = ui.Txt(mid, new Vector2(176, 262), 40, TextAnchor.MiddleLeft, Look.Ink, FontStyle.BoldAndItalic); foes = ui.Txt(mid, new Vector2(176, 218), 21, TextAnchor.MiddleLeft, Look.Ink, FontStyle.Normal); her = ui.Txt(mid, new Vector2(176, 188), 21, TextAnchor.MiddleLeft, Look.Ink, FontStyle.Normal);
            for (int k = 0; k < Lines; k++)
            {
                float y = 96 - k * 134; var l = lines[k] = new Line { Edge = ui.Img(null, mid, new Vector2(330, y), new Vector2(560, 122), Look.Ink), Back = ui.Img(null, mid, new Vector2(330, y), new Vector2(554, 116), Look.Paper) }; l.Name = ui.Txt(mid, new Vector2(200, y + 32), 25, TextAnchor.MiddleLeft, Look.Ink, FontStyle.Bold); l.Body = ui.Para(mid, new Vector2(248, y - 20), new Vector2(360, 62), 20, TextAnchor.UpperLeft, Look.Ink);
                l.Cost = ui.Txt(mid, new Vector2(424, y + 4), 25, TextAnchor.MiddleRight, Look.Ink, FontStyle.Bold); l.Drop = ui.Img(a.uiBlob, mid, new Vector2(576, y + 4), Vector2.one * 26, Look.Ink); for (int d = 0; d < 3; d++) l.Dot[d] = ui.Img(a.uiBlob, mid, new Vector2(500 + d * 28, y + 36), Vector2.one * 22, Look.Ink); foreach (var t in new[] { l.Name, l.Cost }) t.GetComponent<Outline>().enabled = false;
            }
            hint = ui.Para(mid, new Vector2(330, 60), new Vector2(520, 160), 24, TextAnchor.UpperLeft, Look.Ink, FontStyle.Italic); foot = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 34), 19, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Normal); foreach (var t in new[] { title, purse, name, foes, her, foot }) t.GetComponent<Outline>().enabled = false; tabi = new Butterfly(a, ui, sfx, true); ui.Show(false);
        }

        static float Size(int k) => k == 14 ? 54 : k > 11 ? 74 : order[k].Tier() switch { 1 => 96, 2 => 76, _ => 60 };
        static Vector2 Spot(int k) => hub + (k switch { 12 => new Vector2(-54, 34), 13 => new Vector2(54, 34), 14 => new Vector2(0, -62), _ => Radius * new Vector2(Mathf.Sin(k * Mathf.PI / 6), Mathf.Cos(k * Mathf.PI / 6)) });

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Dispose() => tabi.Dispose();
        public void Show(GameData d, Profile profile, Action after) { data = d; p = profile; done = after; at = 4; row = 0; inside = false; shown = poor = 0; Open = true; ui.Show(true); sfx.Play("tabi_fold"); Layout(null); }
        void Close() { Open = false; ui.Show(false); tabi.Hide(); Store.SaveProfile(); var f = done; done = null; f?.Invoke(); }

        /// <summary>For captures: selects a colour and one of its lines, and buys it.</summary>
        public void Point(int spot, int line = -1, bool buy = false) { at = spot; inside = line >= 0; row = Mathf.Max(0, line); if (buy) Buy(); }

        bool Known(int k) => order[k] == Pigment.None ? p.tier > 1 : order[k].Tier() <= p.tier;
        NodeDef[] Nodes(int k) { if (order[k] == Pigment.None) return data.Nodes.Where(n => n.id == "memory").ToArray(); string c = order[k].ToString(); return new[] { ".boost", ".a", ".b" }.Select(x => data.Nodes.First(n => n.id == c + x)).ToArray(); }

        public void Update(Controls c, float dt)
        {
            shown += dt; poor = Mathf.MoveTowards(poor, 0, dt * 2.5f); for (int k = 0; k < pop.Length; k++) pop[k] = Mathf.MoveTowards(pop[k], 0, dt * 2.2f); var nav = c.Nav(dt); bool go = c.Confirm.WasPressedThisFrame(), back = c.Cancel.WasPressedThisFrame(), click = c.Click.WasPressedThisFrame(); int rows = Known(at) ? Nodes(at).Length : 0;
            if (c.PointerMoved || click)
            {
                for (int k = 0; k < order.Length; k++) if (ui.Over(ring[k].rectTransform, c.Pointer)) { if (click) { if (at != k) sfx.Play("ui_move"); at = k; inside = false; click = false; } break; }
                for (int k = 0; k < rows; k++) if (ui.Over(lines[k].Edge.rectTransform, c.Pointer)) { if (!inside || row != k) sfx.Play("ui_move"); inside = true; row = k; if (click) go = true; }
            }
            if (back) { sfx.Play("ui_back"); if (inside) inside = false; else { Close(); return; } }
            else if (inside)
            {
                if (nav.y != 0) { row = Mathf.Clamp(row - nav.y, 0, rows - 1); sfx.Play("ui_move"); } else if (nav.x < 0) { inside = false; sfx.Play("ui_move"); } else if (go) Buy();
            }
            else if (go) { if (rows > 0) { inside = true; row = 0; sfx.Play("ui_go"); } else sfx.Play("ui_back"); }
            else if (nav != Vector2Int.zero && Next(nav) is >= 0 and var to) { at = to; sfx.Play("ui_move"); }
            Layout(c); tabi.Update(inside ? lines[row].Edge.rectTransform.anchoredPosition + new Vector2(-262, 48) : Spot(at) + new Vector2(.32f, .40f) * Size(at), dt);
        }

        /// <summary>The nearest colour in a direction.</summary>
        int Next(Vector2Int nav) { int best = -1; float cost = 1e9f; for (int k = 0; k < order.Length; k++) { if (k == at) continue; var d = Spot(k) - Spot(at); float along = Vector2.Dot(d, nav); if (along < 8) continue; float m = along + 2.2f * (d - (Vector2)nav * along).magnitude; if (m < cost) { cost = m; best = k; } } return best; }

        void Buy()
        {
            var n = Nodes(at)[row]; bool paid = p.Price(n) > 0; if (!p.Take(n)) { sfx.Play("ui_back"); if (paid) poor = 1; return; } pop[at] = 1; sfx.Play(paid ? "flow" : "ui_go"); if (paid) sfx.Play("splat"); Store.SaveProfile();
        }

        void Layout(Controls c)
        {
            float rise = 1 - Mathf.Clamp01(shown * 3); rise *= rise; title.text = Loc.Get("wheel.title"); purse.text = $"{p.ink:0}"; purse.color = Color.Lerp(Look.Ink, Look.Of(Pigment.R), poor); drop.color = purse.color; purse.rectTransform.localScale = Vector3.one * (1 + .15f * poor);
            for (int k = 0; k < order.Length; k++)
            {
                var col = order[k] == Pigment.None ? new Color(.88f, .66f, .25f) : Look.Of(order[k]); bool known = Known(k); float full = known ? Nodes(k).Sum(n => p.Rank(n.id)) / (order[k] == Pigment.None ? 2f : 5f) : 0; var dry = Color.Lerp(Look.Paper, col, order[k] == Pigment.K ? .55f : .34f); blob[k].color = known ? Color.Lerp(dry, col, Mathf.Pow(full, .55f)) : Color.Lerp(Look.Paper, Look.Ink, .10f); ring[k].color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, known ? .35f + .65f * full : .18f);
                float s = Mathf.Max(0, 1 - rise * (1 + k * .04f)) * (1 + .5f * Mathf.Sin(pop[k] * Mathf.PI) * pop[k]) * (k == at ? 1.08f : 1); blob[k].rectTransform.localScale = ring[k].rectTransform.localScale = Vector3.one * s; blob[k].rectTransform.localRotation = ring[k].rectTransform.localRotation = Quaternion.Euler(0, 0, k * 37);
            }
            var mine = order[at]; bool can = Known(at); var tint = mine == Pigment.None ? new Color(.88f, .66f, .25f) : Look.Of(mine); wash.color = new Color(tint.r, tint.g, tint.b, mine == Pigment.K ? .05f : .11f); Ui.Place(ringSel.rectTransform, mid, Spot(at), Vector2.one * (Size(at) * 1.42f)); ringSel.color = inside ? new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, .4f) : Look.Ink;
            string id = mine == Pigment.None ? "memory" : mine.ToString(); name.text = Loc.Get(!can ? "wheel.unknown" : mine == Pigment.None ? "wheel.memory" : "colour." + id); foes.enabled = her.enabled = can && mine != Pigment.None; hint.enabled = !can || mine == Pigment.None; hint.text = Loc.Get(can ? "wheel.memory.text" : mine.Tier() == 3 ? "wheel.locked.3" : "wheel.locked.2"); hint.rectTransform.anchoredPosition = new Vector2(330, can ? 158 : 130); if (foes.enabled) { foes.text = Loc.Get("wheel.foes") + "  <b>" + Loc.Get("foes." + id) + "</b>"; her.text = Loc.Get("wheel.her") + "  <b>" + Loc.Get("her." + id) + "</b>"; }
            var nodes = can ? Nodes(at) : Array.Empty<NodeDef>();
            for (int k = 0; k < Lines; k++)
            {
                var l = lines[k]; bool on = k < nodes.Length; l.Edge.enabled = l.Back.enabled = l.Name.enabled = l.Body.enabled = l.Cost.enabled = on; l.Drop.enabled = false; foreach (var d in l.Dot) d.enabled = false; if (!on) continue; var n = nodes[k]; int rank = p.Rank(n.id), price = p.Price(n); bool sel = inside && row == k, use = p.Uses(n.id);
                l.Edge.color = sel ? tint == Look.Of(Pigment.W) ? Look.Ink : tint : new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, .30f); l.Edge.rectTransform.sizeDelta = sel ? new Vector2(568, 130) : new Vector2(558, 120); l.Back.color = sel ? new Color(.99f, .96f, .89f) : use ? Color.Lerp(Look.Paper, tint, .16f) : Look.Paper; l.Name.text = Loc.Get("node." + n.id); l.Body.text = Loc.Get($"node.{n.id}.text{(n.id == "memory" && rank > 0 ? "2" : "")}");
                bool sale = price > 0; l.Cost.text = sale ? price.ToString() : Loc.Get(!n.Variation ? "wheel.full" : use ? "wheel.used" : "wheel.use"); l.Cost.fontSize = sale ? 27 : 19; l.Cost.color = sale && price > p.ink ? new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, .45f) : Look.Ink; l.Cost.rectTransform.anchoredPosition = new Vector2(sale ? 424 : 458, l.Cost.rectTransform.anchoredPosition.y); l.Drop.enabled = sale; l.Drop.color = l.Cost.color;
                if (n.cost.Length > 1) for (int d = 0; d < n.cost.Length; d++) { l.Dot[d].enabled = true; l.Dot[d].color = d < rank ? tint == Look.Of(Pigment.W) ? new Color(.88f, .66f, .25f) : tint : new Color(0, 0, 0, .14f); }
            }
            foot.text = c == null ? "" : $"{c.Label("Confirm")}  {Loc.Get(inside ? "wheel.buy" : "common.select")}      {c.Label("Cancel")}  {Loc.Get("common.back")}";
        }
    }
}
