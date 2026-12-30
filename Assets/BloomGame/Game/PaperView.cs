using System;
using UnityEngine;

namespace BloomGame
{
    public enum TabiForm { Crane, Fox, Tree, Koi, Lantern, Butterfly, Lotus, Dragon }
    [Serializable] public sealed class Facet { public int parent, depth; public Vector3 hinge, axis, mid, normal; public float angle; public bool red; }
    [Serializable] public sealed class PaperForm { public string name; public Mesh mesh; public Texture2D paint; public int root; public Facet[] facets; }

    /// <summary>How a form stands and moves at one moment.</summary>
    public struct PaperPose { public Vector3 Pos; public Quaternion Turn; public float Scale, Fold, Phase, Amount, Look, Glow, Alarm, Grow; public Vector4[] Spine; public float Length; }

    /// <summary>
    /// Draws folded paper. Fold 0 is the finished form. Towards 1 the outermost facets turn over the edges they share with their neighbours, then those neighbours,
    /// until everything lies on one facet, which is pressed into a flat diamond. Every form ends in the same diamond, so one can open where another closed.
    /// </summary>
    public sealed class PaperView
    {
        const int Max = 48; const float Radius = .27f; public static readonly Vector3 Centre = new(0, .55f, 0);
        readonly PaperForm[] forms; readonly Material[] mat; readonly MaterialPropertyBlock block = new(); readonly Vector4[] rows = new Vector4[Max * 3], still = new Vector4[72]; readonly Matrix4x4[] at = new Matrix4x4[Max]; readonly int[][] order; readonly Mesh sheet; readonly Material blank; readonly Material[] glass;
        /// <summary>Whether water below shows him.</summary>
        public bool Mirror;

        public PaperView(ArtCatalog a)
        {
            forms = a.tabi; mat = Array.ConvertAll(forms, f => { var m = new Material(a.paper); m.SetTexture("_Paint", f.paint); return m; }); blank = new Material(a.inkTwoSided); blank.SetFloat("_Outline", .008f); blank.SetFloat("_Keep", .75f); blank.SetColor("_Flash", new Color(.97f, .93f, .82f, .62f)); sheet = Diamond(); glass = Array.ConvertAll(mat, HeroView.Reflect);
            order = Array.ConvertAll(forms, f => { var o = new int[f.facets.Length]; for (int k = 0; k < o.Length; k++) o[k] = k; Array.Sort(o, (x, y) => f.facets[x].depth.CompareTo(f.facets[y].depth)); return o; });
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        public void Draw(TabiForm form, in PaperPose p, Camera only = null, int layer = 0)
        {
            int id = (int)form; var f = forms[id]; int n = f.facets.Length, deep = Mathf.Max(1, f.facets[order[id][^1]].depth); float gather = Ease((p.Fold - .3f) / .7f), press = Ease((p.Fold - .55f) / .45f); var root = f.facets[f.root]; var middle = Centre / p.Scale;
            var up = Mathf.Abs(root.normal.y) > .95f ? Vector3.forward : Vector3.up; var face = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(Quaternion.LookRotation(root.normal, up)), gather); var home = Matrix4x4.TRS(Vector3.Lerp(root.mid, middle, gather), face, Vector3.one) * Matrix4x4.Translate(-root.mid);
            foreach (int k in order[id])
            {
                var q = f.facets[k]; if (q.parent < 0) at[k] = p.Fold > 0 ? home : Matrix4x4.identity;
                else
                {
                    var m = at[q.parent]; if (p.Fold > 0) m *= Around(q.hinge, Quaternion.AngleAxis(q.angle * Ease(p.Fold * 2.1f - 1.1f * (1 - q.depth / (float)deep)), q.axis), 1);
                    if (q.red && p.Grow < 1 && form == TabiForm.Tree) m *= Around(q.hinge, Quaternion.identity, Mathf.Max(.01f, Ease(p.Grow * 2.2f - k * 7 % 12 * .1f))); at[k] = m;
                }
            }
            for (int k = 0; k < n; k++) { rows[k * 3] = at[k].GetRow(0); rows[k * 3 + 1] = at[k].GetRow(1); rows[k * 3 + 2] = at[k].GetRow(2); }
            float free = Mathf.Clamp01(1 - p.Fold * 2.2f); block.Clear(); block.SetVectorArray("_Facets", rows); block.SetVectorArray("_Spine", p.Spine ?? still); block.SetVector("_Body", new Vector4(p.Length, p.Spine != null ? free : 0, 0, 0));
            block.SetVector("_Packet", new Vector4(middle.x, middle.y, middle.z, Radius / p.Scale)); block.SetVector("_Move", new Vector4(id, p.Phase, p.Amount, free)); block.SetVector("_Mood", new Vector4(press, p.Look, p.Glow, p.Alarm));
            var world = Matrix4x4.TRS(p.Pos, p.Turn, Vector3.one * p.Scale); var bounds = new Bounds(p.Pos, Vector3.one * 14); Graphics.RenderMesh(new RenderParams(mat[id]) { matProps = block, camera = only, layer = layer, worldBounds = bounds, receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On }, f.mesh, 0, world); if (Mirror) Graphics.RenderMesh(new RenderParams(glass[id]) { matProps = block, camera = only, layer = layer, worldBounds = bounds }, f.mesh, 0, world);
            if (press > .05f) Graphics.RenderMesh(new RenderParams(blank) { camera = only, layer = layer, worldBounds = bounds, receiveShadows = true }, sheet, 0, Matrix4x4.TRS(p.Pos, p.Turn, Vector3.one) * Matrix4x4.TRS(Centre, Quaternion.identity, Vector3.one * (Radius * 1.04f * press)));
        }

        static Matrix4x4 Around(Vector3 pivot, Quaternion turn, float scale) => Matrix4x4.TRS(pivot, turn, Vector3.one * scale) * Matrix4x4.Translate(-pivot);

        /// <summary>The square every form passes through: eight creased triangles.</summary>
        static Mesh Diamond()
        {
            var v = new Vector3[48]; var c = new Color[48]; var t = new int[48]; Color cream = new(.93f, .88f, .76f, .6f), blue = new(.30f, .40f, .60f, .6f);
            for (int s = 0; s < 2; s++) for (int k = 0; k < 8; k++)
            {
                Vector3 Rim(int j) { j &= 7; float a = j * Mathf.PI / 4; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); return j % 2 == 0 ? d : d * .7071f + Vector3.forward * (s == 0 ? .10f : -.10f); }
                int i = (s * 8 + k) * 3; v[i] = new Vector3(0, 0, s == 0 ? .05f : -.05f); v[i + 1] = Rim(s == 0 ? k : k + 1); v[i + 2] = Rim(s == 0 ? k + 1 : k); for (int q = 0; q < 3; q++) { c[i + q] = k % 4 == 1 && q > 0 ? Color.Lerp(cream, blue, .45f) : cream; t[i + q] = i + q; }
            }
            var m = new Mesh { name = "Sheet", vertices = v, colors = c, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
    }
}
