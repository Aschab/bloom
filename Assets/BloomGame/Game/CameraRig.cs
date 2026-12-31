using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Follows the hero, pulls back for crowds, never fights manual control.</summary>
    public sealed class CameraRig
    {
        readonly Camera cam;
        Vector3 focus, vel; const float Steep = 56; float yaw, pitch = 24, dist = 8.5f, crowd, manual, trauma, kick, pitchOffset, seed, lift;
        public float Yaw => yaw;
        /// <summary>In a map closed in by trees: how far a point is outside the clearings. The camera stays inside and looks down more steeply where there is no space behind her.</summary>
        public System.Func<Vector2, float> Room;

        public CameraRig(Camera c) { cam = c; cam.fieldOfView = 55; }

        public float Tense, Close = 1;      // Tense, 0 to 1: leans in while time is slow. Close: brings every shot nearer, for clips

        /// <summary>Lets an automated player turn the view.</summary>
        public void Turn(float to) => yaw = to;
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
            if (b.Boss is { Dead: false } boss)
            {
                wantDist = boss.Def.far; wantPitch = boss.Def.tilt; bool away = boss.Guise != "", open = boss.Bare > 0; if (away && boss is not Mountain) { (wantDist, wantPitch) = boss switch { General => (15.5f, 42f), Serpent => (15, 27), Wolf => (18, 6), _ => (19, 37) }; } bool leaps = boss is Wolf { Doing: "moon", T: < Wolf.Rises }; if (leaps) (wantDist, wantPitch) = (23, -2); lift = Mathf.Lerp(lift, leaps ? 3.6f : 0, 1 - Mathf.Exp(-dt * 2.6f)); float off = Mathf.DeltaAngle(yaw, Hero.YawOf(new Vector3(boss.Pos.x - hero.x, 0, boss.Pos.z - hero.z)));      // keep the boss in view unless the player looks elsewhere. What is written on the ground must be read from above, only the Wolf's moon hangs in the sky
                if (open) { wantDist *= 1.12f; wantPitch -= 4; if (manual <= 0) yaw += dt * 11 * Mathf.Clamp01(1.6f - Mathf.Abs(off) / 30) * (off > 0 ? -1 : 1); }      // while it lies open the view swings around the two of them
                if (manual <= 0 && Mathf.Abs(off) > 12 && !(away && boss is not Wolf)) yaw += (off - Mathf.Sign(off) * 12) * (1 - Mathf.Exp(-dt * 1.5f));
            }
            else lift = 0;
            float haste = 1;
            if (Room != null)
            {
                float tilt = Mathf.Clamp(wantPitch + pitchOffset, 0, Steep), flat = wantDist * Mathf.Cos(tilt * Mathf.Deg2Rad), free = 0; var back = -Hero.Dir(yaw);
                while (free < flat && Room(new Vector2(hero.x + back.x * (free + 1), hero.z + back.z * (free + 1))) < 0) free++;
                if (free < flat) { float p = Mathf.Clamp(Mathf.Acos(Mathf.Clamp01(free / wantDist)) * Mathf.Rad2Deg, tilt, Steep); wantPitch = p - pitchOffset; wantDist = Mathf.Clamp(free / Mathf.Cos(p * Mathf.Deg2Rad), 6.5f, wantDist); haste = 2.2f; }
            }
            dist = Mathf.Lerp(dist, wantDist, 1 - Mathf.Exp(-dt * 2.6f * haste)); pitch = Mathf.Lerp(pitch, wantPitch, 1 - Mathf.Exp(-dt * 2.2f * haste));
            var goal = hero + Vector3.up * 1.25f; goal.y = hero.y * .55f + 1.25f + lift;
            focus = Vector3.SmoothDamp(focus, goal, ref vel, .075f, 200, Mathf.Max(dt, 1e-4f));
            if ((focus - goal).magnitude > 12) focus = goal;

            Set(dt, h.Mode == HeroMode.Surf ? 8 : 0);
        }

        /// <summary>A composed shot. The camera glides there and back, because it moves the same state that play uses.</summary>
        public void Cinema(Vector3 at, float toYaw, float toPitch, float toDist, float speed, float dt)
        {
            float k = 1 - Mathf.Exp(-dt * speed); focus = Vector3.Lerp(focus, at, k); yaw = Mathf.LerpAngle(yaw, toYaw, k); pitch = Mathf.Lerp(pitch, toPitch, k); dist = Mathf.Lerp(dist, toDist, k); pitchOffset = Mathf.Lerp(pitchOffset, 0, k); vel = Vector3.zero; Set(dt, 0);
        }

        public void Cut(Vector3 at, float toYaw, float toPitch, float toDist, float tilt = 0) { focus = at; yaw = toYaw; pitch = toPitch; dist = toDist; pitchOffset = tilt; vel = Vector3.zero; trauma = kick = 0; }

        void Set(float dt, float wide)
        {
            trauma = Mathf.Max(0, trauma - dt * 2.1f); kick = Mathf.Lerp(kick, 0, 1 - Mathf.Exp(-dt * 9)); seed += dt * 26;
            float s = trauma * trauma; var n = new Vector3(Mathf.PerlinNoise(seed, 1) - .5f, Mathf.PerlinNoise(2, seed) - .5f, Mathf.PerlinNoise(seed, seed + 5) - .5f) * s;
            n *= Store.Settings.shake; var rot = Quaternion.Euler(Mathf.Clamp(pitch + pitchOffset, -4, 70), yaw, 0);
            var t = cam.transform; var pos = focus - rot * Vector3.forward * (dist * Close * (1 - .13f * Tense) - kick * .8f); pos.y = Mathf.Max(pos.y, .35f);
            t.SetPositionAndRotation(pos + rot * n * .9f, rot * Quaternion.Euler(n.y * 7, n.x * 7, n.z * 10));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 55 + wide - kick * 5 - Tense * 7, 1 - Mathf.Exp(-dt * 8));
        }
    }
}
