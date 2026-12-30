using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>Battle HUD. Laid out for 1280x800 and up.</summary>
    public sealed class Hud
    {
        readonly Ui ui;
        readonly Image hp, hpLag, ink, hurt, divine, divineBack; readonly Text ready, divineName, divineText; readonly Image[] white = new Image[3], orb = new Image[3], preview = new Image[3]; readonly Image[] pip = new Image[3], buff = new Image[Pigments.Count];
        readonly Text hits, hitsLabel, kills, stats, banner, note, line, aim, aimSub, bossName; readonly Image bossBack, bossLag, bossHp, bossPoise, shade, plate, notePlate; readonly Card card; readonly LessonCard lesson; readonly Text[] glyph = new Text[4];
        readonly Image frame, wound, purseDrop; readonly Image[] recipe = new Image[3]; readonly Image thread; readonly Image[] spotBack = new Image[5], spotFill = new Image[5], calls = new Image[3], callBack = new Image[3]; readonly Image ban; readonly Text[] spotName = new Text[5]; readonly Spot[] spots = new Spot[5]; readonly float[] spotPop = new float[5], spotWas = new float[5]; readonly Text purse; float purseShown = -1, pursePop; readonly Image[] cue = new Image[3]; readonly Text[] cueText = new Text[3]; float woundT, focus, cueT;
        float mendT, hitPop, hurtT, bannerT, noteT, lineT, shadeT, aimT; string aimed = ""; int lastCombo; readonly float[] orbPop = new float[3];

        public Hud(ArtCatalog a)
        {
            ui = new Ui("HUD", 0);
            var tl = new Vector2(0, 1); var tr = Vector2.one; var bl = Vector2.zero; var ct = new Vector2(.5f, 1); var cc = new Vector2(.5f, .5f);

            frame = ui.Img(Edges(), cc, Vector2.zero, Vector2.zero, Color.clear); frame.rectTransform.anchorMin = Vector2.zero; frame.rectTransform.anchorMax = Vector2.one; hurt = ui.Img(frame.sprite.texture, cc, Vector2.zero, Vector2.zero, Color.clear); hurt.rectTransform.anchorMin = Vector2.zero; hurt.rectTransform.anchorMax = Vector2.one; wound = ui.Img(Crescent(), cc, Vector2.zero, new Vector2(560, 560), Color.clear);
            for (int k = 0; k < 3; k++) { cue[k] = ui.Img(a.uiBlob, bl, Vector2.zero, new Vector2(58, 58), Look.Ink); cueText[k] = ui.Txt(bl, Vector2.zero, 25, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold); }
            int from = ui.Root.childCount; ui.Img(a.uiBar, tl, new Vector2(212, -44), new Vector2(380, 46), Look.Ink);
            hpLag = ui.Fill(a.uiBar, tl, new Vector2(212, -44), new Vector2(356, 28), new Color(.95f, .80f, .55f)); hp = ui.Fill(a.uiBar, tl, new Vector2(212, -44), new Vector2(356, 28), Look.Of(Pigment.R));
            for (int k = 0; k < 3; k++) { var back = ui.Img(null, tl, new Vector2(48 + k * 30, -84), new Vector2(19, 19), Look.Ink); back.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); white[k] = ui.Img(null, tl, new Vector2(48 + k * 30, -84), new Vector2(13, 13), Look.Of(Pigment.W)); white[k].rectTransform.localRotation = Quaternion.Euler(0, 0, 45); }
            ink = ui.Img(a.uiBlob, tl, new Vector2(160, -84), new Vector2(40, 40), Look.Of(Pigment.K)); ready = ui.Txt(tl, new Vector2(300, -84), 20, TextAnchor.MiddleCenter, new Color(.62f, .42f, .10f), FontStyle.BoldAndItalic);
            life = Gather(from); var low = new Vector2(.5f, 0); divineBack = ui.Img(a.uiBar, low, new Vector2(0, 168), new Vector2(560, 42), Look.Ink); divine = ui.Fill(a.uiBar, low, new Vector2(0, 168), new Vector2(536, 25), new Color(1, .80f, .36f)); divineName = ui.Txt(low, new Vector2(0, 207), 34, TextAnchor.MiddleCenter, new Color(.62f, .42f, .10f), FontStyle.BoldAndItalic); divineText = ui.Txt(low, new Vector2(0, 133), 20, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);

            from = ui.Root.childCount; hits = ui.Txt(tl, new Vector2(110, -190), 76, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); hitsLabel = ui.Txt(tl, new Vector2(110, -250), 22, TextAnchor.MiddleCenter, Look.Of(Pigment.R), FontStyle.BoldAndItalic); hitsLabel.text = Loc.Get("hud.hitlabel");
            kills = ui.Txt(tr, new Vector2(-150, -44), 34, TextAnchor.MiddleRight, Look.Ink, FontStyle.BoldAndItalic); stats = ui.Txt(tr, new Vector2(-150, -80), 15, TextAnchor.MiddleRight, new Color(.16f, .12f, .16f), FontStyle.Normal);

            purse = ui.Txt(tr, new Vector2(-184, -84), 24, TextAnchor.MiddleRight, Look.Ink, FontStyle.Bold); purseDrop = ui.Img(a.uiBlob, tr, new Vector2(-34, -84), new Vector2(26, 26), Look.Ink);

            count = Gather(from);
            // Orbs sit where the buttons are on the pad: blue left, yellow top, red right.
            var at = new[] { new Vector2(182, 108), new Vector2(118, 154), new Vector2(54, 108) };
            for (int k = 0; k < 3; k++)
            {
                from = ui.Root.childCount; ui.Img(a.uiBlob, bl, at[k], new Vector2(82, 82), Look.Ink); orb[k] = ui.Img(a.uiBlob, bl, at[k], new Vector2(66, 66), Look.Of(Pigments.Primaries[k])); preview[k] = ui.Img(a.uiRing, bl, at[k], new Vector2(88, 88), Color.clear);
                pip[k] = ui.Img(a.uiBlob, bl, new Vector2(254 + k * 38, 108), new Vector2(34, 34), Color.clear);
                glyph[k] = ui.Txt(bl, at[k], 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold); orbs[k] = Gather(from);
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
            for (int k = 0; k < 3; k++) recipe[k] = ui.Img(a.uiBlob, ct, new Vector2(0, -108), Vector2.one * 34, Color.clear);
            shade = ui.Img(null, cc, Vector2.zero, new Vector2(4000, 4000), Color.clear); thread = ui.Img(a.uiBar, bl, Vector2.zero, Vector2.one, Color.clear); card = new Card(ui, a); lesson = new LessonCard(ui, a);
        }

        bool whole = true; readonly GameObject life, count; readonly GameObject[] orbs = new GameObject[3];
        /// <summary>Puts everything made since then into one group that can be hidden.</summary>
        GameObject Gather(int from)
        {
            var g = new GameObject("Group", typeof(RectTransform)).GetComponent<RectTransform>(); int n = ui.Root.childCount - from; g.SetParent(ui.Root, false); g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.offsetMin = g.offsetMax = Vector2.zero; for (int k = 0; k < n; k++) ui.Root.GetChild(from).SetParent(g, false); return g.gameObject;
        }

        /// <summary>The prologue shows only what she has: her life, each colour (bits: red, yellow, blue), the score.</summary>
        public void Dress(bool hp, int colours, bool score) { whole = score; life.SetActive(hp); count.SetActive(score); for (int k = 0; k < 3; k++) orbs[k].SetActive((colours >> (Pigments.Primaries[k] switch { Pigment.R => 0, Pigment.Y => 1, _ => 2 }) & 1) != 0); glyph[3].enabled = colours == 7; }

        public void Dispose() => lesson.Dispose();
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
            bool full3 = h.White >= b.Data.Hero.whiteMax && h.Divine == 0; float glow = .5f + .5f * Mathf.Sin(Time.unscaledTime * 6); for (int k = 0; k < 3; k++) { white[k].enabled = h.White > k; white[k].color = full3 ? Color.Lerp(Look.Of(Pigment.W), new Color(1, .80f, .36f), glow) : Look.Of(Pigment.W); white[k].rectTransform.localScale = Vector3.one * (full3 ? 1.1f + .25f * glow : 1); }
            ready.enabled = full3 && whole; if (full3) { ready.text = c.Label("Goddess") + "  " + Loc.Get("name.goddess"); ready.rectTransform.localScale = Vector3.one * (1 + .05f * glow); }
            float inkLeft = h.Ink / (float)GameData.Ticks(b.Data.Hero.inkMs); ink.rectTransform.localScale = Vector3.one * (h.Ink > 0 ? .55f + .6f * inkLeft : 0);
            bool her = h.Divine > 0; divine.enabled = divineBack.enabled = divineName.enabled = divineText.enabled = her; if (her) { float left = h.Divine / (float)GameData.Ticks(b.Data.Hero.goddessMs); divine.fillAmount = left; divineName.text = Loc.Get("name.goddess") + "  " + Mathf.CeilToInt(h.Divine / 60f); divineText.text = Loc.Get("goddess.gifts"); if (h.Divine < 180) divineName.rectTransform.localScale = Vector3.one * (1 + .12f * Mathf.Abs(Mathf.Sin(h.Divine * .105f))); else divineName.rectTransform.localScale = Vector3.one; }
            if (b.Combo != lastCombo) { if (b.Combo > lastCombo) hitPop = 1; lastCombo = b.Combo; }
            hitPop = Mathf.MoveTowards(hitPop, 0, dt * 7); bool show = b.Combo > 1; hits.enabled = hitsLabel.enabled = show; if (show) hits.text = b.Combo.ToString(); hits.rectTransform.localScale = Vector3.one * (1 + hitPop * .28f);
            kills.text = b.Kills + " " + Loc.Get("hud.ko"); stats.text = stat;
            for (int k = 0; k < 3; k++)
            {
                var p = Pigments.Primaries[k]; orbPop[k] = Mathf.MoveTowards(orbPop[k], 0, dt * 6); orb[k].rectTransform.localScale = Vector3.one * (1 + orbPop[k] * .22f);
                orb[k].color = h.White > 0 && Input(h) ? Look.Of(Pigment.W) : h.Ink > 0 ? Look.Of(Pigment.K) : h.Divine > 0 ? Color.Lerp(Look.Of(p), new Color(1, .88f, .56f), .35f + .35f * glow) : Look.Of(p);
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

        /// <summary>What the chapter asks for now.</summary>
        public static string Aim(Chapter c)
        {
            var now = c.Active; if (now is { State: SiteState.Waiting }) return Loc.Get("aim.pour").Replace("{colour}", Loc.Get("colour." + now.Pigment)); if (now is { Def: { kind: "well" } }) return Loc.Get("aim.waves");
            return !c.Arrived ? Loc.Get("aim.arrive") : c.Ready ? Loc.Get("aim." + c.Gate.Def.kind) : Loc.Get("aim." + c.Def.quest + "s").Replace("{count}", c.Done.ToString()).Replace("{all}", c.Def.needed.ToString());
        }

        /// <summary>What to look for on the way there.</summary>
        public static string Clue(Chapter c) => c.Active != null || !c.Arrived ? "" : Loc.Get("aim." + (c.Ready ? c.Gate.Def.kind : c.Def.quest + "s") + ".hint");

        /// <summary>Says what to do when that changes, then leaves the screen to the land: where it is, the player finds by looking.</summary>
        public void Guide(Chapter c, Battle b, float dt)
        {
            Recipe(Pigment.None); aim.enabled = aimSub.enabled = false; if (c is not { Finished: false } || b.Boss is { Dead: false }) return; var now = c.Active; string say = Aim(c), sub = Clue(c); if (say != aimed) { aimed = say; aimT = 9; } aimT -= dt;
            Site easel = null; foreach (var s in c.Sites) if (s.Thirsty && !s.Find && (s.Pos - b.Hero.Pos).magnitude < s.Def.radius + 5) easel = s; if (easel != null) { if (easel.Canvas) say = Loc.Get("aim." + easel.Def.kind).Replace("{colour}", Loc.Get("colour." + easel.Pigment)); Recipe(easel.Pigment); }
            if (now is { State: SiteState.Fighting }) sub = $"{now.Wave} / {c.Def.waves.Length}      {Loc.Get("aim.left")} {now.Left}"; else if ((now ?? easel) is { } open) sub = $"{open.Hold * 100:0}%";
            bool stays = now != null || easel != null; if (!stays && aimT <= 0) return; aim.enabled = aimSub.enabled = true; aim.text = say; aimSub.text = sub; aim.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, stays ? 1 : Mathf.Clamp01(aimT));
        }

        static readonly System.Collections.Generic.Dictionary<string, string> keys = new()
        {
            ["move"] = "Move Look", ["strokes"] = "Red Yellow Blue", ["mix"] = "Red Yellow", ["third"] = "Red Blue Blue", ["harmony"] = "Red Yellow Blue", ["white"] = "White+ Red", ["jump"] = "Jump Red", ["dodge"] = "Dodge", ["black"] = "Move Red", ["surf"] = "Dodge+ Move", ["goddess"] = "Goddess",
            ["tip.general.slash"] = "Dodge", ["tip.general.double"] = "Dodge", ["tip.general.leap"] = "Dodge", ["tip.general.answer"] = "Dodge", ["tip.serpent.tail"] = "Jump", ["tip.serpent.coil"] = "Jump", ["tip.serpent.mirror"] = "Dodge", ["tip.wolf.paw"] = "Dodge", ["tip.wolf.sweep"] = "Jump", ["tip.wolf.bite"] = "Dodge", ["tip.wolf.lanes"] = "Dodge", ["tip.wolf.reflection"] = "Dodge", ["tip.wolf.heart"] = "Red Yellow Blue"
        };

        static string Keys(string id) => keys.TryGetValue(id, out var k) ? k : "";

        /// <summary>The card of a new lesson. True when it has been read.</summary>
        public bool Lecture(Teacher t, Controls c, float dt)
        {
            string id = t.Tip ?? t.Now.Id; bool tip = t.Tip != null; card.Hide(); thread.enabled = false; shadeT = Mathf.MoveTowards(shadeT, 1.5f, dt * 8); return lesson.Show(id, Loc.Get(tip ? id.Replace("tip.", "tip.title.") : "learn." + id), c.Fill(Loc.Get(tip ? id : "learn." + id + ".text")), Keys(id), c, dt);
        }

        /// <summary>What Tabi reminds of while the player tries it, with a thread of ink to wherever Tabi is. While the world waits for a button the scene dims and the buttons pulse.</summary>
        public void Teach(Teacher t, Controls c, Vector3 tabi, float dt)
        {
            if (lesson.Open && t is not { Reading: true }) lesson.Hide(); if (t is { Reading: true }) return;
            shadeT = Mathf.MoveTowards(shadeT, t is { Holding: true } ? 1 : 0, dt * 6); thread.enabled = false; bool good = t is { Now: null, Tip: null, Learned: not null }; if (t == null || t.Now == null && t.Tip == null && !good) { card.Hide(); return; }
            if (good) card.Show(Keys(t.Learned), Loc.Get("learn." + t.Learned), Loc.Get("learn.good"), 1, c, _ => 0, true, false, .8f);
            else if (t.Tip != null) card.Show("", Loc.Get(t.Tip.Replace("tip.", "tip.title.")), c.Fill(Loc.Get(t.Tip)), -1, c, _ => 0, false, false, .86f);
            else { string id = t.Now.Id; float beat = .5f + .5f * Mathf.Sin(Time.unscaledTime * 9); card.Show(Keys(id), Loc.Get("learn." + id), Loc.Get("learn." + id + ".try"), t.Progress, c, k => id == "strokes" ? (t.Tried >> k & 1) : t.Holding ? beat : 0, false, t.Holding, t.Holding ? 1 : .8f); }
            card.Foot(""); if (good || tabi.z < 0 || tabi.x is < .02f or > .98f || tabi.y is < .02f or > .98f) return; var from = card.Edge(ui.Size, tabi); var to = new Vector2(tabi.x, tabi.y) * ui.Size; var d = to - from; if (d.magnitude < 60) return; to -= d.normalized * 34; d = to - from;
            thread.enabled = true; thread.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, .62f); Ui.Place(thread.rectTransform, Vector2.zero, (from + to) * .5f, new Vector2(d.magnitude, 5)); thread.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>The choice of the last colour against a boss.</summary>
        public void Final(Battle b, Controls c) { shadeT = 1; thread.enabled = false; float beat = .5f + .5f * Mathf.Sin(Time.unscaledTime * 9); card.Show("Red Yellow Blue", Loc.Get("hud.final"), Loc.Get("final.text"), b.FinaleLeft, c, _ => beat, false, false, 1); card.Foot(""); }

        sealed class Card
        {
            readonly Image edge, back, track, fill; readonly Text title, text, foot; readonly KeyRow keys; readonly RectTransform root;
            public bool On => edge.enabled; float high; bool top;
            /// <summary>Where a thread towards a point of the view leaves the card.</summary>
            public Vector2 Edge(Vector2 screen, Vector2 view) => new Vector2(screen.x * .5f + Mathf.Clamp((view.x - .5f) * screen.x, -240, 240) * root.localScale.x, (top ? screen.y - 140 : root.anchoredPosition.y) + (top ? -1 : 1) * high * .5f * root.localScale.y);

            public Card(Ui ui, ArtCatalog a)
            {
                root = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(ui.Root, false); var c = new Vector2(.5f, .5f); edge = ui.Img(null, c, Vector2.zero, new Vector2(620, 216), Look.Ink); back = ui.Img(null, c, Vector2.zero, new Vector2(612, 208), Look.Paper); track = ui.Img(null, c, new Vector2(0, -70), new Vector2(570, 5), new Color(0, 0, 0, .15f)); fill = ui.Fill(a.uiBar, c, new Vector2(0, -70), new Vector2(570, 12), Look.Of(Pigment.R));
                title = ui.Txt(c, new Vector2(0, 20), 29, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); text = ui.Para(c, new Vector2(0, -28), new Vector2(580, 60), 22, TextAnchor.MiddleCenter, Look.Ink); foot = ui.Txt(c, new Vector2(0, -89), 18, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Normal); foreach (var t in new Component[] { edge, back, track, fill, title, text, foot }) t.transform.SetParent(root, false); keys = new KeyRow(ui, a, root); Hide();
            }

            public void Hide() { edge.enabled = back.enabled = track.enabled = fill.enabled = title.enabled = text.enabled = foot.enabled = false; keys.Hide(); }
            public void Foot(string s) { foot.enabled = s != ""; foot.text = s; }

            public void Show(string list, string head, string body, float progress, Controls c, System.Func<int, float> lit, bool good, bool onTop, float size)
            {
                bool keyed = list != ""; high = keyed ? 216 : 150; top = onTop; root.localScale = Vector3.one * size; Ui.Place(root, new Vector2(.5f, top ? 1 : 0), new Vector2(0, top ? -140 : 30 + high * .5f * size), Vector2.zero);
                edge.rectTransform.sizeDelta = new Vector2(620, high); back.rectTransform.sizeDelta = new Vector2(612, high - 8); title.rectTransform.anchoredPosition = new Vector2(0, keyed ? 20 : 44); text.rectTransform.anchoredPosition = new Vector2(0, keyed ? -28 : -12); track.rectTransform.anchoredPosition = fill.rectTransform.anchoredPosition = new Vector2(0, keyed ? -86 : -62);
                edge.enabled = back.enabled = title.enabled = text.enabled = true; track.enabled = fill.enabled = progress >= 0; title.text = head; text.text = body; title.color = good ? Look.Of(Pigment.G) : Look.Ink; fill.fillAmount = progress; fill.color = good ? Look.Of(Pigment.G) : Look.Of(Pigment.R);
                keys.Show(list, new Vector2(0, 68), c, lit);
            }
        }

        public bool WhiteHeld; bool Input(Hero h) => WhiteHeld;
    }
}
