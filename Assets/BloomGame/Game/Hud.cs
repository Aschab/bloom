using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>Battle HUD. Laid out for 1280x800 and up.</summary>
    public sealed class Hud
    {
        readonly Ui ui;
        readonly Image hp, hpLag, ink, hurt, divine; readonly Image[] white = new Image[3], orb = new Image[3], preview = new Image[3]; readonly Image[] pip = new Image[3], buff = new Image[Pigments.Count];
        readonly Text hits, hitsLabel, kills, stats, banner, note, line, aim, aimSub, bossName; readonly Image bossBack, bossLag, bossHp, bossPoise, shade, plate, notePlate; readonly GameObject corner; readonly Card card; readonly Image[] mark = new Image[6]; readonly Text[] markText = new Text[6]; readonly Text[] glyph = new Text[4];
        readonly Image frame, wound, purseDrop; readonly Image[] recipe = new Image[3]; readonly Image thread; readonly Image[] spotBack = new Image[5], spotFill = new Image[5], calls = new Image[3], callBack = new Image[3]; readonly Image ban; readonly Text[] spotName = new Text[5]; readonly Spot[] spots = new Spot[5]; readonly float[] spotPop = new float[5], spotWas = new float[5]; readonly Text purse; float purseShown = -1, pursePop; readonly Image[] cue = new Image[3]; readonly Text[] cueText = new Text[3]; float woundT, focus, cueT;
        float mendT, hitPop, hurtT, bannerT, noteT, lineT, shadeT; int lastCombo; readonly float[] orbPop = new float[3];

        public Hud(ArtCatalog a)
        {
            ui = new Ui("HUD", 0);
            var tl = new Vector2(0, 1); var tr = Vector2.one; var bl = Vector2.zero; var ct = new Vector2(.5f, 1); var cc = new Vector2(.5f, .5f);

            frame = ui.Img(Edges(), cc, Vector2.zero, Vector2.zero, Color.clear); frame.rectTransform.anchorMin = Vector2.zero; frame.rectTransform.anchorMax = Vector2.one; hurt = ui.Img(frame.sprite.texture, cc, Vector2.zero, Vector2.zero, Color.clear); hurt.rectTransform.anchorMin = Vector2.zero; hurt.rectTransform.anchorMax = Vector2.one; wound = ui.Img(Crescent(), cc, Vector2.zero, new Vector2(560, 560), Color.clear);
            for (int k = 0; k < 3; k++) { cue[k] = ui.Img(a.uiBlob, bl, Vector2.zero, new Vector2(58, 58), Look.Ink); cueText[k] = ui.Txt(bl, Vector2.zero, 25, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold); }
            ui.Img(a.uiBar, tl, new Vector2(212, -44), new Vector2(380, 46), Look.Ink);
            hpLag = ui.Fill(a.uiBar, tl, new Vector2(212, -44), new Vector2(356, 28), new Color(.95f, .80f, .55f)); hp = ui.Fill(a.uiBar, tl, new Vector2(212, -44), new Vector2(356, 28), Look.Of(Pigment.R));
            for (int k = 0; k < 3; k++) { var back = ui.Img(null, tl, new Vector2(48 + k * 30, -84), new Vector2(19, 19), Look.Ink); back.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); white[k] = ui.Img(null, tl, new Vector2(48 + k * 30, -84), new Vector2(13, 13), Look.Of(Pigment.W)); white[k].rectTransform.localRotation = Quaternion.Euler(0, 0, 45); }
            ink = ui.Img(a.uiBlob, tl, new Vector2(160, -84), new Vector2(40, 40), Look.Of(Pigment.K)); divine = ui.Fill(a.uiBar, tl, new Vector2(212, -112), new Vector2(356, 12), new Color(.88f, .66f, .25f));

            hits = ui.Txt(tl, new Vector2(110, -190), 76, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); hitsLabel = ui.Txt(tl, new Vector2(110, -250), 22, TextAnchor.MiddleCenter, Look.Of(Pigment.R), FontStyle.BoldAndItalic); hitsLabel.text = Loc.Get("hud.hitlabel");
            kills = ui.Txt(tr, new Vector2(-150, -44), 34, TextAnchor.MiddleRight, Look.Ink, FontStyle.BoldAndItalic); stats = ui.Txt(tr, new Vector2(-150, -80), 15, TextAnchor.MiddleRight, new Color(.16f, .12f, .16f), FontStyle.Normal);

            purse = ui.Txt(tr, new Vector2(-184, -84), 24, TextAnchor.MiddleRight, Look.Ink, FontStyle.Bold); purseDrop = ui.Img(a.uiBlob, tr, new Vector2(-34, -84), new Vector2(26, 26), Look.Ink);

            // Orbs sit where the buttons are on the pad: blue left, yellow top, red right.
            var at = new[] { new Vector2(182, 108), new Vector2(118, 154), new Vector2(54, 108) };
            for (int k = 0; k < 3; k++)
            {
                ui.Img(a.uiBlob, bl, at[k], new Vector2(82, 82), Look.Ink); orb[k] = ui.Img(a.uiBlob, bl, at[k], new Vector2(66, 66), Look.Of(Pigments.Primaries[k])); preview[k] = ui.Img(a.uiRing, bl, at[k], new Vector2(88, 88), Color.clear);
                pip[k] = ui.Img(a.uiBlob, bl, new Vector2(254 + k * 38, 108), new Vector2(34, 34), Color.clear);
                glyph[k] = ui.Txt(bl, at[k], 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            }
            for (int k = 0; k < buff.Length; k++) buff[k] = ui.Img(a.uiBlob, tl, Vector2.zero, new Vector2(30, 30), Color.clear);
            glyph[3] = ui.Txt(bl, new Vector2(118, 58), 18, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);

            banner = ui.Txt(ct, new Vector2(0, -190), 58, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); notePlate = ui.Img(a.uiBar, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(400, 44), Look.Paper); note = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 60), 21, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);
