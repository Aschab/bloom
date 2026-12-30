using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>Tabi among the cards: a small stage of its own behind the menus, shown as a picture that flies to the selected card and settles on it.</summary>
    public sealed class Butterfly
    {
        const int Layer = 6; const float Size = 210;
        readonly PaperView paper; readonly Sfx sfx; readonly Camera cam; readonly RawImage picture; readonly RenderTexture target; Vector2 at, vel; float open, phase, clock, rest; static readonly Vector3 stage = new(0, -400, 0);

        public Butterfly(ArtCatalog a, Ui ui, Sfx s, bool onPaper = false)
        {
            paper = new PaperView(a); sfx = s; target = new RenderTexture(420, 420, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam = new GameObject("Paper stage", typeof(Camera)).GetComponent<Camera>(); cam.enabled = false; cam.targetTexture = target; cam.orthographic = true; cam.orthographicSize = .85f; cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = onPaper ? new Color(Look.Paper.r, Look.Paper.g, Look.Paper.b, 0) : new Color(Look.Ink.r, Look.Ink.g, Look.Ink.b, 0); cam.farClipPlane = 12; cam.transform.SetPositionAndRotation(stage + new Vector3(0, .5f, 5), Quaternion.Euler(0, 180, 0)); picture = new GameObject("Butterfly", typeof(RawImage)).GetComponent<RawImage>(); picture.transform.SetParent(ui.Root, false); picture.texture = target; picture.raycastTarget = false; Hide();
        }

        public void Dispose() { if (cam) cam.targetTexture = null; target.Release(); Object.Destroy(target); }
        public void Hide() { picture.enabled = false; open = 0; }

        /// <summary>perch: the place of the selected card, from the middle of the screen.</summary>
        public void Update(Vector2 perch, float dt)
        {
            if (!picture.enabled) { picture.enabled = true; at = new Vector2(0, 330); vel = Vector2.zero; open = 0; rest = 0; sfx.Play("tabi_fold", .55f); }
            clock += dt; open = Mathf.MoveTowards(open, 1, dt / .55f); var to = perch - at; bool there = to.magnitude < 14; rest = there ? rest + dt : 0; var sway = there ? Vector2.zero : new Vector2(Mathf.Sin(clock * 9), Mathf.Cos(clock * 13)) * 260; vel = Vector2.Lerp(vel, to * 7 + sway * Mathf.Clamp01(to.magnitude / 160), 1 - Mathf.Exp(-dt * 9)); if (open > .5f) at += vel * dt;
            phase += dt * Mathf.Lerp(20, 2.6f, Mathf.Clamp01(rest * 2.5f)); float lean = Mathf.Clamp(-vel.x * .05f, -28, 28); float fold = 1 - Mathf.SmoothStep(0, 1, open);
            paper.Draw(TabiForm.Butterfly, new PaperPose { Pos = stage + Vector3.up * .12f, Turn = Quaternion.Euler(8, 18 + fold * 200, -lean * .6f), Scale = 1, Fold = fold, Phase = phase, Amount = 1, Grow = 1, Glow = .10f }, cam, Layer); cam.Render();
            Ui.Place(picture.rectTransform, new Vector2(.5f, .5f), at, Vector2.one * Size); picture.transform.SetAsLastSibling();
        }
    }
}
