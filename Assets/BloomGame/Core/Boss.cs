using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum Zone : byte { Disc, Lane, Fan, Ring }

    /// <summary>A telegraphed attack on the ground. Size is the radius, or the length of a lane. Width is half a lane, the angle of a fan or half the band of a ring.</summary>
    public sealed class Hazard
    {
        public Zone Shape; public Vector3 Pos; public float Yaw, Size, Width, Damage, EndSize; public int T, Windup, Active; public bool Low, Done, Mirror;      // Low: can be jumped
        public float Progress => Mathf.Clamp01((float)T / Windup);
        public float Strike => Mathf.Clamp01((T - Windup) / (float)Mathf.Max(1, Active));
        public float Reach => EndSize > 0 ? Mathf.Lerp(Size, EndSize, Strike) : Size;
        public bool Live => T >= Windup && T < Windup + Active;

        /// <summary>The tick at which this reaches a spot. Lanes travel and rings close, so that is later than the first strike.</summary>
        public int Lands(Vector3 p)
        {
            var d = p - Pos; d.y = 0; float u = Shape == Zone.Lane ? (Vector3.Dot(d, Hero.Dir(Yaw)) / Size - .1f) / 1.6f : Shape == Zone.Ring && EndSize > 0 ? (d.magnitude - Size) / (EndSize - Size) : 0; return Windup + (int)(Mathf.Clamp01(u) * Active);
        }

        /// <summary>Whether this spot is in danger once the attack lands, ignoring how far it has travelled.</summary>
        public bool Covers(Vector3 p) { int t = T; T = Windup + Active / 2; bool on = Hits(p); T = t; return on; }

        public bool Hits(Vector3 p)
        {
            if (Low && p.y > .9f || p.y > 5) return false; var d = p - Pos; d.y = 0; float m = d.magnitude;
            switch (Shape)
            {
                case Zone.Lane: var f = Hero.Dir(Yaw); float along = Vector3.Dot(d, f); return along > -.5f && along < Size * Mathf.Min(1, Strike * 1.6f + .1f) && Mathf.Abs(d.x * f.z - d.z * f.x) < Width;
                case Zone.Fan: return m < Size && (m < 1.5f || Mathf.Abs(Mathf.DeltaAngle(Yaw, Hero.YawOf(d))) < Width * .5f);
                case Zone.Ring: return Mathf.Abs(m - Reach) < Width;
                default: return m < Size;
            }
        }
    }

    [Serializable] public sealed class MoveDef { public string id; public float windup, active, recovery, damage; [NonSerialized] public int W, A, R; }
    [Serializable] public sealed class BossDef { public string id; public float hp, poise, reelMs, reelPoise; public float[] phases; public string[] patterns; public MoveDef[] moves; public MoveDef Move(string m) => Array.Find(moves, x => x.id == m); }

    /// <summary>One boss: walks through its pattern, telegraphs, strikes, rests. Subclasses only decide where it stands and what each move does.</summary>
    public abstract class Boss
    {
        public readonly BossDef Def; public float Hp, Poise, Yaw; public Vector3 Pos, Home; public int Phase, T, Age, Flash, HitId, Broken, Reeling, Fallen; public MoveDef Move; public bool Dying, Dead; public Pigment Tint = Pigment.K;
        public readonly List<Vector4> Body = new(10);      // everything a brush can touch: x, y, z, radius
        protected Rng rng; protected Hazard main; int at, rest = 50;

        public string Id => Def.id;
        public Vector3 Target => main?.Pos ?? Pos + Hero.Dir(Yaw) * 6;
        public float Share => Hp / Def.hp;
        public bool Attacking => Move != null && T < Move.W + Move.A;
        public bool Stunned => Broken > 0 || Reeling > 0;
        public bool Resting => Stunned || Move != null && T >= Move.W + Move.A;
        public string Doing => Stunned ? "broken" : Move?.id ?? "";
        /// <summary>0..1 through the wind-up, 1..2 through the strike, 2..3 through the recovery.</summary>
        public float Beat => Move == null ? 0 : T < Move.W ? (float)T / Move.W : T < Move.W + Move.A ? 1 + (T - Move.W) / (float)Move.A : 2 + (T - Move.W - Move.A) / (float)Mathf.Max(1, Move.R);
        /// <summary>What Tabi could say about this moment, or null. The texts are "tip.{boss}.{advice}".</summary>
        public virtual string Advice => null;
        protected virtual float Leash => 26;

        protected Boss(BossDef d, Vector3 home, uint seed) { Def = d; Hp = d.hp; Poise = d.poise; Pos = Home = home; rng = new Rng(seed); }

        public static Boss Make(BossDef d, Vector3 home, uint seed) => d.id switch { "general" => new General(d, home, seed), "serpent" => new Serpent(d, home, seed), "wolf" => new Wolf(d, home, seed), _ => throw new ArgumentException(d.id) };

        public void Step(Battle b)
        {
            Age++; if (Flash > 0) Flash--;
            if (Dead) { Fallen++; Shape(b); return; }
            if (Broken > 0) { if (--Broken == 0) { Poise = Def.poise; Finish(20); } Rest(b); }
            else if (Reeling > 0) { if (--Reeling == 0) Finish(24); Rest(b); }
            else if (Move == null) { Stalk(b); if (--rest <= 0 && b.Hero.Mode != HeroMode.Dead && Ready(b)) Begin(b); }
            else
            {
                T++; Act(b, Move.id); if (T >= Move.W + Move.A + Move.R) Finish(Mathf.RoundToInt(rng.Range(18f, 44f) * (1 - .25f * Phase)));
            }
            var p = Pos - Home; p.y = 0; if (p.magnitude > Leash) { p = p.normalized * Leash; Pos.x = Home.x + p.x; Pos.z = Home.z + p.z; }
            Shape(b);
        }

        /// <summary>Keeps the body moving while the world waits during its entrance.</summary>
        public void Parade(Battle b) { Age++; Shape(b); }

        void Begin(Battle b)
        {
            var moves = Def.patterns[Mathf.Min(Phase, Def.patterns.Length - 1)].Split(' '); Move = Def.Move(moves[at++ % moves.Length]); T = 0; main = null; Open(b, Move.id); b.Emit(EventKind.BossMove, Pigment.None, Pos, foe: Move.id);
        }

        void Finish(int pause) { Move = null; main = null; T = 0; rest = pause; }

        protected Hazard Warn(Battle b, Zone shape, Vector3 at, float yaw, float size, float width, float damage, bool low = false, int delay = 0, int active = 0)
        {
            at.y = 0; var h = new Hazard { Shape = shape, Pos = at, Yaw = yaw, Size = size, Width = width, Damage = damage, Low = low, Windup = Move.W + delay, Active = active > 0 ? active : Mathf.Max(6, Move.A) }; b.Hazards.Add(h); b.Emit(EventKind.Warn, Pigment.None, at, size: size); return h;
        }

        public void Hurt(Battle b, float dmg, float poise, Pigment tint)
        {
            if (Dying || Dead) return; float k = Broken > 0 ? 1.35f : Reeling > 0 ? 1.2f : Weak; Hp -= dmg * k; Flash = 7; Tint = tint; b.Emit(EventKind.BossHit, tint, Pos, foe: Id, size: dmg * k);
            Wear(b, poise, tint);
            if (Hp <= 0) { Hp = 0; Dying = true; b.Hazards.Clear(); b.Emit(EventKind.FinalOffer, tint, Pos, foe: Id); return; }
            if (Phase + 1 < Def.phases.Length && Share < Def.phases[Phase + 1]) { Phase++; at = 0; b.Hazards.Clear(); if (Broken == 0) Finish(70); b.Emit(EventKind.BossPhase, tint, Pos, foe: Id, count: Phase); }
        }

        void Wear(Battle b, float poise, Pigment tint)
        {
            if (Broken > 0) return; Poise -= poise; if (Poise > 0) return; Broken = 190; Reeling = 0; Move = null; main = null; b.Hazards.Clear(); b.Emit(EventKind.BossBreak, tint, Pos, foe: Id);
        }

        /// <summary>A counter throws the boss out of whatever it was doing.</summary>
        public void Reel(Battle b, Pigment tint)
        {
            if (Dying || Dead || Broken > 0) return; Reeling = GameData.Ticks(Def.reelMs); Move = null; main = null; b.Hazards.Clear(); Flash = 7; b.Emit(EventKind.Reel, tint, Pos, foe: Id); Wear(b, Def.poise * Def.reelPoise, tint);
        }

        protected virtual float Weak => Attacking ? .8f : 1;
        protected bool Locked => T >= Move.W - 20;       // after this the warning no longer follows the player
        protected Vector3 ToHero(Battle b) { var d = b.Hero.Pos - Pos; d.y = 0; return d; }
        protected void Face(Battle b, float speed) => Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(ToHero(b)), speed);
        protected virtual bool Ready(Battle b) => true;
        protected abstract void Stalk(Battle b);
        protected abstract void Open(Battle b, string move);
        protected abstract void Act(Battle b, string move);
        protected virtual void Rest(Battle b) { }
        protected abstract void Shape(Battle b);
    }

    /// <summary>A towering officer: wide slashes, a leap, and orders that send spearmen down a lane.</summary>
    public sealed class General : Boss
    {
        Vector3 from, to;
        public float Speed;
        public General(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 22;
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 13;
        protected override void Stalk(Battle b)
        {
            Pos.y = 0; Face(b, 5); var d = ToHero(b); float gap = d.magnitude - 5; Speed = Mathf.Lerp(Speed, d.magnitude > 30 ? 0 : Mathf.Clamp(gap, -2, 5), .1f); Pos += Hero.Dir(Yaw) * (Speed / 60);
        }

        protected override void Open(Battle b, string move)
        {
            Speed = 0;
            switch (move)
            {
                case "slash": main = Warn(b, Zone.Fan, Pos, Yaw, 8, 130, Move.damage); break;
                case "double": main = Warn(b, Zone.Fan, Pos, Yaw, 8, 130, Move.damage, active: 12); Warn(b, Zone.Fan, Pos, Yaw + 180, 8, 150, Move.damage, delay: 34, active: 12); break;
                case "leap": from = Pos; to = b.Hero.Pos; main = Warn(b, Zone.Disc, to, 0, 6, 0, Move.damage); break;
                case "order": main = Warn(b, Zone.Lane, Pos, Yaw, 26, 2.6f, Move.damage, active: 34); break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            if (!Locked) { Face(b, 4); if (main != null) { if (move == "leap") main.Pos = to = new Vector3(b.Hero.Pos.x, 0, b.Hero.Pos.z); else { main.Pos = Pos; main.Yaw = Yaw; } } }
            if (move == "leap") { float u = Mathf.Clamp01((T - (Move.W - 26)) / 26f); if (T <= Move.W) { var stop = to + (from - to).normalized * 1.6f; stop.y = 0; Pos = Vector3.Lerp(from, stop, u); Pos.y = Mathf.Sin(u * Mathf.PI) * 6; } else Pos.y = 0; }
            if (move is "slash" or "double" && T > Move.W && T <= Move.W + 10) Pos += Hero.Dir(Yaw) * .28f;
            if (move == "order" && T == Move.W - 14) b.SpawnFile(Pos + Hero.Dir(Yaw + 180) * 4 + Hero.Dir(Yaw + 90) * 2, 0, 10);
        }

        protected override void Rest(Battle b) => Pos.y = Mathf.MoveTowards(Pos.y, 0, .3f);
        protected override void Shape(Battle b) { Body.Clear(); Body.Add(new Vector4(Pos.x, Pos.y + 1.2f, Pos.z, 1.3f)); }
    }

    /// <summary>A long river dragon. The body follows the path of the head.</summary>
    public sealed class Serpent : Boss
    {
        public const int Links = 15; const float Step = .4f, Gap = 1.42f; readonly List<Vector3> trail = new(80); Vector3 from, to; float turn = 1, lift = 1.6f;
        public readonly Vector4[] Spine = new Vector4[Links];       // x, y, z, yaw. 0 is the head
        public float Low;                                           // 1 when the head rests on the ground

        public Serpent(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; for (int k = 0; k < 70; k++) trail.Add(home + new Vector3(Mathf.Sin(k * .16f) * 3, 0, k * Step)); }
        protected override float Leash => 34;
        protected override bool Ready(Battle b) { float m = ToHero(b).magnitude; return m < 22; }
        void Swim(float speed, float yaw, float rate) { Yaw = Mathf.MoveTowardsAngle(Yaw, yaw, rate); Pos += Hero.Dir(Yaw) * (speed / 60); }

        protected override void Stalk(Battle b)
        {
            Low = Mathf.MoveTowards(Low, 0, .03f); var d = ToHero(b); if (Age % 260 == 0) turn = -turn; float m = d.magnitude;
            Swim(m > 24 ? 15 : 11, Hero.YawOf(d) + turn * Mathf.Lerp(120, 25, Mathf.InverseLerp(8, 20, m)), 2.4f);
        }

        protected override void Open(Battle b, string move)
        {
            switch (move)
            {
                case "rush": case "mirror": main = Warn(b, Zone.Lane, Pos, Yaw, 26, 2.3f, Move.damage, active: 36); break;
                case "tail": main = Warn(b, Zone.Fan, Pos, Yaw, 11, 150, Move.damage, low: true); break;
                case "coil": main = Warn(b, Zone.Ring, b.Hero.Pos, 0, 12, 1.1f, Move.damage, low: true, active: 66); main.EndSize = 1; break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            switch (move)
            {
                case "rush": case "mirror":
                    if (!Locked) { Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(ToHero(b)), 5); Pos -= Hero.Dir(Yaw) * .03f; main.Pos = new Vector3(Pos.x, 0, Pos.z); main.Yaw = Yaw; from = Pos; to = Pos + Hero.Dir(Yaw) * 24; }
                    if (T == Move.W - 19 && move == "mirror") { float y = Yaw + 90; var h = Warn(b, Zone.Lane, b.Hero.Pos - Hero.Dir(y) * 13, y, 26, 2.3f, Move.damage, active: 30); h.T = Move.W - 62; h.Mirror = true; }
                    if (T >= Move.W && T <= Move.W + 36) Pos = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, (T - Move.W) / 36f));
                    if (T > Move.W + 36) Low = Mathf.MoveTowards(Low, 1, .08f); break;
                case "tail":
                    if (!Locked) { var d = ToHero(b); if (d.magnitude > 6) Swim(13, Hero.YawOf(d), 5); else Face(b, 5); main.Pos = new Vector3(Pos.x, 0, Pos.z); main.Yaw = Yaw; }
                    else if (T < Move.W + Move.A) { Yaw += 360f / (20 + Move.A); Pos += Hero.Dir(Yaw) * .16f; }
                    else Low = Mathf.MoveTowards(Low, 1, .06f); break;
                case "coil":
                    if (T < Move.W + 66) { var c = main.Pos; var d = Pos - c; d.y = 0; float want = Mathf.Max(5, main.Reach); float a = Hero.YawOf(d) + 5.2f; Pos = Vector3.MoveTowards(Pos, c + Hero.Dir(a) * want, .85f); Yaw = Mathf.MoveTowardsAngle(Yaw, a + 90, 9); if (T < Move.W - 25) main.Pos = Vector3.MoveTowards(main.Pos, new Vector3(b.Hero.Pos.x, 0, b.Hero.Pos.z), .1f); }
                    else Low = Mathf.MoveTowards(Low, 1, .06f); break;
            }
        }

        protected override void Rest(Battle b) => Low = Mathf.MoveTowards(Low, 1, .1f);

        protected override void Shape(Battle b)
        {
            var flat = new Vector3(Pos.x, 0, Pos.z); while ((flat - trail[0]).magnitude > Step) trail.Insert(0, trail[0] + (flat - trail[0]).normalized * Step); if (trail.Count > 90) trail.RemoveRange(80, trail.Count - 80);
            lift = Mathf.Lerp(lift, Mathf.Lerp(2.1f, .75f, Low), .12f); Pos.y = 0; Body.Clear();
            for (int k = 0; k < Links; k++)
            {
                float f = k * Gap / Step; int i = Mathf.Min((int)f, trail.Count - 2); var p = Vector3.Lerp(trail[i], trail[i + 1], f - i); if (k == 0) p = flat; var ahead = i > 1 ? trail[i - 2] : flat; var dir = k == 0 ? Hero.Dir(Yaw) : ahead - trail[Mathf.Min(i + 2, trail.Count - 1)];
                float y = k == 0 ? lift : Mathf.Lerp(.35f + 1.15f * Mathf.Sin(Age * .06f - k * .75f), .45f, Low * .7f); if (k == 1) y = Mathf.Lerp(y, lift, .65f); if (Dead) y -= Fallen * .02f;
                Spine[k] = new Vector4(p.x, y, p.z, dir.sqrMagnitude > .001f ? Hero.YawOf(dir) : Yaw); if (k == 0) { var n = p + Hero.Dir(Yaw) * 1.6f; Body.Add(new Vector4(n.x, y, n.z, 1.9f)); } else if (k % 2 == 0 && k < 13) Body.Add(new Vector4(p.x, Mathf.Max(.4f, y), p.z, 1.15f));
            }
        }
    }

    /// <summary>A white wolf the size of a house. Its paws are always within reach; its muzzle and heart only at times.</summary>
    public sealed class Wolf : Boss
    {
        public float HeadLow, Walk, Crouch, Leap; public int Paw; Vector3 from, to; float turn = 1; readonly List<Hazard> echoes = new();
        public Wolf(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 24;
        protected override float Weak => Move?.id == "heart" && T > Move.W ? 1.35f : base.Weak;
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 19;
        public Vector3 Foot(int k) => Pos + Hero.Dir(Yaw) * (k < 2 ? 2.7f : -2.6f) + Hero.Dir(Yaw + 90) * (k % 2 == 0 ? 1.35f : -1.35f);

        protected override void Stalk(Battle b)
        {
            Ease(0, 0); var d = ToHero(b); float m = d.magnitude; if (Age % 300 == 0) turn = -turn; Face(b, m > 16 ? 3 : 1.6f); float go = Mathf.Clamp((m - 9.5f) * .9f, -2.5f, 8);
            var v = Hero.Dir(Yaw) * go + Hero.Dir(Yaw + 90) * (turn * 2.2f); Pos += v / 60; Walk += v.magnitude / 60;
        }

        void Ease(float head, float crouch) { HeadLow = Mathf.Lerp(HeadLow, head, .09f); Crouch = Mathf.Lerp(Crouch, crouch, .09f); }
        Vector3 Near(Battle b, float reach) { var d = ToHero(b); return Pos + Vector3.ClampMagnitude(d, reach); }

        protected override void Open(Battle b, string move)
        {
            Paw = Vector3.Dot(ToHero(b), Hero.Dir(Yaw + 90)) > 0 ? 0 : 1; echoes.Clear();
            switch (move)
            {
                case "paw": main = Warn(b, Zone.Disc, Near(b, 10), 0, 5.5f, 0, Move.damage); break;
                case "sweep": main = Warn(b, Zone.Fan, Pos, Yaw, 14, 165, Move.damage, low: true); break;
                case "bite": main = Warn(b, Zone.Lane, Pos, Yaw, 17, 2.4f, Move.damage, active: 18); break;
                case "lanes": float a = rng.Range(20f, 70f); for (int k = 0; k < 2; k++) { float y = Yaw + (k == 0 ? a : -a); var h = Warn(b, Zone.Lane, b.Hero.Pos - Hero.Dir(y) * 20, y, 40, 2.5f, Move.damage, delay: k * 60, active: 24); if (k == 0) main = h; else echoes.Add(h); } break;
                case "reflection": main = Warn(b, Zone.Disc, Near(b, 11), 0, 5.5f, 0, Move.damage, active: 14); for (int k = 1; k < 3; k++) { var h = Warn(b, Zone.Disc, main.Pos, 0, 5.5f, 0, Move.damage, delay: k * 51, active: 14); h.Mirror = true; echoes.Add(h); } break;
            }
        }

        protected override void Act(Battle b, string move)
        {
            bool strike = T >= Move.W && T < Move.W + Move.A;
            switch (move)
            {
                case "paw": case "reflection":
                    if (!Locked) { Face(b, 2.2f); main.Pos = Vector3.MoveTowards(main.Pos, Near(b, 10), .16f); }
                    if (move == "reflection" && T == Move.W + 14) { var f = Hero.Dir(Yaw); var o = main.Pos - Pos; echoes[0].Pos = Pos + f * (2 * Vector3.Dot(o, f)) - o; } if (move == "reflection" && T == Move.W + 62) echoes[1].Pos = Near(b, 12);
                    Ease(.25f, strike ? .6f : .2f); break;
                case "sweep": if (!Locked) { Face(b, 2.5f); main.Pos = Pos; main.Yaw = Yaw; } Ease(.2f, .5f); break;
                case "bite":
                    if (!Locked) { Face(b, 3); main.Pos = Pos; main.Yaw = Yaw; from = Pos; to = Pos + Hero.Dir(Yaw) * 8; } if (T >= Move.W && T <= Move.W + 18) Pos = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, (T - Move.W) / 18f)); Ease(T > Move.W - 10 ? 1 : .1f, T < Move.W ? .8f : .7f); break;
                case "howl": Ease(-1, 0); if (T == Move.W) for (int k = 0; k < 2; k++) b.SpawnFile(b.Hero.Pos + Hero.Dir(Yaw + (k == 0 ? 70 : -70)) * 15, 0, 12); break;
                case "lanes": Ease(-.2f, .9f); Face(b, 1); break;
                case "heart": Ease(-.8f, 1); break;      // rears its head back and shows the eclipse on its chest
            }
        }

        protected override void Rest(Battle b) => Ease(1, 1);

        protected override void Shape(Battle b)
        {
            Body.Clear(); for (int k = 0; k < 4; k++) { var f = Foot(k); Body.Add(new Vector4(f.x, .6f, f.z, 1.45f)); }
            Body.Add(new Vector4(Pos.x, Mathf.Lerp(3.6f, 2.2f, Crouch), Pos.z, 2.3f)); if (HeadLow > .5f) { var m = Pos + Hero.Dir(Yaw) * 6.2f; Body.Add(new Vector4(m.x, 1, m.z, 2)); }
        }
    }
}
