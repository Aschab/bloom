using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>The General's cage: six curved walls of wet ink that rise around the player, tear as they are painted and fall apart.</summary>
    public sealed class CageView
    {
        const int Columns = 14, Rows = 4; const float Height = 3.1f;
        readonly ArtCatalog art; readonly Mesh wall; readonly MaterialPropertyBlock[] block = new MaterialPropertyBlock[General.Walls]; readonly float[] gone = new float[General.Walls]; float up; bool was;

        public CageView(ArtCatalog a) { art = a; wall = Wall(); for (int k = 0; k < block.Length; k++) block[k] = new MaterialPropertyBlock(); }

        /// <summary>One sixth of a ring, bristly along its upper edge, with an inner and an outer face.</summary>
        static Mesh Wall()
        {
            var v = new Vector3[(Columns + 1) * (Rows + 1) * 2]; var n = new Vector3[v.Length]; var c = new Color[v.Length]; var uv = new Vector2[v.Length]; var t = new int[Columns * Rows * 12]; int i = 0;
            for (int side = 0; side < 2; side++) for (int x = 0; x <= Columns; x++) for (int y = 0; y <= Rows; y++)
            {
                int k = side * (Columns + 1) * (Rows + 1) + x * (Rows + 1) + y; float u = x / (float)Columns, w = y / (float)Rows, bristle = .55f + .45f * Mathf.PerlinNoise(x * .9f, 3) + .16f * (x % 2); var d = Hero.Dir(Mathf.Lerp(-29.5f, 29.5f, u));
                v[k] = d * (General.Cage + (side == 0 ? -.14f : .14f) * (1 - w * .6f) + .10f * Mathf.Sin(u * 19 + w * 3)) + Vector3.up * (w * Height * bristle); n[k] = side == 0 ? -d : d; float streak = .62f + .5f * Mathf.PerlinNoise(u * 3, y * 1.9f + 7); c[k] = new Color(streak, streak, streak, 1); uv[k] = new Vector2(u, w);
            }
            for (int side = 0; side < 2; side++) for (int x = 0; x < Columns; x++) for (int y = 0; y < Rows; y++) { int a = side * (Columns + 1) * (Rows + 1) + x * (Rows + 1) + y, b = a + Rows + 1; if (side == 1) { t[i++] = a; t[i++] = b; t[i++] = a + 1; t[i++] = b; t[i++] = b + 1; t[i++] = a + 1; } else { t[i++] = a; t[i++] = a + 1; t[i++] = b; t[i++] = b; t[i++] = a + 1; t[i++] = b + 1; } }
            var m = new Mesh { name = "Cage", vertices = v, normals = n, colors = c, uv = uv, triangles = t }; m.RecalculateBounds(); return m;
        }

        public void Draw(General g, float time, float dt)
        {
            bool on = g is { Caged: true }; if (on && !was) { up = 0; System.Array.Clear(gone, 0, gone.Length); } was = on; if (g == null) { up = 0; return; } up = Mathf.MoveTowards(up, on ? 1 : 0, dt * (on ? 4 : 2.5f)); if (up <= 0) return;
            for (int k = 0; k < General.Walls; k++)
            {
                gone[k] = Mathf.MoveTowards(gone[k], g.Hole[k] >= 1 ? 1 : g.Hole[k] * .62f, dt * 3); if (gone[k] >= 1) continue; float grow = on ? 1 - (1 - up) * (1 - up) : 1; var c = Look.Of(g.Wall[k]);
                block[k].SetColor("_Tint", (c * 1.05f).linear); block[k].SetVector("_Flash", new Vector4(c.linear.r, c.linear.g, c.linear.b, 0)); block[k].SetFloat("_Dissolve", on ? gone[k] : Mathf.Max(gone[k], 1 - up)); Graphics.RenderMesh(new RenderParams(art.ink) { matProps = block[k], shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }, wall, 0, Matrix4x4.TRS(g.CageAt, Quaternion.Euler(0, k * 60, 0), new Vector3(1, grow * (1 + .03f * Mathf.Sin(time * 3 + k)), 1)));
            }
        }
    }
}
