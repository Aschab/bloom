using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum AgentState : byte { March, Wait, Attack, Stagger, Air, Down, GetUp, Dead }

    public struct Agent
    {
        public Vector3 Pos, Vel;
        public float Yaw, Hp, Poise, Hold, Phase, Speed;
        public byte Type;
        public AgentState State;
        public Pigment Tint;
        public int T, Cool, Root, HitId, Flash, Bodies, Drag;
        public Vector3 Mark;          // locked target of a ranged attack
    }

    /// <summary>Owns the hero, the crowd and every contact between them. Deterministic for a given seed and input.</summary>
    public sealed class Battle
    {
        public const int Max = 512;
        const float Cell = 1.6f; const int Grid = 72;

        public readonly GameData Data;
        public readonly Hero Hero;
        public readonly Agent[] Agents = new Agent[Max];
        public int Count, Tick, Kills, Combo, ComboT, Population = 110;
        public bool Peaceful;
        public readonly List<SimEvent> Events = new(256);
        public readonly List<Mark> Marks = new(4096);
        public Rng Rng;

        struct Blast { public Vector3 Pos, Dir; public float Radius, Length, Damage; public int At; public Pigment Pigment; }
        readonly List<Blast> blasts = new(64);
        struct Shot { public Vector3 Target, From; public float Damage; public int At; }
        readonly List<Shot> shots = new(32);
        readonly int[] head = new int[Grid * Grid], next = new int[Max];
        int ids = 1, spawnT; float camYaw;

        public Battle(GameData d, uint seed) { Data = d; Rng = new Rng(seed); Hero = new Hero(d); }

        public int NextId() => ids++;
        public int Stage { get { int s = 0; foreach (var k in Data.Crowd.stageKills) if (Kills >= k) s++; return s; } }

        public void Emit(EventKind k, Pigment p, Vector3 pos, Vector3 dir = default, Hero h = null, float size = 0, int count = 0) =>
            Events.Add(new SimEvent { Kind = k, Pigment = p, Pos = pos, Dir = dir, Size = h != null ? h.Reach : size, Count = count, Strike = h?.Strike, StrikeId = h?.StrikeId ?? 0, Yaw = h?.Yaw ?? 0 });

        public void Step(in InputFrame i)
        {
            Tick++; camYaw = i.CameraYaw;
            if (ComboT > 0 && --ComboT == 0) Combo = 0;
            Hash();
            Hero.Step(i, this);
            for (int k = blasts.Count - 1; k >= 0; k--) if (blasts[k].At <= Tick) { var b = blasts[k]; blasts.RemoveAt(k); Explode(b); }
            for (int k = shots.Count - 1; k >= 0; k--) if (shots[k].At <= Tick)
                {
                    var s = shots[k]; shots.RemoveAt(k);
                    if (Flat(Hero.Pos - s.Target).magnitude < 1.2f && Hero.Pos.y < 1.4f) Hero.TakeHit(s.Damage, s.From, this);
                }
            Assign();
            for (int k = 0; k < Count; k++) Think(ref Agents[k], k);
            for (int k = Count - 1; k >= 0; k--) if (Agents[k].State == AgentState.Dead && Agents[k].T > 46) Agents[k] = Agents[--Count];
            if (Tick % 12 == 0) Fill();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        public ref readonly EnemyDef Def(in Agent a) => ref Data.Enemies[a.Type];
        public static bool Hittable(in Agent a) => a.State != AgentState.Dead && a.Hp > 0;

        // ------------------------------------------------------------ player contacts
        /// <summary>Soft aim: turns the strike towards the densest group inside the cone.</summary>
        public float Aim(Vector3 from, float yaw, float cone, float reach)
        {
            float best = 0, sum = 0; bool any = false; float nearest = 1e9f;
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (!Hittable(a)) continue;
                var d = Flat(a.Pos - from); float m = d.magnitude; if (m > reach || m < .1f) continue;
                float off = Mathf.DeltaAngle(yaw, Hero.YawOf(d)); if (Mathf.Abs(off) > cone) continue;
                float w = 1 / (1 + m); best += off * w; sum += w; any = true; nearest = Mathf.Min(nearest, m);
            }
            return any ? yaw + best / sum : yaw;
        }

        public void StrikeActive(Hero h)
        {
            Emit(EventKind.StrikeActive, h.Shown, h.Pos, h.Forward, h);
            Marks.Add(new Mark { Tick = Tick, Pigment = h.Shown, Shape = h.Strike.Shape, Pos = new Vector2(h.Pos.x, h.Pos.z), Yaw = h.Yaw, Reach = h.Reach, Weight = (byte)(h.Primary ? 96 : 210) });
            if (h.MixFrom == Pigment.R && h.Base == Pigment.B) blasts.Add(new Blast { Pos = h.Pos, Radius = 4, Damage = h.Damage * .35f, At = Tick + 21, Pigment = Pigment.M });
            if (h.MixFrom == Pigment.B && h.Base == Pigment.R) blasts.Add(new Blast { Pos = h.Pos + h.Forward * 5, Dir = h.Forward, Radius = 1.8f, Length = 9, Damage = h.Damage * .35f, At = Tick + 8, Pigment = Pigment.M });
            if (h.MixFrom == Pigment.G && h.Base == Pigment.R)
                for (int k = 0; k < Count; k++)
                {
                    ref var a = ref Agents[k]; var d = Flat(h.Pos - a.Pos);
                    if (Hittable(a) && a.Pos.y < 1 && d.magnitude < h.Reach + 3 && Def(a).Cost < 2) { a.Vel = d.normalized * 14; a.Drag = 13; }
                }
        }

        public void Sweep(Hero h)
        {
            var d = h.Strike; float p1 = h.Progress; int pulse = Mathf.Min(d.pulses - 1, (int)(p1 * d.pulses - .0001f));
            float q = Mathf.Clamp01(p1 * d.pulses - pulse); int id = h.StrikeId * 8 + pulse; int hits = 0;
            float sweep = pulse % 2 == 0 ? d.sweep : -d.sweep; var f = Hero.Dir(h.StrikeYaw); Vector3 at = Vector3.zero;
            bool air = d.id[0] == 'A';
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (!Hittable(a) || a.HitId == id) continue;
                float rad = Def(a).Radius; var to = Flat(a.Pos - h.Pos); float m = to.magnitude;
                if (a.Pos.y > h.Pos.y + 4.5f || a.Pos.y < h.Pos.y - 3.5f) continue;
                bool hit;
                switch (d.Shape)
                {
                    case Shape.Arc:
                        float ang = Mathf.DeltaAngle(h.StrikeYaw, Hero.YawOf(to)) * sweep;      // + means the side the brush starts from
                        hit = m < h.Reach + rad && (m < 1.2f || (ang <= d.angle * .5f + 6 && ang >= d.angle * .5f - d.angle * q - 6)); break;
                    case Shape.Fan: hit = m < h.Reach * q + rad && (m < 1.2f || Mathf.Abs(Mathf.DeltaAngle(h.StrikeYaw, Hero.YawOf(to))) < d.angle * .5f); break;
                    case Shape.Lane:
                        var o = Flat(a.Pos - h.Origin); float along = Vector3.Dot(o, f), side = Mathf.Abs(o.x * f.z - o.z * f.x);
                        hit = along > -1.2f && along < h.Reach * q + rad && side < h.Width * .5f + rad; break;
                    default: hit = m < h.Reach * Mathf.Sqrt(q) + rad; break;
                }
                if (!hit) continue;
                a.HitId = id; hits++; at += a.Pos;
                var dir = d.Shape == Shape.Lane ? Vector3.Lerp(f, Flat(a.Pos - (h.Origin + f * Vector3.Dot(Flat(a.Pos - h.Origin), f))).normalized, .4f) : m > .1f ? to / m : f;
                Hurt(ref a, h.Damage, d.poise, d.Effect, dir, d.power, h.Shown, h.Pos, breaks: h.Shown == Pigment.K || h.Shown == Pigment.W);
                if (h.MixFrom == Pigment.G && h.Base == Pigment.B && Def(a).Cost < 2 && a.State != AgentState.Air) { a.Vel = f * 24; a.Drag = 12; }
                if (h.MixFrom == Pigment.R && h.Base == Pigment.G && h.HitsThisStrike + hits <= 4)
                    blasts.Add(new Blast { Pos = a.Pos, Radius = 2.4f, Damage = h.Damage * .2f, At = Tick + 3, Pigment = Pigment.Y });
            }
            if (hits == 0) return;
            h.HitsThisStrike += hits; Combo += hits; ComboT = 150;
            h.Connected(this);
            Events.Add(new SimEvent { Kind = EventKind.StrikeHit, Pigment = h.Shown, Pos = at / hits, Dir = f, Count = hits, Strike = d, StrikeId = h.StrikeId, Size = air ? 1 : 0 });
        }

        public void SurfThrough(Hero h)
        {
            int id = -(Tick / 20) - 1, hits = 0;
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (!Hittable(a) || a.HitId == id || a.State == AgentState.Air) continue;
                var d = Flat(a.Pos - h.Pos); if (d.magnitude > 1.5f + Def(a).Radius || Def(a).Cost > 1) continue;
                a.HitId = id; hits++;
                var side = Vector3.Cross(Vector3.up, h.Forward); side *= Mathf.Sign(Vector3.Dot(side, d) + .001f);
                Hurt(ref a, Data.Hero.surfHit, 60, Effect.Launch, (side * .8f + h.Forward * .6f).normalized, .75f, h.LastPigment, h.Pos, true);
            }
            if (hits > 0) { Combo += hits; ComboT = 150; Emit(EventKind.SurfHit, h.LastPigment, h.Pos, h.Forward, count: hits); }
        }

        void Explode(Blast b)
        {
            Emit(EventKind.Blast, b.Pigment, b.Pos, b.Dir, size: b.Length > 0 ? b.Length : b.Radius);
            int id = NextId() * 8, hits = 0;
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (!Hittable(a) || a.HitId == id) continue;
                var o = Flat(a.Pos - b.Pos); bool hit;
                if (b.Length > 0) { float al = Vector3.Dot(o, b.Dir); hit = al > 0 && al < b.Length && (o - b.Dir * al).magnitude < b.Radius + Def(a).Radius; }
                else hit = o.magnitude < b.Radius + Def(a).Radius;
                if (!hit) continue;
                a.HitId = id; hits++; Hurt(ref a, b.Damage, 30, b.Pigment == Pigment.M ? Effect.Launch : Effect.Hit, b.Length > 0 ? b.Dir : o.normalized, .7f, b.Pigment, b.Pos, true);
            }
            if (hits > 0) { Combo += hits; ComboT = 150; }
        }

        void Hurt(ref Agent a, float dmg, float poise, Effect e, Vector3 dir, float power, Pigment tint, Vector3 from, bool breaks)
        {
            var d = Def(a);
            if (d.Id == "Parasol" && !breaks && a.Poise > 0 && a.State is AgentState.March or AgentState.Wait or AgentState.Attack && Mathf.Abs(Mathf.DeltaAngle(a.Yaw, Hero.YawOf(Flat(from - a.Pos)))) < 60)
            {
                a.Poise -= poise; a.Vel = dir * 5; a.Drag = 6; a.Flash = 5; a.Tint = Pigment.None; dmg *= .2f; a.Hp -= dmg;
                Emit(EventKind.GuardBlock, tint, a.Pos);
                if (a.Poise > 0 && a.Hp > 0) return;
            }
            a.Hp -= dmg; a.Poise -= poise; a.Flash = 8; a.Tint = tint;
            bool dead = a.Hp <= 0, heavy = d.Cost > 1, broken = a.Poise <= 0;
            if (dead) { Kills++; Emit(EventKind.Kill, tint, a.Pos, dir, count: a.Type); }
            if (heavy && !dead)
            {
                if (broken) { a.Poise = d.Poise; Set(ref a, AgentState.Stagger); a.Cool = 40; a.Vel = dir * 3; a.Drag = 8; }
                return;
            }
            float r = Rng.Range(.8f, 1.25f), up = Rng.Range(.85f, 1.2f);
            if (a.State == AgentState.Air) { a.Vel = dir * (4 * power * r) + Vector3.up * (6.5f * up); a.Bodies = 2; return; }
            if (dead && e != Effect.Launch && e != Effect.Lift) { Toss(ref a, dir * (6.5f * r) + Vector3.up * (5.5f * up)); return; }
            switch (e)
            {
                case Effect.Launch: Toss(ref a, dir * (8.5f * power * r) + Vector3.up * (7.5f * up * Mathf.Sqrt(power))); break;
                case Effect.Lift: Toss(ref a, dir * (1.5f * r) + Vector3.up * (11.5f * up * power)); break;
                case Effect.Pull: Set(ref a, AgentState.Stagger); var to = Flat(Hero.Pos - a.Pos); a.Vel = to.normalized * (Mathf.Max(0, Mathf.Min(4.5f * power, to.magnitude - 1.8f)) * 60 / 15); a.Drag = 15; break;
                case Effect.Root: Set(ref a, AgentState.Stagger); a.Root = (int)(60 * power); a.Vel = Vector3.zero; break;
                default: Set(ref a, AgentState.Stagger); a.Vel = dir * (4.5f * power * r); a.Drag = 11; break;
            }
        }

        void Toss(ref Agent a, Vector3 v) { Set(ref a, AgentState.Air); a.Vel = v; a.Pos.y = Mathf.Max(a.Pos.y, .05f); a.Bodies = 2; a.Root = 0; }
        static void Set(ref Agent a, AgentState s) { a.State = s; a.T = 0; }

        // ------------------------------------------------------------ enemy brains
        int attackers, nextShot;
        void Assign()
        {
            attackers = 0;
            for (int k = 0; k < Count; k++) if (Agents[k].State == AgentState.Attack && Agents[k].T < Def(Agents[k]).Windup + 4) attackers += Def(Agents[k]).Cost;
            if (Peaceful || Hero.Mode == HeroMode.Dead || Tick % 8 != 0 || attackers >= Data.Crowd.attackers[Mathf.Min(Stage, 3)]) return;
            int best = -1; float bs = 1e9f;
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (a.State is not (AgentState.Wait or AgentState.March) || a.Cool > 0 || a.Root > 0) continue;
                var d = Def(a); if (d.Range > 10 && Tick < nextShot) continue; var to = Flat(Hero.Pos - a.Pos); float m = to.magnitude; if (m > d.Range + 1.2f) continue;
                float off = Mathf.Abs(Mathf.DeltaAngle(camYaw, Hero.YawOf(-to)));           // favour attackers the player can see
                float s = (d.Range > 10 ? 6 : m) + (off > 70 ? 8 : 0) - d.Cost * 1.5f + Rng.Value * 2;
                if (s < bs) { bs = s; best = k; }
            }
            if (best >= 0) { if (Def(Agents[best]).Range > 10) nextShot = Tick + GameData.Ticks(Data.Crowd.archerMs[Mathf.Min(Stage, 3)]); Set(ref Agents[best], AgentState.Attack); Agents[best].Yaw = Hero.YawOf(Flat(Hero.Pos - Agents[best].Pos)); }
        }

        void Think(ref Agent a, int index)
        {
            var d = Def(a); a.T++;
            if (a.Cool > 0) a.Cool--;
            if (a.Flash > 0) a.Flash--;
            if (a.Root > 0) { a.Root--; if (a.State != AgentState.Air) { if (a.State == AgentState.Stagger) a.T = Mathf.Min(a.T, 6); return; } }
            var to = Flat(Hero.Pos - a.Pos); float m = to.magnitude; float want = Hero.YawOf(to);
            switch (a.State)
            {
                case AgentState.March:
                case AgentState.Wait:
                    if (a.Drag > 0) { Drift(ref a); Separate(ref a, index, d); break; }
                    a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, want, 6);
                    float hold = d.Range > 10 ? a.Hold + 9 : a.Cool > 0 ? a.Hold + 1.2f : Mathf.Min(a.Hold, d.Range * .85f + a.Hold * .45f);
                    float gap = m - hold;
                    float sp = Mathf.Clamp(gap * 1.6f, -d.Speed * .55f, d.Speed) * a.Speed; if (Mathf.Abs(gap) < .5f) sp = 0;
                    var side = new Vector3(to.z, 0, -to.x) / Mathf.Max(m, .1f) * (Mathf.Sin(Tick * .01f + a.Phase * 6.28f) * .7f);
                    a.Vel = Vector3.MoveTowards(a.Vel, (m > .1f ? to / m * sp : Vector3.zero) + (m < 14 ? side : Vector3.zero), .35f);
                    a.Pos += a.Vel / 60; Separate(ref a, index, d);
                    a.State = Flat(a.Vel).magnitude > .9f ? AgentState.March : AgentState.Wait;
                    break;
                case AgentState.Attack: Attack(ref a, d, to, want); break;
                case AgentState.Stagger: Drift(ref a); Separate(ref a, index, d); if (a.T > (d.Cost > 1 ? 70 : 26)) { a.Poise = Mathf.Max(a.Poise, d.Poise); Set(ref a, AgentState.Wait); a.Cool = Mathf.Max(a.Cool, 30); } break;
                case AgentState.Air: Fly(ref a, index); break;
                case AgentState.Down: if (a.Hp <= 0) { if (a.T > 10) Set(ref a, AgentState.Dead); } else if (a.T > 32) Set(ref a, AgentState.GetUp); break;
                case AgentState.GetUp: if (a.T > 40) { a.Poise = d.Poise; Set(ref a, AgentState.Wait); a.Cool = 40; } break;
            }
            float lim = Data.Crowd.arena + 10; var p = Flat(a.Pos); if (p.magnitude > lim) { p = p.normalized * lim; a.Pos.x = p.x; a.Pos.z = p.z; }
        }

        static void Drift(ref Agent a) { if (a.Drag > 0) { a.Drag--; a.Pos += a.Vel / 60; } else a.Vel = Vector3.zero; }

        void Attack(ref Agent a, EnemyDef d, Vector3 to, float want)
        {
            bool ranged = d.Range > 10; int lockAt = d.Windup - (ranged ? 24 : 18);
            if (a.T < lockAt) { a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, want, 5); a.Mark = Hero.Pos + (ranged ? Hero.Vel * .15f : Vector3.zero); a.Mark.y = 0; if (!ranged && to.magnitude > d.Range * .8f) a.Pos += Hero.Dir(a.Yaw) * (d.Speed * .5f / 60); }
            if (a.T == d.Windup)
            {
                if (ranged) { shots.Add(new Shot { Target = a.Mark, From = a.Pos, Damage = d.Damage, At = Tick + 14 }); Events.Add(new SimEvent { Kind = EventKind.Arrow, Pos = a.Pos + Vector3.up * 1.4f, Dir = a.Mark, Count = 14 }); }
                else Emit(EventKind.EnemyStrike, Pigment.None, a.Pos + Hero.Dir(a.Yaw) * (d.Cost > 1 ? 2.2f : d.Range * .6f), Hero.Dir(a.Yaw), size: d.Cost > 1 ? d.Range : 1);
            }
            if (!ranged && a.T >= d.Windup && a.T < d.Windup + d.Active)
            {
                var f = Hero.Dir(a.Yaw); bool hit;
                if (d.Cost > 1) hit = Flat(Hero.Pos - (a.Pos + f * 2.2f)).magnitude < d.Range && Hero.Pos.y < 1;
                else { float al = Vector3.Dot(to, f), si = Mathf.Abs(to.x * f.z - to.z * f.x); hit = al > -.2f && al < d.Range + .3f && si < .85f && Hero.Pos.y < 1.6f; a.Pos += f * (2.5f / 60); }
                if (hit && a.Bodies >= 0) { Hero.TakeHit(d.Damage, a.Pos, this); a.Bodies = -1; }
            }
            if (a.T >= d.Windup + d.Active + d.Recovery) { a.Bodies = 0; Set(ref a, AgentState.Wait); a.Cool = 60 + (int)(Rng.Value * 160); }
        }

        void Fly(ref Agent a, int index)
        {
            a.Vel.y -= 23f / 60; a.Pos += a.Vel / 60;
            if (a.Bodies > 0 && a.Vel.x * a.Vel.x + a.Vel.z * a.Vel.z > 20)
            {
                int gx = G(a.Pos.x), gz = G(a.Pos.z);
                for (int o = head[gz * Grid + gx]; o >= 0 && a.Bodies > 0; o = next[o])
                {
                    if (o == index || o >= Count) continue; ref var b = ref Agents[o];
                    if (!Hittable(b) || b.State == AgentState.Air || a.Pos.y > 2f || Flat(b.Pos - a.Pos).sqrMagnitude > 1.1f) continue;
                    a.Bodies--; Hurt(ref b, Data.Crowd.bodyHit, 30, Effect.Hit, Flat(a.Vel).normalized, 1.2f, a.Tint, a.Pos, false); Emit(EventKind.BodyHit, a.Tint, b.Pos);
                }
            }
            if (a.Pos.y > 0) return;
            a.Pos.y = 0;
            if (a.Vel.y < -7 && a.T > 0) { a.Vel = new Vector3(a.Vel.x * .5f, -a.Vel.y * .32f, a.Vel.z * .5f); a.Bodies = 0; return; }
            a.Vel = Vector3.zero; Set(ref a, AgentState.Down);
        }

        // ------------------------------------------------------------ space
        static int G(float v) => Mathf.Clamp((int)(v / Cell) + Grid / 2, 0, Grid - 1);

        void Hash()
        {
            System.Array.Fill(head, -1);
            for (int k = 0; k < Count; k++) { int c = G(Agents[k].Pos.z) * Grid + G(Agents[k].Pos.x); next[k] = head[c]; head[c] = k; }
        }

        void Separate(ref Agent a, int index, EnemyDef d)
        {
            int gx = G(a.Pos.x), gz = G(a.Pos.z); var push = Vector3.zero; int n = 0;
            for (int z = Mathf.Max(0, gz - 1); z <= Mathf.Min(Grid - 1, gz + 1); z++)
                for (int x = Mathf.Max(0, gx - 1); x <= Mathf.Min(Grid - 1, gx + 1); x++)
                    for (int o = head[z * Grid + x]; o >= 0 && n < 12; o = next[o])
                    {
                        if (o == index || o >= Count) continue; ref var b = ref Agents[o]; if (b.State is AgentState.Air or AgentState.Down or AgentState.Dead) continue;
                        var v = Flat(a.Pos - b.Pos); float need = (d.Radius + Data.Enemies[b.Type].Radius) * 1.25f, m = v.magnitude;
                        if (m < need) { push += (m > .01f ? v / m : Hero.Dir(index * 37)) * (need - m); n++; }
                    }
            var h = Flat(a.Pos - Hero.Pos); float hm = h.magnitude, hn = d.Radius + .5f;
            if (hm < hn && Hero.Pos.y < 1.2f) push += (hm > .01f ? h / hm : Hero.Forward) * (hn - hm) * 2;
            a.Pos += Vector3.ClampMagnitude(push * .28f, .16f);
        }

        // ------------------------------------------------------------ reinforcements
        void Fill()
        {
            if (Hero.Mode == HeroMode.Dead) return;
            if (spawnT > 0) { spawnT--; return; }
            int alive = 0; for (int k = 0; k < Count; k++) if (Hittable(Agents[k])) alive++;
            if (alive >= Population || Count > Max - 16) return;
            float yaw = camYaw + Rng.Range(-75f, 75f); var f = Hero.Dir(yaw); float reach = 24;
            var at = Flat(Hero.Pos) + f * reach; if (at.magnitude > Data.Crowd.arena + 6) at = at.normalized * (Data.Crowd.arena + 6);
            SpawnFile(at, -1, 12);
            spawnT = alive < Population / 2 ? 0 : 2;
        }

        public void SpawnFile(Vector3 at, int type, int n)
        {
            var f = Flat(Hero.Pos - at).normalized; var s = new Vector3(f.z, 0, -f.x);
            for (int k = 0; k < n && Count < Max; k++)
            {
                int t = type; float w = Rng.Range(0f, 100f);
                if (t < 0) for (t = 0; t < Data.Enemies.Length - 1 && (w -= Data.Enemies[t].Weight) > 0; t++) { }
                if (type < 0 && t == 3 && k % 6 != 0) t = 0;
                var d = Data.Enemies[t];
                Agents[Count++] = new Agent
                {
                    Pos = at + s * ((k % 6 - 2.5f) * 1.5f) - f * (k / 6 * 1.7f), Yaw = Hero.YawOf(f), Hp = d.Hp * (1 + .12f * Stage), Poise = d.Poise, Type = (byte)t,
                    Hold = 2.6f + Rng.Value * 5.5f, Phase = Rng.Value, Speed = Rng.Range(.88f, 1.12f), Cool = 30 + (int)(Rng.Value * 120)
                };
            }
        }
    }
}
