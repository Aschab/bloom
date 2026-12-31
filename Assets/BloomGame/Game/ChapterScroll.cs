using System;
using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>
    /// The whole journey as one long handscroll. What has been played is painted, the next chapter waits in pencil, and the rest is a faint idea of roads that fork.
    /// It opens after the prologue, after a finished run and from the title.
    /// </summary>
    public sealed class ChapterScroll
    {
        const float High = 436, Lift = 40; static readonly Vector2 mid = new(.5f, .5f);
        sealed class Stop { public StopDef Def; public Image Pot, Bloom, Ring; public Text Name; public float Pick; }
        readonly Ui ui = new("Chapters", 4); readonly ArtCatalog art; readonly Sfx sfx; readonly StopDef[] defs; readonly Stop[] stops; readonly ScrollPicture picture; readonly Image back, shade, rodA, rodB, plate; readonly RawImage bare; readonly RectTransform window, paper; readonly List<(Inked dash, int to)> road = new(); readonly Pot[] seals = new Pot[3]; readonly Text[] sealName = new Text[3]; readonly Text title, head, text, state; readonly Inked line; readonly Hints foot; readonly float aspect;
        Profile p; Action<string, bool> go; int at, open, opens; bool going, left; float t, moved, view, painted, drawn; public bool Open { get; private set; }

        public ChapterScroll(ArtCatalog a, Sfx s, StopDef[] all)
        {
            art = a; sfx = s; defs = all; float end = 0; foreach (var d in all) end = Mathf.Max(end, d.x + d.wide * .5f); aspect = end + .12f; back = ui.Img("", mid, default, new Vector2(4000, 4000), Ui.Night); shade = ui.Img("Blob", mid, new Vector2(0, Lift - 30), new Vector2(1900, 900), new Color(.36f, .27f, .22f, .35f));
            window = ui.Group("Window"); window.gameObject.AddComponent<RectMask2D>(); ui.Into(window); paper = ui.Group("Paper"); Ui.Place(paper, mid, default, new Vector2(aspect * High, High)); ui.Into(paper); bare = ui.Raw(mid, default, new Vector2(aspect * High, High), a.Piece("Ground")); bare.uvRect = new Rect(0, 0, aspect, 1); picture = new ScrollPicture(a, ui, 3400, aspect);
            foreach (var d in all) foreach (var next in d.next) { var to = Array.Find(all, x => x.id == next); for (int k = 1; k < 12; k++) { var spot = Vector2.Lerp(Place(d), Place(to), k / 12f) + Vector2.up * (Mathf.Sin(k / 12f * Mathf.PI) * 16); var dash = ui.Paint("Line", mid, spot, new Vector2(24, 9), Look.Ink, 8); var way = Place(to) - Place(d); dash.Rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + 14 * Mathf.Cos(k / 12f * Mathf.PI)); road.Add((dash, Array.IndexOf(all, to))); } }
            stops = Array.ConvertAll(all, d => { var spot = Place(d); return new Stop { Def = d, Ring = ui.Img("Ring", mid, spot, Vector2.one * 104, Ui.Gold), Pot = ui.Img("Orb", mid, spot, Vector2.one * 84, Look.Ink), Bloom = ui.Img("Blossom", mid, spot, Vector2.one * 42, Color.white), Name = ui.Txt(mid, spot + new Vector2(0, d.y > .6f ? -58 : 58), 28, TextAnchor.MiddleCenter, Ui.Night, Face.Name) }; }); ui.Into(null);
            rodA = Rod(); rodB = Rod(); title = ui.Txt(new Vector2(.5f, 1), new Vector2(0, -46), 50, TextAnchor.MiddleCenter, Look.Paper, Face.Name); plate = ui.Img("Sheet", mid, new Vector2(0, -262), new Vector2(1040, 112), Color.white); head = ui.Txt(mid, new Vector2(-490, -238), 34, TextAnchor.MiddleLeft, Ui.Night, Face.Name, false); line = ui.Paint("Line", mid, new Vector2(-330, -260), new Vector2(320, 9), Ui.Night, 40); text = ui.Para(mid, new Vector2(-256, -291), new Vector2(468, 50), 19, TextAnchor.UpperLeft, Look.Ink); state = ui.Txt(mid, new Vector2(310, -262), 24, TextAnchor.MiddleCenter, Look.Ink, Face.Slant, false);
            head.rectTransform.pivot = new Vector2(0, .5f); for (int k = 0; k < 3; k++) { seals[k] = new Pot(ui, mid); sealName[k] = ui.Txt(mid, default, 17, TextAnchor.MiddleCenter, Look.Ink, Face.Text, false); } foot = new Hints(ui, Look.Paper, 34); ui.Show(false);
        }

        Image Rod() { var r = ui.Img("Roller", mid, default, new Vector2((High + 90) / .9f, 56), Color.white); r.rectTransform.localRotation = Quaternion.Euler(0, 0, 90); r.rectTransform.localScale = Vector3.one * .9f; return r; }
        Vector2 Place(StopDef d) => new((d.x - aspect * .5f) * High, (d.y - .5f) * High);
        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Dispose() => picture.Dispose();

        /// <summary>Done: how many chapters are finished, the prologue counted. Fresh: the last of them was finished just now and is painted while the player watches.</summary>
        public void Show(Profile profile, int done, bool saved, bool fresh, Action<string, bool> start)
        {
            p = profile; go = start; left = false; open = Mathf.Clamp(done, 0, defs.Length - 1); going = saved; at = Mathf.Min(open, Array.FindLastIndex(defs, d => d.built)); t = moved = 0; Open = true; float share = 1f / defs.Length; painted = done * share; drawn = fresh ? Mathf.Max(0, done - 1) * share : painted; opens = fresh ? Mathf.Max(0, done - 1) : at; picture.Load(Compose()); ui.Show(true); sfx.Play("ui_go"); sfx.Play("tabi_fold", .5f, .7f);
        }
        public void Close() { if (!Open) return; Open = false; ui.Show(false); picture.Clear(); }

        /// <summary>The scroll as a painting: every chapter has its pictures and the strokes that bring them out, one after the other.</summary>
        Painting Compose()
        {
            var r = new Rng(77); var all = art.PaintingList(); var o = new Painting { seed = 77, composition = "journey", paper = "Paper2", aspect = aspect, horizon = .30f, covered = 1 };
            for (int n = 0; n < defs.Length; n++)
            {
                var d = defs[n]; if (!d.built) continue; float left = d.x - d.wide * .5f, share = 1f / defs.Length; Vignette.Pictures(o, d.scene, all, left, d.wide, ref r);
                int cols = Mathf.CeilToInt(d.wide / .42f); for (int c = 0; c < cols; c++) for (int k = 0; k < 7; k++) { float x0 = left + d.wide * c / cols - .05f, x1 = left + d.wide * (c + 1) / cols + .07f, y = 1 - (k + .5f) / 7; Vignette.Sweep(o, x0 + r.Range(-.03f, .03f), x1 + r.Range(-.03f, .05f), y, r.Range(.085f, .11f), Colour(d, c, cols), k < 5 ? r.Range(.40f, .66f) : r.Range(.26f, .44f), share * (n + (c + k * .1f) / (cols + 1) * .8f), share * .22f, k % 2 == 1, ref r); }
            }
            for (int k = 0; k < o.ops.Count; k++) { var op = o.ops[k]; if (!p.Remembered(op.subject.ToLowerInvariant(), out var worn, out _)) continue; op.tint = worn; o.ops[k] = op; }
            Vignette.Order(o); return o;
        }

        /// <summary>A guardian's part of the scroll has the colour it was remembered in.</summary>
        Pigment Colour(StopDef d, int column, int columns)
        {
            if (d.guardians.Length == 0) return Pigments.Parse(d.tint); int g = Mathf.Min(d.guardians.Length - 1, column * d.guardians.Length / columns); return p.Remembered(d.guardians[g], out var c, out _) ? c : Pigments.Parse(d.tint);
        }

        /// <summary>How far the paper is moved so that this chapter stands in the middle, without showing where the scroll ends.</summary>
        float Pan(int k) { float room = Mathf.Max(0, aspect * High - Width) * .5f; return Mathf.Clamp(-Place(defs[k]).x, -room, room); }
        float Width => Mathf.Min(ui.Size.x - 150, aspect * High);

        public void Update(Controls c, float dt)
        {
            if (t == 0) view = Pan(opens); t += dt; moved += dt; var nav = c.Nav(dt); bool yes = c.Confirm.WasPressedThisFrame(), click = c.Click.WasPressedThisFrame(); int was = at; float unrolled = Ui.Out(t / .9f);
            if (t > .5f && !left)
            {
                if (nav.x != 0 || nav.y != 0) Step(nav); if (c.PointerMoved || click) for (int k = 0; k < stops.Length; k++) if (ui.Over(stops[k].Pot.rectTransform, c.Pointer)) { at = k; if (click) yes = true; }
                if (at != was) { moved = 0; sfx.Play("ui_move"); }
                if (c.Cancel.WasPressedThisFrame()) { sfx.Play("ui_back"); Close(); return; } bool again = Runs && going && c.Fresh.WasPressedThisFrame(); if ((yes || again) && t > .9f) { if (at <= open && defs[at].built) { sfx.Play("ui_go"); left = true; go(defs[at].id, again); return; } sfx.Play("ui_back"); }
            }
            // first the finished chapter is painted, then the paper moves on by itself
            bool alone = moved >= t - .1f; if (!alone || drawn >= painted) view = Mathf.Lerp(view, Pan(at), 1 - Mathf.Exp(-dt * (alone ? 1.3f : 5))); if (t > 1) drawn = Mathf.MoveTowards(drawn, painted, dt * .13f); picture.Till = drawn; Draw(unrolled, dt); Words(c, dt);
        }
        bool Runs => defs[at].id != "prologue";

        /// <summary>The nearest chapter in this direction.</summary>
        void Step(Vector2Int nav) { int best = -1; float cost = 1e9f; for (int k = 0; k < defs.Length; k++) { if (k == at) continue; var d = Place(defs[k]) - Place(defs[at]); float along = Vector2.Dot(d, nav); if (along < 12) continue; float m = along + 1.4f * (d - (Vector2)nav * along).magnitude; if (m < cost) { cost = m; best = k; } } if (best >= 0) at = best; }

        void Draw(float unrolled, float dt)
        {
            float w = Mathf.Lerp(30, Width, unrolled); Ui.Place(window, mid, new Vector2(0, Lift), new Vector2(w, High)); paper.anchoredPosition = new Vector2(view, 0); Ui.Place(rodA.rectTransform, mid, new Vector2(-w * .5f - 20, Lift), rodA.rectTransform.sizeDelta); Ui.Place(rodB.rectTransform, mid, new Vector2(w * .5f + 20, Lift), rodB.rectTransform.sizeDelta); shade.rectTransform.sizeDelta = new Vector2(w * 1.5f + 200, 900);
            picture.Update(aspect * High, dt, 3); foreach (var (dash, to) in road) dash.Color = Ui.Fade(Look.Ink, to <= open ? .85f : .30f);
            for (int k = 0; k < stops.Length; k++)
            {
                var s = stops[k]; bool can = k <= open && s.Def.built, done = k < open; s.Pick = Mathf.MoveTowards(s.Pick, k == at ? 1 : 0, dt * 6); float big = 1 + .16f * Ui.Spring(s.Pick), beat = can && !done ? .5f + .5f * Mathf.Sin(t * 4) : 0; s.Pot.color = Ui.Fade(Look.Ink, can || done ? 1 : .30f); s.Pot.rectTransform.localScale = Vector3.one * big; s.Bloom.enabled = can || done; s.Bloom.sprite = Ui.Piece(done ? "BlossomGold" : "Blossom"); s.Bloom.rectTransform.localScale = Vector3.one * (big * (1 + .12f * beat)); s.Bloom.rectTransform.localRotation = Quaternion.Euler(0, 0, k == at ? t * 22 : 0);
                s.Ring.color = Ui.Fade(Ui.Gold, Mathf.Max(s.Pick, beat * .5f)); s.Ring.rectTransform.localScale = Vector3.one * big; s.Ring.rectTransform.localRotation = Quaternion.Euler(0, 0, -t * 18); s.Name.enabled = s.Def.built; s.Name.text = Loc.Get("stop." + s.Def.id); s.Name.rectTransform.localScale = Vector3.one * (1 + .10f * s.Pick);
            }
        }

        void Words(Controls c, float dt)
        {
            float a = Ui.Out((t - .7f) / .4f), b = a * Mathf.Clamp01(moved * 6 + (t < 1.2f ? 1 : 0)); var d = defs[at]; bool can = at <= open && d.built, done = at < open; title.text = Loc.Get("scroll.title"); title.color = Ui.Fade(Look.Paper, a); plate.color = new Color(1, 1, 1, a); head.text = Loc.Get(d.built ? "stop." + d.id : "stop.blank"); head.color = Ui.Fade(Ui.Night, b); text.text = Loc.Get(d.built ? $"stop.{d.id}.{(done ? "done" : "text")}" : at == defs.Length - 1 ? "stop.last.text" : "stop.blank.text"); text.color = Ui.Fade(Look.Ink, b); line.Color = Ui.Fade(Ui.Night, a); line.Fill = Ui.Out(moved / .4f); Ui.Place(line.Rect, mid, new Vector2(-490 + (head.preferredWidth + 60) * .5f - 14, -260), new Vector2(head.preferredWidth + 60, 9));
            int n = d.built ? d.guardians.Length : 0; state.enabled = n == 0; state.text = Loc.Get(done ? "stop.done" : can ? "stop.next" : "stop.closed"); state.color = Ui.Fade(Look.Ink, b);
            for (int k = 0; k < 3; k++) { bool on = k < n; sealName[k].enabled = on; if (!on) { seals[k].Hide(); continue; } var spot = new Vector2(304 + (k - (n - 1) * .5f) * 136, -252); bool known = p.Remembered(d.guardians[k], out var tint, out var way); seals[k].Show(spot, 50, known ? Look.Of(tint) : Look.Paper, known ? 1 : 0, known ? b : b * .35f, t * 10 + k * 50); sealName[k].text = known ? LastCard.Name(tint, way) : Loc.Get("name." + d.guardians[k]); sealName[k].color = Ui.Fade(Look.Ink, known ? b : b * .6f); Ui.Place(sealName[k].rectTransform, mid, spot + new Vector2(0, -38), new Vector2(150, 24)); }
            var back = ("Cancel", Loc.Get("scroll.leave")); if (!can) foot.Show(c, back); else if (Runs && going) foot.Show(c, ("Confirm", Loc.Get("title.continue")), ("Fresh", Loc.Get("done.again")), back); else foot.Show(c, ("Confirm", Loc.Get(done ? "scroll.again" : "scroll.go")), back);
        }
    }
}
