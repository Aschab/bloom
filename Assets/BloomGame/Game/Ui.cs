using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>A canvas and the few shapes every screen is built from. Laid out for 1280x800 and up.</summary>
    public sealed class Ui
    {
        readonly Canvas canvas; readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public Transform Root => canvas.transform;

        public Ui(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler)); canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 800); sc.matchWidthOrHeight = .5f;
        }

        public void Show(bool on) => canvas.enabled = on;
        public void CaptureWith(Camera c) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = c; canvas.planeDistance = .5f; }

        public Image Img(Texture2D t, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var i = new GameObject("i", typeof(Image)).GetComponent<Image>(); i.transform.SetParent(canvas.transform, false); if (t) i.sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f); i.color = c; i.raycastTarget = false; Place(i.rectTransform, anchor, pos, size); return i;
        }

        public Image Fill(Texture2D t, Vector2 anchor, Vector2 pos, Vector2 size, Color c) { var i = Img(t, anchor, pos, size, c); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i; }

        public Text Txt(Vector2 anchor, Vector2 pos, int size, TextAnchor align, Color c, FontStyle style)
        {
            var t = new GameObject("t", typeof(Text), typeof(Outline)).GetComponent<Text>(); t.transform.SetParent(canvas.transform, false); t.font = font; t.fontSize = size; t.alignment = align; t.color = c; t.fontStyle = style; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            Tone(t, c); var o = t.GetComponent<Outline>(); o.effectDistance = Vector2.one * Mathf.Max(1, size / 28f); Place(t.rectTransform, anchor, pos, new Vector2(260, 60)); return t;
        }

        /// <summary>Colours a text and gives it the halo that keeps it readable on scenery.</summary>
        public static void Tone(Text t, Color c) { t.color = c; t.GetComponent<Outline>().effectColor = c.grayscale > .6f ? new Color(0, 0, 0, .6f) : new Color(1, .96f, .88f, .8f); }

        /// <summary>Text that wraps inside a box. It sits on paper, so it needs no halo.</summary>
        public Text Para(Vector2 anchor, Vector2 pos, Vector2 box, int size, TextAnchor align, Color c, FontStyle style = FontStyle.Normal) { var t = Txt(anchor, pos, size, align, c, style); t.rectTransform.sizeDelta = box; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.lineSpacing = 1.1f; t.GetComponent<Outline>().enabled = false; return t; }

        public Vector2 Size => ((RectTransform)canvas.transform).rect.size;
        public bool Over(RectTransform r, Vector2 screen) => RectTransformUtility.RectangleContainsScreenPoint(r, screen, canvas.renderMode == RenderMode.ScreenSpaceCamera ? canvas.worldCamera : null);

        public static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }
    }
}
