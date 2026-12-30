using System;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BloomGame
{
    /// <summary>The buttons of a lesson in a row, drawn as they look on the device in use.</summary>
    public sealed class KeyRow
    {
        const int Max = 4; readonly Image[] key = new Image[Max]; readonly Text[] name = new Text[Max]; readonly Sprite round, flat;

        public KeyRow(Ui ui, ArtCatalog a, Transform parent)
        {
            var c = new Vector2(.5f, .5f); for (int k = 0; k < Max; k++) { key[k] = ui.Img(a.uiBlob, c, Vector2.zero, Vector2.one, Look.Ink); name[k] = ui.Txt(c, Vector2.zero, 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold); key[k].transform.SetParent(parent, false); name[k].transform.SetParent(parent, false); }
            round = key[0].sprite; flat = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * .5f);
        }

        public void Hide() { for (int k = 0; k < Max; k++) key[k].enabled = name[k].enabled = false; }

        /// <summary>List: actions with spaces between them, a + behind one that is held. Lit: how strongly each is pressed right now, from 0 to 1.</summary>
        public void Show(string list, Vector2 at, Controls c, Func<int, float> lit)
        {
            var parts = list == "" ? Array.Empty<string>() : list.Split(' '); float total = 0; foreach (var p in parts) total += Wide(p) + 14; float x = at.x - total * .5f;
            for (int k = 0; k < Max; k++)
            {
                bool on = k < parts.Length; key[k].enabled = name[k].enabled = on; if (!on) continue; string a = parts[k].TrimEnd('+'), s = c.Label(a); float w = Wide(parts[k]), press = lit(k); bool ball = c.Gamepad && s.Length == 1; key[k].sprite = ball ? round : flat; var spot = new Vector2(x + w * .5f + 7, at.y);
                var col = a switch { "Red" => Look.Of(Pigment.R), "Yellow" => Look.Of(Pigment.Y), "Blue" => Look.Of(Pigment.B), _ => Look.Ink }; key[k].color = Color.Lerp(col, new Color(1, .84f, .42f), press * .8f);
                Ui.Place(key[k].rectTransform, new Vector2(.5f, .5f), spot, new Vector2(ball ? 56 : w, ball ? 56 : 42) * (1 + .16f * press)); Ui.Place(name[k].rectTransform, new Vector2(.5f, .5f), spot, new Vector2(w, 50)); name[k].text = s; name[k].fontSize = Mathf.RoundToInt((ball ? 28 : 21) * (1 + .12f * press)); x += w + 14;
            }
            float Wide(string p) { string s = c.Label(p.TrimEnd('+')); return c.Gamepad && s.Length == 1 ? 62 : 34 + s.Length * 12.5f; }
        }
    }

    /// <summary>The big card of a lesson: a short clip from the game, what to do, and the buttons, which light up when they are pressed in the clip. The world waits behind it.</summary>
    public sealed class LessonCard
    {
        [Serializable] sealed class Press { public string key; public float at, to; }
        [Serializable] sealed class Notes { public float seconds; public Press[] presses = Array.Empty<Press>(); }      // written beside each clip when it is filmed
        public const float Wait = .9f, Quiet = .3f; const float Wide = 704, High = 396;
        readonly Image edge, back, frame, goOn; readonly RawImage picture; readonly Text title, text, foot; readonly KeyRow keys; readonly VideoPlayer player; readonly RenderTexture screen; readonly RectTransform root; Notes notes; string shown = ""; float open, quiet;
        public bool Open => shown != "";

        public LessonCard(Ui ui, ArtCatalog a)
        {
            root = new GameObject("Lesson", typeof(RectTransform)).GetComponent<RectTransform>(); root.SetParent(ui.Root, false); var c = new Vector2(.5f, .5f); Ui.Place(root, c, Vector2.zero, Vector2.zero);
            edge = ui.Img(null, c, Vector2.zero, new Vector2(776, 706), Look.Ink); back = ui.Img(null, c, Vector2.zero, new Vector2(766, 696), Look.Paper); frame = ui.Img(null, c, new Vector2(0, 126), new Vector2(Wide + 8, High + 8), Look.Ink);
            screen = new RenderTexture(640, 360, 0) { name = "Lesson clip" }; picture = new GameObject("Clip", typeof(RawImage)).GetComponent<RawImage>(); picture.texture = screen; picture.raycastTarget = false; Ui.Place(picture.rectTransform, c, new Vector2(0, 126), new Vector2(Wide, High));
            title = ui.Txt(c, new Vector2(0, -104), 34, TextAnchor.MiddleCenter, Look.Ink, FontStyle.BoldAndItalic); text = ui.Para(c, new Vector2(0, -180), new Vector2(690, 112), 23, TextAnchor.MiddleCenter, Look.Ink);
            goOn = ui.Img(a.uiBar, c, new Vector2(0, -320), new Vector2(250, 40), Look.Of(Pigment.R)); foot = ui.Txt(c, new Vector2(0, -320), 21, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            foreach (var t in new Component[] { edge, back, frame, picture, title, text, goOn, foot }) t.transform.SetParent(root, false); keys = new KeyRow(ui, a, root);
            player = new GameObject("Lesson clip").AddComponent<VideoPlayer>(); player.playOnAwake = false; player.isLooping = true; player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = screen; player.audioOutputMode = VideoAudioOutputMode.None; player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; player.skipOnDrop = true; Hide();
        }

        public void Dispose() { screen.Release(); }

        public void Hide()
        {
            shown = ""; foreach (var g in new Graphic[] { edge, back, frame, picture, title, text, goOn, foot }) g.enabled = false; keys.Hide(); if (player.clip) player.Stop();
        }

        /// <summary>Id: the name of the clip. Returns true when the player has had time to read and then pressed the button to go on. Buttons of the fight that was just interrupted do not count.</summary>
        public bool Show(string id, string head, string body, string list, Controls c, float dt)
        {
            if (shown != id)
            {
                shown = id; open = 0; quiet = 0; foreach (var g in new Graphic[] { edge, back, title, text }) g.enabled = true; title.text = head; text.text = body; var clip = Resources.Load<VideoClip>("Lessons/" + id); var said = Resources.Load<TextAsset>("Lessons/" + id + ".keys"); notes = said ? JsonUtility.FromJson<Notes>(said.text) : new Notes(); frame.enabled = picture.enabled = clip;
                var old = RenderTexture.active; RenderTexture.active = screen; GL.Clear(false, true, Look.Paper); RenderTexture.active = old; player.clip = clip; if (clip) player.Play();
            }
            open += dt; float pop = 1 + .05f * Mathf.Pow(1 - Mathf.Clamp01(open * 5), 2); root.localScale = Vector3.one * pop; float now = player.clip ? (float)player.time : 0; keys.Show(list, new Vector2(0, -262), c, k => Lit(list.Split(' ')[k].TrimEnd('+'), now));
            bool ready = open > Wait; goOn.enabled = foot.enabled = ready; if (ready) { foot.text = c.Label("Confirm") + "   " + Loc.Get("learn.go"); goOn.rectTransform.localScale = Vector3.one * (1 + .03f * Mathf.Sin(open * 5)); }
            bool yes = ready && quiet > Quiet && c.Confirm.WasPressedThisFrame(); quiet = c.Pressed ? 0 : quiet + dt; return yes;
        }

        float Lit(string key, float now) { foreach (var p in notes.presses) if (p.key == key && now >= p.at && now <= p.to + .12f) return now <= p.to ? 1 : 1 - (now - p.to) / .12f; return 0; }
    }
}
