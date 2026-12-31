using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>What the ground shader knows about a map: the distance to water, to roads and to the dry veins of the wells, drawn once into a picture seen from above. A second picture knows which way the rivers run.</summary>
    public sealed class Land
    {
        const int Size = 768; const float Far = 13;      // distances beyond this look alike
        readonly Texture2D map = new(Size, Size, TextureFormat.RGBAHalf, false, true) { name = "Land", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; readonly Vector4[] cell = new Vector4[Size * Size]; readonly ushort[] half = new ushort[Size * Size * 4], run = new ushort[Size * Size * 4]; float side;
        readonly Texture2D flow = new(Size, Size, TextureFormat.RGBA64, false, true) { name = "Flow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };      // metres down the river / 1024 + .5, metres from its middle / 64 + .5, how much it runs
        Vector2 rim;

        public void Draw(Plan p)
        {
            side = Mathf.Max(p.Def.halfX, p.Def.halfZ) + 95; rim = new Vector2(p.Def.halfX - 3, p.Def.halfZ - 3); System.Array.Fill(cell, new Vector4(Far, Far, Far, 0)); System.Array.Clear(run, 0, run.Length); for (int k = 0; k < p.Water.Length; k++) Line(p.Water[k], p.Def.water[k].width, 0, 0); for (int k = 0; k < p.Roads.Length; k++) Line(p.Roads[k], p.Def.roads[k].width, 1, 0); for (int k = 0; k < p.Veins.Length; k++) Line(p.Veins[k], 0, 2, k);
            foreach (var o in p.Def.pools) Box(o.x - o.r - Far, o.z - o.r - Far, o.x + o.r + Far, o.z + o.r + Far, (at, i) => { float d = (at - new Vector2(o.x, o.z)).magnitude - o.r; cell[i].x = Mathf.Min(cell[i].x, d); run[i * 4 + 2] = (ushort)Mathf.Min(run[i * 4 + 2], 65535 * Mathf.SmoothStep(0, 1, (d + 5) / 6)); });
            for (int k = 0; k < cell.Length; k++) for (int c = 0; c < 4; c++) half[k * 4 + c] = Mathf.FloatToHalf(cell[k][c]); map.SetPixelData(half, 0); map.Apply(false); flow.SetPixelData(run, 0); flow.Apply(false); Shader.SetGlobalTexture("_BloomLand", map); Shader.SetGlobalTexture("_BloomFlow", flow); Shader.SetGlobalFloat("_BloomLandHalf", side);
        }

        delegate void Dot(Vector2 at, int i);
        void Box(float x0, float z0, float x1, float z1, Dot go)
        {
            int A(float v) => Mathf.Clamp(Mathf.FloorToInt((v / side * .5f + .5f) * Size), 0, Size - 1); int xa = A(x0), xb = A(x1), za = A(z0), zb = A(z1); float step = side * 2 / Size; for (int z = za; z <= zb; z++) for (int x = xa; x <= xb; x++) go(new Vector2((x + .5f) * step - side, (z + .5f) * step - side), z * Size + x);
        }

        /// <summary>Lines that end at the edge of the map run on into the distance.</summary>
        void Line(Vector2[] l, float wide, int channel, int index)
        {
            float all = 0, done = 0; for (int k = 1; k < l.Length; k++) all += (l[k] - l[k - 1]).magnitude;
            for (int k = 1; k < l.Length; k++)
            {
                Vector2 a = l[k - 1], b = l[k]; float len = (b - a).magnitude, from = done; done += len; if (channel < 2) { if (k == 1 && Out(a)) { a += (a - b).normalized * 140; from -= 140; } if (k == l.Length - 1 && Out(b)) b += (b - a).normalized * 140; } float whole = (b - a).magnitude; float r = wide + Far;
                Box(Mathf.Min(a.x, b.x) - r, Mathf.Min(a.y, b.y) - r, Mathf.Max(a.x, b.x) + r, Mathf.Max(a.y, b.y) + r, (at, i) => { float d = Plan.Segment(at, a, b, out float u) - wide; if (d >= cell[i][channel]) return; cell[i][channel] = d; if (channel == 0) { run[i * 4] = Unit((from + u * whole) / 1024); run[i * 4 + 1] = Unit(((at.x - a.x) * (b.y - a.y) - (at.y - a.y) * (b.x - a.x)) / whole / 64); run[i * 4 + 2] = 65535; } if (channel == 2) cell[i].w = index + Mathf.Clamp((from + u * len) / all, 0, .99f); });
            }
            static ushort Unit(float v) => (ushort)Mathf.Clamp((v + .5f) * 65535, 0, 65535);
            bool Out(Vector2 v) => Mathf.Abs(v.x) >= rim.x || Mathf.Abs(v.y) >= rim.y;
        }
    }
}
