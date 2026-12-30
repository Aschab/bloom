using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum AgentState : byte { March, Wait, Attack, Stagger, Air, Down, GetUp, Float, Dead }      // Float: beaten, filling with colour until it bursts

    public struct Agent
    {
        public Vector3 Pos, Vel;
        public float Yaw, Hp, Poise, Hold, Phase, Speed;
        public byte Type, Group;          // Group: soldiers who stand, wake and count together. 0 is the roaming army
        public AgentState State;
        public Pigment Tint, Stain;      // Stain: the colour still working on it
        public int StainT, T, Cool, Root, HitId, Flash, Bodies, Drag, Daze, Fuse;
        public Vector3 Mark;          // locked target of a ranged attack
        public bool Asleep;           // stands in formation until someone comes near
    }

    /// <summary>An attack on its way to the girl. Left: ticks until it lands. Sure: it hits if she stays where she is.</summary>
    public struct Threat { public Vector3 From; public int Left, Windup, Agent; public bool Sure, Low, Mirror; public float Progress => Mathf.Clamp01(1 - Left / (float)Windup); }

    /// <summary>Owns the hero, the crowd and every contact between them. Deterministic for a given seed and input.</summary>
    public sealed partial class Battle
    {
        public const int Max = 512;
        const float Cell = 1.6f; const int Grid = 128;      // the grid repeats every 205 m, which only costs a few extra distance checks

        public readonly GameData Data;
        public readonly Hero Hero;
        public readonly Agent[] Agents = new Agent[Max];
        public int Count, Tick, Kills, Combo, ComboT, Population = 110, Rank = -1;      // Rank: difficulty 0 to 3 set by a chapter, or -1 to follow the kills
        public Vector2 Half = new(116, 98);
        public Vector3[] Blocks = System.Array.Empty<Vector3>();      // things to walk around: x, z, radius
        public bool Peaceful;
        public Boss Boss;
        public readonly List<Hazard> Hazards = new(16);
        public Build Build => Hero.Build;
        public readonly List<SimEvent> Events = new(512);
        public readonly List<Threat> Threats = new(24); public const int CueTicks = 16;      // the moment to press dodge, a little before the perfect window so that a person can react
        public Rng Rng;

        struct Blast { public Vector3 Pos, Dir; public float Radius, Length, Damage; public int At; public Pigment Pigment; }
        struct Garden { public Vector3 Pos; public float Radius, Damage; public int Until; public Pigment Pigment; }
        readonly List<Garden> gardens = new(8);
        readonly List<Blast> blasts = new(64);
        struct Shot { public Vector3 Target, From; public float Damage; public int At; }
        readonly List<Shot> shots = new(32);
        readonly int[] head = new int[Grid * Grid], next = new int[Max];
        int ids = 1, spawnT; float camYaw;

        public Battle(GameData d, uint seed) { Data = d; Rng = new Rng(seed); Hero = new Hero(d); }

        public float CameraYaw => camYaw;
        public int NextId() => ids++;
        public int Stage { get { if (Rank >= 0) return Rank; int s = 0; foreach (var k in Data.Crowd.stageKills) if (Kills >= k) s++; return s; } }

        public void Emit(EventKind k, Pigment p, Vector3 pos, Vector3 dir = default, Hero h = null, float size = 0, int count = 0, string foe = null) =>
            Events.Add(new SimEvent { Kind = k, Pigment = p, Pos = pos, Dir = dir, Size = h != null ? h.Reach : size, Count = count, Strike = h?.Strike, StrikeId = h?.StrikeId ?? 0, Yaw = h?.Yaw ?? 0, Pulses = h?.Pulses ?? 1, Foe = foe });

        public void Step(in InputFrame i)
        {
            Tick++; camYaw = i.CameraYaw;
            if (Boss is { Dying: true, Dead: false }) { Finale(i); return; }
            if (ComboT > 0 && --ComboT == 0) Combo = 0;
            Hash();
            Hero.Step(i, this);
            for (int k = blasts.Count - 1; k >= 0; k--) if (blasts[k].At <= Tick) { var b = blasts[k]; blasts.RemoveAt(k); Explode(b); }
            for (int k = shots.Count - 1; k >= 0; k--) if (shots[k].At <= Tick)
                {
                    var s = shots[k]; shots.RemoveAt(k);
                    if (Flat(Hero.Shadow - s.Target).magnitude < 1.2f && Hero.Shadow.y < 1.4f) Hero.TakeHit(s.Damage, s.From, this);
                }
            for (int k = gardens.Count - 1; k >= 0; k--) { var g = gardens[k]; if (Tick % 30 == 0) Ring(g.Pos, g.Radius, g.Damage, 8, Effect.Hit, g.Pigment); if (Tick >= g.Until) gardens.RemoveAt(k); }
            Boss?.Step(this); if (Boss is { Fallen: > 200 }) Boss = null; Threaten();
            Assign();
            for (int k = 0; k < Count; k++) Think(ref Agents[k], k);
            for (int k = Count - 1; k >= 0; k--) if (Agents[k].State == AgentState.Dead) Agents[k] = Agents[--Count];
            if (Tick % 12 == 0) Fill(); Watch();
            if (Combo == 0) flow = 0; else if (flow < Marks.Length && Combo >= Marks[flow]) Emit(EventKind.Flow, Hero.Shown, Hero.Pos, count: Marks[flow++]);
        }

        static readonly int[] Marks = { 50, 100, 200, 300, 500, 750, 1000, 1500, 2000 }; int flow;

        /// <summary>Lists every attack that is about to land, so that warnings, sounds and hints all agree.</summary>
        void Watch()
        {
            Threats.Clear(); var me = Hero.Pos; if (Hero.Mode == HeroMode.Dead) return;
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (a.State != AgentState.Attack || a.Bodies < 0) continue; var d = Def(a); bool shot = d.Range > 10; int left = d.Windup + (shot ? 14 : 0) - a.T; if (left < 0) continue; var to = Flat(me - a.Pos); float m = to.magnitude; bool sure;
                if (shot) sure = Flat(me - a.Mark).magnitude < 1.4f; else if (a.T < d.Windup - 18) sure = m < d.Range + 1.4f; else { var f = Hero.Dir(a.Yaw); sure = d.Cost > 1 ? Flat(me - a.Pos - f * 2.2f).magnitude < d.Range + .2f : Vector3.Dot(to, f) is var al && al > -.3f && al < d.Range + .6f && Mathf.Abs(to.x * f.z - to.z * f.x) < 1.1f; }
                if (sure || m < d.Range + 4 || shot) Warn(new Threat { From = a.Pos, Left = left, Windup = d.Windup, Agent = k, Sure = sure });
            }
            foreach (var h in Hazards) { int left = h.Lands(me) - h.T; if (h.T >= 0 && left >= 0 && !h.Done) Warn(new Threat { From = h.Shape == Zone.Lane || Boss == null ? h.Pos : Boss.Pos, Left = left, Windup = h.Windup, Agent = -1, Sure = h.Covers(me), Low = h.Low, Mirror = h.Mirror }); }
            void Warn(Threat t) { t.Sure &= t.Left >= Hero.Safe; Threats.Add(t); if (t.Sure && t.Left == CueTicks) Emit(EventKind.Cue, Pigment.None, t.From, count: t.Low ? 1 : 0); }
        }

        /// <summary>Where a counter goes: to the foe nearest to where the player points, or back at whoever attacked. Gap is how far away that is.</summary>
        public float CounterAim(Hero h, Vector3 stick, out float gap)
        {
            bool point = stick.sqrMagnitude > .06f; float want = Hero.YawOf(point ? stick : Flat(h.Rival - h.Pos)), best = 1e9f, yaw = want, far = 0;
            void Try(Vector3 at, float rad)
            {
                var d = Flat(at - h.Pos); float m = d.magnitude, off = Mathf.Abs(Mathf.DeltaAngle(want, Hero.YawOf(d))); if (m > 18 || point && off > 34) return; float cost = point ? off * .14f + m * .3f : h.RivalIsBoss ? m : Flat(at - h.Rival).magnitude; if (cost < best) { best = cost; yaw = Hero.YawOf(d); far = Mathf.Max(0, m - rad); }
            }
            if (point || !h.RivalIsBoss) for (int k = 0; k < Count; k++) if (Hittable(Agents[k]) && Agents[k].Pos.y < 2) Try(Agents[k].Pos, 0); if (Boss is { Dead: false }) foreach (var p in Boss.Body) Try(p, p.w); gap = far; return yaw;
        }

        /// <summary>A counter shakes everyone close to where it lands, whether it touched them or not.</summary>
        void Daze(Vector3 at)
        {
            int near = GameData.Ticks(Data.Crowd.dazeNearMs); for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (!Hittable(a) || a.Asleep || a.State is AgentState.Air or AgentState.Down || Flat(a.Pos - at).magnitude > Data.Crowd.dazeReach) continue; if (a.Daze < near) a.Daze = near; if (a.State != AgentState.Stagger) Set(ref a, AgentState.Stagger); }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        public ref readonly EnemyDef Def(in Agent a) => ref Data.Enemies[a.Type];
        public static bool Hittable(in Agent a) => a.State != AgentState.Dead && a.Hp > 0;

        // ------------------------------------------------------------ player contacts
        /// <summary>Soft aim: turns the strike towards the densest group inside the cone.</summary>
        public float Aim(Vector3 from, float yaw, float cone, float reach)
        {
            float best = 0, sum = 0; bool any = false;
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (!Hittable(a)) continue;
                var d = Flat(a.Pos - from); float m = d.magnitude; if (m > reach || m < .1f) continue;
                float off = Mathf.DeltaAngle(yaw, Hero.YawOf(d)); if (Mathf.Abs(off) > cone) continue;
                float w = 1 / (1 + m); best += off * w; sum += w; any = true;
            }
            if (Boss is { Dead: false }) foreach (var p in Boss.Body) { var d = Flat((Vector3)p - from); float m = Mathf.Max(.1f, d.magnitude - p.w); if (m > reach) continue; float off = Mathf.DeltaAngle(yaw, Hero.YawOf(d)); if (Mathf.Abs(off) > cone) continue; float w = 2.5f / (1 + m); best += off * w; sum += w; any = true; }
            return any ? yaw + best / sum : yaw;
        }

        public void StrikeActive(Hero h)
        {
            Emit(EventKind.StrikeActive, h.Shown, h.Pos, h.Forward, h);
            More(h.Strike); if (h.Evo != null) More(h.Evo);
            void More(Extra evo)
            {
                if (evo.blast > 0) blasts.Add(new Blast { Pos = h.Pos + h.Forward * evo.blastAhead, Dir = h.Forward, Radius = evo.blastRadius, Length = evo.blastLength, Damage = h.Damage * evo.blast, At = Tick + GameData.Ticks(evo.blastMs), Pigment = h.Shown });
                if (evo.zone > 0) Plant(h.Pos + h.Forward * 2, evo.zoneRadius, evo.zone, GameData.Ticks(evo.zoneMs), h.Shown);
            }
            if (Build.Garden > 0 && h.Finisher && h.Shown == h.Base) Plant(h.Pos, 4, 25, (int)(Build.Garden * 60), h.Shown);
        }

        public void Sweep(Hero h)
        {
            var d = h.Strike; float p1 = h.Progress; int pulse = Mathf.Min(h.Pulses - 1, (int)(p1 * h.Pulses - .0001f));
            float q = Mathf.Clamp01(p1 * h.Pulses - pulse); int id = h.StrikeId * 8 + pulse; int hits = 0; string foe = null;
            float sweep = pulse % 2 == 0 ? d.sweep : -d.sweep; var f = Hero.Dir(h.StrikeYaw); Vector3 at = Vector3.zero; bool breaks = h.Shown is Pigment.K or Pigment.W;
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (!Hittable(a) || a.HitId == id || !Touches(h, a.Pos, Def(a).Radius, q, sweep)) continue;
                a.HitId = id; hits++; at += a.Pos; if (Def(a).Cost > 1) foe = Def(a).Key; var to = Flat(a.Pos - h.Pos); float m = to.magnitude;
                var dir = d.Shape == Shape.Lane ? Vector3.Lerp(f, Flat(a.Pos - (h.Origin + f * Vector3.Dot(Flat(a.Pos - h.Origin), f))).normalized, .4f) : m > .1f ? to / m : f;
                Hurt(ref a, h.Damage, h.Poise, h.Effect, dir, d.power, h.Shown, h.Pos, breaks); bool light = Def(a).Cost < 2; if (a.Hp <= 0) h.KillsThisStrike++;
                if (h.Countering && a.Hp > 0) { a.Daze = GameData.Ticks(light ? Data.Crowd.dazeMs : Data.Crowd.dazeHeavyMs); if (!light) { Set(ref a, AgentState.Stagger); a.Vel = dir * 7; a.Drag = 12; } }
                if (a.Hp > 0 || h.Shown is Pigment.O or Pigment.A or Pigment.M) Soil(ref a, k, h, h.HitsThisStrike + hits);
                if (light && a.State != AgentState.Air)
                {
                    int root = Mathf.Max(h.Shown == Pigment.Y ? GameData.Ticks(Build.YellowStun) : 0, h.Evo != null ? GameData.Ticks(h.Evo.root) : 0); if (root > 0) { if (a.State != AgentState.Stagger) Set(ref a, AgentState.Stagger); a.Root = root; }
                    float pull = Data.Gift.Pull[(int)h.Shown] + (h.Shown == Pigment.B ? Build.BluePull : 0); if (pull > 0 && m > 2) { a.Vel = to / -m * (pull * 5); a.Drag = 12; }
                }
            }
            if (Boss is { Dying: false, Dead: false } && Boss.HitId != id)
                for (int n = 0; n < Boss.Body.Count; n++) if (Boss.Body[n] is var p && Touches(h, p, p.w, q, sweep)) { Boss.HitId = id; hits++; at += (Vector3)p; foe = Boss.Id; Boss.Hurt(this, h.Damage, h.Poise * (breaks ? 1.5f : 1), h.Shown, h.Base, n); if (h.Countering) Boss.Reel(this, h.Shown); break; }
            if (hits == 0) return; if (h.Countering && h.HitsThisStrike == 0) { Daze(at / hits); Emit(EventKind.CounterHit, h.Base, at / hits, f, count: hits, foe: foe); }
            h.HitsThisStrike += hits; Combo += hits; ComboT = 150; if (h.Evo is { heal: > 0 }) h.Heal(h.Evo.heal * Mathf.Min(hits, 8)); if (h.Evo is { dodge: true } || Data.Gift.Fresh[(int)h.Shown] > 0) h.Refresh(); h.Heal(Data.Gift.Heal[(int)h.Shown] * Mathf.Min(hits, 8)); if (h.Buffed(Pigment.V)) h.Heal(Data.Buff.leech * Mathf.Min(hits, 8));
            if (h.Primary && h.Shown != h.Base && Build.MixedEcho > 0 && h.HitsThisStrike == hits) blasts.Add(new Blast { Pos = Flat(at / hits), Radius = 4, Damage = h.Damage * Build.MixedEcho, At = Tick + 30, Pigment = h.Shown });
            h.Connected(this);
            Events.Add(new SimEvent { Kind = EventKind.StrikeHit, Pigment = h.Shown, Pos = at / hits, Dir = f, Count = hits, Strike = d, StrikeId = h.StrikeId, Size = d.id[0] == 'A' ? 1 : 0, Foe = foe });
        }

        /// <summary>Whether the brush reaches a body right now. q is how far this sweep has come, sweep the side it starts from.</summary>
        static bool Touches(Hero h, Vector3 at, float rad, float q, float sweep)
        {
            var d = h.Strike; var to = Flat(at - h.Pos); float m = to.magnitude; if (at.y > h.Pos.y + 4.5f || at.y < h.Pos.y - 3.5f) return false; float near = Mathf.Max(1.2f, rad + .3f);
            switch (d.Shape)
            {
                case Shape.Arc: float ang = Mathf.DeltaAngle(h.StrikeYaw, Hero.YawOf(to)) * sweep; return m < h.Reach + rad && (m < near || (ang <= d.angle * .5f + 6 && ang >= d.angle * .5f - d.angle * q - 6));
                case Shape.Fan: return m < h.Reach * q + rad && (m < near || Mathf.Abs(Mathf.DeltaAngle(h.StrikeYaw, Hero.YawOf(to))) < d.angle * .5f);
                case Shape.Lane: var o = Flat(at - h.Origin); var f = Hero.Dir(h.StrikeYaw); float along = Vector3.Dot(o, f), side = Mathf.Abs(o.x * f.z - o.z * f.x); return along > -1.2f - rad * .5f && along < h.Reach * q + rad && side < h.Width * .5f + rad;
                default: return m < h.Reach * Mathf.Sqrt(q) + rad;
            }
        }

        void Plant(Vector3 at, float radius, float damage, int ticks, Pigment p) { gardens.Add(new Garden { Pos = Flat(at), Radius = radius, Damage = damage, Until = Tick + ticks, Pigment = p }); Emit(EventKind.Zone, p, at, size: radius, count: ticks); }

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
            if (Boss is { Dying: false, Dead: false } && Boss.HitId != id) for (int n = 0; n < Boss.Body.Count; n++) if (Boss.Body[n] is var p && p.y < 2.5f && Flat((Vector3)p - h.Pos).magnitude < p.w + 1) { Boss.HitId = id; hits++; Boss.Hurt(this, Data.Hero.surfHit, 10, h.Shown, part: n); break; }
            if (hits > 0) { Combo += hits; ComboT = 150; Emit(EventKind.SurfHit, h.LastPigment, h.Pos, h.Forward, count: hits); }
        }

        void Explode(Blast b)
        {
            Emit(EventKind.Blast, b.Pigment, b.Pos, b.Dir, size: b.Length > 0 ? b.Length : b.Radius);
            if (b.Length == 0) { Ring(b.Pos, b.Radius, b.Damage, 30, b.Pigment == Pigment.M ? Effect.Launch : Effect.Hit, b.Pigment); return; }
            int id = NextId() * 8, hits = 0; bool In(Vector3 p, float rad) { var o = Flat(p - b.Pos); float al = Vector3.Dot(o, b.Dir); return al > -rad && al < b.Length + rad && (o - b.Dir * al).magnitude < b.Radius + rad; }
            for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (!Hittable(a) || !In(a.Pos, Def(a).Radius)) continue; a.HitId = id; hits++; Hurt(ref a, b.Damage, 30, b.Pigment == Pigment.M ? Effect.Launch : Effect.Hit, b.Dir, .7f, b.Pigment, b.Pos, true); }
            if (Boss is { Dying: false, Dead: false }) foreach (var p in Boss.Body) if (In(p, p.w)) { hits++; Boss.Hurt(this, b.Damage, 20, b.Pigment); break; }
            if (hits > 0) { Combo += hits; ComboT = 150; }
        }

        /// <summary>Damage to everyone in a circle.</summary>
        void Ring(Vector3 at, float radius, float damage, float poise, Effect e, Pigment tint)
        {
            int hits = 0;
            for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (!Hittable(a)) continue; var o = Flat(a.Pos - at); if (o.magnitude > radius + Def(a).Radius) continue; hits++; Hurt(ref a, damage, poise, e, o.normalized, .7f, tint, at, true); }
            if (Boss is { Dying: false, Dead: false }) foreach (var p in Boss.Body) if (Flat((Vector3)p - at).magnitude < radius + p.w) { hits++; Boss.Hurt(this, damage, poise * .5f, tint); break; }
            if (hits > 0) { Combo += hits; ComboT = 150; }
        }

        // ------------------------------------------------------------ bosses
        void Threaten()
        {
            for (int k = Hazards.Count - 1; k >= 0; k--)
            {
                var h = Hazards[k]; h.T++; if (h.T == h.Windup) Emit(EventKind.HazardHit, h.Tint, h.Pos, Hero.Dir(h.Yaw), size: h.Size, count: (int)h.Shape);
                if (h.Live && !h.Done && h.Hits(Hero.Shadow) && !(Hero.Mode == HeroMode.Surf && h.Tint.Suits(Hero.Shown, Hero.Shown))) h.Done = Hero.TakeHit(h.Damage, h.Pos, this, Boss?.Pos) || Hero.Evaded == Tick;
                if (h.T >= h.Windup + h.Active) { int at = Hazards.IndexOf(h); if (at >= 0) Hazards.RemoveAt(at); } if (k > Hazards.Count) k = Hazards.Count;
            }
        }

        Pigment first; int finaleT, firstT; public Pigment FinaleFirst => first; public float FinaleLeft => Mathf.Clamp01(1 - finaleT / 300f);

        /// <summary>The world waits while the player chooses the last colour. A second colour within a moment mixes with the first.</summary>
        void Finale(in InputFrame i)
        {
            finaleT++; var press = i.R ? Pigment.R : i.Y ? Pigment.Y : i.B ? Pigment.B : Pigment.None; var last = Pigment.None;
            if (first == Pigment.None) { if (press != Pigment.None && finaleT > 20) { first = press; firstT = finaleT; } else if (finaleT > 300) last = Boss.Tint is Pigment.None or Pigment.K ? Pigment.R : Boss.Tint; }
            else if (press != Pigment.None) last = Pigments.Mix(first, press); else if (finaleT > firstT + 48) last = first;
            if (last == Pigment.None) return;
            first = Pigment.None; finaleT = 0; Boss.Dead = true; Boss.Tint = last; Hero.Finish(last, Flat(Boss.Pos - Hero.Pos), this); Emit(EventKind.FinalStroke, last, Boss.Pos, foe: Boss.Id); Emit(EventKind.BossDown, last, Boss.Pos, foe: Boss.Id);
            for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (!Hittable(a) || Flat(a.Pos - Boss.Pos).magnitude > 34) continue; a.Hp = 0; a.Tint = last; Kills++; Emit(EventKind.Kill, last, a.Pos, count: a.Type); Toss(ref a, Flat(a.Pos - Boss.Pos).normalized * 9 + Vector3.up * 8); }
        }

        void Hurt(ref Agent a, float dmg, float poise, Effect e, Vector3 dir, float power, Pigment tint, Vector3 from, bool breaks)
        {
            var d = Def(a); if (a.Daze > 0) dmg *= Data.Crowd.dazeDamage; if (a.Stain == Pigment.P) dmg *= Data.Stain.vulnerable; else if (a.Stain == Pigment.Y) dmg *= Data.Stain.dazzled;
            if (d.Id == "Parasol" && !breaks && a.Poise > 0 && a.State is AgentState.March or AgentState.Wait or AgentState.Attack && Mathf.Abs(Mathf.DeltaAngle(a.Yaw, Hero.YawOf(Flat(from - a.Pos)))) < 60)
            {
                a.Poise -= poise; a.Vel = dir * 5; a.Drag = 6; a.Flash = 5; a.Tint = Pigment.None; dmg *= .2f; a.Hp -= dmg;
                Emit(EventKind.GuardBlock, tint, a.Pos);
                if (a.Poise > 0 && a.Hp > 0) return;
            }
            a.Hp -= dmg; a.Poise -= poise; a.Flash = 8; a.Tint = tint; Emit(EventKind.Touch, tint, a.Pos, dir, size: d.Scale);
            bool dead = a.Hp <= 0, heavy = d.Cost > 1, broken = a.Poise <= 0;
            if (a.Asleep) Wake(a.Group); if (dead) { Kills++; if (a.Stain == Pigment.O) Burst(a.Pos, Pigment.O, Data.Stain.burst); else if (a.Stain == Pigment.T && Data.Stain.shatter > 0) Burst(a.Pos, Pigment.T, Data.Stain.shatter); a.StainT = 0; a.Stain = Pigment.None; Emit(EventKind.Kill, tint, a.Pos, dir, count: a.Type); }
            if (heavy && !dead)
            {
                if (broken) { a.Poise = d.Poise; Set(ref a, AgentState.Stagger); a.Cool = 40; a.Vel = dir * 3; a.Drag = 8; }
                return;
            }
            float r = Rng.Range(.8f, 1.25f), up = Rng.Range(.85f, 1.2f);
            if (a.State == AgentState.Air) { a.Vel = dir * (4 * power * r) + Vector3.up * (6.5f * up); a.Bodies = 2; return; }
            if (dead && e != Effect.Launch && e != Effect.Lift) { Toss(ref a, dir * (8 * r) + Vector3.up * (6 * up)); return; }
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
        int attackers, nextShot; const int Breather = 30;      // after a hit nobody starts an attack until its blow would land on a girl who can be hurt again
        void Assign()
        {
            attackers = 0;
            for (int k = 0; k < Count; k++) if (Agents[k].State == AgentState.Attack && Agents[k].T < Def(Agents[k]).Windup + 4) attackers += Def(Agents[k]).Cost;
            if (Peaceful || Hero.Mode == HeroMode.Dead || Hero.Mercy > Breather || Tick % 8 != 0 || attackers >= Data.Crowd.attackers[Mathf.Min(Stage, 3)]) return;
            int best = -1; float bs = 1e9f;
            for (int k = 0; k < Count; k++)
            {
                ref var a = ref Agents[k]; if (a.State is not (AgentState.Wait or AgentState.March) || a.Cool > 0 || a.Root > 0 || a.Daze > 0 || a.Asleep || a.Stain == Pigment.Y) continue;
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
            if (a.Flash > 0) a.Flash--; if (a.Daze > 0) a.Daze--; if (a.StainT > 0 && Work(ref a, index)) return;
            if (a.Root > 0) { a.Root--; if (a.State != AgentState.Air) { if (a.State == AgentState.Stagger) a.T = Mathf.Min(a.T, 6); return; } }
            var to = Flat(Hero.Pos - a.Pos); float m = to.magnitude; float want = Hero.YawOf(to);
            if (a.Asleep) { if (m < 13 && !Peaceful) Wake(a.Group); return; }
            switch (a.State)
            {
                case AgentState.March:
                case AgentState.Wait:
                    if (a.Daze > 0) { Set(ref a, AgentState.Stagger); break; } if (a.Drag > 0) { Drift(ref a); Separate(ref a, index, d); break; }
                    a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, want, 6);
                    float hold = d.Range > 10 ? a.Hold + 9 : a.Cool > 0 ? a.Hold + 1.2f : Mathf.Min(a.Hold, d.Range * .85f + a.Hold * .45f);
                    float gap = m - hold;
                    float sp = Mathf.Clamp(gap * 1.6f, -d.Speed * .55f, d.Speed) * a.Speed * (a.Stain == Pigment.B ? Data.Stain.slow : 1); if (Mathf.Abs(gap) < .5f) sp = 0;
                    var side = new Vector3(to.z, 0, -to.x) / Mathf.Max(m, .1f) * (Mathf.Sin(Tick * .01f + a.Phase * 6.28f) * .7f);
                    a.Vel = Vector3.MoveTowards(a.Vel, (m > .1f ? to / m * sp : Vector3.zero) + (m < 14 ? side : Vector3.zero), .35f);
                    a.Pos += a.Vel / 60; Separate(ref a, index, d);
                    a.State = Flat(a.Vel).magnitude > .9f ? AgentState.March : AgentState.Wait;
                    break;
                case AgentState.Attack: Attack(ref a, d, to, want); break;
                case AgentState.Stagger: Drift(ref a); Separate(ref a, index, d); if (a.T > (d.Cost > 1 ? 70 : 26) && a.Daze == 0) { a.Poise = Mathf.Max(a.Poise, d.Poise); Set(ref a, AgentState.Wait); a.Cool = Mathf.Max(a.Cool, 30); } break;
                case AgentState.Air: Fly(ref a, index); break;
                case AgentState.Down: if (a.T > 32) Set(ref a, AgentState.GetUp); break;
                case AgentState.GetUp: if (a.T > 40) { a.Poise = d.Poise; Set(ref a, AgentState.Wait); a.Cool = 40; } break;
                case AgentState.Float:
                    a.Vel = Vector3.Lerp(a.Vel, Vector3.up * (d.Cost > 1 ? .9f : 1.5f), .09f); a.Pos += a.Vel / 60; if (a.T >= a.Fuse) { Set(ref a, AgentState.Dead); Emit(EventKind.Bloom, a.Tint, a.Pos, a.Vel, count: a.Type, size: d.Scale); Harvest += (d.Cost > 1 ? 10 : 1) * (Hero.Buffed(Pigment.H) ? Data.Buff.ink : 1); Hero.Soak(a.Tint); if (a.Tint == Pigment.W) Hero.Mend(d.Cost > 1 ? Data.Hero.whiteHealGiant : Data.Hero.whiteHeal, a.Pos, this); } break;
            }
a.Pos = Keep(a.Pos, 8);
        }

        static void Drift(ref Agent a) { if (a.Drag > 0) { a.Drag--; a.Pos += a.Vel / 60; } else a.Vel = Vector3.zero; }

        void Attack(ref Agent a, EnemyDef d, Vector3 to, float want)
        {
            bool ranged = d.Range > 10; int lockAt = d.Windup - (ranged ? 24 : 18);
            if (a.T < lockAt) { a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, want, 5); a.Mark = Hero.Pos + (ranged ? Hero.Vel * .15f : Vector3.zero); a.Mark.y = 0; if (!ranged && to.magnitude > d.Range * .8f) a.Pos += Hero.Dir(a.Yaw) * (d.Speed * .5f / 60); }
            if (a.T == d.Windup)
            {
                if (ranged) { shots.Add(new Shot { Target = a.Mark, From = a.Pos, Damage = d.Damage * (1 + Data.Crowd.rankDamage * Stage), At = Tick + 14 }); Events.Add(new SimEvent { Kind = EventKind.Arrow, Pos = a.Pos + Vector3.up * 1.4f, Dir = a.Mark, Count = 14 }); }
                else Emit(EventKind.EnemyStrike, Pigment.None, a.Pos + Hero.Dir(a.Yaw) * (d.Cost > 1 ? 2.2f : d.Range * .6f), Hero.Dir(a.Yaw), size: d.Cost > 1 ? d.Range : 1);
            }
            if (!ranged && a.T >= d.Windup && a.T < d.Windup + d.Active)
            {
                var f = Hero.Dir(a.Yaw); var me = Hero.Shadow; to = Flat(me - a.Pos); bool hit;
                if (d.Cost > 1) hit = Flat(me - (a.Pos + f * 2.2f)).magnitude < d.Range && me.y < 1;
                else { float al = Vector3.Dot(to, f), si = Mathf.Abs(to.x * f.z - to.z * f.x); hit = al > -.2f && al < d.Range + .3f && si < .85f && me.y < 1.6f; a.Pos += f * (2.5f / 60); }
                if (hit && a.Bodies >= 0) { Hero.TakeHit(d.Damage * (1 + Data.Crowd.rankDamage * Stage), a.Pos, this); a.Bodies = -1; }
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
                    a.Bodies--; Hurt(ref b, Data.Crowd.bodyHit, 30, Effect.Hit, Flat(a.Vel).normalized, 1.2f, a.Tint, a.Pos, false); Emit(EventKind.BodyHit, a.Tint, b.Pos); if (Build.Splash > 0) blasts.Add(new Blast { Pos = b.Pos, Radius = Build.Splash, Damage = 60, At = Tick + 1, Pigment = a.Tint == Pigment.None ? Pigment.R : a.Tint });
                }
            }
            if (a.Hp <= 0 && (a.Vel.y < -1 || a.T > 30)) { a.Fuse = Def(a).Cost > 1 ? 64 : 14 + (int)(a.Phase * 30); Set(ref a, AgentState.Float); return; }
            if (a.Pos.y > 0) return;
            a.Pos.y = 0;
            if (a.Vel.y < -7 && a.T > 0) { a.Vel = new Vector3(a.Vel.x * .5f, -a.Vel.y * .32f, a.Vel.z * .5f); a.Bodies = 0; return; }
            a.Vel = Vector3.zero; Set(ref a, AgentState.Down);
        }

        // ------------------------------------------------------------ space
        static int G(float v) => Mathf.FloorToInt(v / Cell) & (Grid - 1);
        public Vector3 Keep(Vector3 p, float extra) { p.x = Mathf.Clamp(p.x, -Half.x - extra, Half.x + extra); p.z = Mathf.Clamp(p.z, -Half.y - extra, Half.y + extra); if (p.y > 4) return p;
            foreach (var c in Blocks) { float x = p.x - c.x, z = p.z - c.y, m = x * x + z * z; if (m >= c.z * c.z) continue; m = Mathf.Sqrt(m); if (m < .01f) { p.x += c.z; continue; } p.x = c.x + x / m * c.z; p.z = c.y + z / m * c.z; }
            return p;
        }

        void Hash()
        {
            System.Array.Fill(head, -1);
            for (int k = 0; k < Count; k++) { int c = G(Agents[k].Pos.z) * Grid + G(Agents[k].Pos.x); next[k] = head[c]; head[c] = k; }
        }

        void Separate(ref Agent a, int index, EnemyDef d)
        {
            int gx = G(a.Pos.x), gz = G(a.Pos.z); var push = Vector3.zero; int n = 0;
            for (int z = gz - 1; z <= gz + 1; z++)
                for (int x = gx - 1; x <= gx + 1; x++)
                    for (int o = head[(z & (Grid - 1)) * Grid + (x & (Grid - 1))]; o >= 0 && n < 12; o = next[o])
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
            int alive = 0;
            for (int k = Count - 1; k >= 0; k--)
            {
                ref var a = ref Agents[k]; if (!Hittable(a) || a.Group > 0) continue;
                if (Flat(a.Pos - Hero.Pos).sqrMagnitude > 3400 && a.State is AgentState.March or AgentState.Wait) { Agents[k] = Agents[--Count]; continue; }      // left behind: march on ahead of the player instead
                alive++;
            }
            if (alive >= Population || Count > Max - 16) return;
            float yaw = camYaw + Rng.Range(-75f, 75f), reach = Rank < 0 ? 24 : 30; var at = Keep(Flat(Hero.Pos) + Hero.Dir(yaw) * reach, 4); if (Flat(at - Hero.Pos).magnitude < 15) return;
            SpawnFile(at, -1, 12);
            spawnT = alive < Population / 2 ? 0 : 2;
        }

        /// <summary>Makes room for an entrance.</summary>
        public void ClearAround(Vector3 at, float radius) { for (int k = Count - 1; k >= 0; k--) if (Flat(Agents[k].Pos - at).magnitude < radius) Agents[k] = Agents[--Count]; }

        public int Left(int group) { int n = 0; for (int k = 0; k < Count; k++) if (Agents[k].Group == group && Hittable(Agents[k])) n++; return n; }
        public void Wake(int group) { if (group == 0) return; for (int k = 0; k < Count; k++) if (Agents[k].Group == group && Agents[k].Asleep) { Agents[k].Asleep = false; Agents[k].Cool = 20 + (int)(Agents[k].Phase * 90); } }

        /// <summary>A block of soldiers standing in ranks, for example "Ashigaru 24, Parasol 8".</summary>
        public void SpawnBlock(Vector3 at, float yaw, string who, byte group, bool asleep, int files = 8)
        {
            var f = Hero.Dir(yaw); var s = Hero.Dir(yaw + 90); int row = 0;
            foreach (var part in who.Split(','))
            {
                var w = part.Trim().Split(' '); int type = System.Array.FindIndex(Data.Enemies, e => e.Id == w[0]), n = int.Parse(w[1]); float gap = Data.Enemies[type].Cost > 1 ? 4 : 1.55f; int wide = Data.Enemies[type].Cost > 1 ? 3 : files;
                for (int k = 0; k < n && Count < Max; k++) Agents[Count++] = Make(type, at + s * ((k % wide - (Mathf.Min(wide, n) - 1) * .5f) * gap) - f * ((row + k / wide) * 1.7f), yaw, group, asleep);
                row += (n + wide - 1) / wide + (gap > 3 ? 1 : 0);
            }
        }

        Agent Make(int type, Vector3 pos, float yaw, byte group, bool asleep)
        {
            var d = Data.Enemies[type]; return new Agent { Pos = pos, Yaw = yaw, Hp = d.Hp * (1 + Data.Crowd.rankHp * Stage), Poise = d.Poise, Type = (byte)type, Group = group, Asleep = asleep, State = AgentState.Wait, Hold = 2.6f + Rng.Value * 5.5f, Phase = Rng.Value, Speed = Rng.Range(.88f, 1.12f), Cool = 30 + (int)(Rng.Value * 120) };
        }

        public void SpawnFile(Vector3 at, int type, int n)
        {
            var f = Flat(Hero.Pos - at).normalized; var s = new Vector3(f.z, 0, -f.x);
            for (int k = 0; k < n && Count < Max; k++)
            {
                int t = type; float w = Rng.Range(0f, 100f);
                if (t < 0) for (t = 0; t < Data.Enemies.Length - 1 && (w -= Data.Enemies[t].Weight) > 0; t++) { }
                if (type < 0 && t == 3 && k % 6 != 0) t = 0;
                Agents[Count++] = Make(t, at + s * ((k % 6 - 2.5f) * 1.5f) - f * (k / 6 * 1.7f), Hero.YawOf(f), 0, false);
            }
        }
    }
}
