using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Follows the hero, pulls back for crowds, never fights manual control.</summary>
    public sealed class CameraRig
    {
        readonly Camera cam;
        Vector3 focus, vel; float yaw, pitch = 24, dist = 8.5f, crowd, manual, trauma, kick, pitchOffset, seed;
        public float ShakeScale = 1;
        public float Yaw => yaw;

        public CameraRig(Camera c) { cam = c; cam.fieldOfView = 55; }

        public void Shake(float t) => trauma = Mathf.Min(1, trauma + t);
        public void Kick(float k) => kick = Mathf.Max(kick, k);

        public void Update(Vector3 hero, Battle b, Vector2 look, float dt)
        {
            manual = look.sqrMagnitude > .0004f ? 1.6f : manual - dt;
            yaw += look.x; pitchOffset = Mathf.Clamp(pitchOffset - look.y, -20, 32);
            var h = b.Hero; float speed = new Vector2(h.Vel.x, h.Vel.z).magnitude;
            if (manual <= 0 && speed > 4 && h.Mode is HeroMode.Free or HeroMode.Surf && manual <= 0)
            {
                float off = Mathf.DeltaAngle(yaw, h.Yaw);
                if (Mathf.Abs(off) < 140) yaw += off * dt * (h.Mode == HeroMode.Surf ? 1.5f : .55f);
            }
            int near = 0; for (int k = 0; k < b.Count; k++) if ((b.Agents[k].Pos - h.Pos).sqrMagnitude < 196 && Battle.Hittable(b.Agents[k])) near++;
            crowd = Mathf.MoveTowards(crowd, near > 20 ? 1 : near < 12 ? 0 : crowd, dt * .9f);
            float e = Mathf.SmoothStep(0, 1, crowd);
            float wantDist = Mathf.Lerp(7.2f, 11.2f, e) + (h.Mode == HeroMode.Surf ? 1.2f : 0), wantPitch = Mathf.Lerp(18, 31, e);
            dist = Mathf.Lerp(dist, wantDist, 1 - Mathf.Exp(-dt * 2.6f)); pitch = Mathf.Lerp(pitch, wantPitch, 1 - Mathf.Exp(-dt * 2.2f));
            var goal = hero + Vector3.up * 1.25f; goal.y = hero.y * .55f + 1.25f;
            focus = Vector3.SmoothDamp(focus, goal, ref vel, .075f, 200, Mathf.Max(dt, 1e-4f));
            if ((focus - goal).magnitude > 12) focus = goal;

            trauma = Mathf.Max(0, trauma - dt * 2.1f); kick = Mathf.Lerp(kick, 0, 1 - Mathf.Exp(-dt * 9)); seed += dt * 26;
            float s = trauma * trauma * ShakeScale; var n = new Vector3(Mathf.PerlinNoise(seed, 1) - .5f, Mathf.PerlinNoise(2, seed) - .5f, Mathf.PerlinNoise(seed, seed + 5) - .5f) * s;
            var rot = Quaternion.Euler(Mathf.Clamp(pitch + pitchOffset, -4, 70), yaw, 0);
            var t = cam.transform; var pos = focus - rot * Vector3.forward * (dist - kick * .8f); pos.y = Mathf.Max(pos.y, .35f);
            t.SetPositionAndRotation(pos + rot * n * .9f, rot * Quaternion.Euler(n.y * 7, n.x * 7, n.z * 10));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 55 + (h.Mode == HeroMode.Surf ? 8 : 0) - kick * 5, 1 - Mathf.Exp(-dt * 8));
        }
    }
}
