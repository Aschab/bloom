using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Where running water is too deep to stand in. Pools are shallow, and planks over the water are dry.
    /// Measured once into a grid, because every soldier asks on every tick.
    /// </summary>
    public sealed class Banks
    {
        public const float Edge = .35f; const float Far = 12;      // Edge: how close to the water anyone walks. Far: distances beyond this look alike
        readonly float[] dry, shore; readonly int wide, tall; readonly float left, low;

        public Banks(Plan p)
        {
            left = -p.Def.halfX - 14; low = -p.Def.halfZ - 14; wide = Mathf.CeilToInt(-left * 2) + 1; tall = Mathf.CeilToInt(-low * 2) + 1; dry = new float[wide * tall]; Array.Fill(dry, Far);
            for (int k = 0; k < p.Water.Length; k++)
            {
                var l = p.Water[k]; float half = p.Def.water[k].width, r = half + Far;
                for (int i = 1; i < l.Length; i++) { var a = l[i - 1]; var b = l[i]; Box(Mathf.Min(a.x, b.x) - r, Mathf.Min(a.y, b.y) - r, Mathf.Max(a.x, b.x) + r, Mathf.Max(a.y, b.y) + r, (at, n) => dry[n] = Mathf.Min(dry[n], Plan.Segment(at, a, b, out _) - half)); }
            }
            foreach (var o in p.Def.pools) { var mid = new Vector2(o.x, o.z); Box(o.x - o.r, o.z - o.r, o.x + o.r, o.z + o.r, (at, n) => dry[n] = Mathf.Max(dry[n], o.r - (at - mid).magnitude)); } shore = (float[])dry.Clone();
            foreach (var o in p.Def.props) if (o.id == "Bridge") Deck(o.x, o.z, o.yaw, 4.2f * o.s, 0, 8 * o.s); else if (o.id == "BridgeBroken") Deck(o.x, o.z, o.yaw, 2.2f * o.s, 4.2f * o.s, 8.6f * o.s);
            foreach (var m in p.Def.marks) if (m.kind == "deck") Deck(m.x, m.z, 90, 2.6f, 0, m.radius);
        }

        /// <summary>Planks along the way a bridge leads, from so far off its middle to its end, on both sides.</summary>
        void Deck(float x, float z, float yaw, float half, float from, float to)
        {
            var f = Hero.Dir(yaw); float r = to + half + 1; Box(x - r, z - r, x + r, z + r, (at, n) => { float dx = at.x - x, dz = at.y - z, along = Mathf.Abs(dx * f.x + dz * f.z), side = Mathf.Abs(dx * f.z - dz * f.x); dry[n] = Mathf.Max(dry[n], Mathf.Min(half - side, Mathf.Min(to - along, from > 0 ? along - from : to))); });
        }

        void Box(float x0, float z0, float x1, float z1, Action<Vector2, int> go)
        {
            for (int z = Mathf.Max(0, Mathf.FloorToInt(z0 - low)); z <= Mathf.Min(tall - 1, Mathf.CeilToInt(z1 - low)); z++) for (int x = Mathf.Max(0, Mathf.FloorToInt(x0 - left)); x <= Mathf.Min(wide - 1, Mathf.CeilToInt(x1 - left)); x++) go(new Vector2(x + left, z + low), z * wide + x);
        }

        float Read(float[] map, float px, float pz)
        {
            float x = Mathf.Clamp(px - left, 0, wide - 1.001f), z = Mathf.Clamp(pz - low, 0, tall - 1.001f); int i = (int)x, j = (int)z, n = j * wide + i; x -= i; z -= j; return (map[n] * (1 - x) + map[n + 1] * x) * (1 - z) + (map[n + wide] * (1 - x) + map[n + wide + 1] * x) * z;
        }

        /// <summary>Metres to deep water, below zero in it.</summary>
        public float Dry(Vector3 p) => Read(dry, p.x, p.z);
        /// <summary>The same as if there were no planks.</summary>
        public float Shore(Vector3 p) => Read(shore, p.x, p.z);
        /// <summary>The direction in which the ground gets drier.</summary>
        public Vector3 Inland(Vector3 p) { var g = new Vector3(Read(dry, p.x + .5f, p.z) - Read(dry, p.x - .5f, p.z), 0, Read(dry, p.x, p.z + .5f) - Read(dry, p.x, p.z - .5f)); return g.sqrMagnitude > 1e-5f ? g.normalized : Vector3.zero; }
        /// <summary>The nearest place to stand.</summary>
        public Vector3 Out(Vector3 p) { for (int k = 0; k < 4; k++) { float d = Dry(p); if (d >= Edge - .01f) break; p += Inland(p) * (Edge - d); } return p; }
        /// <summary>Takes from a movement whatever leads into the water.</summary>
        public Vector3 Along(Vector3 p, Vector3 v) { if (Dry(p) > 1) return v; var n = Inland(p); float into = Vector3.Dot(v, n); return into < 0 ? v - n * into : v; }
        /// <summary>Whether deep water lies on the straight way between two places.</summary>
        public bool Between(Vector3 a, Vector3 b) { var d = b - a; d.y = 0; int n = Mathf.CeilToInt(d.magnitude / 1.5f); for (int k = 0; k <= n; k++) if (Dry(a + d * (k / (float)Mathf.Max(1, n))) < -.6f) return true; return false; }
        /// <summary>How far somebody gets on the straight way before the water.</summary>
        public Vector3 Reach(Vector3 from, Vector3 to) { var d = to - from; d.y = 0; int n = Mathf.CeilToInt(d.magnitude); var at = from; for (int k = 1; k <= n; k++) { var p = from + d * (k / (float)n); if (Dry(p) < Edge) return at; at = p; } return to; }
    }
}
