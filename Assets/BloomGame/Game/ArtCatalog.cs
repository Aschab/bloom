using System;
using UnityEngine;

namespace BloomGame
{
    [Serializable] public sealed class ClipInfo { public string name; public int start, count; public bool loop; public int[] marks; public AnimationClip clip; }
    [Serializable] public sealed class NamedMesh { public string name; public Mesh mesh; }
    [Serializable] public sealed class SoundGroup { public string name; public AudioClip[] clips; public float volume = 1; }
    [Serializable] public sealed class PaintImage { public string name; public float aspect; }
    [Serializable] public sealed class CrowdModel
    {
        public string name; public Mesh mesh; public int bones; public string[] boneNames; public ClipInfo[] clips; public Vector4[] rows;
        public ClipInfo Clip(string n) => Array.Find(clips, c => c.name == n);
    }

    /// <summary>Everything the game draws or plays, collected by the art baker (menu Bloom/Rebuild).</summary>
    public sealed class ArtCatalog : ScriptableObject
    {
        public GameObject girl, deer;
        public ClipInfo[] girlClips;
        public CrowdModel[] crowd;
        public NamedMesh[] props;
        public PaperForm[] tabi;
        public Material paper, ink, inkGirl, inkTwoSided, inkCrowd, inkFlora, ground, stroke, drop, petal, warning, sky, painting, sign, flock, ribbon, trail, birth, backdrop, light, uiInk, uiBubbles, goo, gooCrowd, gooStrand, gooEye;
        public Texture2D[] ui;
        public SoundGroup[] sounds; public AudioClip[] stems;
        public PaintImage[] paintings;

        public Texture2D Piece(string n) => Array.Find(ui, t => t.name == n);
        public Mesh Prop(string n) => Array.Find(props, p => p.name == n).mesh;
        /// <summary>Paintings use a handful of well over a hundred pictures, so each is loaded when needed. PaintingView lets them go.</summary>
        public Texture2D Image(string n) => Resources.Load<Texture2D>("Painting/" + n);
        public Core.ArtInfo[] PaintingList() => Array.ConvertAll(paintings, p => new Core.ArtInfo { Name = p.name, Aspect = p.aspect });
        public static ArtCatalog Load() => Resources.Load<ArtCatalog>("ArtCatalog");
    }

    /// <summary>Palette and fog, shared by every shader.</summary>
    public static class Look
    {
        /// <summary>A colour for the "_Wash" of the ink shader, set as a vector. As dark as the looks of all bodies were tuned with, but with its own hue: yellow has to stay yellow, because colour says which stroke to use.</summary>
        public static Vector4 Wash(Color c) { static float Light(Color x) => .30f * x.r + .56f * x.g + .14f * x.b; var l = c.linear; float deep = Light(l.linear) / Mathf.Max(1e-4f, Light(l)); return new Vector4(l.r * deep, l.g * deep, l.b * deep, c.a); }

        public static readonly Color Paper = Hex(0xF3E6CA), Ink = Hex(0x25202A);
        static readonly Color[] pigments = { Ink, Hex(0xCB2E31), Hex(0x388458), Hex(0x255DBB), Hex(0xC23A86), Hex(0xF0C033), Hex(0x27B0AA), Hex(0xFFFBEF), Hex(0x17131C),
            Hex(0xF08A24), Hex(0x7D3F9F), Hex(0xE4532A), Hex(0xF5A31C), Hex(0x9CC23C), Hex(0x3A3B9E) };      // in the order of Pigment
        public static Color Of(Core.Pigment p) => pigments[(int)p];

        public static Color Hex(string h) => Hex(System.Convert.ToInt32(h, 16));
        static Color Hex(int h) => new((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);

        public static void Apply()
        {
            Shader.SetGlobalVector("_BloomPaper", Paper.linear); Shader.SetGlobalVector("_BloomSheet", Paper.linear);
            Shader.SetGlobalVector("_BloomInk", Ink.linear);
            Shader.SetGlobalVector("_BloomFog", new Vector4(22, 105, .93f, 0));
            Shader.SetGlobalVectorArray("_BloomPigments", Array.ConvertAll(pigments, c => (Vector4)c.linear));
        }

        /// <summary>The paper a chapter is painted on. Fog is that paper showing through, so it changes too.</summary>
        public static void Mood(Core.ChapterDef d) => Shader.SetGlobalVector("_BloomPaper", Hex(d.paper).linear);
    }

    /// <summary>Player-facing text by key. English only for now.</summary>
    public static class Loc
    {
        static System.Collections.Generic.Dictionary<string, string> map;
        public static bool Knows(string key) => Get(key) != key;
        public static string Get(string key)
        {
            if (map == null)
            {
                map = new();
                foreach (var line in Resources.Load<TextAsset>("Data/English").text.Split('\n'))
                {
                    int a = line.IndexOf(','), b = line.LastIndexOf(','); if (a < 0 || b <= a) continue;
                    map[line[..a]] = line[(a + 1)..b].Trim('"').Replace("\\n", "\n");
                }
            }
            return map.TryGetValue(key, out var v) ? v : key;
        }
    }
}
