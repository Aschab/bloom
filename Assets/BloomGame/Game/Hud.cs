using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>Battle HUD. Laid out for 1280x800 and up.</summary>
    public sealed class Hud
    {
        readonly Ui ui;
        readonly Image hp, hpLag, ink, hurt, divine; readonly Image[] white = new Image[3], orb = new Image[3], preview = new Image[3]; readonly Image[,] pip = new Image[3, 3]; readonly Image[] harmony = new Image[2];
        readonly Text hits, hitsLabel, kills, stats, banner, note, line, aim, aimSub, bossName; readonly Image bossBack, bossLag, bossHp, bossPoise, shade, plate, notePlate; readonly GameObject corner; readonly Card card; readonly Image[] mark = new Image[6]; readonly Text[] markText = new Text[6]; readonly Text[] glyph = new Text[4];
        float hitPop, hurtT, bannerT, noteT, lineT, shadeT; int lastCombo; readonly float[] orbPop = new float[3];

        public Hud(ArtCatalog a)
        {
            ui = new Ui("HUD", 0);
            var tl = new Vector2(0, 1); var tr = Vector2.one; var bl = Vector2.zero; var ct = new Vector2(.5f, 1); var cc = new Vector2(.5f, .5f);

            hurt = ui.Img(null, cc, Vector2.zero, new Vector2(4000, 4000), new Color(.7f, .05f, .04f, 0));
            ui.Img(a.uiBar, tl, new Vector2(212, -44), new Vector2(380, 46), Look.Ink);
            hpLag = ui.Fill(a.uiBar, tl, new Vector2(212, -44), new Vector2(356, 28), new Color(.95f, .80f, .55f)); hp = ui.Fill(a.uiBar, tl, new Vector2(212, -44), new Vector2(356, 28), Look.Of(Pigment.R));
            for (int k = 0; k < 3; k++) { var back = ui.Img(null, tl, new Vector2(48 + k * 30, -84), new Vector2(19, 19), Look.Ink); back.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); white[k] = ui.Img(null, tl, new Vector2(48 + k * 30, -84), new Vector2(13, 13), Look.Of(Pigment.W)); white[k].rectTransform.localRotation = Quaternion.Euler(0, 0, 45); }
            ink = ui.Img(a.uiBlob, tl, new Vector2(160, -84), new Vector2(40, 40), Look.Of(Pigment.K)); divine = ui.Fill(a.uiBar, tl, new Vector2(212, -112), new Vector2(356, 12), new Color(.88f, .66f, .25f));
            for (int k = 0; k < 2; k++) harmony[k] = ui.Img(a.uiBlob, tl, new Vector2(196 + k * 22, -84), new Vector2(20, 20), Color.clear);

            hits = ui.Txt(tl, new Vector2(110, -190), 76, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); hitsLabel = ui.Txt(tl, new Vector2(110, -250), 22, TextAnchor.MiddleCenter, Look.Of(Pigment.R), FontStyle.BoldAndItalic); hitsLabel.text = Loc.Get("hud.hitlabel");
            kills = ui.Txt(tr, new Vector2(-150, -44), 34, TextAnchor.MiddleRight, Look.Ink, FontStyle.BoldAndItalic); stats = ui.Txt(tr, new Vector2(-150, -80), 15, TextAnchor.MiddleRight, new Color(.16f, .12f, .16f), FontStyle.Normal);

            // Orbs sit where the buttons are on the pad: blue left, green bottom, red right.
            var at = new[] { new Vector2(178, 104), new Vector2(118, 62), new Vector2(58, 104) };
            for (int k = 0; k < 3; k++)
            {
                ui.Img(a.uiBlob, bl, at[k], new Vector2(82, 82), Look.Ink); orb[k] = ui.Img(a.uiBlob, bl, at[k], new Vector2(66, 66), Look.Of((Pigment)(k + 1))); preview[k] = ui.Img(a.uiRing, bl, at[k], new Vector2(88, 88), Color.clear);
                for (int s = 0; s < 3; s++) pip[k, s] = ui.Img(a.uiBlob, bl, at[k] + new Vector2((s - 1) * 15, -42), new Vector2(12, 12), Look.Ink);
                glyph[k] = ui.Txt(bl, at[k], 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            }
            glyph[3] = ui.Txt(bl, new Vector2(118, 146), 18, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);

            banner = ui.Txt(ct, new Vector2(0, -190), 58, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); notePlate = ui.Img(a.uiBar, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(400, 44), Look.Paper); note = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 60), 21, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);
