using System;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>What lies between playing and everything else: bubbles of black and white ink fill the screen, something changes behind them, and they shrink away. Where flashes are turned off it is a plain sheet of paper, and out of the dark it is always black.</summary>
    public sealed class Veil
    {
        const float Closes = .80f, Stays = .10f, Opens = .95f; static readonly int full = Shader.PropertyToID("_Full"), rise = Shader.PropertyToID("_Rise"), leaves = Shader.PropertyToID("_Leaves"), seed = Shader.PropertyToID("_Seed");
        readonly Ui ui = new("Veil", 9); readonly Image sheet, foam; readonly Material ink; Action mid; Color tone = Look.Paper; float t, hold, age, number; bool closing, bubbles;
        /// <summary>It begins to cover the screen, or to clear it.</summary>
        public Action<bool> Moves;
        public bool Busy => mid != null || t > .35f && (hold > 0 || bubbles || tone == Look.Paper);

        public Veil(ArtCatalog a)
        {
            foam = ui.Img("", new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000), Color.white); foam.material = ink = new Material(a.uiBubbles); foam.enabled = false; sheet = ui.Img("", new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000), Look.Paper); t = 1;
        }

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        /// <summary>The next cover ends in this colour. It goes back to paper when it has lifted.</summary>
        public void Tone(Color c) => tone = c;
        /// <summary>Covers everything now and stays for a while.</summary>
        public void Hold(Color c, float seconds) { tone = c; t = 1; hold = seconds; bubbles = false; }

        public void Through(Action a)
        {
            if (mid != null) return; mid = a; closing = true; bubbles = Store.Settings.flashes; age = 0; ink.SetFloat(seed, number = (number + 1) % 9); if (bubbles) Moves?.Invoke(true);
        }

        public void Update(float dt)
        {
            age += dt; bool paper = tone == Look.Paper;
            if (closing) { t = Mathf.MoveTowards(t, 1, dt / (bubbles ? Closes : .33f)); if (t >= 1) { closing = false; hold = Stays; var a = mid; mid = null; a(); if (bubbles && paper) Moves?.Invoke(false); } }
            else if ((hold -= dt) <= 0) t = Mathf.MoveTowards(t, 0, dt / (bubbles && paper ? Opens : paper ? .55f : 1.4f));
            float flat = !bubbles ? t : paper ? 0 : closing ? Mathf.InverseLerp(.80f, 1, t) : t; sheet.enabled = flat > 0; sheet.color = new Color(tone.r, tone.g, tone.b, Mathf.SmoothStep(0, 1, flat));
            foam.enabled = bubbles && t > 0 && (paper || closing); if (foam.enabled) { ink.SetFloat(full, t); ink.SetFloat(rise, age); ink.SetFloat(leaves, closing ? 0 : 1); } if (t <= 0 && !closing) { tone = Look.Paper; bubbles = false; }
        }
    }
}
