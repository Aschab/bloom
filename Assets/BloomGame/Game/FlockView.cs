using System.Runtime.InteropServices;
using BloomGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BloomGame
{
    /// <summary>Butterflies, petals, leaves, fish, birds, dragonflies and fireflies: what beaten soldiers turn into. Flock.shader works out the whole flight, so this only remembers births.</summary>
    public sealed class FlockView
    {
        enum Kind { Butterfly, Petal, Leaf, Fish, Bird, Dragonfly, Firefly, Gift }
        [StructLayout(LayoutKind.Sequential)] struct One { public Vector3 pos; public float yaw; public Vector3 vel; public float birth, life, size, tint, kind; }

        const int Max = 1536; readonly One[] all = new One[Max]; readonly GraphicsBuffer buffer = new(GraphicsBuffer.Target.Structured, Max, 48); readonly Mesh mesh = Grid(); readonly Material mat; readonly MaterialPropertyBlock block = new(); static readonly Bounds everywhere = new(Vector3.zero, Vector3.one * 700);
        int next; bool dirty; float until; Rng rng = new(31);

        public FlockView(ArtCatalog art) { mat = art.flock; Clear(); block.SetBuffer("_Instances", buffer); }
        public void Dispose() => buffer.Release();
        public void Clear() { System.Array.Clear(all, 0, Max); for (int k = 0; k < Max; k++) all[k].birth = -1000; dirty = true; }

        /// <summary>One soldier's worth. Every pigment sets its own creatures free; Big is for giants.</summary>
        public void Release(Vector3 at, Vector3 vel, Pigment p, float big, float now)
        {
            int n = big > 1.4f ? 5 : 1;
            for (int k = 0; k < n; k++)
                switch (p)
                {
                    case Pigment.R: Add(Kind.Butterfly, 1); Add(Kind.Petal, 3); break;
                    case Pigment.G: Add(Kind.Leaf, 3); if (rng.Value < .6f) Add(Kind.Butterfly, 1); break;
                    case Pigment.B: Add(Kind.Fish, 1); if (rng.Value < .7f) Add(Kind.Butterfly, 1); break;
                    case Pigment.M: Add(Kind.Butterfly, 2); Add(Kind.Petal, 1); break;
                    case Pigment.Y: Add(Kind.Firefly, 3); Add(Kind.Butterfly, 1); break;
                    case Pigment.C: Add(Kind.Dragonfly, 1); Add(Kind.Firefly, 1); if (rng.Value < .4f) Add(Kind.Fish, 1); break;
                    case Pigment.W: Add(Kind.Bird, 1); Add(Kind.Petal, 2); break;
                    default: Add(Kind.Bird, 1); if (rng.Value < .5f) Add(Kind.Butterfly, 1); break;
                }
            void Add(Kind kind, int count) { for (int k = 0; k < count; k++) Birth(kind, p == Pigment.None ? Pigment.K : p, at, vel, big, now); }
        }

        public void Butterflies(Vector3 at, Pigment p, int n, float now) { for (int k = 0; k < n; k++) Birth(Kind.Butterfly, p, at, Vector3.zero, 1, now); }
        public void Birds(Vector3 at, Pigment p, int n, float now) { for (int k = 0; k < n; k++) Birth(Kind.Bird, p, at, Vector3.zero, 1, now); }

        /// <summary>Drops of light that fly back to the girl: the life a white stroke returns. They arrive after GiftTime.</summary>
        public void Gifts(Vector3 at, int n, float now) { for (int k = 0; k < n; k++) Birth(Kind.Gift, Pigment.W, at, Vector3.zero, 1, now); }
        public const float GiftTime = .85f;

        void Birth(Kind kind, Pigment p, Vector3 at, Vector3 vel, float big, float now)
        {
            float a = rng.Range(0f, 6.283f), push = kind switch { Kind.Fish => rng.Range(1.6f, 3f), Kind.Gift => rng.Range(3f, 6f), Kind.Bird => rng.Range(2.5f, 5f), Kind.Petal or Kind.Leaf => rng.Range(2f, 6f), _ => rng.Range(1f, 3.4f) } * Mathf.Lerp(1, big, .5f), life = kind switch { Kind.Gift => GiftTime, Kind.Fish => rng.Range(.85f, 1.2f), Kind.Bird => rng.Range(1.4f, 2.1f), Kind.Petal or Kind.Leaf => rng.Range(2.6f, 4.4f), _ => rng.Range(2f, 3.6f) };
            float size = kind switch { Kind.Butterfly => rng.Range(.17f, .31f), Kind.Petal => rng.Range(.07f, .13f), Kind.Leaf => rng.Range(.12f, .20f), Kind.Fish => rng.Range(.34f, .50f), Kind.Bird => rng.Range(.42f, .66f), Kind.Dragonfly => rng.Range(.24f, .34f), Kind.Gift => rng.Range(.20f, .28f), _ => rng.Range(.10f, .15f) } * Mathf.Lerp(1, big, .35f);
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); all[next] = new One { pos = at + dir * .15f + Vector3.up * rng.Range(-.25f, .35f), yaw = a, vel = dir * push + Vector3.up * (kind is Kind.Petal or Kind.Leaf ? rng.Range(1.5f, 4.5f) : rng.Range(.2f, 1.6f)) + vel * .25f, birth = now + rng.Range(0f, .05f), life = life, size = size, tint = (float)p, kind = (float)kind }; next = (next + 1) % Max; dirty = true; until = Mathf.Max(until, now + life + .1f);
        }

        public void Draw(float now)
        {
            if (now > until) return; if (dirty) { buffer.SetData(all); dirty = false; }
            Graphics.RenderMeshPrimitives(new RenderParams(mat) { matProps = block, worldBounds = everywhere, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, mesh, 0, Max);
        }

        /// <summary>A sheet from -1 to 1 with a fold in the middle, fine enough to bend.</summary>
        static Mesh Grid()
        {
            const int X = 4, Z = 6; var v = new Vector3[(X + 1) * (Z + 1)]; var t = new int[X * Z * 6]; int n = 0; for (int z = 0; z <= Z; z++) for (int x = 0; x <= X; x++) v[z * (X + 1) + x] = new Vector3(x * 2f / X - 1, 0, z * 2f / Z - 1);
            for (int z = 0; z < Z; z++) for (int x = 0; x < X; x++) { int i = z * (X + 1) + x; t[n++] = i; t[n++] = i + X + 1; t[n++] = i + 1; t[n++] = i + 1; t[n++] = i + X + 1; t[n++] = i + X + 2; }
            return new Mesh { name = "Wings", vertices = v, triangles = t };
        }
    }
}
