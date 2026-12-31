using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>What the player sees during a fight. Quiet by default: whatever is not needed now leaves the picture to the land.</summary>
    public sealed class Hud
    {
        static readonly Vector2 tl = new(0, 1), tr = Vector2.one, bl = Vector2.zero, ct = new(.5f, 1), cc = new(.5f, .5f), cb = new(.5f, 0); static readonly Color cream = new(.97f, .84f, .62f); static readonly string[] actions = { "Red", "Yellow", "Blue" };
        readonly Ui ui; readonly RectTransform life, tally, enemy, her; readonly Image frame, hurt, wound, shade;
        readonly Image blossom, seal, grace; readonly Inked hp, hpLag, bossBack, bossHp, bossLag, bossPoise, divine, divineBack; readonly Image[] charge = new Image[3]; readonly Pot[] orbs = new Pot[3], pips = new Pot[3], buffs = new Pot[Pigments.Count], recipe = new Pot[3], spotPot = new Pot[Dots], calls = new Pot[3]; readonly Image[] mix = new Image[3], cueBlot = new Image[3]; readonly Key[] orbKey = new Key[3], cue = new Key[3]; readonly Key goddessKey;
        readonly Text hits, hitsLabel, kills, stats, purse, ready, bossName, aim, aimSub, note, line, banner, title, divineName, divineText; const int Dots = 8; readonly Text[] spotName = new Text[Dots]; readonly Inked notePlate, plate, aimLine, bannerWet, titleWet, thread; readonly Pot purseDrop; readonly Card card; readonly LessonCard lesson;
        readonly Spot[] spots = new Spot[Dots]; readonly float[] spotPop = new float[Dots], spotWas = new float[Dots], orbPop = new float[3]; float purseShown = -1, pursePop, purseT, woundT, focus, cueT, mendT, hitPop, hitsT, hurtT, bannerT, bannerLong, titleT, noteT, lineT, shadeT, aimT, bossIn, time; string aimed = "", later = ""; int lastCombo, given = 7; bool whole = true, turned;

        public Hud(ArtCatalog a)
        {
            ui = new Ui("HUD", 0); frame = Whole(ui.Img(Edges(), cc, default, default, Color.clear)); hurt = Whole(ui.Img(frame.sprite.texture, cc, default, default, Color.clear)); wound = ui.Img(Crescent(), cc, default, new Vector2(560, 560), Color.clear);
            for (int k = 0; k < 3; k++) { cueBlot[k] = ui.Img("Blob", bl, default, Vector2.one, Look.Ink); cue[k] = new Key(ui); }

            life = ui.Group("Life"); ui.Into(life); var bar = ui.Paint("Stroke", tl, new Vector2(236, -50), new Vector2(322, 46), Look.Ink, 40); hpLag = ui.Paint("Stroke", tl, new Vector2(224, -50), new Vector2(284, 28), cream, 30); hp = ui.Paint("Stroke", tl, new Vector2(224, -50), new Vector2(284, 28), Look.Of(Pigment.R), 30); foreach (var w in new[] { bar, hpLag, hp }) w.Rect.localRotation = Quaternion.Euler(0, 0, 1.2f);
            ui.Img("Orb", tl, new Vector2(64, -54), Vector2.one * 98, Look.Ink); grace = ui.Img("Ring", tl, new Vector2(64, -54), Vector2.one * 124, Ui.Gold); grace.type = Image.Type.Filled; grace.fillMethod = Image.FillMethod.Radial360; grace.fillOrigin = 2; blossom = ui.Img("Blossom", tl, new Vector2(64, -54), Vector2.one * 50, Color.white);
            for (int k = 0; k < 3; k++) { ui.Img("Diamond", tl, new Vector2(108 + k * 30, -92), Vector2.one * 28, Look.Ink); charge[k] = ui.Img("Diamond", tl, new Vector2(108 + k * 30, -92), Vector2.one * 17, Color.white); }
            goddessKey = new Key(ui); ready = ui.Txt(tl, new Vector2(0, -93), 24, TextAnchor.MiddleLeft, Ui.Gold, Face.Name); for (int k = 0; k < buffs.Length; k++) buffs[k] = new Pot(ui, tl); ui.Into(null);

            tally = ui.Group("Tally"); ui.Into(tally); hits = ui.Txt(tr, new Vector2(-226, -56), 70, TextAnchor.MiddleRight, Look.Ink, Face.Storm); seal = ui.Img("Seal", tr, new Vector2(-54, -57), new Vector2(60, 36), Ui.Stamp); hitsLabel = ui.Txt(tr, new Vector2(-54, -57), 21, TextAnchor.MiddleCenter, Look.Paper, Face.Reed, false); hitsLabel.text = Loc.Get("hud.hitlabel");
            purse = ui.Txt(tr, new Vector2(-196, -112), 27, TextAnchor.MiddleRight, Look.Ink, Face.Reed); purseDrop = new Pot(ui, tr); kills = ui.Txt(tr, new Vector2(-166, -146), 22, TextAnchor.MiddleRight, Look.Ink, Face.Reed); stats = ui.Txt(tr, new Vector2(-166, -170), 15, TextAnchor.MiddleRight, Ui.Dim); ui.Into(null);

            for (int k = 0; k < 3; k++) { mix[k] = ui.Img("Ring", bl, default, Vector2.one * 118, Color.clear); mix[k].type = Image.Type.Filled; mix[k].fillMethod = Image.FillMethod.Radial360; mix[k].fillOrigin = 2; orbs[k] = new Pot(ui, bl, true); orbKey[k] = new Key(ui); pips[k] = new Pot(ui, bl); }

            her = ui.Group("Goddess"); ui.Into(her); divineBack = ui.Paint("Bar", cb, new Vector2(0, 164), new Vector2(580, 42), Look.Ink, 40); divine = ui.Paint("Bar", cb, new Vector2(0, 164), new Vector2(548, 24), Ui.Shine, 34); divineName = ui.Txt(cb, new Vector2(0, 204), 38, TextAnchor.MiddleCenter, Ui.Gold, Face.Name); divineText = ui.Txt(cb, new Vector2(0, 132), 20, TextAnchor.MiddleCenter, Look.Ink, Face.Strong); divineText.text = Loc.Get("goddess.gifts"); ui.Into(null);

            enemy = ui.Group("Guardian"); ui.Into(enemy); bossName = ui.Txt(ct, new Vector2(0, -38), 38, TextAnchor.MiddleCenter, Ui.Night, Face.Name); bossBack = ui.Paint("Stroke", ct, new Vector2(18, -78), new Vector2(618, 46), Look.Ink, 46); bossLag = ui.Paint("Bar", ct, new Vector2(-14, -78), new Vector2(520, 24), cream, 22); bossHp = ui.Paint("Bar", ct, new Vector2(-14, -78), new Vector2(520, 24), Look.Of(Pigment.R), 22); bossPoise = ui.Paint("Line", ct, new Vector2(0, -106), new Vector2(520, 17), new Color(.86f, .60f, .12f), 18); ui.Into(null);
            for (int k = 0; k < Dots; k++) { spotPot[k] = new Pot(ui, ct); spotName[k] = ui.Txt(ct, default, 16, TextAnchor.MiddleCenter, Look.Ink, Face.Strong); } for (int k = 0; k < 3; k++) calls[k] = new Pot(ui, bl, true);

            aimLine = ui.Paint("Line", ct, new Vector2(0, -62), new Vector2(300, 9), Ui.Night, 40); aim = ui.Txt(ct, new Vector2(0, -38), 31, TextAnchor.MiddleCenter, Ui.Night, Face.Name); aimSub = ui.Txt(ct, new Vector2(0, -84), 21, TextAnchor.MiddleCenter, Look.Ink, Face.Text); for (int k = 0; k < 3; k++) recipe[k] = new Pot(ui, ct);
            banner = ui.Txt(ct, new Vector2(0, -206), 74, TextAnchor.MiddleCenter, Look.Ink, Face.Storm); bannerWet = Ui.Wetten(banner, 60); title = ui.Txt(cb, new Vector2(0, 196), 84, TextAnchor.MiddleCenter, Look.Ink, Face.Name); titleWet = Ui.Wetten(title, 90);
            notePlate = ui.Paint("Bar", cb, new Vector2(0, 58), new Vector2(400, 48), Look.Paper, 40); note = ui.Txt(cb, new Vector2(0, 59), 21, TextAnchor.MiddleCenter, Look.Ink, Face.Strong, false); plate = ui.Paint("Bar", cb, new Vector2(0, 118), new Vector2(700, 64), Look.Paper, 60); line = ui.Txt(cb, new Vector2(0, 119), 27, TextAnchor.MiddleCenter, Look.Ink, Face.Slant, false);
            shade = ui.Img("", cc, default, new Vector2(4000, 4000), Color.clear); thread = ui.Paint("Line", bl, default, Vector2.one, Color.clear, 20); card = new Card(ui); lesson = new LessonCard(ui); foreach (var t in new Graphic[] { note, line, aim, aimSub, banner, title }) t.enabled = false; her.gameObject.SetActive(false); enemy.gameObject.SetActive(false);
        }

        static Image Whole(Image i) { i.rectTransform.anchorMin = Vector2.zero; i.rectTransform.anchorMax = Vector2.one; i.rectTransform.sizeDelta = Vector2.zero; return i; }

        /// <summary>The prologue shows only what she has: her life, each colour (bits: red, yellow, blue), the score.</summary>
        public void Dress(bool hp, int colours, bool score) { whole = score; given = colours; life.gameObject.SetActive(hp); tally.gameObject.SetActive(score); }

        public void Dispose() => lesson.Dispose();
        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        bool on = true, quiet;
        public void Show(bool o) { on = o; ui.Show(on && !quiet); }
        /// <summary>Everything steps back while a last stroke is chosen and painted.</summary>
        public bool Quiet { set { if (quiet != value) { quiet = value; ui.Show(on && !quiet); } } }

        /// <summary>Low: the name of somebody who enters, large and slow, instead of a shout.</summary>
        public void Banner(string key, Color c, bool low = false) { if (!low) { Shout(Loc.Get(key), c); return; } title.text = Loc.Get(key); Ui.Tone(title, c); titleT = 2.7f; }
        public void Shout(string text, Color c) { banner.text = text; Ui.Tone(banner, c); bannerT = bannerLong = 1.25f; }
        public void Note(string text) { note.text = text; noteT = 2.4f; }
        /// <summary>A note that must not be lost: it waits until the others have gone.</summary>
        public void Later(string text) => later = text;
        public void Line(string key) { if (line.text != Loc.Get(key) || lineT <= 0) { line.text = Loc.Get(key); lineT = 4.5f; } else lineT = Mathf.Max(lineT, 4); }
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
            time += dt; var h = b.Hero; bool pad = c.Gamepad; float glow = .5f + .5f * Mathf.Sin(Time.unscaledTime * 6); Life(h, b.Data, c, glow, dt); Tally(b, stat, dt); Orbs(h, b.Data, c, pad, glow, dt);
            hurtT = Mathf.MoveTowards(hurtT, 0, dt * 3); hurt.color = new Color(.72f, .05f, .04f, hurtT * .62f); frame.color = Ui.Fade(Look.Ink, focus * .80f); woundT = Mathf.MoveTowards(woundT, 0, dt * 1.7f); wound.color = new Color(.80f, .06f, .04f, Mathf.Clamp01(woundT * 2) * .9f); wound.rectTransform.localScale = Vector3.one * (1 + .12f * woundT * woundT);
            Words(dt); shade.color = Ui.Fade(Ui.Dim, shadeT * .34f);

            var boss = b.Boss is { Dead: false, Dying: false } o ? o : null; bossIn = boss != null ? Mathf.MoveTowards(bossIn, 1, dt * 1.1f) : 0; enemy.gameObject.SetActive(boss != null); if (boss == null) { bossLag.Fill = 1; return; }
            bool away = boss.Away; bossName.text = Loc.Get(away ? "guise." + boss.Guise : "name." + boss.Id); bossName.color = Ui.Fade(Ui.Night, Mathf.Clamp01(bossIn * 3)); bossBack.Fill = Ui.Out(bossIn * 2); bossHp.Fill = Mathf.Min(boss.Share, Ui.Out(bossIn * 1.6f - .3f)); bossLag.Fill = Mathf.MoveTowards(Mathf.Max(bossLag.Fill, boss.Share), boss.Share, dt * .25f); if (bossIn < 1) bossLag.Fill = bossHp.Fill;
            if (boss.Shelled)      // the shell lies under its life as a black line that gets shorter and turns to gold, and then runs down again as the time in which it is open
            {
                bool bare = boss.Bare > 0; bossPoise.Fill = bare ? boss.Window : Mathf.Min(away ? 1 - boss.Strain : boss.Shell, Ui.Out(bossIn * 1.6f - .6f)); bossPoise.Color = bare ? Color.Lerp(Ui.Gold, Color.white, glow * .6f) : Color.Lerp(new Color(.10f, .08f, .13f), Ui.Gold, boss.Cracks * (.75f + .25f * glow)); bossPoise.Rect.localScale = new Vector3(1, bare ? 1.35f + .15f * glow : 1, 1); bossHp.Color = bare ? Color.Lerp(Look.Of(Pigment.R), Color.white, boss.Flash / 7f * .5f + .15f * glow) : new Color(.47f, .33f, .37f); return;
            }
            bossPoise.Fill = boss.Broken > 0 ? 0 : away ? 1 - boss.Strain : Mathf.Min(boss.Poise / boss.Def.poise, Ui.Out(bossIn * 1.6f - .6f)); bossHp.Color = away ? new Color(.50f, .47f, .55f) : boss.Broken > 0 ? Color.Lerp(Look.Of(Pigment.Y), Color.white, glow * .3f) : Color.Lerp(Look.Of(Pigment.R), Color.white, boss.Flash / 7f * .5f);
        }

        void Life(Hero h, GameData data, Controls c, float glow, float dt)
        {
            float f = h.Hp / h.MaxHp; hp.Fill = f; mendT = Mathf.MoveTowards(mendT, 0, dt * 2.6f); float low = f < .28f && h.Mode != HeroMode.Dead ? glow : 0; hp.Color = Color.Lerp(Color.Lerp(Look.Of(Pigment.R), Ui.Shine, mendT), new Color(1, .45f, .38f), low * .7f); hp.Rect.localScale = new Vector3(1, 1 + .22f * mendT, 1); hpLag.Fill = Mathf.MoveTowards(Mathf.Max(hpLag.Fill, f), f, dt * .4f);
            bool full = h.Ripe, next = h.Whitens; for (int k = 0; k < 3; k++) { charge[k].enabled = h.White > k; charge[k].rectTransform.localScale = Vector3.one * (next && k == h.White - 1 ? 1.15f + .25f * glow : 1); } bool many = h.Colours >= data.Hero.graceColours; grace.enabled = h.Grace > .01f && h.Divine == 0; grace.fillAmount = h.Grace; grace.color = Ui.Fade(Color.Lerp(Ui.Gold, Ui.Shine, full || many ? glow : 0), many || full ? 1 : .55f); grace.rectTransform.localScale = Vector3.one * (many ? 1 + .04f * glow : 1);      // it pales while too few colours are at work
            bool golden = full || h.Divine > 0; if (golden != turned) { turned = golden; blossom.sprite = Ui.Piece(golden ? "BlossomGold" : "Blossom"); } blossom.rectTransform.localScale = Vector3.one * (1 + (golden ? .10f * glow : 0) + .25f * mendT - .12f * hurtT); blossom.rectTransform.localRotation = Quaternion.Euler(0, 0, golden ? time * 24 : 0);
            ready.enabled = full && whole; if (ready.enabled) { string s = c.Label("Goddess"); float w = Key.Wide(s, false, 30); goddessKey.Show(s, c.Gamepad && s.Length < 3, tl, new Vector2(208 + w * .5f, -93), 30, glow * .5f); ready.text = Loc.Get("name.goddess"); ready.rectTransform.anchoredPosition = new Vector2(208 + w + 12 + 130, -93); } else goddessKey.Hide();
            int shown = 0; float most = GameData.Ticks(data.Buff.ms); for (int k = 1; k < buffs.Length; k++) { float left = h.Buff[k] / most; if (left <= 0) { buffs[k].Hide(); continue; } buffs[k].Show(new Vector2(48 + shown++ * 40, -134), 38 * (left > .97f ? 1.2f : 1), Look.Of((Pigment)k), left, left < .15f ? .5f + .5f * glow : 1); }
            bool divineNow = h.Divine > 0; her.gameObject.SetActive(divineNow); if (!divineNow) return; divine.Fill = h.Divine / (float)GameData.Ticks(data.Hero.goddessMs); divineName.text = Loc.Get("name.goddess") + "   " + Mathf.CeilToInt(h.Divine / 60f); divineName.rectTransform.localScale = Vector3.one * (h.Divine < 180 ? 1 + .12f * Mathf.Abs(Mathf.Sin(h.Divine * .105f)) : 1);
        }

        void Tally(Battle b, string stat, float dt)
        {
            if (b.Combo != lastCombo) { if (b.Combo > lastCombo) hitPop = Mathf.Max(hitPop, 1); lastCombo = b.Combo; } hitPop = Mathf.MoveTowards(hitPop, 0, dt * 7); bool show = b.Combo > 1; hitsT = Mathf.MoveTowards(hitsT, show ? 1 : 0, dt * (show ? 8 : 3)); hits.enabled = hitsLabel.enabled = seal.enabled = hitsT > 0;
            if (hitsT > 0) { if (show) hits.text = b.Combo.ToString(); float far = (1 - hitsT) * 60; hits.color = Ui.Fade(b.Combo >= 50 || !show ? Color.Lerp(Look.Ink, Look.Of(Pigment.R), Mathf.Clamp01(hitPop - .4f)) : Look.Ink, hitsT); hits.rectTransform.anchoredPosition = new Vector2(-226 + far, -56); hits.rectTransform.pivot = new Vector2(1, .5f); hits.rectTransform.anchoredPosition += new Vector2(130, 0); hits.rectTransform.localScale = Vector3.one * (1 + hitPop * .24f); seal.color = Ui.Fade(Ui.Stamp, hitsT); hitsLabel.color = Ui.Fade(Look.Paper, hitsT); seal.rectTransform.localScale = hitsLabel.rectTransform.localScale = Vector3.one * (1 + Mathf.Max(0, hitPop - 1) * .3f); }
            bool free = stat != ""; kills.enabled = stats.enabled = free; if (free) { kills.text = b.Kills + "  " + Loc.Get("hud.ko"); stats.text = stat; }
        }

        void Orbs(Hero h, GameData data, Controls c, bool pad, float glow, float dt)
        {
            float black = h.Ink / (float)GameData.Ticks(data.Hero.inkMs); int done = Pigments.Strokes(h.Phrase);
            for (int k = 0; k < 3; k++)
            {
                var p = Pigments.Primaries[k]; bool have = (given >> k & 1) != 0; int place = pad ? 2 - k : k; var at = new Vector2(78 + place * 96, 90); orbPop[k] = Mathf.MoveTowards(orbPop[k], 0, dt * 5); if (!have) { orbs[k].Hide(); orbKey[k].Hide(); mix[k].enabled = false; }
                else
                {
                    bool white = h.Whitens; var col = white ? new Color(.98f, .96f, .90f) : h.Ink > 0 ? new Color(.26f, .23f, .29f) : h.Divine > 0 ? Color.Lerp(Look.Of(p), new Color(1, .88f, .56f), .35f + .35f * glow) : Look.Of(p); orbs[k].Show(at, 92 * (1 + orbPop[k] * .16f), col, 1, 1, time * 14 + orbPop[k] * 140 + k * 70);
                    var next = h.Preview(p); bool mixes = next != p && h.Ink == 0; mix[k].enabled = mixes || h.Ink > 0; mix[k].fillAmount = h.Ink > 0 ? black : 1; mix[k].color = h.Ink > 0 ? Color.white : Look.Of(next); mix[k].rectTransform.anchoredPosition = at; mix[k].rectTransform.localScale = Vector3.one * (1 + (h.Ink > 0 ? .05f * glow : 0)); orbKey[k].Show(c.Label(actions[k]), pad, bl, at + new Vector2(0, -52), 29, orbPop[k]);
                }
                int digit = k < done ? h.Phrase >> 2 * (done - 1 - k) & 3 : 0; if (digit > 0) pips[k].Show(new Vector2(372 + k * 38, 90), 24 + 14 * h.Memory, Look.Of(Pigments.Primaries[digit - 1]), 1, .4f + .6f * h.Memory, time * 20); else pips[k].Hide();      // they shrink while the brush forgets
            }
        }

        void Words(float dt)
        {
            bannerT -= dt; banner.enabled = bannerT > 0; if (banner.enabled) { float age = bannerLong - bannerT; bannerWet.Fill = Ui.Out(age / .16f); banner.color = Ui.Fade(banner.color, Mathf.Clamp01(bannerT * 4)); banner.rectTransform.localScale = Vector3.one * (1.22f - .22f * Ui.Out(age / .2f)); }
            titleT -= dt; title.enabled = titleT > 0; if (title.enabled) { titleWet.Fill = Mathf.Clamp01((2.7f - titleT) / .8f); title.color = Ui.Fade(title.color, Mathf.Clamp01(titleT * 2)); }
            noteT -= dt; if (noteT <= 0 && later != "") { Note(later); later = ""; noteT = 3.6f; } note.enabled = notePlate.Shown = noteT > 0; if (note.enabled) { float a = Mathf.Clamp01(noteT * 3); note.color = Ui.Fade(Look.Ink, a); notePlate.Color = Ui.Fade(Look.Paper, a * .94f); notePlate.Rect.sizeDelta = new Vector2(note.preferredWidth * 1.1f + 90, 50); notePlate.Fill = Ui.Out(noteT > 2.4f ? 1 : (2.4f - noteT) / .28f); }
            lineT -= dt; line.enabled = plate.Shown = lineT > 0 && !card.On; if (!line.enabled) return; float seen = Mathf.Clamp01(lineT * 2); line.color = Ui.Fade(Look.Ink, seen * Mathf.Clamp01((4.5f - lineT) * 5 - .6f)); plate.Color = Ui.Fade(Look.Paper, seen * .94f); plate.Rect.sizeDelta = new Vector2(line.preferredWidth * 1.12f + 130, 66); plate.Fill = Ui.Out((4.5f - lineT) / .4f);
        }

        /// <summary>The ink that belongs to the player. It appears when some arrives and leaves again. Below zero hides it.</summary>
        public void Purse(float ink, bool free, float dt)
        {
            if (ink < 0) { purseShown = -1; purseT = 0; } else { if (purseShown < 0) { purseShown = ink; purseT = 3; } if (ink > purseShown + .5f) { pursePop = 1; purseT = 3; } purseShown = Mathf.MoveTowards(purseShown, ink, dt * Mathf.Max(20, Mathf.Abs(ink - purseShown) * 4)); }
            purseT -= dt; pursePop = Mathf.MoveTowards(pursePop, 0, dt * 5); float a = Mathf.Clamp01(purseT * 2); purse.enabled = a > 0; if (a <= 0) { purseDrop.Hide(); return; } purse.text = free ? "∞" : $"{purseShown:0}"; purse.color = Ui.Fade(Look.Ink, a); purseDrop.Show(new Vector2(-46, -112), 32 * (1 + .3f * pursePop), new Color(.30f, .27f, .34f), 1, a, time * 30);
        }

        /// <summary>The parts of a guardian that take colour, under its life, and the colours it shows above its head.</summary>
        public void Guardian(Boss b, Camera cam, float now, float dt)
        {
            bool on = b is { Dead: false, Dying: false }; int n = on && !b.Away ? b.Spots(spots) : 0; bool told = false;
            for (int k = 0; k < Dots; k++)
            {
                spotName[k].enabled = k < n; if (k >= n) { spotPot[k].Hide(); spotWas[k] = -1; continue; } var s = spots[k]; if (spotWas[k] >= 0 && Mathf.Abs(s.Fill - spotWas[k]) > .01f) spotPop[k] = 1; spotWas[k] = s.Fill; spotPop[k] = Mathf.MoveTowards(spotPop[k], 0, dt * 4);
                var at = new Vector2((k - (n - 1) * .5f) * (n > 5 ? 70 : 86), -140); var c = s.Colour == Pigment.None ? Look.Paper : s.Colour == Pigment.K ? new Color(.45f, .42f, .47f) : Look.Of(s.Colour); float size = 1 + .4f * spotPop[k] + (s.Wanted ? .12f + .10f * Mathf.Sin(now * 7) : 0); spotPot[k].Show(at, 46 * size, c, s.Gone ? 0 : .08f + .92f * s.Fill, s.Gone ? .30f : 1);
                spotName[k].text = Loc.Get("spot." + s.Name); spotName[k].rectTransform.anchoredPosition = at + new Vector2(0, -33); spotName[k].color = Ui.Fade(Look.Ink, s.Gone ? .4f : 1); if (s.Wanted && !told && s.Colour.Tier() > 1) { Recipe(s.Colour, at + new Vector2(70, 0), 28); told = true; }
            }
            int m = on ? b.Calls.Count : 0; var head = b is Serpent && b.Body.Count > 0 ? (Vector3)b.Body[0] + Vector3.up * 2.7f : b != null ? b.Pos + Vector3.up * b.Def.high : default; var v = cam.WorldToViewportPoint(head); if (v.z < 0) m = 0; var mid = new Vector2(Mathf.Clamp(v.x, .10f, .90f), Mathf.Clamp(v.y, .20f, .63f)) * ui.Size; int next = 0; while (next < 3 && next < m && b.Met[next]) next++;
            for (int k = 0; k < 3; k++) { if (k >= m) { calls[k].Hide(); continue; } bool met = b.Met[k]; float big = (met ? 50 : k == next && m > 1 ? 98 + 8 * Mathf.Sin(now * 9) : 90); calls[k].Show(mid + new Vector2((k - (m - 1) * .5f) * 90, 0), big, Look.Of(b.Calls[k]), 1, met ? .35f : 1, now * 60); }
            if (m == 1 && !b.Calls[0].Primary()) Recipe(b.Calls[0], new Vector2(mid.x - ui.Size.x * .5f, mid.y - ui.Size.y - 62), 30); else if (on && !told) Recipe(Pigment.None);
        }

        /// <summary>The button to press right now, beside the girl: dodge or jump as a blow arrives, any colour while the brush holds black ink.</summary>
        public void Prompt(Battle b, Controls c, Camera cam, Vector3 hero, bool on, float dt)
        {
            Threat now = default; bool near = false; var h = b.Hero; on &= Store.Settings.hints && h.Mode is HeroMode.Free or HeroMode.Strike && on; if (on) foreach (var t in b.Threats) if (t.Sure && t.Ask != Ask.Leave && t.Left > 1 && t.Left <= Battle.Cue(t.Ask) + 5 && (!near || t.Left < now.Left)) { now = t; near = true; }
            bool black = on && !near && h.Ink > 0 && h.Mode == HeroMode.Free; cueT = near || black ? Mathf.MoveTowards(cueT, 1, dt * 10) : 0; var v = cam.WorldToViewportPoint(hero + Vector3.up * 2.25f); var at = new Vector2(v.x, v.y) * ui.Size;
            for (int k = 0; k < 3; k++)
            {
                bool show = cueT > 0 && v.z > 0 && (black || near && k == 1); cueBlot[k].enabled = show && near; if (!show) { cue[k].Hide(); continue; } bool hot = now.Left <= Battle.Cue(now.Ask); string s = near ? c.Label(now.Ask == Ask.Leap ? "Jump" : "Dodge") : c.Label(c.Gamepad ? actions[2 - k] : actions[k]); float size = near ? 40 * Mathf.Lerp(1.5f, 1, cueT) * (hot ? 1.15f : .85f) : 34 * Mathf.Lerp(.5f, 1, cueT), wide = Key.Wide(s, c.Gamepad, size); var p = at + new Vector2(near ? 0 : (k - 1) * (c.Gamepad ? 48 : 66), near ? 28 : k == 1 ? 6 : 20);
                if (near) { cueBlot[k].color = hot && now.Ask == Ask.Meet ? SignView.Gold : Look.Ink; Ui.Place(cueBlot[k].rectTransform, bl, p, new Vector2(wide + 40, size + 34) * (hot ? 1.1f : 1)); } cue[k].Show(s, c.Gamepad, bl, p, size, near && hot ? .5f : 0);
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

        /// <summary>The colours to press, as pots of paint under the aim.</summary>
        void Recipe(Pigment p, Vector2 at = default, float size = 38)
        {
            if (at == default) at = new Vector2(0, -122); string s = p == Pigment.None ? "" : p.Recipe(); for (int k = 0; k < 3; k++) if (k < s.Length) recipe[k].Show(at + new Vector2((k - (s.Length - 1) * .5f) * size * 1.08f, 0), size, Look.Of(Pigments.Parse(s[k].ToString()))); else recipe[k].Hide();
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
            Recipe(Pigment.None); aim.enabled = aimSub.enabled = aimLine.Shown = false; if (c is not { Finished: false } || b.Boss is { Dead: false }) return; var now = c.Active; string say = Aim(c), sub = Clue(c); if (say != aimed) { aimed = say; aimT = 9; } aimT -= dt;
            Site easel = null; foreach (var s in c.Sites) if (s.Thirsty && !s.Find && (s.Pos - b.Hero.Pos).magnitude < s.Def.radius + 5) easel = s; if (easel != null) { if (easel.Canvas) say = Loc.Get("aim." + easel.Def.kind).Replace("{colour}", Loc.Get("colour." + easel.Pigment)); Recipe(easel.Pigment); }
            if (now is { State: SiteState.Fighting }) sub = $"{now.Wave} / {c.Def.waves.Length}      {Loc.Get("aim.left")} {now.Left}"; else if ((now ?? easel) is { } open) sub = $"{open.Hold * 100:0}%";
            bool stays = now != null || easel != null; if (!stays && aimT <= 0) return; float a = stays ? 1 : Mathf.Clamp01(aimT); aim.enabled = aimSub.enabled = aimLine.Shown = true; aim.text = say; aimSub.text = sub; aim.color = Ui.Fade(Ui.Night, a); aimSub.color = Ui.Fade(Look.Ink, a); aimLine.Color = Ui.Fade(Ui.Night, a); aimLine.Rect.sizeDelta = new Vector2(aim.preferredWidth + 110, 9); aimLine.Fill = Ui.Out((9 - aimT) / .5f);
        }

        static readonly System.Collections.Generic.Dictionary<string, string> keys = new()
        {
            ["move"] = "Move Look", ["strokes"] = "Red Yellow Blue", ["mix"] = "Red Yellow", ["third"] = "Red Blue Blue", ["harmony"] = "Red Yellow Blue", ["white"] = "Red Yellow Blue", ["jump"] = "Jump Red", ["air"] = "Jump Yellow Blue", ["dodge"] = "Dodge", ["black"] = "Move Red", ["surf"] = "Dodge+ Move", ["goddess"] = "Goddess",
            ["tip.general.slash"] = "Dodge", ["tip.general.double"] = "Dodge", ["tip.general.leap"] = "Dodge", ["tip.serpent.tail"] = "Jump", ["tip.serpent.coil"] = "Jump", ["tip.serpent.mirror"] = "Dodge", ["tip.wolf.paw"] = "Dodge", ["tip.wolf.sweep"] = "Jump", ["tip.wolf.bite"] = "Dodge", ["tip.wolf.lanes"] = "Dodge", ["tip.wolf.reflection"] = "Dodge", ["tip.wolf.heart"] = "Red Yellow Blue", ["tip.general.edict"] = "Dodge", ["tip.serpent.flood"] = "Dodge+", ["tip.wolf.moon"] = "Dodge", ["tip.general.charge"] = "Dodge", ["tip.general.how2"] = "Dodge", ["tip.serpent.how0"] = "Dodge+"
        };

        static string Keys(string id) => keys.TryGetValue(id, out var k) ? k : "";

        /// <summary>The card of a new lesson. True when it has been read.</summary>
        public bool Lecture(Teacher t, Controls c, float dt)
        {
            string id = t.Now.Id; card.Hide(); thread.Shown = false; shadeT = Mathf.MoveTowards(shadeT, 1.5f, dt * 8); shade.color = Ui.Fade(Ui.Dim, shadeT * .34f); return lesson.Show(id, Loc.Get("learn." + id), c.Fill(Loc.Get("learn." + id + ".text")), Keys(id), c, dt);
        }

        /// <summary>What Tabi reminds of while the player tries it, with a thread of ink to wherever Tabi is. While the world waits for a button the scene dims and the buttons pulse.</summary>
        public void Teach(Teacher t, Controls c, Vector3 tabi, float dt)
        {
            if (lesson.Open && t is not { Reading: true }) lesson.Hide(); if (t is { Reading: true }) return;
            shadeT = Mathf.MoveTowards(shadeT, t is { Holding: true } ? 1 : 0, dt * 6); thread.Shown = false; bool good = t is { Now: null, Learned: not null }; if (t == null || t.Now == null && !good) { card.Hide(); return; }
            if (good) card.Show(Keys(t.Learned), Loc.Get("learn." + t.Learned), Loc.Get("learn.good"), 1, c, _ => 0, true, dt);
            else { string id = t.Now.Id; float beat = .5f + .5f * Mathf.Sin(Time.unscaledTime * 9); card.Show(Keys(id), Loc.Get("learn." + id), Loc.Get("learn." + id + ".try"), t.Progress, c, k => id == "strokes" ? (t.Tried >> k & 1) : t.Holding ? beat : 0, false, dt); }
            if (good || tabi.z < 0 || tabi.x is < .02f or > .98f || tabi.y is < .02f or > .98f) return; var from = card.Edge(ui.Size, tabi); var to = new Vector2(tabi.x, tabi.y) * ui.Size; var d = to - from; if (d.magnitude < 60) return; to -= d.normalized * 34; d = to - from;
            thread.Shown = true; thread.Color = Ui.Fade(Look.Ink, .62f); Ui.Place(thread.Rect, Vector2.zero, (from + to) * .5f, new Vector2(d.magnitude, 9)); thread.Rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>The small scroll of a lesson that is being tried: buttons, name, what to do, how far.</summary>
        sealed class Card
        {
            const float Wide = 520; readonly Hanging scroll; readonly Text title, text; readonly Inked track, fill; readonly KeyRow keys; float open; string shown = "";
            public bool On => shown != ""; float high;
            /// <summary>Where a thread towards a point of the view leaves the card.</summary>
            public Vector2 Edge(Vector2 screen, Vector2 view) => new(screen.x * .5f + Mathf.Clamp((view.x - .5f) * screen.x, -200, 200), 62 + high);

            public Card(Ui ui)
            {
                scroll = new Hanging(ui); var c = new Vector2(.5f, 1); title = ui.Txt(c, default, 29, TextAnchor.MiddleCenter, Ui.Night, Face.Name, false); text = ui.Para(c, default, new Vector2(Wide - 50, 60), 20, TextAnchor.MiddleCenter, Look.Ink); track = ui.Paint("Line", c, default, new Vector2(Wide - 90, 9), Ui.Fade(Look.Ink, .22f), 20); fill = ui.Paint("Line", c, default, new Vector2(Wide - 90, 13), Look.Of(Pigment.R), 20); keys = new KeyRow(ui, scroll.Inside, c); ui.Into(null); Hide();
            }

            public void Hide() { shown = ""; open = 0; scroll.Hide(); }

            public void Show(string list, string head, string body, float progress, Controls c, System.Func<int, float> lit, bool good, float dt)
            {
                if (shown == "") open = 0; shown = head; open += dt; bool keyed = list != ""; high = keyed ? 172 : 122; scroll.Show(new Vector2(.5f, 0), new Vector2(0, 48 + high * .5f), new Vector2(Wide, high), Ui.Out(open / .35f)); float y = keyed ? -72 : -26;
                title.text = head; title.color = good ? Color.Lerp(Look.Of(Pigment.G), Look.Ink, .25f) : Ui.Night; title.rectTransform.anchoredPosition = new Vector2(0, y); text.text = body; text.rectTransform.anchoredPosition = new Vector2(0, y - 38); track.Shown = fill.Shown = progress >= 0; track.Rect.anchoredPosition = fill.Rect.anchoredPosition = new Vector2(0, y - 78); fill.Fill = progress; fill.Color = good ? Look.Of(Pigment.G) : Look.Of(Pigment.R); keys.Show(list, new Vector2(0, -34), 38, c, lit);
            }
        }

    }
}
