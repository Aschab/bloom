using System;
using System.Linq;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>The colour wheel: twelve colours in a ring, white, black and Sumi herself in the middle. It starts pale, and every colour fed with ink becomes stronger, learns moves, and can be set to one of several variations.</summary>
    public sealed class WheelScreen
    {
        static readonly Pigment[] order = { Pigment.Y, Pigment.A, Pigment.O, Pigment.V, Pigment.R, Pigment.M, Pigment.P, Pigment.I, Pigment.B, Pigment.T, Pigment.G, Pigment.H, Pigment.W, Pigment.K, Pigment.None };      // clockwise from the top, then the middle; the last is Sumi
        const int Lines = 10, Heads = 3; const float Radius = 238, High = 35; static readonly Vector2 hub = new(-300, -20), mid = new(.5f, .5f); static readonly Color gold = new(.88f, .66f, .25f);
        sealed class Line { public Inked Bar; public Image Rim, Mark, Drop; public Text Name, Cost; public readonly Image[] Rank = new Image[4]; }

        readonly Ui ui = new("Wheel", 4); readonly Sfx sfx; readonly Butterfly tabi; readonly Clip clip; readonly KeyRow keys; readonly Image[] blob = new Image[15], ring = new Image[15]; readonly float[] pop = new float[15]; readonly Image wash, circle, drop, ringSel, frame, rule; readonly Text title, purse, name, foes, her, text; readonly Hints foot; readonly Text[] head = new Text[Heads]; readonly Line[] lines = new Line[Lines];
        GameData data; Profile p; Action done; NodeDef[][] all; int at, row; bool inside; float shown, poor, read;

        public bool Open { get; private set; } public float Shown => shown;

        public WheelScreen(ArtCatalog a, Sfx s)
        {
            sfx = s; var sheet = ui.Raw(mid, Vector2.zero, new Vector2(4000, 4000), a.Piece("Ground")); sheet.uvRect = new Rect(0, 0, 7.8f, 7.8f); wash = ui.Img("Blob", mid, hub, Vector2.one * 760, Color.clear); circle = ui.Img("Ring", mid, hub, Vector2.one * (Radius * 2 + 34), Faint(.22f));
            for (int k = 0; k < order.Length; k++) { ring[k] = ui.Img("Orb", mid, Spot(k), Vector2.one * (Size(k) * 1.42f), Look.Ink); blob[k] = ui.Img("Swirl", mid, Spot(k), Vector2.one * Size(k), Color.white); } ringSel = ui.Img("Ring", mid, hub, Vector2.one, Ui.Gold);
            title = ui.Txt(mid, new Vector2(-300, 344), 52, TextAnchor.MiddleCenter, Ui.Night, Face.Name); drop = ui.Img("Blob", mid, new Vector2(596, 338), Vector2.one * 34, Look.Ink); purse = ui.Txt(mid, new Vector2(436, 338), 38, TextAnchor.MiddleRight, Look.Ink, Face.Reed);
            name = ui.Txt(mid, new Vector2(206, 292), 44, TextAnchor.MiddleLeft, Ui.Night, Face.Name); foes = ui.Txt(mid, new Vector2(206, 252), 20, TextAnchor.MiddleLeft, Look.Ink); her = ui.Txt(mid, new Vector2(206, 226), 20, TextAnchor.MiddleLeft, Look.Ink);
            for (int k = 0; k < Lines; k++)
            {
                var l = lines[k] = new Line { Bar = ui.Paint("Stroke", mid, Vector2.zero, new Vector2(600, High + 9), Color.white, 50), Rim = ui.Img("Blob", mid, Vector2.zero, Vector2.one * 21, Look.Ink), Mark = ui.Img("Blob", mid, Vector2.zero, Vector2.one * 15, Color.white) };
                l.Name = ui.Txt(mid, Vector2.zero, 22, TextAnchor.MiddleLeft, Look.Ink, Face.Strong); l.Cost = ui.Txt(mid, Vector2.zero, 22, TextAnchor.MiddleRight, Look.Ink, Face.Strong); l.Drop = ui.Img("Blob", mid, Vector2.zero, Vector2.one * 20, Look.Ink); for (int d = 0; d < l.Rank.Length; d++) l.Rank[d] = ui.Img("Blob", mid, Vector2.zero, Vector2.one * 17, Look.Ink);
            }
            for (int k = 0; k < Heads; k++) head[k] = ui.Txt(mid, Vector2.zero, 19, TextAnchor.MiddleLeft, Faint(.85f), Face.Text); rule = ui.Img("Line", mid, new Vector2(350, -234), new Vector2(556, 8), Faint(.5f)); text = ui.Para(mid, new Vector2(350, -284), new Vector2(556, 88), 22, TextAnchor.UpperLeft, Look.Ink);
            foot = new Hints(ui, Look.Ink, 30); frame = ui.Img("Sheet", mid, hub + new Vector2(0, 22), new Vector2(372, 216), Color.white); clip = new Clip(ui.Root); Ui.Place(clip.Picture.rectTransform, mid, hub + new Vector2(0, 22), new Vector2(352, 198)); keys = new KeyRow(ui, ui.Root, mid);
            foreach (var t in head.Concat(lines.SelectMany(l => new[] { l.Name, l.Cost })).Concat(new[] { title, purse, name, foes, her })) t.GetComponent<Outline>().enabled = false; tabi = new Butterfly(a, ui, sfx); ui.Show(false);
        }

        static Color Faint(float a) => new(Look.Ink.r, Look.Ink.g, Look.Ink.b, a);
        static float Size(int k) => k == 14 ? 66 : k > 11 ? 74 : order[k].Tier() switch { 1 => 96, 2 => 76, _ => 60 };
        static Vector2 Spot(int k) => hub + (k switch { 12 => new Vector2(-54, 34), 13 => new Vector2(54, 34), 14 => new Vector2(0, -56), _ => Radius * new Vector2(Mathf.Sin(k * Mathf.PI / 6), Mathf.Cos(k * Mathf.PI / 6)) });
        static Color Tint(int k) => order[k] == Pigment.None ? gold : Look.Of(order[k]);
        /// <summary>Strength first, then moves, then the two choices.</summary>
        static int Part(NodeDef n) => n.colour == "" || n.id.EndsWith(".boost") ? 0 : n.group switch { "" => 1, "style" => 2, _ => 3 };

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Dispose() { tabi.Dispose(); clip.Dispose(); }

        public void Show(GameData d, Profile profile, Action after)
        {
            data = d; p = profile; done = after; all = order.Select(o => d.Nodes.Where(n => n.Pigment == o).OrderBy(Part).ToArray()).ToArray(); at = 4; row = 0; inside = false; shown = poor = 0; Open = true; ui.Show(true); sfx.Play("tabi_fold"); Layout(null);
        }

        public void Close() { Store.SaveProfile(); var f = done; done = null; f?.Invoke(); Leave(() => { Open = false; ui.Show(false); tabi.Hide(); clip.Stop(); }); }
        /// <summary>When it may disappear.</summary>
        public Action<Action> Leave = now => now();

        /// <summary>For captures: selects a colour and one of its lines.</summary>
        public void Point(int spot, int line) { at = spot; inside = line >= 0; row = Mathf.Max(0, line); }

        bool Known(int k) => order[k].Tier() <= p.Learned;

        public void Update(Controls c, float dt)
        {
            shown += dt; poor = Mathf.MoveTowards(poor, 0, dt * 2.5f); for (int k = 0; k < pop.Length; k++) pop[k] = Mathf.MoveTowards(pop[k], 0, dt * 2.2f); var nav = c.Nav(dt); bool go = c.Confirm.WasPressedThisFrame(), back = c.Cancel.WasPressedThisFrame(), click = c.Click.WasPressedThisFrame(); int rows = Known(at) ? all[at].Length : 0, was = at * 100 + (inside ? row : 99);
            if (c.PointerMoved || click)
            {
                for (int k = 0; k < order.Length; k++) if (!(inside && k > 11 && frame.enabled) && ui.Over(ring[k].rectTransform, c.Pointer)) { if (click) { if (at != k) sfx.Play("ui_move"); at = k; inside = false; click = false; } break; }
                for (int k = 0; k < rows; k++) if (ui.Over(lines[k].Bar.Rect, c.Pointer)) { if (!inside || row != k) sfx.Play("ui_move"); inside = true; row = k; if (click) go = true; }
            }
            if (back) { sfx.Play("ui_back"); if (inside) inside = false; else { Close(); return; } }
            else if (inside)
            {
                if (nav.y != 0) { row = Mathf.Clamp(row - nav.y, 0, rows - 1); sfx.Play("ui_move"); } else if (nav.x < 0) { inside = false; sfx.Play("ui_move"); } else if (go) Buy();
            }
            else if (go) { if (rows > 0) { inside = true; row = 0; sfx.Play("ui_go"); } else sfx.Play("ui_back"); }
            else if (nav != Vector2Int.zero && Next(nav) is >= 0 and var to) { at = to; sfx.Play("ui_move"); }
            read = was == at * 100 + (inside ? row : 99) ? read + dt : 0; if (!inside) clip.Stop(); else if (read > .18f) clip.Play(all[at][row].id);      // running through the list loads nothing
            Layout(c); tabi.Update(inside ? lines[row].Bar.Rect.anchoredPosition + new Vector2(-334, -2) : Spot(at) + new Vector2(.32f, .40f) * Size(at), dt);
        }

        /// <summary>The nearest colour in a direction.</summary>
        int Next(Vector2Int nav) { int best = -1; float cost = 1e9f; for (int k = 0; k < order.Length; k++) { if (k == at) continue; var d = Spot(k) - Spot(at); float along = Vector2.Dot(d, nav); if (along < 8) continue; float m = along + 2.2f * (d - (Vector2)nav * along).magnitude; if (m < cost) { cost = m; best = k; } } return best; }

        void Buy()
        {
            var n = all[at][row]; bool paid = p.Price(n) > 0; if (!p.Take(n, data.Nodes)) { sfx.Play("ui_back"); if (paid && !p.Shut(n)) poor = 1; return; } pop[at] = paid ? 1 : .4f; if (paid) sfx.Koto("flow"); else sfx.Play("ui_go"); if (paid) sfx.Play("splat"); Store.SaveProfile();
        }

        void Layout(Controls c)
        {
            float rise = 1 - Mathf.Clamp01(shown * 3); rise *= rise; title.text = Loc.Get("wheel.title"); purse.text = p.free ? "∞" : $"{p.ink:0}"; purse.color = Color.Lerp(Look.Ink, Look.Of(Pigment.R), poor); drop.color = purse.color; purse.rectTransform.localScale = Vector3.one * (1 + .15f * poor);
            for (int k = 0; k < order.Length; k++)
            {
                var col = Tint(k); bool known = Known(k); int have = 0, most = 0; foreach (var n in all[k]) { have += p.Rank(n.id); most += n.cost.Length; } float full = known ? have / (float)most : 0; var dry = Color.Lerp(Look.Paper, col, order[k] == Pigment.K ? .55f : .34f); blob[k].color = known ? Color.Lerp(dry, col, Mathf.Pow(full, .5f)) : Color.Lerp(Look.Paper, Look.Ink, .10f); ring[k].color = Faint(known ? .35f + .65f * full : .18f);
                float s = Mathf.Max(0, 1 - rise * (1 + k * .04f)) * (1 + .5f * Mathf.Sin(pop[k] * Mathf.PI) * pop[k]) * (k == at ? 1.08f : 1); blob[k].rectTransform.localScale = ring[k].rectTransform.localScale = Vector3.one * s; blob[k].rectTransform.localRotation = ring[k].rectTransform.localRotation = Quaternion.Euler(0, 0, k * 37);
            }
            var mine = order[at]; bool can = Known(at), girl = mine == Pigment.None; var tint = Tint(at); bool pale = tint.grayscale > .6f; wash.color = new Color(tint.r, tint.g, tint.b, mine == Pigment.K ? .05f : .11f); Ui.Place(ringSel.rectTransform, mid, Spot(at), Vector2.one * (Size(at) * 1.72f)); ringSel.color = inside ? Ui.Fade(Ui.Gold, .5f) : Ui.Shine; ringSel.rectTransform.localRotation = Quaternion.Euler(0, 0, -shown * 26);
            name.text = Loc.Get(!can ? "wheel.unknown" : girl ? "wheel.sumi" : "colour." + mine); foes.text = !can ? Loc.Get(mine.Tier() == 3 ? "wheel.locked.3" : "wheel.locked.2") : girl ? Loc.Get("wheel.sumi.text") : Loc.Get("wheel.foes") + "  <b>" + Loc.Get("foes." + mine) + "</b>"; her.enabled = can && !girl; if (her.enabled) her.text = Loc.Get("wheel.her") + "  <b>" + Loc.Get("her." + mine) + "</b>";
            var nodes = can ? all[at] : Array.Empty<NodeDef>(); float y = girl ? 196 : 186; int part = 0, heads = 0; foreach (var h in head) h.enabled = false;
            for (int k = 0; k < Lines; k++)
            {
                var l = lines[k]; bool on = k < nodes.Length; l.Rim.enabled = l.Mark.enabled = l.Name.enabled = l.Cost.enabled = on; l.Bar.Shown = l.Drop.enabled = false; foreach (var d in l.Rank) d.enabled = false; if (!on) { l.Bar.Rect.anchoredPosition = new Vector2(0, 2000); continue; }
                var n = nodes[k]; int rank = p.Rank(n.id), price = p.Price(n), now = Part(n); bool sel = inside && row == k, use = p.Uses(n.id), shut = p.Shut(n), sale = price > 0 && !shut; if (now != part) { part = now; var h = head[heads++]; h.enabled = true; h.text = Loc.Get("wheel.group." + (now == 1 ? "move" : n.group)); Ui.Place(h.rectTransform, mid, new Vector2(206, y - 3), new Vector2(260, 30)); y -= High - 5; }
                var ink = sel && !pale ? Look.Paper : Look.Ink; l.Bar.Shown = sel; l.Bar.Color = tint; l.Bar.Fill = Ui.Out(read / .2f); Ui.Place(l.Bar.Rect, mid, new Vector2(362, y), new Vector2(604, High + 9)); Ui.Place(l.Rim.rectTransform, mid, new Vector2(88, y), Vector2.one * 21); Ui.Place(l.Mark.rectTransform, mid, new Vector2(88, y), Vector2.one * 15); l.Rim.color = rank > 0 ? Look.Ink : Faint(.35f); l.Mark.color = use ? tint : Look.Paper;
                l.Name.text = Loc.Get("node." + n.id); l.Name.color = rank > 0 || sel ? ink : Faint(shut ? .42f : .78f); Ui.Place(l.Name.rectTransform, mid, new Vector2(238, y), new Vector2(260, 40)); l.Cost.text = sale ? price.ToString() : shut ? Loc.Get("after." + n.after.Replace(':', '.')) : Loc.Get(!n.Choice ? "wheel.full" : use ? "wheel.used" : "wheel.plain"); l.Cost.fontSize = sale ? 22 : 18; l.Cost.color = shut || sale && !p.Affords(price) ? Faint(.5f) : Look.Ink; Ui.Place(l.Cost.rectTransform, mid, new Vector2(sale ? 460 : 486, y), new Vector2(260, 40)); l.Drop.enabled = sale; l.Drop.color = l.Cost.color; Ui.Place(l.Drop.rectTransform, mid, new Vector2(606, y), Vector2.one * 20);
                if (n.cost.Length > 1) for (int d = 0; d < n.cost.Length; d++) { l.Rank[d].enabled = true; l.Rank[d].color = d < rank ? sel || pale ? Look.Ink : tint : new Color(0, 0, 0, .16f); Ui.Place(l.Rank[d].rectTransform, mid, new Vector2(400 + d * 22, y), Vector2.one * 17); }
                y -= High;
            }
            bool told = inside && nodes.Length > 0; rule.enabled = text.enabled = told; if (told) { var n = nodes[row]; string key = $"node.{n.id}.text", later = key + "2"; string said = Loc.Get(n.id == "wings" && p.Rank(n.id) > 0 ? later : key); text.text = c == null ? said : c.Fill(said); }
            frame.enabled = clip.Picture.enabled; if (frame.enabled && c != null) keys.Show(clip.Keys, hub + new Vector2(0, -118), 38, c, k => clip.Lit(clip.Keys.Split(' ')[k])); else keys.Hide();
            string act = ""; if (told) { var n = nodes[row]; act = p.Shut(n) ? "" : p.Price(n) > 0 ? "wheel.buy" : !n.Choice ? "" : p.Uses(n.id) ? "wheel.away" : "wheel.put"; } else if (can) act = "common.select"; if (c == null) foot.Hide(); else if (act == "") foot.Show(c, ("Cancel", Loc.Get("common.back"))); else foot.Show(c, ("Confirm", Loc.Get(act)), ("Cancel", Loc.Get("common.back")));
        }
    }
}
