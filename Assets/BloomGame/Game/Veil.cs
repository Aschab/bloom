using System;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>What lies between playing and everything else: black and white ink is poured over the screen until it is full, something changes behind it, and clear water opens it again. Every time from another side. Where flashes are turned off it is a plain sheet of paper, and out of the dark it is always black.</summary>
    public sealed class Veil
    {
        const float Closes = 1.05f, Stays = .12f, Opens = 1.2f, Still = .06f; static readonly int pour = Shader.PropertyToID("_Pour"), from = Shader.PropertyToID("_From");
        readonly Ui ui = new("Veil", 9); readonly Image sheet; readonly Net net; readonly Material ink; readonly System.Random dice = new(); Action mid, late; Color tone = Look.Paper; float t, hold; int side, way; bool closing, pours;
        /// <summary>It begins to cover the screen, or to clear it.</summary>
        public Action<bool> Moves;
        /// <summary>It is on its way over the screen: what is open stays as it is, and nothing listens to buttons.</summary>
        public bool Covers => mid != null;
        public bool Busy => mid != null || t > .35f && (hold > 0 || pours || tone == Look.Paper);

        public Veil(ArtCatalog a)
        {
            net = ui.Group("Pour").gameObject.AddComponent<Net>(); net.raycastTarget = false; net.material = ink = new Material(a.uiPour); sheet = ui.Img("", new Vector2(.5f, .5f), Vector2.zero, new Vector2(4000, 4000), Look.Paper); t = 1;
        }

        public void CaptureWith(Camera c) => ui.CaptureWith(c);
        /// <summary>The next cover ends in this colour. It goes back to paper when it has lifted.</summary>
        public void Tone(Color c) => tone = c;
        /// <summary>Covers everything now and stays for a while.</summary>
        public void Hold(Color c, float seconds) { tone = c; t = 1; hold = seconds; pours = false; }

        /// <summary>Done as soon as nobody can see it: now, or when the ink that is on its way has covered everything.</summary>
        public void Behind(Action a) { if (mid == null) a(); else late += a; }

        public void Through(Action a)
        {
            if (mid != null) return; mid = a; closing = true; pours = Store.Settings.flashes; if (!pours) return; Moves?.Invoke(true);
            side = (side + 2 + dice.Next(5)) % 8; way = (way + 1 + dice.Next(2)) % 3; if (way == 2) side |= 1;      // never from where it came the last time, and a bloom always opens out of a corner
            ink.SetVector(from, new Vector4((side * 45 + dice.Next(-12, 13)) * Mathf.Deg2Rad, way, dice.Next(2), (float)dice.NextDouble() * 40));
        }

        public void Update(float dt)
        {
            bool paper = tone == Look.Paper;
            if (closing) { t = Mathf.MoveTowards(t, 1, dt / (pours ? Closes : .33f)); if (t >= 1) { closing = false; hold = Stays; Action a = mid, l = late; mid = late = null; l?.Invoke(); a(); if (pours && paper) Moves?.Invoke(false); } }
            else if ((hold -= dt) <= 0) t = Mathf.MoveTowards(t, 0, dt / (pours && paper ? Opens : paper ? .55f : 1.4f));
            float flat = !pours ? t : paper ? 0 : closing ? Mathf.InverseLerp(.80f, 1, t) : t; sheet.enabled = flat > 0; sheet.color = new Color(tone.r, tone.g, tone.b, Mathf.SmoothStep(0, 1, flat));
            bool flows = pours && t > 0 && (paper || closing); net.Rest(!flows);
            if (flows) ink.SetFloat(pour, closing ? t : hold > 0 ? 1 + Still * (1 - hold / Stays) : 2 - (1 - Still) * t); if (t <= 0 && !closing) { tone = Look.Paper; pours = false; }
        }
    }

    /// <summary>A net over the whole screen. Where the ink comes from is only worked out at its knots: it costs little, and the thinnest seams stay clean.</summary>
    public sealed class Net : Graphic
    {
        const int Wide = 320, High = 180; bool woven;
        /// <summary>Not drawn for now. Hidden, it would never be woven, so the first time it waits for that.</summary>
        public void Rest(bool on) { on &= woven; if (canvasRenderer.cull == on) return; canvasRenderer.cull = on; OnCullingChanged(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            woven = true; vh.Clear(); var r = rectTransform.rect; for (int y = 0; y <= High; y++) for (int x = 0; x <= Wide; x++) vh.AddVert(new Vector3(r.x + r.width * x / Wide, r.y + r.height * y / High), Color.white, Vector4.zero);
            for (int y = 0; y < High; y++) for (int x = 0; x < Wide; x++) { int k = y * (Wide + 1) + x; vh.AddTriangle(k, k + Wide + 1, k + Wide + 2); vh.AddTriangle(k, k + Wide + 2, k + 1); }
        }
    }
}
