using System.Runtime.InteropServices;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>Draws every soldier with one call per type. Poses come from bone tables sampled on the GPU.</summary>
    public sealed class CrowdView
    {
        [StructLayout(LayoutKind.Sequential)] struct Gpu { public Vector3 pos; public float yaw, scale, frameA, frameB, blend, flash, dissolve, tint, tumble; }

        sealed class Kind
        {
            public CrowdModel Model; public GraphicsBuffer Instances, Rows; public MaterialPropertyBlock Block; public Gpu[] Data = new Gpu[Battle.Max]; public int Count;
            public ClipInfo Idle, March, Attack, Stagger, Air, Down, GetUp;
        }

        readonly Kind[] kinds; readonly Material mat; static readonly Bounds everywhere = new(Vector3.zero, Vector3.one * 400);

        public CrowdView(ArtCatalog art)
        {
            mat = art.inkCrowd;
            kinds = System.Array.ConvertAll(art.crowd, m =>
            {
                var k = new Kind { Model = m, Block = new MaterialPropertyBlock(), Idle = m.Clip("Idle"), March = m.Clip("March"), Attack = m.Clip("Attack"), Stagger = m.Clip("Stagger"), Air = m.Clip("Air"), Down = m.Clip("Down"), GetUp = m.Clip("GetUp") };
                k.Instances = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Battle.Max, 48); k.Rows = new GraphicsBuffer(GraphicsBuffer.Target.Structured, m.rows.Length, 16); k.Rows.SetData(m.rows);
                k.Block.SetBuffer("_Instances", k.Instances); k.Block.SetBuffer("_BoneRows", k.Rows); k.Block.SetFloat("_BoneCount", m.bones); return k;
            });
        }

        public void Dispose() { foreach (var k in kinds) { k.Instances.Release(); k.Rows.Release(); } }

        static float Loop(ClipInfo c, float seconds) => c.start + Mathf.Repeat(seconds * 30, c.count - 1);
        static float Once(ClipInfo c, float frame) => c.start + Mathf.Clamp(frame, 0, c.count - 1);

        public void Draw(Battle b, float time, float ahead)
        {
            foreach (var k in kinds) k.Count = 0;
            for (int n = 0; n < b.Count; n++)
            {
                ref var a = ref b.Agents[n]; var k = kinds[a.Type]; var d = b.Data.Enemies[a.Type]; ref var g = ref k.Data[k.Count++];
                bool moving = a.State is AgentState.March or AgentState.Wait or AgentState.Air || a.Drag > 0;
                g.pos = moving && a.Root == 0 ? a.Pos + a.Vel * ahead : a.Pos; if (g.pos.y < 0) g.pos.y = 0;
                g.yaw = a.Yaw * Mathf.Deg2Rad; g.scale = d.Scale * (.95f + .1f * a.Phase); g.flash = a.Flash / 8f * .9f; g.tint = (float)a.Tint; g.dissolve = 0; g.tumble = 0; g.blend = 0;
                float t = a.T + ahead * 60, own = time + a.Phase * 7;
                switch (a.State)
                {
                    case AgentState.March: case AgentState.Wait:
                        g.frameA = Loop(k.Idle, own); g.frameB = Loop(k.March, own * 1.35f * a.Speed); g.blend = Mathf.Clamp01(new Vector2(a.Vel.x, a.Vel.z).magnitude / 1.6f); break;
                    case AgentState.Attack:
                        var m = k.Attack.marks; float f = t < d.Windup ? m[0] * EaseOut(t / d.Windup) : t < d.Windup + d.Active * .5f ? Mathf.Lerp(m[0], m[1], (t - d.Windup) / (d.Active * .5f)) : Mathf.Lerp(m[1], m[2], (t - d.Windup - d.Active * .5f) / (d.Recovery + d.Active * .5f));
                        g.frameA = Once(k.Attack, f); g.frameB = Loop(k.March, own); g.blend = Mathf.Clamp01(1 - t / 6); break;
                    case AgentState.Stagger: g.frameA = Once(k.Stagger, a.Root > 0 ? 4 + Mathf.Sin(time * 40 + a.Phase * 9) : t * .5f); break;
                    case AgentState.Air: g.frameA = Loop(k.Air, own * 1.6f); g.tumble = -Mathf.Min(t * .10f, 3.4f) * (a.Phase > .35f ? 1 : -.6f); break;
                    case AgentState.Down: g.frameA = Once(k.Down, 0); break;
                    case AgentState.GetUp: g.frameA = Once(k.GetUp, t * .5f); break;
                    case AgentState.Dead: g.frameA = Once(k.Down, 0); g.dissolve = Mathf.Clamp01(t / 46); break;
                }
                g.frameA = Mathf.Floor(g.frameA); g.frameB = Mathf.Floor(g.frameB);
            }
            foreach (var k in kinds)
            {
                if (k.Count == 0) continue;
                k.Instances.SetData(k.Data, 0, 0, k.Count);
                Graphics.RenderMeshPrimitives(new RenderParams(mat) { matProps = k.Block, worldBounds = everywhere, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }, k.Model.mesh, 0, k.Count);
            }
        }

        static float EaseOut(float t) => 1 - (1 - t) * (1 - t);
    }

    /// <summary>Plants, waves and the far army: anything static that grows out of the paper.</summary>
    public sealed class FloraView
    {
        [StructLayout(LayoutKind.Sequential)] struct Gpu { public Vector3 pos; public float yaw, scale, birth, tint, life; }

        sealed class Bed { public Mesh Mesh; public Gpu[] Data; public GraphicsBuffer Buffer; public MaterialPropertyBlock Block; public Material Mat; public int Next, Count; public bool Dirty, Shadows; }

        readonly Bed lily, bamboo, grass, wave, ranks; readonly Bed[] beds; static readonly Bounds everywhere = new(Vector3.zero, Vector3.one * 600);
        public int Total { get { int n = 0; foreach (var b in beds) if (b != ranks) n += b.Count; return n; } }

        public FloraView(ArtCatalog art)
        {
            Bed Make(string mesh, int max, float sway, bool shadows, bool outline = true)
            {
                var m = new Material(art.inkFlora); m.SetFloat("_Sway", sway); m.SetFloat("_Outline", .007f); m.SetShaderPassEnabled("SRPDefaultUnlit", outline);
                var b = new Bed { Mesh = art.Prop(mesh), Data = new Gpu[max], Buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, max, 32), Block = new MaterialPropertyBlock(), Mat = m, Shadows = shadows }; b.Block.SetBuffer("_Instances", b.Buffer); return b;
            }
            lily = Make("Lily", 1500, 1, false, false); bamboo = Make("Bamboo", 420, .25f, true); grass = Make("Grass", 1600, 1.6f, false, false); wave = Make("Wave", 260, .4f, false); ranks = Make("Rank", 3000, .10f, false, false);
            beds = new[] { lily, bamboo, grass, wave, ranks };
        }

        public void Dispose() { foreach (var b in beds) b.Buffer.Release(); }
        public void Clear() { foreach (var b in beds) if (b != ranks) { b.Count = b.Next = 0; } }

        static void Add(Bed b, Vector3 p, float yaw, float scale, float birth, Pigment tint = Pigment.None, float life = 0)
        {
            b.Data[b.Next] = new Gpu { pos = p, yaw = yaw, scale = scale, birth = birth, tint = (float)tint, life = life }; b.Next = (b.Next + 1) % b.Data.Length; b.Count = Mathf.Min(b.Count + 1, b.Data.Length); b.Dirty = true;
        }

        /// <summary>Grows what this pigment means: lilies, bamboo, waves or a mixture.</summary>
        public void Grow(Pigment p, Vector3 at, float birth, ref Rng r)
        {
            at.y = 0; at += new Vector3(r.Range(-.7f, .7f), 0, r.Range(-.7f, .7f)); float yaw = r.Range(0, 6.28f), s = r.Range(.75f, 1.3f);
            switch (p)
            {
                case Pigment.R: Add(lily, at, yaw, s, birth); break;
                case Pigment.M: Add(lily, at, yaw, s * 1.1f, birth, Pigment.M); break;
                case Pigment.W: Add(lily, at, yaw, s * 1.25f, birth, Pigment.W); break;
                case Pigment.Y: if (r.Value < .5f) Add(lily, at, yaw, s * .9f, birth, Pigment.Y); else Add(grass, at, yaw, s * 1.5f, birth, Pigment.Y); break;
                case Pigment.G: if (r.Value < .32f) Add(bamboo, at, yaw, s * .85f, birth); else Add(grass, at, yaw, s * 1.4f, birth); break;
                case Pigment.B: Add(wave, at, yaw, s * 1.5f, birth, Pigment.None, 1.5f + r.Value); break;
                case Pigment.C: if (r.Value < .5f) Add(wave, at, yaw, s * 1.4f, birth, Pigment.C, 1.8f + r.Value); else Add(grass, at, yaw, s * 1.5f, birth, Pigment.C); break;
            }
        }

        public void PlaceRank(Vector3 p, float yaw, float scale) => Add(ranks, p, yaw * Mathf.Deg2Rad, scale, -100);

        public void Draw()
        {
            foreach (var b in beds)
            {
                if (b.Count == 0) continue;
                if (b.Dirty) { b.Buffer.SetData(b.Data, 0, 0, b.Count); b.Dirty = false; }
                Graphics.RenderMeshPrimitives(new RenderParams(b.Mat) { matProps = b.Block, worldBounds = everywhere, shadowCastingMode = b.Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true }, b.Mesh, 0, b.Count);
            }
        }
    }
}