plate = ui.Img(a.uiBar, new Vector2(.5f, 0), new Vector2(0, 118), new Vector2(700, 60), Look.Paper); line = ui.Txt(new Vector2(.5f, 0), new Vector2(0, 118), 27, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Italic);
            aim = ui.Txt(ct, new Vector2(0, -38), 26, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); aimSub = ui.Txt(ct, new Vector2(0, -70), 21, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold);
            bossName = ui.Txt(ct, new Vector2(0, -32), 26, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); bossBack = ui.Img(a.uiBar, ct, new Vector2(0, -64), new Vector2(480, 34), Look.Ink); bossLag = ui.Fill(a.uiBar, ct, new Vector2(0, -64), new Vector2(462, 20), new Color(.95f, .80f, .55f)); bossHp = ui.Fill(a.uiBar, ct, new Vector2(0, -64), new Vector2(462, 20), Look.Of(Pigment.R)); bossPoise = ui.Fill(a.uiBar, ct, new Vector2(0, -88), new Vector2(360, 9), new Color(.88f, .66f, .25f));
            for (int k = 0; k < mark.Length; k++) { mark[k] = ui.Img(a.uiBlob, bl, Vector2.zero, new Vector2(30, 30), Color.white); markText[k] = ui.Txt(bl, Vector2.zero, 16, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Bold); }
            shade = ui.Img(null, cc, Vector2.zero, new Vector2(4000, 4000), Color.clear); card = new Card(ui, a);
        }

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        public void Show(bool on) => ui.Show(on);

        public void Banner(string key, Color c, bool low = false) { banner.rectTransform.anchoredPosition = new Vector2(0, low ? -585 : -190); banner.text = Loc.Get(key); banner.color = c; bannerT = 1.1f; }
        public void Note(string text) { note.text = text; noteT = 2.2f; }
        public void Line(string key) { line.text = Loc.Get(key); lineT = 4.5f; }
        public void Hurt() => hurtT = Store.Settings.flashes ? 1 : .3f;
        public void OrbPop(Pigment p) { if (p is Pigment.R or Pigment.G or Pigment.B) orbPop[(int)p - 1] = 1; }

        public void Update(Battle b, Controls c, string stat, float dt)
        {
            bool pad = c.Gamepad; var h = b.Hero; float f = h.Hp / h.MaxHp; hp.fillAmount = f; hpLag.fillAmount = Mathf.MoveTowards(hpLag.fillAmount, f, dt * .4f);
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
                glyph[k].text = c.Label(p == Pigment.R ? "Red" : p == Pigment.G ? "Green" : "Blue").Replace(" ", "\n"); glyph[k].fontSize = pad ? 26 : 15;
            }
            glyph[3].text = c.Label("Jump");
            hurtT = Mathf.MoveTowards(hurtT, 0, dt * 3); hurt.color = new Color(.7f, .05f, .04f, hurtT * .22f);
            bannerT -= dt; banner.enabled = bannerT > 0; banner.rectTransform.localScale = Vector3.one * (1 + Mathf.Max(0, bannerT - .95f) * 3); noteT -= dt; note.enabled = notePlate.enabled = noteT > 0; if (note.enabled) { float a = Mathf.Clamp01(noteT * 3); note.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, a); notePlate.color = new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, a * .9f); notePlate.rectTransform.sizeDelta = new Vector2(note.preferredWidth * 1.2f + 60, 42); } lineT -= dt; line.enabled = lineT > 0 && !card.On; float seen = Mathf.Clamp01(lineT * 2); line.color = new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, seen); plate.enabled = line.enabled; plate.color = new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, seen * .92f); if (line.enabled) plate.rectTransform.sizeDelta = new Vector2(line.preferredWidth * 1.25f + 90, 58); shade.color = new Color(.12f, .09f, .14f, shadeT * .34f);
            var boss = b.Boss is { Dead: false } o ? o : null; bossName.enabled = bossBack.enabled = bossLag.enabled = bossHp.enabled = bossPoise.enabled = boss != null; if (boss != null) { bossName.text = Loc.Get("name." + boss.Id); bossHp.fillAmount = boss.Share; bossLag.fillAmount = Mathf.MoveTowards(Mathf.Max(bossLag.fillAmount, boss.Share), boss.Share, dt * .25f); bossPoise.fillAmount = boss.Broken > 0 ? 0 : boss.Poise / boss.Def.poise; bossHp.color = boss.Broken > 0 ? Look.Of(Pigment.Y) : Look.Of(Pigment.R); } else bossLag.fillAmount = 1;
            static void Dot(Image i, Pigment p) => i.color = p == Pigment.None ? new Color(0, 0, 0, .15f) : Look.Of(p);
        }

        /// <summary>What to do next, with an arrow of ink towards every open place.</summary>
        public void Guide(Chapter c, Battle b, Camera cam)
        {
            foreach (var m in mark) m.enabled = false; foreach (var m in markText) m.enabled = false; aim.enabled = aimSub.enabled = c is { Finished: false } && b.Boss is not { Dead: false }; if (!aim.enabled) return;
            var now = c.Active; string sub = ""; aim.text = now is { State: SiteState.Waiting } ? Loc.Get("aim.stand") : now is { Def: { kind: "well" } } ? Loc.Get("aim.waves") : !c.Arrived ? Loc.Get("aim.arrive") : c["bridge"].State != SiteState.Done ? Loc.Get("map.bridge") : c["river"].State == SiteState.Open ? Loc.Get("map.river") : c.Wells < c.Def.wellsNeeded ? Loc.Get("map.wells").Replace("{count}", c.Wells.ToString()) : Loc.Get("map.lake");
            if (now is { State: SiteState.Fighting, Def: { kind: "well" } }) sub = $"{now.Wave} / {c.Def.waves.Length}      {Loc.Get("aim.left")} {now.Left}"; else if (now is { State: SiteState.Waiting }) sub = $"{now.Hold * 100:0}%"; aimSub.text = sub; if (now != null && now.State == SiteState.Fighting) return;
            var size = ui.Size; int n = 0;
            foreach (var s in c.Sites)
            {
                if (s.State is not (SiteState.Open or SiteState.Waiting) || n >= mark.Length) continue; var d = s.Pos - b.Hero.Pos; d.y = 0; if (d.magnitude < s.Def.radius) continue;
                var v = cam.WorldToViewportPoint(s.Pos + Vector3.up * 5); var at = new Vector2(v.x - .5f, v.y - .5f); if (v.z < 0) at = -at * 9; float over = Mathf.Max(Mathf.Abs(at.x) / .44f, Mathf.Abs(at.y) / .36f); if (over > 1) at /= over; at = (at + Vector2.one * .5f) * size;
                mark[n].enabled = markText[n].enabled = true; mark[n].color = FxView.Tint(s); mark[n].rectTransform.anchoredPosition = at; markText[n].rectTransform.anchoredPosition = at + Vector2.down * 26; markText[n].text = $"{d.magnitude:0} m"; n++;
            }
        }

        static readonly System.Collections.Generic.Dictionary<string, string> keys = new() { ["move"] = "Move", ["look"] = "Look", ["red"] = "Red", ["green"] = "Green", ["blue"] = "Blue", ["mix"] = "Blue Red", ["harmony"] = "Red Green Blue", ["white"] = "White+ Red", ["jump"] = "Jump Red", ["dodge"] = "Dodge", ["black"] = "Red", ["surf"] = "Dodge+ Move", ["goddess"] = "Goddess" };

        /// <summary>The lesson card. While the world is stopped the scene dims and the buttons pulse.</summary>
        public void Teach(Tutorial t, Controls c, bool good, float dt)
        {
            shadeT = Mathf.MoveTowards(shadeT, t is { Frozen: true } ? 1 : 0, dt * 6); if (t == null || t.Finished) { card.Hide(); return; } if (t.Waiting && !good) { card.Hide(); return; }
            string id = good ? t.Lessons[t.At - 1].Id : t.Now.Id; card.Show(keys[id], Loc.Get("learn." + id), good ? Loc.Get("learn.good") : c.Fill(Loc.Get("learn." + id + ".text")), good ? 1 : t.Progress, c, t.Frozen, good, true); card.Foot($"{t.At + (good ? 0 : 1)} / {t.Lessons.Length}      {c.Label("Pause")}  {Loc.Get("learn.skip")}");
        }

        /// <summary>The choice of the last colour against a boss.</summary>
        public void Final(Battle b, Controls c) { shadeT = 1; card.Show("Red Green Blue", Loc.Get("hud.final"), Loc.Get("final.text"), b.FinaleLeft, c, true, false, false); card.Foot(""); }

        sealed class Card
        {
            readonly Image edge, back, track, fill; readonly Text title, text, foot; readonly Image[] key = new Image[4]; readonly Text[] name = new Text[4]; readonly RectTransform root; readonly Sprite round, flat;
            public bool On => edge.enabled;

            public Card(Ui ui, ArtCatalog a)
            {
                root = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(ui.Root, false); var c = new Vector2(.5f, .5f); edge = ui.Img(null, c, Vector2.zero, new Vector2(620, 216), Look.Ink); back = ui.Img(null, c, Vector2.zero, new Vector2(612, 208), Look.Paper); track = ui.Img(null, c, new Vector2(0, -70), new Vector2(570, 5), new Color(0, 0, 0, .15f)); fill = ui.Fill(a.uiBar, c, new Vector2(0, -70), new Vector2(570, 12), Look.Of(Pigment.R));
                for (int k = 0; k < 4; k++) { key[k] = ui.Img(a.uiBlob, c, Vector2.zero, Vector2.one, Look.Ink); name[k] = ui.Txt(c, Vector2.zero, 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold); }
                round = key[0].sprite; flat = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * .5f); title = ui.Txt(c, new Vector2(0, 20), 29, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); text = ui.Para(c, new Vector2(0, -28), new Vector2(580, 60), 22, TextAnchor.MiddleCenter, Look.Ink); foot = ui.Txt(c, new Vector2(0, -89), 18, TextAnchor.MiddleCenter, Look.Ink, FontStyle.Normal); foreach (var t in new Component[] { edge, back, track, fill, title, text, foot }) t.transform.SetParent(root, false); for (int k = 0; k < 4; k++) { key[k].transform.SetParent(root, false); name[k].transform.SetParent(root, false); } Hide();
            }

            public void Hide() { edge.enabled = back.enabled = track.enabled = fill.enabled = title.enabled = text.enabled = foot.enabled = false; for (int k = 0; k < 4; k++) key[k].enabled = name[k].enabled = false; }
            public void Foot(string s) { foot.enabled = s != ""; foot.text = s; }

            public void Show(string list, string head, string body, float progress, Controls c, bool pulse, bool good, bool top)
            {
                Ui.Place(root, new Vector2(.5f, top ? 1 : 0), new Vector2(0, top ? -140 : 190), Vector2.zero);
                edge.enabled = back.enabled = track.enabled = fill.enabled = title.enabled = text.enabled = true; title.text = head; text.text = body; title.color = good ? Look.Of(Pigment.G) : Look.Ink; fill.fillAmount = progress; fill.color = good ? Look.Of(Pigment.G) : Look.Of(Pigment.R);
                var parts = list.Split(' '); float beat = pulse ? 1 + .09f * Mathf.Sin(Time.unscaledTime * 7) : 1, total = 0; for (int k = 0; k < parts.Length; k++) total += Wide(parts[k]) + 14; float x = -total * .5f;
                for (int k = 0; k < 4; k++)
                {
                    bool on = k < parts.Length; key[k].enabled = name[k].enabled = on; if (!on) continue; string a = parts[k].TrimEnd('+'), s = c.Label(a); float w = Wide(parts[k]); bool ball = c.Gamepad && s.Length == 1; key[k].sprite = ball ? round : flat;
                    key[k].color = a switch { "Red" => Look.Of(Pigment.R), "Green" => Look.Of(Pigment.G), "Blue" => Look.Of(Pigment.B), _ => Look.Ink }; Ui.Place(key[k].rectTransform, new Vector2(.5f, .5f), new Vector2(x + w * .5f + 7, 68), new Vector2(ball ? 56 : w, ball ? 56 : 42) * beat); Ui.Place(name[k].rectTransform, new Vector2(.5f, .5f), new Vector2(x + w * .5f + 7, 68), new Vector2(w, 50)); name[k].text = s; name[k].fontSize = ball ? 28 : 21; x += w + 14;
                }
                float Wide(string p) { string s = c.Label(p.TrimEnd('+')); return c.Gamepad && s.Length == 1 ? 62 : 34 + s.Length * 12.5f; }
            }
        }

        public bool WhiteHeld; bool Input(Hero h) => WhiteHeld;
    }
}
