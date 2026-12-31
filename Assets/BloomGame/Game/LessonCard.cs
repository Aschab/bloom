using System;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>The big scroll of a lesson: a short clip from the game, what to do, and the buttons, which light up when they are pressed in the clip. The world waits behind it.</summary>
    public sealed class LessonCard
    {
        public const float Wait = .9f, Quiet = .3f; const float Wide = 712, High = 654, Film = 672;
        readonly Hanging scroll; readonly Text title, text, foot; readonly Inked line, goOn; readonly Key key; readonly KeyRow keys; readonly Clip clip; string shown = ""; float open, quiet;
        public bool Open => shown != "";

        public LessonCard(Ui ui)
        {
            scroll = new Hanging(ui); var c = new Vector2(.5f, 1); clip = new Clip(scroll.Inside); Ui.Place(clip.Picture.rectTransform, c, new Vector2(0, -26 - Film * .28125f), new Vector2(Film, Film * .5625f));
            title = ui.Txt(c, new Vector2(0, -432), 36, TextAnchor.MiddleCenter, Ui.Night, Face.Name, false); line = ui.Paint("Line", c, new Vector2(0, -456), new Vector2(300, 9), Ui.Night, 40); text = ui.Para(c, new Vector2(0, -504), new Vector2(640, 90), 22, TextAnchor.MiddleCenter, Look.Ink); keys = new KeyRow(ui, scroll.Inside, c);
            goOn = ui.Paint("Stroke", c, new Vector2(0, -624), new Vector2(330, 44), Look.Of(Pigment.R), 40); key = new Key(ui); foot = ui.Txt(c, new Vector2(24, -624), 22, TextAnchor.MiddleCenter, Look.Paper, Face.Strong, false); ui.Into(null); Hide();
        }

        public void Dispose() => clip.Dispose();
        public void Hide() { shown = ""; scroll.Hide(); clip.Stop(); }

        /// <summary>Id: the name of the clip. Returns true when the player has had time to read and then pressed the button to go on. Buttons of the fight that was just interrupted do not count.</summary>
        public bool Show(string id, string head, string body, string list, Controls c, float dt)
        {
            if (shown != id) { shown = id; open = quiet = 0; title.text = head; text.text = body; clip.Play(id); }
            open += dt; scroll.Show(Vector2.one * .5f, new Vector2(0, -4), new Vector2(Wide, High), Ui.Out(open / .45f), 0, 60); line.Rect.sizeDelta = new Vector2(title.preferredWidth + 90, 9); line.Fill = Ui.Out((open - .3f) / .5f); keys.Show(list, new Vector2(0, -574), 40, c, k => clip.Lit(list.Split(' ')[k].TrimEnd('+')));
            bool ready = open > Wait; goOn.Shown = foot.enabled = ready; if (ready) { goOn.Fill = Ui.Out((open - Wait) / .3f); foot.text = Loc.Get("learn.go"); string s = c.Label("Confirm"); key.Show(s, c.Gamepad, new Vector2(.5f, 1), new Vector2(-foot.preferredWidth * .5f - 24, -624), 31, .3f + .3f * Mathf.Sin(open * 5)); } else key.Hide();
            bool yes = ready && quiet > Quiet && c.Confirm.WasPressedThisFrame(); quiet = c.Pressed ? 0 : quiet + dt; return yes;
        }
    }
}
