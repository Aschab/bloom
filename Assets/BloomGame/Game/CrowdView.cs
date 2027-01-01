using System.Runtime.InteropServices;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>Draws every soldier with one call per type. Poses come from bone tables sampled on the GPU.</summary>
    public sealed class CrowdView
    {
        [StructLayout(LayoutKind.Sequential)] struct Gpu { public Vector3 pos; public float yaw, scale, frameA, frameB, blend, flash, dissolve, tint, tumble, threat, daze, fill, spare; }

        sealed class Kind
        {
            public CrowdModel Model; public GraphicsBuffer Instances, Rows; public MaterialPropertyBlock Block; public Gpu[] Data = new Gpu[Battle.Max]; public int Count;
            public ClipInfo Idle, March, Attack, Stagger, Air, Down, GetUp, Point, Drum, Roll, Dizzy;
            public GooView.Skin Skin; public bool Foul;      // somebody of this kind wears black ooze now
        }

        readonly GooView goo; readonly Kind[] kinds; readonly int general; readonly Material mat; readonly float[] heat = new float[Battle.Max]; static readonly Bounds everywhere = new(Vector3.zero, Vector3.one * 700);

        public CrowdView(ArtCatalog art, GooView g)
        {
            goo = g; mat = art.inkCrowd; general = System.Array.FindIndex(art.crowd, m => m.name == "General");      // the others are in the order of Enemies.csv
            kinds = System.Array.ConvertAll(art.crowd, m =>
            {
                var k = new Kind { Model = m, Block = new MaterialPropertyBlock(), Idle = m.Clip("Idle"), March = m.Clip("March"), Attack = m.Clip("Attack"), Stagger = m.Clip("Stagger"), Air = m.Clip("Air"), Down = m.Clip("Down"), GetUp = m.Clip("GetUp"), Point = m.Clip("Point"), Drum = m.Clip("Drum"), Roll = m.Clip("Roll"), Dizzy = m.Clip("Dizzy") };
                k.Instances = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Battle.Max, 64); k.Rows = new GraphicsBuffer(GraphicsBuffer.Target.Structured, m.rows.Length, 16); k.Rows.SetData(m.rows);
                k.Block.SetBuffer("_Instances", k.Instances); k.Block.SetBuffer("_BoneRows", k.Rows); k.Block.SetFloat("_BoneCount", m.bones); { bool big = m.name is "General" or "Oni" or "Toad"; k.Skin = goo.Of(m.mesh, m.name == "General" ? 16 : big ? 9 : 4, b => !big || m.boneNames[b] is "Hips" or "Spine" or "Chest" or "Neck" or "Head" or "Body" or "Bulk" || m.boneNames[b].EndsWith("Arm")); k.Block.SetFloat("_Grain", 2.1f); k.Block.SetFloat("_Thick", m.name == "Toad" ? .13f : big ? .085f : .06f); k.Block.SetFloat("_Seed", m.name.Length * 3.3f); } return k;
            });
        }

        public void Dispose() { foreach (var k in kinds) { k.Instances.Release(); k.Rows.Release(); } }

        static float Loop(ClipInfo c, float seconds) => c.start + Mathf.Repeat(seconds * 30, c.count - 1);
        static float Once(ClipInfo c, float frame) => c.start + Mathf.Clamp(frame, 0, c.count - 1);

        float step, was;
        public void Draw(Battle b, float time, float ahead)
        {
            step = Mathf.Clamp(time - was, 0, .1f); was = time; foreach (var k in kinds) { k.Count = 0; k.Foul = false; } System.Array.Clear(heat, 0, heat.Length); foreach (var t in b.Threats) if (t.Agent >= 0) heat[t.Agent] = t.Sure ? .35f + .65f * t.Progress : .22f * t.Progress;
            for (int n = 0; n < b.Count; n++)
            {
                ref var a = ref b.Agents[n]; if (a.State == AgentState.Dead) continue; var k = kinds[a.Type]; var d = b.Data.Enemies[a.Type]; ref var g = ref k.Data[k.Count++];
                bool moving = a.State is AgentState.March or AgentState.Wait or AgentState.Air or AgentState.Float || a.Drag > 0;
                g.pos = moving && a.Root == 0 ? a.Pos + a.Vel * ahead : a.Pos; if (g.pos.y < 0) g.pos.y = 0;
                g.yaw = a.Yaw * Mathf.Deg2Rad; g.scale = d.Scale * (.95f + .1f * a.Phase) * (a.Group is > Battle.Guards and < 200 ? 1.2f : 1); g.flash = a.Flash / 8f * .9f; g.tint = (float)a.Tint; g.dissolve = 0; g.tumble = 0; g.blend = 0; g.threat = heat[n]; g.daze = Mathf.Clamp01(a.Daze / 26f); g.fill = 0;
                float t = a.T + ahead * 60, own = time + a.Phase * 7;
                switch (a.State)
                {
                    case AgentState.March: case AgentState.Wait:
                        g.frameA = Loop(a.Asleep ? k.Idle : k.Drum ?? k.Idle, own); g.frameB = Loop(k.March, own * 1.35f * a.Speed); g.blend = Mathf.Clamp01(new Vector2(a.Vel.x, a.Vel.z).magnitude / 1.6f); break;
                    case AgentState.Attack:
                        var m = k.Attack.marks; float hit = d.Style is Style.Leap or Style.Pounce ? d.Active : d.Active * .5f, f = t < d.Windup ? m[0] * EaseOut(t / d.Windup) : t < d.Windup + hit ? Mathf.Lerp(m[0], m[1], (t - d.Windup) / hit) : Mathf.Lerp(m[1], m[2], (t - d.Windup - hit) / (d.Recovery + d.Active - hit));
                        g.frameA = k.Roll == null || t < d.Windup ? Once(k.Attack, f) : t < d.Windup + d.Active ? Loop(k.Roll, time * 1.5f) : Loop(k.Dizzy, own); g.frameB = Loop(k.March, own); g.blend = Mathf.Clamp01(1 - t / 6); break;
                    case AgentState.Stagger: g.frameA = k.Dizzy != null && a.Daze > 0 ? Loop(k.Dizzy, own) : Once(k.Stagger, a.Root > 0 ? 4 + Mathf.Sin(time * 40 + a.Phase * 9) : a.Daze > 0 && t > 10 ? 6 + Mathf.Sin(time * 4.2f + a.Phase * 9) * 3 : t * .5f); break;
                    case AgentState.Air: g.frameA = Loop(k.Air, own * 1.6f); g.tumble = -Mathf.Min(t * .10f, 3.4f) * (a.Phase > .35f ? 1 : -.6f); break;
                    case AgentState.Down: g.frameA = Once(k.Down, 0); break;
                    case AgentState.GetUp: g.frameA = Once(k.GetUp, t * .5f); break;
                    case AgentState.Float:
                        float u = Mathf.Clamp01(t / a.Fuse); g.frameA = Loop(k.Air, own * .5f); g.tumble = -(2.2f + u * 1.3f) * (a.Phase > .35f ? 1 : -.6f); g.fill = .12f + .88f * u; g.scale *= 1 + .16f * Mathf.Sin(u * u * 9) * u + .10f * u * u * u; break;
                }
                if (a.Ally) { g.tint = (float)a.Tint; g.flash = .62f + .12f * Mathf.Sin(time * 12 + a.Phase * 6); }      // he has changed sides, and glows with what turned him
                if (a.Haste > 0 && a.Flash == 0 && a.Tint == Pigment.None) { g.tint = (float)Pigment.R; g.flash = .10f + .09f * Mathf.Sin(time * 15 + a.Phase * 6); }      // driven on by a drum
                g.frameA = Mathf.Floor(g.frameA); g.frameB = Mathf.Floor(g.frameB); g.spare = a.State == AgentState.Float ? 0 : b.Foul(a); if (g.spare > 0) Grow(k, g, a.State == AgentState.Attack && a.T < d.Windup + d.Active ? 1 : .2f, a.Vel);
            }
            if (b.Boss is General boss) Lead(boss, time); else foul = 1;
            foreach (var k in kinds)
            {
                if (k.Count == 0) continue;
                k.Instances.SetData(k.Data, 0, 0, k.Count);
                Graphics.RenderMeshPrimitives(new RenderParams(mat) { matProps = k.Block, worldBounds = everywhere, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true }, k.Model.mesh, 0, k.Count);
                if (k.Foul) Graphics.RenderMeshPrimitives(new RenderParams(goo.Crowd) { matProps = k.Block, worldBounds = everywhere, shadowCastingMode = ShadowCastingMode.On }, k.Skin.Mesh, 0, k.Count);
            }
        }

        /// <summary>Strands and eyes at the places where the ooze sits on this body, wherever its bones are now.</summary>
        void Grow(Kind k, in Gpu g, float fury, Vector3 drag, float[] covers = null)
        {
            k.Foul = true; if (g.dissolve > 0) return; var body = Matrix4x4.TRS(g.pos, Quaternion.Euler(0, g.yaw * Mathf.Rad2Deg, 0), Vector3.one * g.scale); if (g.tumble != 0) body *= Matrix4x4.Translate(Vector3.up * .95f) * Matrix4x4.Rotate(Quaternion.Euler(g.tumble * Mathf.Rad2Deg, 0, 0)) * Matrix4x4.Translate(Vector3.down * .95f);
            for (int n = 0; n < k.Skin.At.Length; n++)
            {
                int bone = k.Skin.Bone[n], a = ((int)g.frameA * k.Model.bones + bone) * 3, b = ((int)g.frameB * k.Model.bones + bone) * 3; var m = Matrix4x4.identity; for (int r = 0; r < 3; r++) m.SetRow(r, Vector4.Lerp(k.Model.rows[a + r], k.Model.rows[b + r], g.blend));
                goo.Sprout(k.Skin, n, body * m, covers == null ? g.spare : covers[bone], g.scale * 7 + k.Model.bones, g.scale * .46f, g.scale * .09f, fury, drag, true);
            }
        }

        readonly float[] covers = new float[24]; float foul = 1, fury;
        /// <summary>The Blight on him: least on his weapon, so that his blade can be read.</summary>
        void Smear(General o, Kind k)
        {
            foul = Mathf.MoveTowards(foul, o.Foul, step * (o.Bare > 0 || o.Dying ? 9 : 1.4f)); fury = Mathf.MoveTowards(fury, o.Attacking ? 1 : .25f, step * 3); var names = k.Model.boneNames; for (int n = 0; n < names.Length; n++) covers[n] = foul * (names[n] == "Weapon" ? .45f : 1); k.Block.SetFloatArray("_Covers", covers); k.Block.SetFloat("_Covered", 1); k.Block.SetFloat("_Crack", o.Cracks);
        }

        readonly Vector4[] plates = new Vector4[24]; Rng rng = new(7); int volley;
        /// <summary>Under the Blight he is an unfinished drawing, bare paper. While he lies open every hit paints another part of him.</summary>
        void Dress(General o, Kind k)
        {
            if (o.Bare == 0 && !o.Dead) { volley = 0; for (int n = 0; n < plates.Length; n++) plates[n] = Vector4.MoveTowards(plates[n], Blank, step * 2); } else if (o.Volley > volley || o.Dead) { volley = o.Volley; var c = Look.Of(o.Dead || o.Bare > 0 ? o.Tint : Pigment.R).linear; c.a = 1; if (o.Dead) System.Array.Fill(plates, (Vector4)c); else plates[rng.Range(0, k.Model.boneNames.Length)] = c; }
            k.Block.SetVectorArray("_Plates", plates); k.Block.SetFloat("_Plated", 1);
        }
        static readonly Vector4 Blank = new(Look.Paper.linear.r, Look.Paper.linear.g, Look.Paper.linear.b, .55f);

        /// <summary>The General: a soldier's model of his own, posed by its current move.</summary>
        void Lead(General o, float time)
        {
            var k = kinds[general]; Dress(o, k); Smear(o, k); ref var g = ref k.Data[k.Count++]; g = default; g.pos = o.Pos; g.yaw = o.Yaw * Mathf.Deg2Rad; g.scale = 1.95f; g.flash = o.Flash / 7f * .3f; g.tint = (float)o.Tint; float b = o.Beat, move = Mathf.Abs(o.Speed); g.frameA = Loop(k.Idle, time); g.frameB = Loop(k.March, time * 1.1f); g.blend = o.Doing == "" ? Mathf.Clamp01(move / 2) : 0; var m = k.Attack.marks;
            float Swing(float t, float wind, float act, float rest) => t < wind ? m[0] * EaseOut(t / wind) : t < wind + act ? Mathf.Lerp(m[0], m[1], (t - wind) / act) : Mathf.Lerp(m[1], m[2], Mathf.Clamp01((t - wind - act) / rest));
            if (o.Melt > 0 && !o.Dead) { g.dissolve = o.Melt; g.tint = (float)Pigment.K; } if (o.Dead) { g.frameA = Once(k.Down, o.Fallen * .5f); g.dissolve = Mathf.Clamp01((o.Fallen - 40) / 130f); }
            else if (o.Dying || o.Stunned) g.frameA = Once(k.Stagger, 5 + Mathf.Sin(time * 5) * 2);
            else switch (o.Doing)
            {
                case "slash": g.frameA = Once(k.Attack, Swing(o.T, o.Move.W, 8, o.Move.R)); break;
                case "double": bool back = o.T > o.Move.W + 14; g.frameA = Once(k.Attack, back ? Swing(o.T - o.Move.W - 14, 20, 8, o.Move.R) : Swing(o.T, o.Move.W, 8, 40)); if (back) g.yaw += Mathf.PI * Mathf.Clamp01((o.T - o.Move.W - 14) / 18f); break;
                case "leap": g.frameA = o.T < o.Move.W - 26 ? Once(k.Attack, m[0] * EaseOut(o.T / (o.Move.W - 26f))) : o.T < o.Move.W - 4 ? Once(k.Attack, m[0]) : Once(k.Attack, Swing(o.T - o.Move.W + 4, 0, 7, o.Move.R)); break;
                case "prison": float down = o.T - o.Move.W + 26; g.frameA = o.T < 22 ? Once(k.Air, 6) : down < 0 ? Once(k.Attack, m[0] * EaseOut(Mathf.Clamp01((o.T - 22) / 40f))) : down < 22 ? Once(k.Attack, m[0]) : Once(k.Attack, Swing(down - 22, 0, 7, o.Move.R)); break;
                case "sequence": float beat3 = o.T / (o.Move.W / 3.2f); g.frameA = b < 1 ? beat3 < 3 ? Once(k.Attack, Mathf.Lerp(m[0], m[1], Mathf.SmoothStep(0, 1, Mathf.Repeat(beat3, 1) * 2))) : Once(k.Attack, m[0]) : Once(k.Attack, Swing(o.T - o.Move.W, 0, 8, o.Move.R)); break;
                case "charge": case "order": g.frameA = Once(k.Point, b < 2 ? o.T * .5f : (3 - b) * 15); break;
            }
            g.frameA = Mathf.Floor(g.frameA); g.frameB = Mathf.Floor(g.frameB); g.spare = foul; if (foul > .01f) Grow(k, g, fury, Hero.Dir(o.Yaw) * o.Speed, covers);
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
                case Pigment.G: if (r.Value < .32f) Add(bamboo, at, yaw, s * .85f, birth); else Add(grass, at, yaw, s * 1.4f, birth); break;
                case Pigment.B: Add(wave, at, yaw, s * 1.5f, birth, Pigment.None, 1.5f + r.Value); break;
                case Pigment.T or Pigment.I: if (r.Value < .5f) Add(wave, at, yaw, s * 1.4f, birth, p, 1.8f + r.Value); else Add(grass, at, yaw, s * 1.5f, birth, p); break;
                case Pigment.Y or Pigment.A or Pigment.H: if (r.Value < .5f) Add(lily, at, yaw, s * .9f, birth, p); else Add(grass, at, yaw, s * 1.5f, birth, p); break;
                case Pigment.W or Pigment.M or Pigment.P or Pigment.O or Pigment.V: Add(lily, at, yaw, s * 1.15f, birth, p); break;
            }
        }

        /// <summary>Flowers around a place bow down until they are no higher than this.</summary>
        public void Bow(Vector3 at, float radius, float height, float dt)
        {
            foreach (var b in beds) if (b != ranks) for (int k = 0; k < b.Count; k++) { ref var g = ref b.Data[k]; float x = g.pos.x - at.x, z = g.pos.z - at.z, low = Mathf.Lerp(height, 2, Mathf.InverseLerp(radius * .7f, radius, Mathf.Sqrt(x * x + z * z))); if (g.scale <= low) continue; g.scale = Mathf.MoveTowards(g.scale, low, dt * 1.1f); b.Dirty = true; }
        }

        /// <summary>Everything that grows now has been there before her, and lacks what the land lacks.</summary>
        public void Wild() { foreach (var b in beds) if (b != ranks) { for (int k = 0; k < b.Count; k++) b.Data[k].life = -1; b.Dirty = true; } }

        /// <summary>Takes the far army away.</summary>
        public void Bare() { ranks.Count = ranks.Next = 0; }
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
