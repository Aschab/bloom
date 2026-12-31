using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>How a soldier fights. Spear: a short thrust. Guard: the same behind a parasol. Bow: a shot at a marked spot. Smash: a wide blow in front. Pounce: a leap along a lane. Drum: drives the others on. Roll: a long lane that can be jumped, dizzy afterwards. Leap: comes down on a marked spot. Burst: walks up and blows up.</summary>
    public enum Style : byte { Spear, Guard, Bow, Smash, Pounce, Drum, Roll, Leap, Burst }

    /// <summary>The ground a soldier's attack covers and the tick of it that lands. Hits, warnings and hints all ask this.</summary>
    public struct Danger
    {
        public Zone Shape; public Vector3 Pos; public float Yaw, Size, Width; public int Lands; public bool Low;
        public bool Covers(Vector3 p, float more = 0)
        {
            if (p.y > (Low ? .9f : 1.6f)) return false; var d = p - Pos; d.y = 0; if (Shape == Zone.Disc) return d.magnitude < Size + more;
            var f = Hero.Dir(Yaw); float along = Vector3.Dot(d, f); return along > -.2f - more && along < Size + more && Mathf.Abs(d.x * f.z - d.z * f.x) < Width + more;
        }
    }

    /// <summary>Things that block the way, sorted into squares so that hundreds cost no more than a few.</summary>
    public sealed class Walls
    {
        const float Side = 8; const int Wide = 64; readonly Vector3[][] cells = new Vector3[Wide * Wide][];      // the squares repeat every 512 m
        public Walls(Vector3[] blocks)
        {
            var all = new List<Vector3>[Wide * Wide]; foreach (var b in blocks) for (int z = At(b.y - b.z); z <= At(b.y + b.z); z++) for (int x = At(b.x - b.z); x <= At(b.x + b.z); x++) (all[Cell(x, z)] ??= new()).Add(b);
            for (int k = 0; k < all.Length; k++) cells[k] = all[k]?.ToArray();
        }
        static int At(float v) => Mathf.FloorToInt(v / Side); static int Cell(int x, int z) => (z & (Wide - 1)) * Wide + (x & (Wide - 1));
        /// <summary>Moves a point out of whatever it stands in. Blocks are x, z and radius.</summary>
        public Vector3 Push(Vector3 p)
        {
            var near = cells[Cell(At(p.x), At(p.z))]; if (near == null) return p;
            foreach (var c in near) { float x = p.x - c.x, z = p.z - c.y, m = x * x + z * z; if (m >= c.z * c.z) continue; m = Mathf.Sqrt(m); if (m < .01f) { p.x += c.z; continue; } p.x = c.x + x / m * c.z; p.z = c.y + z / m * c.z; } return p;
        }
    }

    public sealed partial class Battle
    {
        const float Flight = 14; const int Hurry = 170; const float Hasty = 1.35f, Shell = .3f, Shove = 70;

        /// <summary>From this tick on an attack no longer follows her.</summary>
        static int Settled(EnemyDef d) => d.Windup - (d.Style == Style.Bow ? 24 : d.Style == Style.Leap ? 6 : 18);
        static float Run(in Agent a, EnemyDef d) => Mathf.Clamp01((a.T - d.Windup) / (float)d.Active);

        public Danger Reach(in Agent a)
        {
            var d = Def(a); var at = Flat(a.Pos); var r = new Danger { Pos = at, Yaw = a.Yaw, Size = d.Size, Width = d.Size, Lands = d.Windup };
            switch (d.Style)
            {
                case Style.Bow: r.Shape = Zone.Disc; r.Pos = a.Mark; r.Lands += (int)Flight; break;
                case Style.Leap: r.Shape = Zone.Disc; r.Pos = a.Mark; r.Lands += d.Active; break;
                case Style.Smash: r.Shape = Zone.Disc; r.Pos = at + Hero.Dir(a.Yaw) * 2.2f; break;
                case Style.Burst: r.Shape = Zone.Disc; break;
                case Style.Pounce: case Style.Roll: r.Shape = Zone.Lane; r.Size = d.Range * (1 - Run(a, d)); r.Low = d.Style == Style.Roll; r.Lands += (int)(Mathf.Clamp01(Vector3.Dot(Flat(Hero.Pos) - at, Hero.Dir(a.Yaw)) / d.Range) * d.Active); break;
                default: r.Shape = Zone.Lane; r.Size = d.Range + .3f; break;
            }
            return r;
        }

        /// <summary>How far from her this one likes to stand.</summary>
        static float Stand(in Agent a, EnemyDef d) => d.Style switch
        {
            Style.Bow => a.Hold + 9, Style.Drum => a.Hold + 9, Style.Roll => a.Hold * .6f + 5, Style.Leap => a.Hold * .8f + 5.5f, Style.Burst => .6f,
            Style.Pounce when d.Speed > 7 => a.Cool > 0 ? a.Hold * .7f + 5 : Mathf.Min(a.Hold + 2, d.Range * .9f),
            _ => a.Cool > 0 ? a.Hold + 1.2f : Mathf.Min(a.Hold, d.Range * .85f + a.Hold * .45f)
        };

        /// <summary>Drummers and lanterns wait for nobody's turn.</summary>
        bool Alone(ref Agent a, EnemyDef d, float m)
        {
            if (a.Cool > 0 || Peaceful || a.Stain == Pigment.Y || Hero.Mode == HeroMode.Dead || d.Style is not (Style.Drum or Style.Burst)) return false;
            if (d.Style == Style.Drum ? m > d.Range : m > d.Range || Hero.Mercy > Breather) return false; Set(ref a, AgentState.Attack); return true;
        }

        void Attack(ref Agent a, int index, EnemyDef d, Vector3 to, float want)
        {
            var style = d.Style; var f = Hero.Dir(a.Yaw); float pain = d.Damage * (1 + Data.Crowd.rankDamage * Stage); int end = d.Windup + d.Active;
            if (a.T < Settled(d))
            {
                a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, want, 5); float m = to.magnitude;
                if (style is Style.Bow or Style.Leap) { a.Mark = Flat(Hero.Pos + Hero.Vel * (style == Style.Bow ? .15f : .3f)); a.Mark = Flat(a.Pos) + Vector3.ClampMagnitude(a.Mark - Flat(a.Pos), d.Range + 4); }
                else if (style == Style.Burst ? m > 1 : style is Style.Spear or Style.Guard or Style.Smash && m > d.Range * .8f) a.Pos += f * (d.Speed * .5f / 60);
            }
            if (a.T == d.Windup) switch (style)
            {
                case Style.Bow: shots.Add(new Shot { Target = a.Mark, From = a.Pos, Damage = pain, At = Tick + (int)Flight }); Events.Add(new SimEvent { Kind = EventKind.Arrow, Pos = a.Pos + Vector3.up * 1.4f, Dir = a.Mark, Count = (int)Flight }); break;
                case Style.Drum: Drive(a.Pos, d.Size); Emit(EventKind.Drum, Pigment.None, a.Pos, size: d.Size); break;
                case Style.Leap: a.Vel = Flat(a.Mark - a.Pos) / d.Active; a.Yaw = Hero.YawOf(a.Vel.sqrMagnitude > .001f ? a.Vel : f); break;
                case Style.Burst: Emit(EventKind.EnemyStrike, Pigment.K, a.Pos, f, size: d.Size); if (Reach(a).Covers(Hero.Shadow)) Hero.TakeHit(pain, a.Pos, this, null, d.Blow); Scatter(a.Pos, d.Size, index, Shove); Boss?.Blasted(this, a.Pos, d.Size, Pigment.K); a.Hp = 0; a.Tint = Pigment.K; Set(ref a, AgentState.Dead); Emit(EventKind.Bloom, Pigment.K, a.Pos + Vector3.up, count: a.Type, size: d.Scale); return;
                default: Emit(EventKind.EnemyStrike, Pigment.None, a.Pos + f * (style == Style.Smash ? 2.2f : style is Style.Spear or Style.Guard ? d.Range * .6f : 1), f, size: style == Style.Smash ? d.Size : 1); break;
            }
            if (a.T >= d.Windup && a.T < end)
            {
                float u = Run(a, d); bool hit = false; var me = Hero.Shadow;
                switch (style)
                {
                    case Style.Spear: case Style.Guard: hit = Reach(a).Covers(me); a.Pos += f * (2.5f / 60); break;
                    case Style.Smash: hit = Reach(a).Covers(me); break;
                    case Style.Pounce: case Style.Roll: a.Pos += f * (d.Range / d.Active); if (style == Style.Pounce) a.Pos.y = Mathf.Sin(u * Mathf.PI) * .9f; else Scatter(a.Pos, 1.1f, index, 0); hit = Flat(me - a.Pos).magnitude < d.Size + .5f && me.y < (style == Style.Roll ? .9f : 1.6f); break;
                    case Style.Leap: a.Pos += a.Vel; a.Pos.y = 4.4f * 4 * u * (1 - u); if (a.T == end - 1) { a.Pos = Flat(a.Mark); a.Vel = Vector3.zero; hit = Reach(a).Covers(me); Scatter(a.Pos, d.Size * .7f, index, 0); Emit(EventKind.EnemyStrike, Pigment.None, a.Pos, f, size: d.Size); } break;
                }
                if (hit && a.Bodies >= 0) { Hero.TakeHit(pain, a.Pos, this, null, d.Blow); a.Bodies = -1; }
            }
            if (a.T == end) { if (a.Pos.y > 0) a.Pos.y = 0; if (style == Style.Roll) { a.Bodies = 0; a.Cool = 90; a.Vel = Vector3.zero; a.Daze = d.Recovery; Set(ref a, AgentState.Stagger); return; } }
            if (a.T >= end + d.Recovery) { a.Bodies = 0; Set(ref a, AgentState.Wait); a.Cool = style == Style.Drum ? 45 : 60 + (int)(Rng.Value * 160); }
        }

        /// <summary>The drum: everyone near runs faster and strikes again sooner, until the drummer falls silent.</summary>
        void Drive(Vector3 at, float radius) { for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (!Hittable(a) || a.Asleep || Def(a).Style == Style.Drum || Flat(a.Pos - at).magnitude > radius) continue; a.Haste = Hurry; a.Cool = Mathf.Min(a.Cool, 25); } }

        /// <summary>Soldiers in the way of their own side are thrown about.</summary>
        void Scatter(Vector3 at, float radius, int self, float damage)
        {
            for (int k = 0; k < Count; k++)
            {
                if (k == self) continue; ref var a = ref Agents[k]; if (!Hittable(a) || a.State is AgentState.Air or AgentState.Down || a.Asleep || Def(a).Cost > 1) continue; var o = Flat(a.Pos - at); if (o.magnitude > radius) continue;
                var dir = o.sqrMagnitude > .01f ? o.normalized : Hero.Dir(k * 37); if (damage > 0) Hurt(ref a, damage, 30, Effect.Launch, dir, .7f, Pigment.K, at, true); else Toss(ref a, dir * 5 + Vector3.up * 5);
            }
        }

        /// <summary>Strikes the tents of a group that never woke, or lets those who did join the roaming army. True when nobody is left to come back to.</summary>
        public bool Dismiss(int group)
        {
            bool woke = false; for (int k = 0; k < Count; k++) if (Agents[k].Group == group && !Agents[k].Asleep) woke = true;
            for (int k = Count - 1; k >= 0; k--) if (Agents[k].Group == group) { if (woke) Agents[k].Group = 0; else Agents[k] = Agents[--Count]; } return !woke;
        }
    }
}
