using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>A long body that follows the path of its head: the Serpent, and each half of the Jade Dragon.</summary>
    public sealed class Worm
    {
        const float Step = .4f, Gap = 1.36f; readonly int trailLength;
        public readonly int Links; public readonly float[] Girth, Along;      // how thick each link is, and how far behind the head it follows
        readonly List<Vector3> trail; float lift = 1.6f;
        public readonly Vector4[] Spine;                            // x, y, z, yaw. 0 is the head
        public Vector3 Pos; public float Yaw = 180, Low;            // Low: 1 when the head rests on the ground

        public Worm(int links, float girth, Vector3 at, float yaw)
        {
            Links = links; Girth = new float[links]; Along = new float[links]; Spine = new Vector4[links]; Pos = at; Yaw = yaw; int neck = Mathf.Min(9, links / 3);
            for (int k = 0; k < links; k++) { Girth[k] = girth * (k < neck ? Mathf.Lerp(1.06f, 1.28f, k / (neck - 1f)) : Mathf.Lerp(1.28f, .56f, Mathf.Pow((k - (float)neck) / (links - neck - 1), 1.35f))); if (k > 0) Along[k] = Along[k - 1] + Gap * Mathf.Min(1.1f, (Girth[k] + Girth[k - 1]) * .5f); }
            trailLength = Mathf.CeilToInt(Along[links - 1] / Step) + 4; trail = new List<Vector3>(trailLength + 12); var back = -Hero.Dir(yaw); var side = Hero.Dir(yaw + 90); for (int k = 0; k < trailLength; k++) trail.Add(at + side * (Mathf.Sin(k * .13f) * 4) + back * (k * Step * .82f));
        }

        public void Swim(float speed, float yaw, float rate) { Yaw = Mathf.MoveTowardsAngle(Yaw, yaw, rate); Pos += Hero.Dir(Yaw) * (speed / 60); }

        /// <summary>Lays the links along the path and adds what can be hit to a body.</summary>
        public void Shape(List<Vector4> body, int age, int fallen)
        {
            var flat = new Vector3(Pos.x, 0, Pos.z); if ((flat - trail[0]).magnitude > 40) for (int k = 0; k < trail.Count; k++) trail[k] = flat - Hero.Dir(Yaw) * (k * Step); while ((flat - trail[0]).magnitude > Step) trail.Insert(0, trail[0] + (flat - trail[0]).normalized * Step); if (trail.Count > trailLength + 10) trail.RemoveRange(trailLength, trail.Count - trailLength);
            lift = Mathf.Lerp(lift, Mathf.Lerp(2.1f, .75f, Low), .12f); Pos.y = 0;
            for (int k = 0; k < Links; k++)
            {
                float f = Along[k] / Step; int i = Mathf.Min((int)f, trail.Count - 2); var p = Vector3.Lerp(trail[i], trail[i + 1], f - i); if (k == 0) p = flat; var ahead = i > 1 ? trail[i - 2] : flat; var dir = k == 0 ? Hero.Dir(Yaw) : ahead - trail[Mathf.Min(i + 2, trail.Count - 1)];
                float y = k == 0 ? lift : Mathf.Lerp(.35f + 1.15f * Mathf.Sin(age * .06f - k * .75f), .45f, Low * .7f); if (k == 1) y = Mathf.Lerp(y, lift, .65f); y -= fallen * .02f;
                Spine[k] = new Vector4(p.x, y, p.z, dir.sqrMagnitude > .001f ? Hero.YawOf(dir) : Yaw); if (k == 0) { var n = p + Hero.Dir(Yaw) * 1.6f; body.Add(new Vector4(n.x, y, n.z, 1.9f)); } else if (k % 2 == 0 && k < Links - 4) body.Add(new Vector4(p.x, Mathf.Max(.4f, y), p.z, Girth[k]));
            }
        }
    }
}
