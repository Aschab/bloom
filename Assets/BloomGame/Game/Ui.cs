using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BloomGame
{
    /// <summary>What a text is for. Text and Strong are for sentences. Slant is for lines somebody says, never below size 24: its word spaces are narrow. Name is Moonfold: names, titles, scrolls. Storm is Inkstorm: numbers and shouts of a fight. Reed is Bloom Reed: short labels.</summary>
    public enum Face { Text, Slant, Strong, Name, Storm, Reed }

    /// <summary>A canvas and the painted pieces every screen is built from. Laid out for 1280x800 and up.</summary>
    public sealed class Ui
    {
        public static readonly Color Gold = new(.62f, .42f, .10f), Shine = new(1, .80f, .36f), Dim = new(.12f, .09f, .14f), Night = new(.16f, .13f, .17f), Stamp = new(.70f, .10f, .09f);
        static readonly string[] files = { "AlegreyaSans-Medium", "AlegreyaSans-MediumItalic", "AlegreyaSans-ExtraBold", "BloomMoonfold", "BloomInkstorm", "BloomReed" }; static readonly Font[] fonts = new Font[files.Length]; static readonly Dictionary<string, Sprite> sprites = new(); static Material wet;
        /// <summary>Pieces whose corners keep their shape when they are stretched: left, bottom, right, top.</summary>
        static readonly Dictionary<string, Vector4> corners = new() { ["Plate"] = Vector4.one * 20, ["Sheet"] = Vector4.one * 28, ["Gold"] = Vector4.one * 92, ["Roller"] = new Vector4(40, 0, 40, 0), ["Seal"] = Vector4.one * 26 };

        readonly Canvas canvas;
        public RectTransform Root => (RectTransform)canvas.transform;
        /// <summary>Where new pieces go: a group, or the canvas itself.</summary>
        public RectTransform Here { get; private set; }

        public Ui(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler)); canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order; canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1; Here = Root;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 800); sc.matchWidthOrHeight = .5f; if (!wet) wet = ArtCatalog.Load().uiInk;
        }

        public void Show(bool on) => canvas.enabled = on;
        public void CaptureWith(Camera c) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = c; canvas.planeDistance = .5f; canvas.sortingOrder += 100; }

        /// <summary>Everything made from now on goes into this group. Null: back to the canvas.</summary>
        public void Into(RectTransform group) => Here = group ? group : Root;
        /// <summary>A group as large as whatever it stands in.</summary>
        public RectTransform Group(string name, Transform parent = null) { var g = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); g.SetParent(parent ? parent : Here, false); g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.offsetMin = g.offsetMax = Vector2.zero; return g; }

        // ------------------------------------------------------------ pictures
        static Font Font(Face f) => fonts[(int)f] ? fonts[(int)f] : fonts[(int)f] = Resources.Load<Font>("Fonts/" + files[(int)f]);

        public static Sprite Piece(string name)
        {
            if (sprites.TryGetValue(name, out var s) && s) return s; var t = ArtCatalog.Load().Piece(name); return sprites[name] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, corners.GetValueOrDefault(name));
        }

        /// <summary>A painted piece from ArtSource/textures.py, or a plain rectangle when the name is empty.</summary>
        public Image Img(string piece, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var i = new GameObject(piece == "" ? "i" : piece, typeof(Image)).GetComponent<Image>(); i.transform.SetParent(Here, false); if (piece != "") { i.sprite = Piece(piece); if (corners.ContainsKey(piece)) i.type = Image.Type.Sliced; }
            i.color = c; i.raycastTarget = false; Place(i.rectTransform, anchor, pos, size); return i;
        }
        public Image Img(Texture2D t, Vector2 anchor, Vector2 pos, Vector2 size, Color c) { var i = Img("", anchor, pos, size, c); i.sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f); return i; }
        public RawImage Raw(Vector2 anchor, Vector2 pos, Vector2 size, Texture t = null) { var r = new GameObject("Picture", typeof(RawImage)).GetComponent<RawImage>(); r.transform.SetParent(Here, false); r.texture = t; r.raycastTarget = false; Place(r.rectTransform, anchor, pos, size); return r; }

        /// <summary>A shape that can be painted on, from nothing to whole, and ends in bristles as long as this many units.</summary>
        public Inked Paint(string piece, Vector2 anchor, Vector2 pos, Vector2 size, Color c, float bristles = 26) => Wetten(Img(piece, anchor, pos, size, c), bristles);
        public static Inked Wetten(Graphic g, float bristles = 26) { g.material = wet; var w = g.gameObject.AddComponent<Inked>(); w.Bristles = bristles; return w; }

        // ------------------------------------------------------------ words
        public Text Txt(Vector2 anchor, Vector2 pos, int size, TextAnchor align, Color c, Face face = Face.Text, bool halo = true)
        {
            var t = new GameObject("t", typeof(Text), typeof(Outline)).GetComponent<Text>(); t.transform.SetParent(Here, false); t.font = Font(face); t.fontSize = size; t.alignment = align; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            Tone(t, c); var o = t.GetComponent<Outline>(); o.effectDistance = Vector2.one * Mathf.Clamp(size / 22f, 1, 3); o.enabled = halo; Place(t.rectTransform, anchor, pos, new Vector2(260, 60)); return t;
        }

        /// <summary>Colours a text and gives it the halo that keeps it readable on scenery.</summary>
        public static void Tone(Text t, Color c) { t.color = c; t.GetComponent<Outline>().effectColor = c.grayscale > .6f ? new Color(.08f, .06f, .09f, .62f) : new Color(1, .96f, .88f, .85f); }
        public static void Turn(Text t, Face f) => t.font = Font(f);

        /// <summary>Text that wraps inside a box. It sits on paper, so it needs no halo.</summary>
        public Text Para(Vector2 anchor, Vector2 pos, Vector2 box, int size, TextAnchor align, Color c, Face face = Face.Text) { var t = Txt(anchor, pos, size, align, c, face, false); t.rectTransform.sizeDelta = box; t.horizontalOverflow = HorizontalWrapMode.Wrap; return t; }

        // ------------------------------------------------------------ places
        public Vector2 Size => ((RectTransform)canvas.transform).rect.size;
        public bool Over(RectTransform r, Vector2 screen) => RectTransformUtility.RectangleContainsScreenPoint(r, screen, canvas.renderMode == RenderMode.ScreenSpaceCamera ? canvas.worldCamera : null);
        /// <summary>Makes a line smaller when it would not fit.</summary>
        public static void Fit(Text t, int size, float room) { t.fontSize = size; float w = t.preferredWidth; if (w > room) t.fontSize = Mathf.Max(8, (int)(size * room / w)); }
        public static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; r.sizeDelta = size; }
        public static Color Fade(Color c, float a) { c.a = a; return c; }

        /// <summary>Movement with a little weight: quick, slightly past the end, back.</summary>
        public static float Spring(float t) { t = Mathf.Clamp01(t); float s = t - 1; return 1 + 2.4f * s * s * s + 1.4f * s * s; }
        public static float Out(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
    }

    /// <summary>Tells the shader UiInk how much of a shape or a word is painted, from left to right.</summary>
    public sealed class Inked : BaseMeshEffect
    {
        float fill = 1; public float Bristles = 26; static readonly List<UIVertex> all = new(); UIVertex v;
        public Image Image => (Image)graphic; public RectTransform Rect => graphic.rectTransform; public Color Color { get => graphic.color; set => graphic.color = value; }
        public bool Shown { get => graphic.enabled; set => graphic.enabled = value; }
        public float Fill { get => fill; set { value = Mathf.Clamp01(value); if (Mathf.Abs(value - fill) < .0004f && value is > 0 and < 1 || value == fill) return; fill = value; graphic.SetVerticesDirty(); } }

        public override void ModifyMesh(VertexHelper vh)
        {
            int n = vh.currentVertCount; if (n == 0) return; float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; for (int k = 0; k < n; k++) { vh.PopulateUIVertex(ref v, k); var p = v.position; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            float w = Mathf.Max(1, x1 - x0), h = Mathf.Max(1, y1 - y0), rag = Mathf.Min(.6f, Bristles / w); for (int k = 0; k < n; k++) { vh.PopulateUIVertex(ref v, k); v.uv1 = new Vector4((v.position.x - x0) / w, (v.position.y - y0) / h, fill, rag); vh.SetUIVertex(v, k); }
        }
    }

    /// <summary>The button of an action as it looks on the device in use: a cream label for a key, a black disc with a coloured letter for a pad.</summary>
    public sealed class Key
    {
        readonly Image plate, disc, rim; readonly Text name; public readonly RectTransform Root;
        public Key(Ui ui)
        {
            var c = Vector2.one * .5f; var was = ui.Here; Root = ui.Group("Key"); Ui.Place(Root, c, Vector2.zero, Vector2.zero); ui.Into(Root); rim = ui.Img("Blob", c, Vector2.zero, Vector2.one, Ui.Gold); disc = ui.Img("Blob", c, Vector2.zero, Vector2.one, Look.Ink); plate = ui.Img("Plate", c, Vector2.zero, Vector2.one, Color.white); name = ui.Txt(c, Vector2.zero, 22, TextAnchor.MiddleCenter, Look.Ink, Face.Reed, false); ui.Into(was);
        }
        public static float Wide(string label, bool pad, float size) => pad && label.Length < 3 ? size * 1.08f : size * (.62f + .40f * label.Length);
        public void Hide() => Root.gameObject.SetActive(false);
        /// <summary>Press: how strongly it is pressed right now, from 0 to 1.</summary>
        public void Show(string label, bool pad, Vector2 anchor, Vector2 pos, float size, float press = 0, float alpha = 1)
        {
            if (!Root.gameObject.activeSelf) Root.gameObject.SetActive(true); bool ball = pad && label.Length < 3; float w = Wide(label, pad, size), big = 1 + .14f * press; Ui.Place(Root, anchor, pos, Vector2.zero); Root.localScale = Vector3.one * big; plate.enabled = !ball; disc.enabled = rim.enabled = ball;
            plate.rectTransform.sizeDelta = new Vector2(w, size); plate.color = Ui.Fade(Color.Lerp(Color.white, Ui.Shine, press * .8f), alpha); disc.rectTransform.sizeDelta = Vector2.one * (size * 1.06f); rim.rectTransform.sizeDelta = Vector2.one * (size * 1.22f); disc.color = Ui.Fade(Look.Ink, alpha); rim.color = Ui.Fade(Color.Lerp(new Color(.86f, .66f, .30f), Color.white, press), alpha);
            name.text = label; name.fontSize = Mathf.RoundToInt(size * (ball ? .78f : .66f)); name.color = Ui.Fade(!ball ? Look.Ink : label switch { "A" => new Color(.52f, .82f, .44f), "B" => new Color(.94f, .36f, .32f), "X" => new Color(.40f, .66f, .98f), "Y" => new Color(.97f, .80f, .30f), _ => Look.Paper }, alpha);
        }
    }

    /// <summary>A hanging scroll: a sheet between two wooden rods on a red cord. It rolls open from the top, and what is Inside appears with it: anchor that to the top edge.</summary>
    public sealed class Hanging
    {
        const float Rod = 34; readonly Image shade, sheet, top, low, cord, frame, glow; public readonly RectTransform Root, Inside; public float Open { get; private set; }
        public Hanging(Ui ui)
        {
            var c = Vector2.one * .5f; Root = ui.Group("Scroll"); Ui.Place(Root, c, Vector2.zero, Vector2.zero); ui.Into(Root); shade = ui.Img("Sheet", c, Vector2.zero, Vector2.one, new Color(.10f, .06f, .10f, .30f)); glow = ui.Img("Blob", c, Vector2.zero, Vector2.one, Color.clear); cord = ui.Img("Cord", c, Vector2.zero, Vector2.one, Color.white); sheet = ui.Img("Sheet", c, Vector2.zero, Vector2.one, Color.white);
            Inside = ui.Group("Inside"); Inside.gameObject.AddComponent<RectMask2D>(); frame = ui.Img("Gold", c, Vector2.zero, Vector2.one, Color.white); top = ui.Img("Roller", c, Vector2.zero, Vector2.one, Color.white); low = ui.Img("Roller", c, Vector2.zero, Vector2.one, Color.white); ui.Into(Inside);
        }

        public void Hide() { if (Root.gameObject.activeSelf) Root.gameObject.SetActive(false); }

        /// <summary>Pos: the middle of the whole open sheet. Open: how far it is unrolled. Gold: how strongly its golden frame shows. Cord 0 hides the cord.</summary>
        public void Show(Vector2 anchor, Vector2 pos, Vector2 size, float open, float gold = 0, float rope = 0, float alpha = 1)
        {
            if (!Root.gameObject.activeSelf) Root.gameObject.SetActive(true); Open = open = Mathf.Clamp01(open); Ui.Place(Root, anchor, pos, Vector2.zero); var c = Vector2.one * .5f; float h = Mathf.Max(8, size.y * open), y0 = size.y * .5f, mid = y0 - h * .5f, k = Rod * Mathf.Clamp(size.x / 420, .72f, 1.1f);
            var white = new Color(1, 1, 1, alpha); Ui.Place(sheet.rectTransform, c, new Vector2(0, mid), new Vector2(size.x, h)); sheet.color = white; Ui.Place(shade.rectTransform, c, new Vector2(7, mid - 9), new Vector2(size.x + 8, h + 14)); shade.color = new Color(.10f, .06f, .10f, .30f * alpha);
            Ui.Place(Inside, c, new Vector2(0, mid), new Vector2(size.x - 8, h)); foreach (var (rod, y) in new[] { (top, y0 + k * .28f), (low, y0 - h - k * .28f) }) { float s = k / 40; Ui.Place(rod.rectTransform, c, new Vector2(0, y), new Vector2((size.x + 62) / s, 56)); rod.rectTransform.localScale = Vector3.one * s; rod.color = white; }
            frame.enabled = gold > .01f; frame.color = new Color(1, 1, 1, gold * alpha); Ui.Place(frame.rectTransform, c, new Vector2(0, mid), new Vector2(size.x - 6, h - 4)); cord.enabled = rope > 0; Ui.Place(cord.rectTransform, c, new Vector2(0, y0 + rope * .5f - 6), new Vector2(rope * .25f, rope)); cord.color = white;
        }
    }
    /// <summary>A pot of paint: a black brushed rim and the colour stirred inside.</summary>
    public sealed class Pot
    {
        readonly Image rim, paint; readonly Vector2 anchor;
        public Pot(Ui ui, Vector2 a, bool rough = false) { anchor = a; rim = ui.Img(rough ? "Orb" : "Blob", a, Vector2.zero, Vector2.one, Look.Ink); paint = ui.Img("Swirl", a, Vector2.zero, Vector2.one, Color.white); paint.type = Image.Type.Filled; paint.fillMethod = Image.FillMethod.Vertical; Hide(); }
        public void Hide() => rim.enabled = paint.enabled = false;
        /// <summary>Full: how high the paint stands in it. Turn: degrees, for stirring.</summary>
        public void Show(Vector2 pos, float size, Color c, float full = 1, float alpha = 1, float turn = 0) { rim.enabled = true; paint.enabled = full > 0; Ui.Place(rim.rectTransform, anchor, pos, Vector2.one * size); Ui.Place(paint.rectTransform, anchor, pos, Vector2.one * (size * .70f)); rim.color = Ui.Fade(Look.Ink, alpha); paint.color = Ui.Fade(c, alpha * c.a); paint.fillAmount = full; paint.rectTransform.localRotation = Quaternion.Euler(0, 0, full < 1 ? 0 : turn); }
    }
}