plate = ui.Img(a.uiBar, new Vector2(.5f, 0), new Vector2(0, 118), new Vector2(700, 60), Look.Paper); line = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 118), 27, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Italic);
            aim = ui.Txt(ct, new Vector2(0, -38), 26, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); aimSub = ui.Txt(ct, new Vector2(0, -70), 21, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);
            for (int k = 0; k < 5; k++) { spotBack[k] = ui.Img(a.uiBlob, ct, Vector2.zero, new Vector2(40, 40), Look.Ink); spotFill[k] = ui.Fill(a.uiBlob, ct, Vector2.zero, new Vector2(31, 31), Color.clear); spotFill[k].fillMethod = Image.FillMethod.Vertical; spotName[k] = ui.Txt(ct, Vector2.zero, 15, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold); }
            for (int k = 0; k < 3; k++) { callBack[k] = ui.Img(a.uiBlob, bl, Vector2.zero, Vector2.one, Look.Ink); calls[k] = ui.Img(a.uiBlob, bl, Vector2.zero, Vector2.one, Color.clear); }
            ban = ui.Img(a.uiBar, bl, Vector2.zero, Vector2.one, Look.Ink); ban.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            bossName = ui.Txt(ct, new Vector2(0, -32), 26, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); bossBack = ui.Img(a.uiBar, ct, new Vector2(0, -64), new Vector2(480, 34), Look.Ink); bossLag = ui.Fill(a.uiBar, ct, new Vector2(0, -64), new Vector2(462, 20), new Color(.95f, .80f, .55f)); bossHp = ui.Fill(a.uiBar, ct, new Vector2(0, -64), new Vector2(462, 20), Look.Of(Pigment.R)); bossPoise = ui.Fill(a.uiBar, ct, new Vector2(0, -88), new Vector2(360, 9), new Color(.88f, .66f, .25f));
            for (int k = 0; k < mark.Length; k++) { mark[k] = ui.Img(a.uiBlob, bl, Vector2.zero, new Vector2(30, 30), Color.white); markText[k] = ui.Txt(bl, Vector2.zero, 16, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold); }
            for (int k = 0; k < 3; k++) recipe[k] = ui.Img(a.uiBlob, ct, new Vector2(0, -108), Vector2.one * 34, Color.clear);
            shade = ui.Img(null, cc, Vector2.zero, new Vector2(4000, 4000), Color.clear); thread = ui.Img(a.uiBar, bl, Vector2.zero, Vector2.one, Color.clear); card = new Card(ui, a);
        }

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Show(bool on) => ui.Show(on);

        public void Banner(string key, Color c, bool low = false) => Shout(Loc.Get(key), c, low);
        public void Shout(string text, Color c, bool low = false) { banner.rectTransform.anchoredPosition = new Vector2(0, low ? -585 : -190); banner.text = text; Ui.Tone(banner, c); bannerT = 1.1f; }
        public void Note(string text) { note.text = text; noteT = 2.2f; }
        public void Line(string key) { line.text = Loc.Get(key); lineT = 4.5f; }
        /// <summary>Red bristles at the edge and a crescent on the side the blow came from, in degrees clockwise from ahead.</summary>
        public void Hurt(float from) { hurtT = Store.Settings.flashes ? 1 : .35f; woundT = 1; wound.rectTransform.localRotation = Quaternion.Euler(0, 0, -from); }
        /// <summary>Ink closes in from the edges while time is slow.</summary>
        public void Focus(float f) => focus = f;
        public void Milestone() => hitPop = 2.2f;
        /// <summary>Life comes back: the bar turns gold for a moment.</summary>
        public void Mend() => mendT = 1;
        public void OrbPop(Pigment p) { if (p.Primary()) orbPop[p.Digit() - 1] = 1; }

        public void Update(Battle b, Controls c, string stat, float dt)
        {
            bool pad = c.Gamepad; var h = b.Hero; float f = h.Hp / h.MaxHp; hp.fillAmount = f; mendT = Mathf.MoveTowards(mendT, 0, dt * 2.6f); hp.color = Color.Lerp(Look.Of(Pigment.R), new Color(1, .80f, .36f), mendT); hp.rectTransform.localScale = new Vector3(1, 1 + .22f * mendT, 1); hpLag.fillAmount = Mathf.MoveTowards(hpLag.fillAmount, f, dt * .4f);
            for (int k = 0; k < 3; k++) white[k].enabled = h.White > k;
            float inkLeft = h.Ink / (float)GameData.Ticks(b.Data.Hero.inkMs); ink.rectTransform.localScale = Vector3.one * (h.Ink > 0 ? .55f + .6f * inkLeft : 0);
            divine.fillAmount = h.Divine / (float)GameData.Ticks(b.Data.Hero.goddessMs);
            if (b.Combo != lastCombo) { if (b.Combo > lastCombo) hitPop = 1; lastCombo = b.Combo; }
            hitPop = Mathf.MoveTowards(hitPop, 0, dt * 7); bool show = b.Combo > 1; hits.enabled = hitsLabel.enabled = show; if (show) hits.text = b.Combo.ToString(); hits.rectTransform.localScale = Vector3.one * (1 + hitPop * .28f);
            kills.text = b.Kills + " " + Loc.Get("hud.ko"); stats.text = stat;
            for (int k = 0; k < 3; k++)
            {
                var p = Pigments.Primaries[k]; orbPop[k] = Mathf.MoveTowards(orbPop[k], 0, dt * 6); orb[k].rectTransform.localScale = Vector3.one * (1 + orbPop[k] * .22f);
                orb[k].color = h.White > 0 && Input(h) ? Look.Of(Pigment.W) : h.Ink > 0 ? Look.Of(Pigment.K) : Look.Of(p);
                var mix = h.Preview(p); preview[k].color = mix != p && h.Ink == 0 ? Look.Of(mix) : Color.clear;
                int done = Pigments.Strokes(h.Phrase), digit = k < done ? h.Phrase >> 2 * (done - 1 - k) & 3 : 0; pip[k].color = digit > 0 ? Look.Of(Pigments.Primaries[digit - 1]) : new Color(0, 0, 0, .16f); pip[k].rectTransform.localScale = Vector3.one * (digit > 0 ? 1 : .6f);
                glyph[k].text = c.Label(p == Pigment.R ? "Red" : p == Pigment.Y ? "Yellow" : "Blue").Replace(" ", "\n"); glyph[k].fontSize = pad ? 26 : 15;
            }
            int shown = 0; float full = GameData.Ticks(b.Data.Buff.ms); for (int k = 1; k < buff.Length; k++) { float left = h.Buff[k] / full; buff[k].enabled = left > 0; if (left <= 0) continue; buff[k].color = Look.Of((Pigment)k); buff[k].rectTransform.anchoredPosition = new Vector2(48 + shown++ * 30, -138); buff[k].rectTransform.localScale = Vector3.one * (.35f + .65f * left); }
            glyph[3].text = c.Label("Jump");
            hurtT = Mathf.MoveTowards(hurtT, 0, dt * 3); hurt.color = new Color(.72f, .05f, .04f, hurtT * .62f); frame.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, focus * .80f); woundT = Mathf.MoveTowards(woundT, 0, dt * 1.7f); wound.color = new Color(.80f, .06f, .04f, Mathf.Clamp01(woundT * 2) * .9f); wound.rectTransform.localScale = Vector3.one * (1 + .12f * woundT * woundT);
            bannerT -= dt; banner.enabled = bannerT > 0; banner.rectTransform.localScale = Vector3.one * (1 + Mathf.Max(0, bannerT - .95f) * 3); noteT -= dt; note.enabled = notePlate.enabled = noteT > 0; if (note.enabled) { float a = Mathf.Clamp01(noteT * 3); note.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, a); notePlate.color = new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, a * .9f); notePlate.rectTransform.sizeDelta = new Vector2(note.preferredWidth * 1.2f + 60, 42); } lineT -= dt; line.enabled = lineT > 0 && !card.On; float seen = Mathf.Clamp01(lineT * 2); line.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, seen); plate.enabled = line.enabled; plate.color = new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, seen * .92f); if (line.enabled) plate.rectTransform.sizeDelta = new Vector2(line.preferredWidth * 1.25f + 90, 58); shade.color = new Color(.12f, .09f, .14f, shadeT * .34f);
            var boss = b.Boss is { Dead: false } o ? o : null; bossName.enabled = bossBack.enabled = bossLag.enabled = bossHp.enabled = bossPoise.enabled = boss != null; if (boss != null) { bossName.text = Loc.Get("name." + boss.Id); bossHp.fillAmount = boss.Share; bossLag.fillAmount = Mathf.MoveTowards(Mathf.Max(bossLag.fillAmount, boss.Share), boss.Share, dt * .25f); bossPoise.fillAmount = boss.Broken > 0 ? 0 : boss.Poise / boss.Def.poise; bossHp.color = boss.Broken > 0 ? Look.Of(Pigment.Y) : Look.Of(Pigment.R); } else bossLag.fillAmount = 1;
            }

        /// <summary>The ink that belongs to the player, counting up as drops arrive. Below zero hides it.</summary>
        public void Purse(float ink, float dt)
        {
            purse.enabled = purseDrop.enabled = ink >= 0; if (ink < 0) { purseShown = -1; return; } if (purseShown < 0) purseShown = ink; if (ink > purseShown + .5f) pursePop = 1; purseShown = Mathf.MoveTowards(purseShown, ink, dt * Mathf.Max(20, Mathf.Abs(ink - purseShown) * 4)); pursePop = Mathf.MoveTowards(pursePop, 0, dt * 5); purse.text = $"{purseShown:0}"; purseDrop.rectTransform.localScale = Vector3.one * (1 + .35f * pursePop);
        }

        /// <summary>The parts of a guardian that take colour, under its life, and the colours it shows above its head.</summary>
        public void Guardian(Boss b, Camera cam, float time, float dt)
        {
            bool on = b is { Dead: false, Dying: false }; int n = on ? b.Spots(spots) : 0;
            for (int k = 0; k < 5; k++)
            {
                bool show = k < n; spotBack[k].enabled = spotFill[k].enabled = spotName[k].enabled = show; if (!show) { spotWas[k] = -1; continue; } var s = spots[k]; if (spotWas[k] >= 0 && Mathf.Abs(s.Fill - spotWas[k]) > .01f) spotPop[k] = 1; spotWas[k] = s.Fill; spotPop[k] = Mathf.MoveTowards(spotPop[k], 0, dt * 4);
                var at = new Vector2((k - (n - 1) * .5f) * 84, -119); var c = s.Colour == Pigment.None ? Look.Paper : s.Colour == Pigment.K ? new Color(.45f, .42f, .47f) : Look.Of(s.Colour); float size = 1 + .4f * spotPop[k] + (s.Wanted ? .12f + .10f * Mathf.Sin(time * 7) : 0);
                spotBack[k].color = s.Gone ? new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, .30f) : Look.Ink; spotFill[k].color = s.Gone ? Color.clear : c; spotFill[k].fillAmount = .08f + .92f * s.Fill; spotBack[k].rectTransform.anchoredPosition = spotFill[k].rectTransform.anchoredPosition = at; spotBack[k].rectTransform.localScale = spotFill[k].rectTransform.localScale = Vector3.one * size;
                spotName[k].text = Loc.Get("spot." + s.Name); spotName[k].rectTransform.anchoredPosition = at + new Vector2(0, -29); var ink = Look.Ink; ink.a = s.Gone ? .4f : 1; spotName[k].color = ink; if (s.Wanted && !s.Colour.Primary()) Recipe(s.Colour, at + new Vector2(76, 0), 24);
            }
            int m = on ? b.Calls.Count : 0; var head = b is General ? b.Pos + Vector3.up * 5.1f : b is Serpent && b.Body.Count > 0 ? (Vector3)b.Body[0] + Vector3.up * 2.7f : b != null ? b.Pos + Vector3.up * 8 : default; var v = cam.WorldToViewportPoint(head); if (v.z < 0) m = 0; var mid = new Vector2(Mathf.Clamp(v.x, .10f, .90f), Mathf.Clamp(v.y, .20f, .63f)) * ui.Size; int next = 0; while (next < 3 && next < m && b.Met[next]) next++;
            for (int k = 0; k < 3; k++)
            {
                bool show = k < m; calls[k].enabled = callBack[k].enabled = show; if (!show) continue; bool met = b.Met[k]; float big = (met ? 34 : k == next && m > 1 ? 66 + 6 * Mathf.Sin(time * 9) : 60) * (b.Forbids ? .9f : 1); var at = mid + new Vector2((k - (m - 1) * .5f) * 74, 0); callBack[k].rectTransform.anchoredPosition = calls[k].rectTransform.anchoredPosition = at; callBack[k].rectTransform.sizeDelta = Vector2.one * (big + 14); calls[k].rectTransform.sizeDelta = Vector2.one * big; var c = Look.Of(b.Calls[k]); c.a = met ? .35f : 1; calls[k].color = c; callBack[k].color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, met ? .3f : 1);
            }
            ban.enabled = m > 0 && b.Forbids; if (ban.enabled) Ui.Place(ban.rectTransform, Vector2.zero, mid, new Vector2(92, 15)); if (m == 1 && !b.Forbids && !b.Calls[0].Primary()) Recipe(b.Calls[0], new Vector2(mid.x - ui.Size.x * .5f, mid.y - ui.Size.y - 52), 26);
        }

        /// <summary>The button to press right now, beside the girl: dodge or jump as a blow arrives, any colour while the brush holds black ink.</summary>
        public void Prompt(Battle b, Controls c, Camera cam, Vector3 hero, bool on, float dt)
        {
            Threat now = default; bool near = false; var h = b.Hero; on &= Store.Settings.hints && h.Mode is HeroMode.Free or HeroMode.Strike && on; if (on) foreach (var t in b.Threats) if (t.Sure && t.Left is > 1 and <= Battle.CueTicks + 5 && (!near || t.Left < now.Left)) { now = t; near = true; }
            bool black = on && !near && h.Ink > 0 && h.Mode == HeroMode.Free; cueT = near || black ? Mathf.MoveTowards(cueT, 1, dt * 10) : 0; var v = cam.WorldToViewportPoint(hero + Vector3.up * 2.25f); var at = new Vector2(v.x, v.y) * ui.Size;
            for (int k = 0; k < 3; k++)
            {
                bool show = cueT > 0 && v.z > 0 && (black || near && k == 1); cue[k].enabled = cueText[k].enabled = show; if (!show) continue;
                string s = near ? c.Label(now.Low ? "Jump" : "Dodge") : c.Label(k == 0 ? "Blue" : k == 1 ? "Yellow" : "Red").Replace(" ", "\n"); bool ball = s.Length <= 2; float pop = near ? Mathf.Lerp(1.5f, 1, cueT) * (now.Left <= Battle.CueTicks ? 1.18f : .85f) : Mathf.Lerp(.4f, .74f, cueT); var p = at + new Vector2(near ? 0 : (k - 1) * (ball ? 48 : 74), near ? 26 : k == 1 ? 6 : 22);
                cue[k].color = near ? now.Left <= Battle.CueTicks ? now.Low ? new Color(.86f, .45f, .05f) : new Color(.80f, .10f, .07f) : Look.Ink : Look.Of(Pigment.K); cue[k].rectTransform.anchoredPosition = cueText[k].rectTransform.anchoredPosition = p; cue[k].rectTransform.sizeDelta = new Vector2(ball ? 58 : 92, 58) * pop; cueText[k].text = s; cueText[k].fontSize = Mathf.RoundToInt((ball ? 25 : s.Contains('\n') ? 15 : 20) * pop);
            }
        }

        /// <summary>Bristles of a wide brush coming in from every side.</summary>
        static Texture2D Edges()
        {
            const int w = 320, h = 200; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var p = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float u = (x + .5f) / w * 2 - 1, v = (y + .5f) / h * 2 - 1, a = Mathf.Atan2(v, u), r = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 3) + Mathf.Pow(Mathf.Abs(v), 3), 1 / 3f), n = Mathf.PerlinNoise(Mathf.Cos(a) * 16 + 40, Mathf.Sin(a) * 16 + 40) * .6f + Mathf.PerlinNoise(Mathf.Cos(a) * 47 + 90, Mathf.Sin(a) * 47 + 90) * .4f;
                p[y * w + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.70f + n * .42f, 1.12f + n * .12f, r))));
            }
            t.SetPixels32(p); t.Apply(); return t;
        }

        static Texture2D Crescent()
        {
            const int n = 256; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var p = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1, a = Mathf.Abs(Mathf.Atan2(u, v)) / .62f, r = Mathf.Sqrt(u * u + v * v), wide = .15f * Mathf.Clamp01(1 - a * a), rough = Mathf.PerlinNoise(x * .16f, y * .16f) * .03f; p[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01((wide - Mathf.Abs(r - .82f) - rough) * 40)));
            }
            t.SetPixels32(p); t.Apply(); return t;
        }

        /// <summary>The colours to press, as drops of paint under the aim.</summary>
        void Recipe(Pigment p, Vector2 at = default, float size = 34)
        {
            if (at == default) at = new Vector2(0, -108); string s = p == Pigment.None ? "" : p.Recipe(); for (int k = 0; k < 3; k++) { recipe[k].enabled = k < s.Length; if (k >= s.Length) continue; recipe[k].color = Look.Of(Pigments.Parse(s[k].ToString())); recipe[k].rectTransform.sizeDelta = Vector2.one * size; recipe[k].rectTransform.anchoredPosition = at + new Vector2((k - (s.Length - 1) * .5f) * size * 1.18f, 0); }
        }

        /// <summary>What to do next, with an arrow of ink towards every open place.</summary>
        public void Guide(Chapter c, Battle b, Camera cam)
        {
            foreach (var m in mark) m.enabled = false; foreach (var m in markText) m.enabled = false; Recipe(Pigment.None); aim.enabled = aimSub.enabled = c is { Finished: false } && b.Boss is not { Dead: false }; if (!aim.enabled) return;
            var now = c.Active; string sub = ""; aim.text = now is { State: SiteState.Waiting } ? Loc.Get("aim.pour").Replace("{colour}", Loc.Get("colour." + now.Pigment)) : now is { Def: { kind: "well" } } ? Loc.Get("aim.waves") : !c.Arrived ? Loc.Get("aim.arrive") : c["bridge"].State != SiteState.Done ? c["bridge"].State == SiteState.Hidden ? Loc.Get("aim.banners").Replace("{count}", c.Count("banner").ToString()) : Loc.Get("map.bridge") : c["river"].State == SiteState.Open ? Loc.Get("map.river") : c.Wells < c.Def.wellsNeeded ? Loc.Get("map.wells").Replace("{count}", c.Wells.ToString()) : c.Count("tree") < c.Def.treesNeeded ? Loc.Get("aim.trees").Replace("{count}", c.Count("tree").ToString()) : Loc.Get("map.lake");
            Site easel = null; foreach (var s in c.Sites) if (s.Thirsty && (s.Pos - b.Hero.Pos).magnitude < s.Def.radius + 5) easel = s; if (easel != null) { if (easel.Canvas) aim.text = Loc.Get("aim." + easel.Def.kind).Replace("{colour}", Loc.Get("colour." + easel.Pigment)); Recipe(easel.Pigment); }
            if (now is { State: SiteState.Fighting, Def: { kind: "well" } }) sub = $"{now.Wave} / {c.Def.waves.Length}      {Loc.Get("aim.left")} {now.Left}"; else if (now is { State: SiteState.Waiting }) sub = $"{now.Hold * 100:0}%"; else if (easel != null) sub = $"{easel.Hold * 100:0}%"; aimSub.text = sub; if (now != null && now.State == SiteState.Fighting) return;
            var size = ui.Size; int n = 0;
            foreach (var s in c.Sites)
            {
                if (s.State is not (SiteState.Open or SiteState.Waiting) || n >= mark.Length) continue; var d = s.Pos - b.Hero.Pos; d.y = 0; if (d.magnitude < s.Def.radius) continue;
                var v = cam.WorldToViewportPoint(s.Pos + Vector3.up * 5); var at = new Vector2(v.x - .5f, v.y - .5f); if (v.z < 0) at = -at * 9; float over = Mathf.Max(Mathf.Abs(at.x) / .44f, Mathf.Abs(at.y) / .36f); if (over > 1) at /= over; at = (at + Vector2.one * .5f) * size;
                mark[n].enabled = markText[n].enabled = true; mark[n].color = FxView.Tint(s); mark[n].rectTransform.anchoredPosition = at; markText[n].rectTransform.anchoredPosition = at + Vector2.down * 26; markText[n].text = $"{d.magnitude:0} m"; n++;
            }
        }

        static readonly System.Collections.Generic.Dictionary<string, string> keys = new() { ["move"] = "Move", ["look"] = "Look", ["red"] = "Red", ["yellow"] = "Yellow", ["blue"] = "Blue", ["mix"] = "Red Yellow", ["third"] = "Red Blue Blue", ["harmony"] = "Red Yellow Blue", ["white"] = "White+ Red", ["mend"] = "White+ Red", ["jump"] = "Jump Red", ["dodge"] = "Dodge", ["black"] = "Move Red", ["surf"] = "Dodge+ Move", ["goddess"] = "Goddess" };

        static string Keys(string id) => keys.TryGetValue(id, out var k) ? k : "";

        /// <summary>What Tabi says, with a thread of ink to wherever Tabi is. While the world is stopped the scene dims and the buttons pulse.</summary>
        public void Teach(Teacher t, Controls c, Vector3 tabi, float dt)
        {
            shadeT = Mathf.MoveTowards(shadeT, t is { Frozen: true } ? 1 : 0, dt * 6); thread.enabled = false; bool good = t is { Now: null, Tip: null, Learned: not null }; if (t == null || t.Now == null && t.Tip == null && !good) { card.Hide(); return; }
            if (good) card.Show(Keys(t.Learned), Loc.Get("learn." + t.Learned), Loc.Get("learn.good"), 1, c, false, true, false, .8f);
            else if (t.Tip != null) card.Show("", Loc.Get("tip.title"), c.Fill(Loc.Get(t.Tip)), -1, c, false, false, false, .86f);
            else { string id = t.Now.Id; card.Show(Keys(id), Loc.Get("learn." + id), c.Fill(Loc.Get("learn." + id + ".text")), t.Now.Tell > 0 ? -1 : t.Progress, c, t.Frozen, false, t.Frozen, t.Frozen ? 1 : .86f); }
            card.Foot(""); if (good || tabi.z < 0 || tabi.x is < .02f or > .98f || tabi.y is < .02f or > .98f) return; var from = card.Edge(ui.Size, tabi); var to = new Vector2(tabi.x, tabi.y) * ui.Size; var d = to - from; if (d.magnitude < 60) return; to -= d.normalized * 34; d = to - from;
            thread.enabled = true; thread.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, .62f); Ui.Place(thread.rectTransform, Vector2.zero, (from + to) * .5f, new Vector2(d.magnitude, 5)); thread.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>The choice of the last colour against a boss.</summary>
        public void Final(Battle b, Controls c) { shadeT = 1; thread.enabled = false; card.Show("Red Yellow Blue", Loc.Get("hud.final"), Loc.Get("final.text"), b.FinaleLeft, c, true, false, false, 1); card.Foot(""); }

        sealed class Card
        {
            readonly Image edge, back, track, fill; readonly Text title, text, foot; readonly Image[] key = new Image[4]; readonly Text[] name = new Text[4]; readonly RectTransform root; readonly Sprite round, flat;
            public bool On => edge.enabled; float high; bool top;
            /// <summary>Where a thread towards a point of the view leaves the card.</summary>
            public Vector2 Edge(Vector2 screen, Vector2 view) => new Vector2(screen.x * .5f + Mathf.Clamp((view.x - .5f) * screen.x, -240, 240) * root.localScale.x, (top ? screen.y - 140 : root.anchoredPosition.y) + (top ? -1 : 1) * high * .5f * root.localScale.y);

            public Card(Ui ui, ArtCatalog a)
            {
                root = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(ui.Root, false); var c = new Vector2(.5f, .5f); edge = ui.Img(null, c, Vector2.zero, new Vector2(620, 216), Look.Ink); back = ui.Img(null, c, Vector2.zero, new Vector2(612, 208), Look.Paper); track = ui.Img(null, c, new Vector2(0, -70), new Vector2(570, 5), new Color(0, 0, 0, .15f)); fill = ui.Fill(a.uiBar, c, new Vector2(0, -70), new Vector2(570, 12), Look.Of(Pigment.R));
                for (int k = 0; k < 4; k++) { key[k] = ui.Img(a.uiBlob, c, Vector2.zero, Vector2.one, Look.Ink); name[k] = ui.Txt(c, Vector2.zero, 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold); }
                round = key[0].sprite; flat = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * .5f); title = ui.Txt(c, new Vector2(0, 20), 29, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); text = ui.Para(c, new Vector2(0, -28), new Vector2(580, 60), 22, TextAnchor.MiddleCenter, Look.Ink); foot = ui.Txt(c, new Vector2(0, -89), 18, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Normal); foreach (var t in new Component[] { edge, back, track, fill, title, text, foot }) t.transform.SetParent(root, false); for (int k = 0; k < 4; k++) { key[k].transform.SetParent(root, false); name[k].transform.SetParent(root, false); } Hide();
            }

            public void Hide() { edge.enabled = back.enabled = track.enabled = fill.enabled = title.enabled = text.enabled = foot.enabled = false; for (int k = 0; k < 4; k++) key[k].enabled = name[k].enabled = false; }
            public void Foot(string s) { foot.enabled = s != ""; foot.text = s; }

            public void Show(string list, string head, string body, float progress, Controls c, bool pulse, bool good, bool onTop, float size)
            {
                bool keyed = list != ""; high = keyed ? 216 : 150; top = onTop; root.localScale = Vector3.one * size; Ui.Place(root, new Vector2(.5f, top ? 1 : 0), new Vector2(0, top ? -140 : 30 + high * .5f * size), Vector2.zero);
                edge.rectTransform.sizeDelta = new Vector2(620, high); back.rectTransform.sizeDelta = new Vector2(612, high - 8); title.rectTransform.anchoredPosition = new Vector2(0, keyed ? 20 : 44); text.rectTransform.anchoredPosition = new Vector2(0, keyed ? -28 : -12); track.rectTransform.anchoredPosition = fill.rectTransform.anchoredPosition = new Vector2(0, keyed ? -86 : -62);
                edge.enabled = back.enabled = title.enabled = text.enabled = true; track.enabled = fill.enabled = progress >= 0; title.text = head; text.text = body; title.color = good ? Look.Of(Pigment.G) : Look.Ink; fill.fillAmount = progress; fill.color = good ? Look.Of(Pigment.G) : Look.Of(Pigment.R);
                var parts = keyed ? list.Split(' ') : System.Array.Empty<string>(); float beat = pulse ? 1 + .09f * Mathf.Sin(Time.unscaledTime * 7) : 1, total = 0; for (int k = 0; k < parts.Length; k++) total += Wide(parts[k]) + 14; float x = -total * .5f;
                for (int k = 0; k < 4; k++)
                {
                    bool on = k < parts.Length; key[k].enabled = name[k].enabled = on; if (!on) continue; string a = parts[k].TrimEnd('+'), s = c.Label(a); float w = Wide(parts[k]); bool ball = c.Gamepad && s.Length == 1; key[k].sprite = ball ? round : flat;
                    key[k].color = a switch { "Red" => Look.Of(Pigment.R), "Yellow" => Look.Of(Pigment.Y), "Blue" => Look.Of(Pigment.B), _ => Look.Ink }; Ui.Place(key[k].rectTransform, new Vector2(.5f, .5f), new Vector2(x + w * .5f + 7, 68), new Vector2(ball ? 56 : w, ball ? 56 : 42) * beat); Ui.Place(name[k].rectTransform, new Vector2(.5f, .5f), new Vector2(x + w * .5f + 7, 68), new Vector2(w, 50)); name[k].text = s; name[k].fontSize = ball ? 28 : 21; x += w + 14;
                }
                float Wide(string p) { string s = c.Label(p.TrimEnd('+')); return c.Gamepad && s.Length == 1 ? 62 : 34 + s.Length * 12.5f; }
            }
        }

        public bool WhiteHeld; bool Input(Hero h) => WhiteHeld;
    }
}
