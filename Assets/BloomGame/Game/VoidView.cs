using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>The forgotten land of the prologue: black water that turns to paper where somebody walks, the white wash that uncovers the forest, and the colours that return in waves.</summary>
    public sealed class VoidView
    {
        const int Size = 2048; const float Across = 196, Whole = 420;
        readonly Material mat; readonly RenderTexture trail; readonly CommandBuffer cmd = new() { name = "Bloom trail" }; readonly Mesh mesh = new() { name = "Trail" }; readonly Camera cam;
        readonly List<Vector3> v = new(64); readonly List<Vector4> seg = new(64), ex = new(64); readonly List<int> tri = new(96); readonly Vector4[] rings = new Vector4[12], waves = new Vector4[3]; readonly Vector3[] pen = new Vector3[2]; readonly bool[] down = new bool[2]; readonly float[] far = new float[2];
        Vector4 dark, hues, maple; Color paper; int held, spread, ring;      // held: what is hers, spread: what the land has back
         bool clear, washing, own; static readonly Color grey = new(.900f, .885f, .850f), mist = new(.90f, .90f, .89f);
        public bool Dark => dark.x > 0;
        /// <summary>Dark, and no light on its way yet.</summary>
        public bool Blind => Dark && !washing;
        /// <summary>Whether water shows what stands above it.</summary>
        public bool Glass => own;

        public VoidView(ArtCatalog a, Camera c)
        {
            mat = a.trail; cam = c; trail = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Trail", wrapMode = TextureWrapMode.Clamp }; trail.Create(); Shader.SetGlobalTexture("_BloomTrail", trail); Shader.SetGlobalVector("_BloomTrailArea", new Vector4(0, -46, 1 / Across, 0)); Off();
        }

        public void Dispose() { trail.Release(); cmd.Release(); }

        /// <summary>Any other place: nothing is dark and nothing lacks colour.</summary>
        public void Off() { own = false; dark = hues = Vector4.zero; System.Array.Clear(waves, 0, 3); System.Array.Clear(rings, 0, rings.Length); cam.backgroundColor = mist; Shader.SetGlobalFloat("_BloomStones", 0); maple = Vector4.zero; Send(); }

        /// <summary>The prologue begins, or goes on with some of its colours. Got: what is hers. Did: what she has used, and so given back to the land.</summary>
        public void Begin(ChapterDef d, bool black, int got, int did)
        {
            own = true; clear = true; washing = false; down[0] = down[1] = false; dark = new Vector4(black ? 1 : 0, -30, 0, 36); held = got; spread = did; hues = new Vector4(got & 1, got >> 1 & 1, got >> 2 & 1, 1); for (int k = 0; k < 3; k++) waves[k] = new Vector4(0, 0, (did >> k & 1) != 0 ? Whole : -40, 0); System.Array.Clear(rings, 0, rings.Length); paper = Look.Hex(d.paper); Shader.SetGlobalFloat("_BloomStones", 1); Vector3 At(string id) => System.Array.Find(d.marks, m => m.id == id).Pos; Vector3 g = At("grove"), f = At("fire"), m = At("maple"); maple = new Vector4(m.x, m.z, 13, 0); Shader.SetGlobalVector("_BloomGrove", new Vector4(g.x, g.z, f.x, f.z)); Lamp(default, 0, 0); Send();
        }

        /// <summary>Draws a stroke of the path to here. Who: 0 Sumi, 1 Tabi.</summary>
        public void Walk(int who, Vector3 at, float wide, float glow)
        {
            at.y = 0; if (!Dark) return; if (!down[who]) { down[who] = true; pen[who] = at; return; } var d = at - pen[who]; float m = d.magnitude; if (m < .45f) return; if (m > 9) { pen[who] = at; return; }
            var f = d / m; var s = new Vector3(f.z, 0, -f.x); float r = Mathf.Max(wide * 1.3f, glow); int i = v.Count; for (int k = 0; k < 4; k++) { float x = k is 0 or 3 ? -r : r, y = k < 2 ? -r : m + r; v.Add(pen[who] + s * x + f * y); seg.Add(new Vector4(pen[who].x, pen[who].z, at.x, at.z)); ex.Add(new Vector4(wide, glow, far[who], who * 3.7f + 1)); }
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2); far[who] += m; pen[who] = at;
        }

        /// <summary>A light that stands on the black water, and the light around her own feet.</summary>
        public void Lamp(Vector3 at, float shine, float feet) => Shader.SetGlobalVector("_BloomLamp", new Vector4(at.x, at.z, shine, feet));
        /// <summary>A white ring spreads over black water.</summary>
        public void Ring(Vector3 at, float strength, float now) { rings[ring] = new Vector4(at.x, at.z, now, strength); ring = (ring + 1) % rings.Length; }
        /// <summary>The first drop of ink falls, and paper spreads from it through the whole land.</summary>
        public void Wash(Vector3 at) { dark.z = at.x; dark.w = at.z; dark.y = 0; washing = true; }
        static int Slot(Pigment p) => p == Pigment.R ? 0 : p == Pigment.Y ? 1 : 2;
        /// <summary>A pigment is hers: her clothes and her strokes have it, the land does not.</summary>
        public void Take(Pigment p) => held |= 1 << Slot(p);
        /// <summary>She has used it: it runs out from her over the whole land.</summary>
        public void Wave(Pigment p, Vector3 at) { int k = Slot(p); held |= 1 << k; spread |= 1 << k; waves[k] = new Vector4(at.x, at.z, 0, 1); }
        /// <summary>How brightly a lamp burns here, 0 before yellow light has reached it. A new one flares up.</summary>
        public float Lamp(Vector3 at) { float past = waves[1].z - new Vector2(at.x - waves[1].x, at.z - waves[1].y).magnitude; return past <= 0 ? 0 : Mathf.Min(1, past / 1.5f) * (1 + .9f * Mathf.Exp(-past * .22f)); }
        /// <summary>From here on every colour is simply there.</summary>
        public void Free() => held |= 8;

        public void Draw(float dt)
        {
            if (own)
            {
                if (washing) { dark.y += dt * Mathf.Lerp(13, 90, Mathf.Clamp01(dark.y / 170)); if (dark.y > Whole) { washing = false; dark.x = 0; } } for (int k = 0; k < 3; k++) { hues[k] = Mathf.MoveTowards(hues[k], held >> k & 1, dt * .9f); if ((spread >> k & 1) != 0 && waves[k].z < Whole) { waves[k].z += dt * Mathf.Lerp(8, 75, Mathf.Clamp01(waves[k].z / 160)); waves[k].w = Mathf.Clamp01(1.15f - waves[k].z / 190); } }
                if ((held & 8) != 0) hues.w = Mathf.MoveTowards(hues.w, 0, dt * .5f); cam.backgroundColor = dark.x > 0 ? Color.Lerp(Color.black, mist, Mathf.Clamp01(dark.y / 120)) : mist; Shader.SetGlobalVector("_BloomPaper", Color.Lerp(grey, paper, (Mathf.Clamp01(waves[0].z / 140) + Mathf.Clamp01(waves[1].z / 140) + Mathf.Clamp01(waves[2].z / 140)) / 3).linear); Send();
            }
            if (!clear && v.Count == 0) return; cmd.Clear(); cmd.SetRenderTarget(trail); if (clear) { cmd.ClearRenderTarget(false, true, Color.clear); clear = false; }
            if (v.Count > 0) { mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, seg); mesh.SetUVs(1, ex); mesh.SetTriangles(tri, 0); cmd.DrawMesh(mesh, Matrix4x4.identity, mat, 0, 0); v.Clear(); seg.Clear(); ex.Clear(); tri.Clear(); } Graphics.ExecuteCommandBuffer(cmd);
        }

        void Send() { maple.w = 0; for (int k = 0; k < 3; k++) if (waves[k].z is > 0 and < Whole) maple.w = 1; Shader.SetGlobalVector("_BloomMaple", maple); Shader.SetGlobalVector("_BloomVoid", dark); Shader.SetGlobalVector("_BloomHues", hues); Shader.SetGlobalVectorArray("_BloomWaves", waves); Shader.SetGlobalVectorArray("_BloomRings", rings); }
    }
}
