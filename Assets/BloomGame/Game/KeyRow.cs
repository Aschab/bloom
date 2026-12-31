using System;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>The buttons of a lesson in a row, drawn as they look on the device in use.</summary>
    public sealed class KeyRow
    {
        const int Max = 4; readonly Key[] keys = new Key[Max]; readonly Vector2 anchor;
        public KeyRow(Ui ui, RectTransform into, Vector2 a) { anchor = a; var was = ui.Here; ui.Into(into); for (int k = 0; k < Max; k++) { keys[k] = new Key(ui); keys[k].Hide(); } ui.Into(was); }
        public void Hide() { foreach (var k in keys) k.Hide(); }

        /// <summary>List: actions with spaces between them, a + behind one that is held. Lit: how strongly each is pressed right now, from 0 to 1.</summary>
        public void Show(string list, Vector2 at, float size, Controls c, Func<int, float> lit)
        {
            var parts = list == "" ? Array.Empty<string>() : list.Split(' '); float gap = size * .34f, total = -gap; foreach (var p in parts) total += Wide(p) + gap; float x = at.x - total * .5f;
            for (int k = 0; k < Max; k++) { if (k >= parts.Length) { keys[k].Hide(); continue; } float w = Wide(parts[k]); keys[k].Show(c.Label(parts[k].TrimEnd('+')), c.Gamepad, anchor, new Vector2(x + w * .5f, at.y), size, lit(k)); x += w + gap; }
            float Wide(string p) => Key.Wide(c.Label(p.TrimEnd('+')), c.Gamepad, size);
        }
    }

    /// <summary>What can be pressed on this screen, along its foot: a button and a word for each.</summary>
    public sealed class Hints
    {
        const int Max = 5; readonly Key[] keys = new Key[Max]; readonly Text[] words = new Text[Max]; static readonly Vector2 foot = new(.5f, 0); readonly float height;
        public Hints(Ui ui, Color ink, float y = 36) { height = y; for (int k = 0; k < Max; k++) { keys[k] = new Key(ui); words[k] = ui.Txt(foot, default, 19, TextAnchor.MiddleLeft, ink, Face.Strong, false); } Hide(); }
        public void Hide() { for (int k = 0; k < Max; k++) { keys[k].Hide(); words[k].enabled = false; } }

        /// <summary>Pairs of an action and a text key, already translated. An empty action shows the words alone.</summary>
        public void Show(Controls c, params (string action, string words)[] all)
        {
            float total = -34; for (int k = 0; k < all.Length; k++) { words[k].text = all[k].words; total += Wide(k) + words[k].preferredWidth + Gap(k); } float x = -total * .5f;
            for (int k = 0; k < Max; k++)
            {
                bool on = k < all.Length; words[k].enabled = on; if (!on) { keys[k].Hide(); continue; } float w = Wide(k); if (w > 0) keys[k].Show(Name(k), c.Gamepad, foot, new Vector2(x + (w - 10) * .5f, height), 30); else keys[k].Hide(); x += w;
                float len = words[k].preferredWidth; Ui.Place(words[k].rectTransform, foot, new Vector2(x + len * .5f, height), new Vector2(len + 4, 40)); x += len + Gap(k);
            }
            float Gap(int k) => all[k].words == "" ? 0 : 34; string Name(int k) => all[k].action is "<" ? "<" : c.Label(all[k].action); float Wide(int k) => all[k].action == "" ? 0 : Key.Wide(Name(k), c.Gamepad, 30) + 10;
        }
    }
}
