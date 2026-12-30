using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>War banners that take colour and dissolve, cherry trees that bloom as they are painted, and what lies hidden: jars, shrines and scrolls.</summary>
    public sealed class QuestView
    {
        static readonly Vector3[] tips = { new(-2.2f, 3.5f, .4f), new(2.3f, 3.7f, .7f), new(-.6f, 4.6f, -1.4f), new(.9f, 5, -.1f), new(-1.2f, 4.8f, .9f), new(1.7f, 4.4f, -1.2f), new(-2.6f, 4, -.9f), new(.2f, 4.2f, 1.8f), new(2.9f, 3.1f, -.3f), new(-.1f, 5.5f, .3f) };      // TIPS in props.py
        const float Size = 1.25f; sealed class Look3 { public float Fill, Gone, Pop, Petal, Drift; public readonly MaterialPropertyBlock Cloth = new(), Crest = new(), Dark = new(); }
        readonly ArtCatalog art; readonly FxView fx; readonly Dictionary<Site, Look3> looks = new(); Chapter last;

        public QuestView(ArtCatalog a, FxView f) { art = a; fx = f; }

        public static readonly Vector3 Wind = new Vector3(.22f, 0, .10f).normalized;      // the way the smoke leans

        public void Draw(Chapter c, Vector3 hero, float now, float dt)
        {
            if (c != last) { looks.Clear(); last = c; } if (c == null) return;
            foreach (var s in c.Sites)
            {
                if (!s.Canvas) continue; bool done = s.State == SiteState.Done; if (!looks.TryGetValue(s, out var l)) { l = looks[s] = new Look3 { Fill = done ? 1 : 0, Gone = done ? 1 : 0, Petal = s.Pos.x * .1f }; l.Dark.SetColor("_Tint", Color.white); }
                float to = done ? 1 : s.Hold; if (to > l.Fill + .02f && l.Pop <= 0) l.Pop = 1; l.Fill = Mathf.MoveTowards(l.Fill, to, dt * .9f); l.Pop = Mathf.MoveTowards(l.Pop, 0, dt * 3); if (done && l.Fill >= 1) l.Gone = Mathf.MoveTowards(l.Gone, 1, dt * .8f);
                if (s.Find) Hidden(s, l, hero, dt); else if (s.Def.kind == "banner") Banner(s, l, now); else Tree(s, l, hero, now, dt);
            }
        }

        void Mesh(string n, MaterialPropertyBlock b, Matrix4x4 m) => Graphics.RenderMesh(new RenderParams(art.ink) { matProps = b, receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On }, art.Prop(n), 0, m);

        void Banner(Site s, Look3 l, float now)
        {
            var at = Matrix4x4.TRS(s.Pos, Quaternion.Euler(0, 180, 0), Vector3.one); Mesh("WarPole", l.Dark, at); if (l.Gone >= 1) return; Mesh("Brazier", l.Dark, Matrix4x4.TRS(new Vector3(s.Pos.x + FxView.Fire.x, 0, s.Pos.z + FxView.Fire.z), Quaternion.identity, Vector3.one)); var col = Look.Of(s.Pigment);
            l.Cloth.SetColor("_Tint", Color.Lerp(new Color(.80f, .76f, .70f), col, l.Fill).linear); l.Crest.SetColor("_Tint", Color.Lerp(col, Look.Paper, l.Fill).linear); l.Cloth.SetFloat("_Dissolve", l.Gone); l.Crest.SetFloat("_Dissolve", l.Gone);
            var wave = at * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 5 * Mathf.Sin(now * 1.7f + s.Pos.x) + 14 * l.Pop * Mathf.Sin(now * 34), 0), Vector3.one); Mesh("WarFlag", l.Cloth, wave); Mesh("WarCrest", l.Crest, wave);
        }

        /// <summary>Hidden things only catch the light now and then when she is not far. A jar breaks, a scroll is taken along, a shrine stays.</summary>
        void Hidden(Site s, Look3 l, Vector3 hero, float dt)
        {
            bool stays = s.Def.kind == "shrine"; if (l.Gone >= 1 && !stays) return; string n = s.Def.kind == "jar" ? "Jar" : stays ? "Shrine" : "Scroll"; l.Dark.SetFloat("_Dissolve", stays ? 0 : l.Gone); float yaw = Hero.YawOf(new Vector3(-s.Pos.x, 0, -s.Pos.z)) + s.Pos.z * 3 % 40; Mesh(n, l.Dark, Matrix4x4.TRS(s.Pos, Quaternion.Euler(0, yaw, 5 * l.Pop * Mathf.Sin(l.Pop * 20)), Vector3.one * (stays ? 1.25f : 1.1f)));
            if (s.State == SiteState.Done || dt <= 0 || (l.Petal -= dt) > 0) return; l.Petal = 1.1f; var d = hero - s.Pos; d.y = 0; if (d.magnitude < 48) fx.Petals(s.Pos + Vector3.up * 1.2f, .5f, stays ? Pigment.W : s.Def.kind == "jar" ? Pigment.B : Pigment.Y, 2);
        }

        /// <summary>The wind carries petals away from a sleeping tree. Whoever crosses them can walk against the wind and find it.</summary>
        void Tree(Site s, Look3 l, Vector3 hero, float now, float dt)
        {
            float yaw = s.Pos.x * 7; var at = Matrix4x4.TRS(s.Pos, Quaternion.Euler(0, yaw, 1.5f * l.Pop * Mathf.Sin(now * 30)), Vector3.one * Size); Mesh("Cherry", l.Dark, at); var col = Color.Lerp(Look.Of(s.Pigment), Look.Paper, .16f); l.Cloth.SetColor("_Tint", Color.Lerp(new Color(.62f, .57f, .58f), col, Mathf.Clamp01(l.Fill * 2)).linear);
            for (int k = 0; k < tips.Length; k++)
            {
                float open = Mathf.Clamp01(l.Fill * 1.7f - k * .07f), big = .16f + .84f * Mathf.SmoothStep(0, 1, open) + .10f * Mathf.Sin(open * Mathf.PI); big *= 1 + .02f * Mathf.Sin(now * 1.3f + k); Mesh("Blossom", l.Cloth, at * Matrix4x4.TRS(tips[k], Quaternion.Euler(0, k * 77, 0), new Vector3(1, .92f, 1) * (big * (1.02f + .16f * (k % 3)))));
            }
            if (l.Fill < 1 && dt > 0 && s.State != SiteState.Hidden && (l.Drift -= dt) <= 0)
            {
                l.Drift = .05f; float far = 4 + 62 * Mathf.Repeat(now * .37f + s.Pos.z * .1f, 1), side = 2.5f + far * .10f; var from = s.Pos + Wind * far + Vector3.Cross(Vector3.up, Wind) * (side * Mathf.Sin(now * 5.3f)); var d = from - hero; d.y = 0; if (d.magnitude < 70) fx.Blow(from + Vector3.up * (3.6f - far * .035f), Wind * 5, s.Pigment);
            }
            if (l.Fill < 1 || dt <= 0 || (l.Petal -= dt) > 0) return; l.Petal = .45f; fx.Petals(s.Pos + Vector3.up * 4.6f, 2.8f, s.Pigment, 2);
        }
    }
}
