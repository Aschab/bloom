using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>Battle HUD. Laid out for 1280x800 and up.</summary>
    public sealed class Hud
    {
        readonly Canvas canvas; readonly ArtCatalog art; readonly Font font;
        readonly Image hp, hpLag, ink, hurt, divine; readonly Image[] white = new Image[3], orb = new Image[3], preview = new Image[3]; readonly Image[,] pip = new Image[3, 3]; readonly Image[] harmony = new Image[2];
        readonly Text hits, hitsLabel, kills, stats, help, banner, note; readonly GameObject helpPanel; readonly Text[] glyph = new Text[4];
        float hitPop, hurtT, bannerT, noteT; int lastCombo; readonly float[] orbPop = new float[3];
        public bool HelpOpen { get => helpPanel.activeSelf; set => helpPanel.SetActive(value); }

        public Hud(ArtCatalog a)
        {
            art = a; font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler)); canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 800); sc.matchWidthOrHeight = .5f;
            var tl = new Vector2(0, 1); var tr = Vector2.one; var bl = Vector2.zero; var ct = new Vector2(.5f, 1); var cc = new Vector2(.5f, .5f);

            hurt = Img(null, cc, Vector2.zero, new Vector2(4000, 4000), new Color(.7f, .05f, .04f, 0));
            Img(a.uiBar, tl, new Vector2(212, -44), new Vector2(380, 46), Look.Ink);
            hpLag = Fill(a.uiBar, tl, new Vector2(212, -44), new Vector2(356, 28), new Color(.95f, .80f, .55f)); hp = Fill(a.uiBar, tl, new Vector2(212, -44), new Vector2(356, 28), Look.Of(Pigment.R));
            for (int k = 0; k < 3; k++) { var back = Img(null, tl, new Vector2(48 + k * 30, -84), new Vector2(19, 19), Look.Ink); back.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); white[k] = Img(null, tl, new Vector2(48 + k * 30, -84), new Vector2(13, 13), Look.Of(Pigment.W)); white[k].rectTransform.localRotation = Quaternion.Euler(0, 0, 45); }
            ink = Img(a.uiBlob, tl, new Vector2(160, -84), new Vector2(40, 40), Look.Of(Pigment.K)); divine = Fill(a.uiBar, tl, new Vector2(212, -112), new Vector2(356, 12), new Color(.88f, .66f, .25f));
            for (int k = 0; k < 2; k++) harmony[k] = Img(a.uiBlob, tl, new Vector2(196 + k * 22, -84), new Vector2(20, 20), Color.clear);

            hits = Txt(tl, new Vector2(110, -190), 76, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); hitsLabel = Txt(tl, new Vector2(110, -250), 22, TextAnchor.MiddleCenter, Look.Of(Pigment.R), FontStyle.BoldAndItalic); hitsLabel.text = Loc.Get("hud.hitlabel");
            kills = Txt(tr, new Vector2(-150, -44), 34, TextAnchor.MiddleRight, Look.Ink, FontStyle.BoldAndItalic); stats = Txt(tr, new Vector2(-150, -80), 15, TextAnchor.MiddleRight, new Color(.16f, .12f, .16f), FontStyle.Normal);

            // Orbs sit where the buttons are on the pad: blue left, green bottom, red right.
            var at = new[] { new Vector2(178, 104), new Vector2(118, 62), new Vector2(58, 104) };
            for (int k = 0; k < 3; k++)
            {
                Img(a.uiBlob, bl, at[k], new Vector2(82, 82), Look.Ink); orb[k] = Img(a.uiBlob, bl, at[k], new Vector2(66, 66), Look.Of((Pigment)(k + 1))); preview[k] = Img(a.uiRing, bl, at[k], new Vector2(88, 88), Color.clear);
                for (int s = 0; s < 3; s++) pip[k, s] = Img(a.uiBlob, bl, at[k] + new Vector2((s - 1) * 15, -42), new Vector2(12, 12), Look.Ink);
                glyph[k] = Txt(bl, at[k], 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            }
            glyph[3] = Txt(bl, new Vector2(118, 146), 18, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);

            banner = Txt(ct, new Vector2(0, -190), 58, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); note = Txt(new Vector2(.5f, 0), new Vector2(0, 60), 21, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);
            var panel = Img(null, cc, Vector2.zero, new Vector2(820, 560), new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, .96f)); helpPanel = panel.gameObject; help = Txt(cc, Vector2.zero, 21, TextAnchor.UpperLeft, Look.Ink, FontStyle.Normal); help.rectTransform.sizeDelta = new Vector2(740, 500); help.transform.SetParent(helpPanel.transform, true); help.lineSpacing = 1.12f;
        }

        public void CaptureWith(Camera c) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = c; canvas.planeDistance = .5f; }

        Image Img(Texture2D t, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var i = new GameObject("i", typeof(Image)).GetComponent<Image>(); i.transform.SetParent(canvas.transform, false); if (t) i.sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f); i.color = c; i.raycastTarget = false; Place(i.rectTransform, anchor, pos, size); return i;
        }

        Image Fill(Texture2D t, Vector2 anchor, Vector2 pos, Vector2 size, Color c) { var i = Img(t, anchor, pos, size, c); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i; }

        Text Txt(Vector2 anchor, Vector2 pos, int size, TextAnchor align, Color c, FontStyle style)
        {
            var t = new GameObject("t", typeof(Text), typeof(Outline)).GetComponent<Text>(); t.transform.SetParent(canvas.transform, false); t.font = font; t.fontSize = size; t.alignment = align; t.color = c; t.fontStyle = style; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = t.GetComponent<Outline>(); o.effectColor = c.grayscale > .6f ? new Color(0, 0, 0, .6f) : new Color(1, .96f, .88f, .8f); o.effectDistance = Vector2.one * Mathf.Max(1, size / 28f); Place(t.rectTransform, anchor, pos, new Vector2(260, 60)); return t;
        }

        static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }

        public void Banner(string key, Color c) { banner.text = Loc.Get(key); banner.color = c; bannerT = 1.1f; }
        public void Note(string text) { note.text = text; noteT = 2.2f; }
        public void Hurt() => hurtT = 1;
        public void OrbPop(Pigment p) { if (p is Pigment.R or Pigment.G or Pigment.B) orbPop[(int)p - 1] = 1; }

        public void Update(Battle b, bool pad, string stat, float dt)
        {
            var h = b.Hero; float f = h.Hp / b.Data.Hero.hp; hp.fillAmount = f; hpLag.fillAmount = Mathf.MoveTowards(hpLag.fillAmount, f, dt * .4f);
            for (int k = 0; k < 3; k++) white[k].enabled = h.White > k;
            float inkLeft = h.Ink / (float)GameData.Ticks(b.Data.Hero.inkMs); ink.rectTransform.localScale = Vector3.one * (h.Ink > 0 ? .55f + .6f * inkLeft : 0);
            divine.fillAmount = h.Divine / (float)GameData.Ticks(b.Data.Hero.goddessMs);
            Dot(harmony[0], h.HarmonyA); Dot(harmony[1], h.HarmonyB);
            if (b.Combo != lastCombo) { if (b.Combo > lastCombo) hitPop = 1; lastCombo = b.Combo; }
            hitPop = Mathf.MoveTowards(hitPop, 0, dt * 7); bool show = b.Combo > 1; hits.enabled = hitsLabel.enabled = show; if (show) hits.text = b.Combo.ToString(); hits.rectTransform.localScale = Vector3.one * (1 + hitPop * .28f);
            kills.text = b.Kills + " " + Loc.Get("hud.ko"); stats.text = stat;
            for (int k = 0; k < 3; k++)
            {
                var p = (Pigment)(k + 1); int s = h.StepOf(p); orbPop[k] = Mathf.MoveTowards(orbPop[k], 0, dt * 6); orb[k].rectTransform.localScale = Vector3.one * (1 + orbPop[k] * .22f);
                orb[k].color = h.White > 0 && Input(h) ? Look.Of(Pigment.W) : h.Ink > 0 ? Look.Of(Pigment.K) : Look.Of(p);
                var mix = Pigments.Mix(h.LastPigment, p); preview[k].color = mix != p && h.Ink == 0 ? Look.Of(mix) : Color.clear;
                for (int q = 0; q < 3; q++) pip[k, q].color = q < s ? Look.Of(p) : q == s ? new Color(1, .97f, .9f) : Look.Ink;
                glyph[k].text = pad ? k == 0 ? "B" : k == 1 ? "A" : "X" : k == 0 ? "LMB" : k == 1 ? "RMB" : "Q"; glyph[k].fontSize = pad ? 26 : 18;
            }
            glyph[3].text = Loc.Get(pad ? "hud.jump.pad" : "hud.jump.key");
            help.text = Loc.Get(pad ? "help.pad" : "help.key");
            hurtT = Mathf.MoveTowards(hurtT, 0, dt * 3); hurt.color = new Color(.7f, .05f, .04f, hurtT * .22f);
            bannerT -= dt; banner.enabled = bannerT > 0; banner.rectTransform.localScale = Vector3.one * (1 + Mathf.Max(0, bannerT - .95f) * 3); noteT -= dt; note.enabled = noteT > 0;
            static void Dot(Image i, Pigment p) => i.color = p == Pigment.None ? new Color(0, 0, 0, .15f) : Look.Of(p);
        }

        public bool WhiteHeld; bool Input(Hero h) => WhiteHeld;
    }
}
