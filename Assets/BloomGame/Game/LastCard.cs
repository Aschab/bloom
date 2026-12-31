using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>A small painting on a hanging scroll. Its pictures are loaded while the scroll unrolls, then it paints itself in.</summary>
    public sealed class ScrollPicture
    {
        readonly PaintingView view; readonly RenderTexture sheet; readonly List<ResourceRequest> loading = new(); Painting next; float now = 2; public float Till = 1.02f;      // how much of it is painted
        public readonly RawImage Image; readonly float aspect;
        public bool Ready { get; private set; }

        public ScrollPicture(ArtCatalog a, Ui ui, int width, float shape) { view = new PaintingView(a); aspect = shape; sheet = PaintingView.Canvas(width, shape); Image = ui.Raw(new Vector2(.5f, 1), Vector2.zero, Vector2.one, sheet); Image.enabled = false; }
        public void Dispose() { view.Dispose(); sheet.Release(); }

        public void Load(Painting p) { next = p; Ready = false; now = 0; loading.Clear(); Image.enabled = false; loading.Add(Resources.LoadAsync<Texture2D>("Painting/" + p.paper)); foreach (var o in p.ops) if (o.art != "") loading.Add(Resources.LoadAsync<Texture2D>("Painting/" + o.art)); }
        public void Clear() { if (Ready || next != null) view.Clear(); next = null; Ready = false; Image.enabled = false; }

        /// <summary>Width: how wide the sheet is on the screen. Seconds: how long the painting takes. Top: how much paper stays free above it.</summary>
        public void Update(float width, float dt, float seconds = 1.5f, float top = 0)
        {
            Ui.Place(Image.rectTransform, new Vector2(.5f, 1), new Vector2(0, -top - width / aspect * .5f), new Vector2(width, width / aspect)); if (next == null) return;
            if (!Ready) { foreach (var l in loading) if (!l.isDone) return; view.Build(next); view.Render(sheet, 0); Ready = Image.enabled = true; return; }
            if (now >= Till) return; now = Mathf.Min(Till, now + dt / seconds); view.Render(sheet, now);
        }
    }

    /// <summary>The choice of a last stroke: three scrolls beside the kneeling guardian, one for each attack button.</summary>
    public sealed class LastCard
    {
        sealed class Card { public Hanging Scroll; public ScrollPicture Picture; public Text Name, Why; public Inked Line, Dash; public Image Bloom; public Key Key; public float Pick; }
        const float Wide = 226, Image = Wide / Vignette.Aspect, Tall = Image + 92, Middle = 184, Apart = 296;
        readonly Ui ui = new("Last stroke", 2); readonly ArtCatalog art; readonly Card[] cards = new Card[3]; readonly Text title; readonly Inked[] flourish = new Inked[2]; Offer[] offers; float t, chosen; int pick = -1;
        public bool Open { get; private set; }

        public LastCard(ArtCatalog a)
        {
            art = a; Vector2 c = new(.5f, .5f), top = new(.5f, 1); title = ui.Txt(c, new Vector2(Middle, 338), 42, TextAnchor.MiddleCenter, Ui.Night, Face.Name); for (int k = 0; k < 2; k++) flourish[k] = ui.Paint("Line", c, default, new Vector2(110, 13), Ui.Night, 30);
            for (int k = 0; k < 3; k++)
            {
                var card = cards[k] = new Card { Scroll = new Hanging(ui) }; card.Picture = new ScrollPicture(a, ui, 560, Vignette.Aspect); card.Name = ui.Txt(top, default, 23, TextAnchor.MiddleCenter, Ui.Night, Face.Name, false); card.Line = ui.Paint("Stroke", top, default, new Vector2(150, 13), Color.white, 34); card.Why = ui.Txt(top, default, 19, TextAnchor.MiddleCenter, Ui.Dim, Face.Text, false); card.Bloom = ui.Img("BlossomGold", top, default, Vector2.one * 26, Color.white); ui.Into(null);
                card.Dash = ui.Paint("Stroke", c, default, new Vector2(170, 40), Look.Ink, 60); card.Key = new Key(ui);
            }
            Hide();
        }

        public void CaptureWith(Camera cam) => ui.CaptureWith(cam);
        public void Dispose() { foreach (var c in cards) c.Picture.Dispose(); }
        public void Hide() { ui.Show(false); if (Open) foreach (var c in cards) c.Picture.Clear(); Open = false; offers = null; pick = -1; }

        public static string Name(Pigment p, string way) => Loc.Get("final.name").Replace("{colour}", Loc.Get("hue." + p)).Replace("{way}", Loc.Get("way." + way));

        public void Offer(Offer[] o, GameData data, string guardian, uint seed)
        {
            offers = o; Open = true; t = chosen = 0; pick = -1; title.text = Loc.Get("final.ask." + guardian); Ui.Fit(title, 42, 760); for (int k = 0; k < 3; k++) { cards[k].Picture.Load(Vignette.Make(data.Finale(o[k].Way), guardian, o[k].Colour, art.PaintingList(), seed + (uint)k * 7919)); cards[k].Name.text = Name(o[k].Colour, o[k].Way); cards[k].Why.text = Loc.Get("final.why." + o[k].Why); cards[k].Pick = 0; } ui.Show(true);
        }
        public void Pick(int k) => pick = k;

        /// <summary>Ready: a press counts now. The three stand in the order of the buttons on the device.</summary>
        public void Update(Controls input, bool ready, float dt)
        {
            if (!Open) return; t += dt; if (pick >= 0) chosen += dt; var c = new Vector2(.5f, .5f); bool pad = input.Gamepad; float leave = Mathf.Clamp01((chosen - .62f) / .3f), show = Ui.Out(t / .5f) * (1 - Mathf.Clamp01(chosen / .3f)); if (leave >= 1) { Hide(); return; }
            title.color = Ui.Fade(Ui.Night, show); float half = title.preferredWidth * .5f; for (int k = 0; k < 2; k++) { flourish[k].Fill = Ui.Out((t - .3f) / .6f); flourish[k].Color = Ui.Fade(Ui.Night, show); Ui.Place(flourish[k].Rect, c, new Vector2(Middle + (k == 0 ? -1 : 1) * (half + 58), 334), new Vector2(90, 12)); }
            for (int n = 0; n < 3; n++)
            {
                int k = pad ? 2 - n : n; var card = cards[k]; bool mine = pick == k; card.Pick = Mathf.MoveTowards(card.Pick, mine ? 1 : 0, dt / .22f); float late = .18f + n * .16f, open = Ui.Out((t - late) / .75f), lift = Ui.Spring(card.Pick), away = pick >= 0 && !mine ? Ui.Out(chosen / .34f) : 0, big = 1 + .07f * lift, wide = Wide * big, x = Middle + (n - 1) * Apart, y = 46 + 2 * Mathf.Sin(t * .9f + n * 1.7f), fade = (1 - leave) * (1 - Mathf.Clamp01(away * 1.4f - .4f));
                if (t < late) { card.Scroll.Hide(); card.Dash.Shown = false; card.Key.Hide(); card.Picture.Update(wide, 0); continue; }
                card.Scroll.Show(c, new Vector2(x, y), new Vector2(wide, Tall * big), Mathf.Lerp(.03f, 1, open * (1 - away)), card.Pick, 62, fade); if (mine) card.Scroll.Root.SetAsLastSibling(); card.Picture.Update(wide - 26, dt, 1.5f, 13); card.Picture.Image.color = new Color(1, 1, 1, fade);
                float words = Ui.Out((t - late - .45f) / .4f) * fade, low = -(Image - 8) * big; card.Name.color = Ui.Fade(Ui.Night, words); card.Line.Color = Ui.Fade(Color.Lerp(Look.Of(offers[k].Colour), Look.Ink, offers[k].Colour == Pigment.W ? .35f : 0), words); card.Line.Fill = Ui.Out((t - late - .6f) / .5f); card.Why.color = Ui.Fade(Ui.Dim, words * .92f); card.Name.rectTransform.anchoredPosition = new Vector2(0, low - 18); card.Line.Rect.anchoredPosition = new Vector2(0, low - 38); card.Why.rectTransform.anchoredPosition = new Vector2(0, low - 58);
                card.Bloom.color = new Color(1, 1, 1, card.Pick * fade); card.Bloom.rectTransform.anchoredPosition = new Vector2(0, low - 82); card.Bloom.rectTransform.localScale = Vector3.one * lift; card.Bloom.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 40);
                float keys = Mathf.Clamp01((t - late - .7f) / .25f) * (1 - leave) * (1 - Mathf.Clamp01(away * 3)), beat = ready && pick < 0 ? .5f + .5f * Mathf.Sin(t * 5 - n) : mine ? 1 : 0; var spot = new Vector2(x, y - Tall * .5f - 60); card.Dash.Shown = keys > 0; card.Dash.Color = Ui.Fade(Look.Ink, .85f * keys); card.Dash.Fill = Ui.Out((t - late - .6f) / .4f); Ui.Place(card.Dash.Rect, c, spot + Vector2.right * 12, new Vector2(150 + 16 * beat, 42)); if (keys > 0) card.Key.Show(input.Label(new[] { "Red", "Yellow", "Blue" }[k]), pad, c, spot, 48, mine ? 1 - chosen * 1.5f : beat * .3f, ready || pick >= 0 ? keys : keys * .55f); else card.Key.Hide();
            }
        }
    }
}
