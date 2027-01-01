using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum Zone : byte { Disc, Lane, Fan, Ring, Wave }

    /// <summary>How a blow can be met. Plain: dodge it and strike back. Heavy: a dodge gets through, but there is no counter. Sweep: no dodge gets through.</summary>
    public enum Blow : byte { Plain, Heavy, Sweep }
    /// <summary>What a blow asks of the player, which is what every warning shows: meet it, only dodge it, leap over it, or be somewhere else.</summary>
    public enum Ask : byte { Meet, Dodge, Leap, Leave }

    /// <summary>A telegraphed attack on the ground. Size is the radius, or the length of a lane. Width is half a lane, the angle of a fan or half the band of a ring. A wave rolls Size far, Width to either side.</summary>
    public sealed class Hazard
    {
        public Zone Shape; public Vector3 Pos; public float Yaw, Size, Width, Damage, EndSize; public int T, Windup, Active; public bool Low, Done; public Blow Blow;      // Low: can be jumped
        public Ask Ask => Blow == Blow.Plain ? Ask.Meet : Blow == Blow.Heavy ? Ask.Dodge : Low || Shape == Zone.Wave ? Ask.Leap : Ask.Leave;
        public const float Crest = 1.1f, High = 1.2f; public float Gap, GapYaw; public Pigment Tint;      // a ring may leave an opening this many degrees wide. Tint: riding ink of this colour passes through
        public float Progress => Mathf.Clamp01((float)T / Windup);
        public float Strike => Mathf.Clamp01((T - Windup) / (float)Mathf.Max(1, Active));
        public float Reach => EndSize > 0 ? Mathf.Lerp(Size, EndSize, Strike) : Size;
        public bool Live => T >= Windup && T < Windup + Active;

        /// <summary>The tick at which this reaches a spot. Lanes travel and rings close, so that is later than the first strike. What counts is the front edge: whoever answers when the signal says so must not be late.</summary>
        public int Lands(Vector3 p)
        {
            var d = p - Pos; d.y = 0; float u = Shape == Zone.Wave ? (Vector3.Dot(d, Hero.Dir(Yaw)) - Crest) / Size : Shape == Zone.Lane ? (Vector3.Dot(d, Hero.Dir(Yaw)) / Size - .1f) / 1.6f : Shape == Zone.Ring && EndSize > 0 ? (d.magnitude - Mathf.Sign(EndSize - Size) * Width - Size) / (EndSize - Size) : 0; return Windup + (int)(Mathf.Clamp01(u) * Active);
        }

        /// <summary>Whether this spot is in danger once the attack lands, ignoring how far it has travelled.</summary>
        public bool Covers(Vector3 p) { if (Shape == Zone.Wave) { var o = p - Pos; var way = Hero.Dir(Yaw); return Mathf.Abs(o.x * way.z - o.z * way.x) < Width && Vector3.Dot(o, way) > Size * Strike - Crest; } if (Shape == Zone.Ring && EndSize > 0) { var d = p - Pos; d.y = 0; float m = d.magnitude; return m > Mathf.Min(Size, EndSize) - Width && m < Mathf.Max(Size, EndSize) + Width && !Open(d); } int t = T; T = Windup + Active / 2; bool on = Hits(p); T = t; return on; }

        bool Open(Vector3 d) => Gap > 0 && Mathf.Abs(Mathf.DeltaAngle(GapYaw, Hero.YawOf(d))) < Gap * .5f;

        public bool Hits(Vector3 p)
        {
            if (Low && p.y > .9f || p.y > (Shape == Zone.Wave ? High : 5)) return false; var d = p - Pos; d.y = 0; float m = d.magnitude;
            switch (Shape)
            {
                case Zone.Lane: var f = Hero.Dir(Yaw); float along = Vector3.Dot(d, f); return along > -.5f && along < Size * Mathf.Min(1, Strike * 1.6f + .1f) && Mathf.Abs(d.x * f.z - d.z * f.x) < Width;
                case Zone.Wave: var g = Hero.Dir(Yaw); return Mathf.Abs(Vector3.Dot(d, g) - Size * Strike) < Crest && Mathf.Abs(d.x * g.z - d.z * g.x) < Width;
                case Zone.Fan: return m < Size && (m < 1.5f || Mathf.Abs(Mathf.DeltaAngle(Yaw, Hero.YawOf(d))) < Width * .5f);
                case Zone.Ring: return Mathf.Abs(m - Reach) < Width && !Open(d);
                default: return m < Size;
            }
        }
    }

    [Serializable] public sealed class MoveDef { public string id; public float windup, active, recovery, damage; public bool guise; public string blow = ""; public Blow Blow => blow switch { "heavy" => Blow.Heavy, "sweep" => Blow.Sweep, _ => Blow.Plain }; public int holds = 4, every = 110; public string acts = ""; [NonSerialized] public int W, A, R; public string[] Acts => acts.Split(' ', StringSplitOptions.RemoveEmptyEntries); public MoveDef Slower(float by) { var m = (MoveDef)MemberwiseClone(); m.W = Mathf.RoundToInt(W * by); return m; } public MoveDef At(WashDef w) { var m = (MoveDef)MemberwiseClone(); m.damage *= w.damage; m.W = Mathf.RoundToInt(W * (1 + w.pace) * .5f); m.R = Mathf.RoundToInt(R * w.pace); return m; } }
    /// <summary>How much harder a guardian is in the second and third wash. Pace: how long it rests.</summary>
    [Serializable] public sealed class WashDef { public float hp = 1, damage = 1, pace = 1, ink = 1; }
    [Serializable] public sealed class BossDef { public string id; public float hp, poise, reelMs, reelPoise, mark = .1f, stand = 6, window,  far = 15, tilt = 21, high = 5, spite = 85; public int army, patience = 4; public string colour = "R", map = "", song = "", calm = "0", climax = "1";      // window: seconds it lies open once the Blight is off, none for whoever has no shell. army: how many soldiers are always around it. map, song: where it is fought and to what. far, tilt: the camera. high: where its head is. patience: how many useless strokes it takes before it strikes back, 0 for never. might: how hard everything of it hits, yields: how much of the shell each right thing takes; both only serve to make the guardians equally hard. spite: how hard
         public float might = 1, yields = 1; public Pigment Pigment => Pigments.Parse(colour); public float[] phases; public string[] patterns, signs; public MoveDef[] moves; [NonSerialized] public int Level; [NonSerialized] public float Pace = 1; [NonSerialized] public BossDef[] Washes; public MoveDef Move(string m) => Array.Find(moves, x => x.id == m); public BossDef In(int wash) => Washes == null ? this : Washes[Mathf.Clamp(wash, 0, Washes.Length - 1)];
        /// <summary>In a pattern, "2:moon" is a move that only comes from the second wash on.</summary>
        public BossDef At(int wash, WashDef w) { var d = (BossDef)MemberwiseClone(); d.Level = wash; d.Pace = w.pace; d.hp *= w.hp; d.spite *= w.damage * might; d.poise *= Mathf.Sqrt(w.hp); d.moves = Array.ConvertAll(moves, m => { m = m.At(w); m.damage *= might; return m; }); d.patterns = Array.ConvertAll(patterns, p => string.Join(" ", Array.ConvertAll(Array.FindAll(p.Split(' '), m => m[0] > '9' || m[0] - '1' <= wash), m => m[0] > '9' ? m : m[2..]))); return d; } }

    /// <summary>A part of a guardian that takes colour, for the display. Fill: how much is left, or how much is covered. Wanted: this colour would break something now.</summary>
    public struct Spot { public string Name; public Pigment Colour; public float Fill; public bool Gone, Wanted; }

    /// <summary>
    /// One boss: walks through its pattern, telegraphs, strikes, rests. Subclasses decide where it stands, what each move does and how the Blight comes off it (Blight.cs).
    /// </summary>
    public abstract partial class Boss
    {
        public readonly BossDef Def; public float Hp, Poise, Yaw; public Vector3 Pos, Home; public int Phase, T, Age, Flash, HitId, Broken, Reeling, Fallen; public MoveDef Move; public bool Dying, Dead; public Pigment Tint = Pigment.K;
        public readonly List<Vector4> Body = new(10);      // everything a brush can touch: x, y, z, radius
        public readonly List<Pigment> Calls = new(3); public readonly bool[] Met = new bool[3];      // colours it shows above its head, and which of them were answered
        protected Rng rng; protected Hazard main; int at, rest = 50;

        public string Id => Def.id;
        public Vector3 Target => main?.Pos ?? Pos + Hero.Dir(Yaw) * 6;
        public float Share => Hp / Def.hp;
        /// <summary>How much of it is covered in the Blight, for the eye. Without a shell: less and less as it loses strength.</summary>
        public virtual float Foul => Dying || Dead || Bare > 0 ? 0 : Shelled ? Mathf.Lerp(.40f, 1, Shell) : Mathf.Pow(Share, .8f);
        public bool Attacking => Move != null && T < Move.W + Move.A;
        public bool Stunned => Broken > 0 || Reeling > 0 || Bare > 0;
        public bool Resting => Stunned || Move != null && T >= Move.W + Move.A;
        public string Doing => Stunned ? "broken" : Move?.id ?? "";
        /// <summary>0..1 through the wind-up, 1..2 through the strike, 2..3 through the recovery.</summary>
        public float Beat => Move == null ? 0 : T < Move.W ? (float)T / Move.W : T < Move.W + Move.A ? 1 + (T - Move.W) / (float)Move.A : 2 + (T - Move.W - Move.A) / (float)Mathf.Max(1, Move.R);
        /// <summary>Fills in the parts that take colour and returns how many there are.</summary>
        public virtual int Spots(Spot[] into) => 0;
        /// <summary>The player did more than was needed before meeting it.</summary>
        public void Favour(Battle b) { foreach (var p in Pigments.Primaries) b.Hero.Soak(p); }
        /// <summary>What Tabi could say about this moment, or null. The texts are "tip.{boss}.{advice}".</summary>
        public string Advice => Guise != "" ? Guise : Shelled && Stuck > 60 * 13 ? "how" + Phase : null;
        protected virtual float Leash => 26;
        /// <summary>Whether a blow that takes the last of its strength ends the fight.</summary>
        protected virtual bool Yields(Battle b, Pigment tint) => true;
        /// <summary>Its last stroke is not a killing blow.</summary>
        public virtual bool Gentle => false;

        protected Boss(BossDef d, Vector3 home, uint seed) { Def = d; Hp = d.hp; Poise = d.poise; Pos = Home = home; rng = new Rng(seed); Shell = d.window > 0 ? 1 : 0; }

        /// <summary>Wash: 0 to 2, how strong it is and how much it can do.</summary>
        public static Boss Make(BossDef d, Vector3 home, uint seed, int wash = 0) { d = d.In(wash); return d.id switch { "general" => new General(d, home, seed), "serpent" => new Serpent(d, home, seed), "wolf" => new Wolf(d, home, seed), "deer" => new Deer(d, home, seed), "daruma" => new Daruma(d, home, seed), "jade" => new Jade(d, home, seed), "moth" => new Moth(d, home, seed), "weaver" => new Weaver(d, home, seed), "monk" => new Monk(d, home, seed), "mountain" => new Mountain(d, home, seed), "eraser" => new Eraser(d, home, seed), "heron" => new Heron(d, home, seed), "peony" => new Peony(d, home, seed), "carp" => new Carp(d, home, seed), "lions" => new Lions(d, home, seed), "wave" => new Wave(d, home, seed), "bell" => new Bell(d, home, seed), "lantern" => new Lantern(d, home, seed), "mother" => new Mother(d, home, seed), "captain" => new Captain(d, home, seed), "stag" => new Stag(d, home, seed), "fox" => new Fox(d, home, seed), "hill" => new Hill(d, home, seed), "falcon" => new Falcon(d, home, seed), "sundial" => new Sundial(d, home, seed), "scarab" => new Scarab(d, home, seed), "prism" => new Prism(d, home, seed), "caravan" => new Caravan(d, home, seed), "bride" => new Bride(d, home, seed), "brothers" => new Brothers(d, home, seed), "wind" => new Wind(d, home, seed), "empress" => new Empress(d, home, seed), "dance" => new Dance(d, home, seed), "hand" => new Hand(d, home, seed), "gambler" => new Gambler(d, home, seed), _ => throw new ArgumentException(d.id) }; }

        public void Step(Battle b)
        {
            Age++; if (Flash > 0) Flash--;
            if (Dead) { Fallen++; Shape(b); return; }
            if (!Dying) { Flow(b); Brood(b); if (Sealed) Stuck++; if (!Shelled || Sealed) Tend(b); Judge(b); }
            if (Bare > 0) Revel(b);
            else if (Growing > 0) Regrow(b);
            else if (Broken > 0) { if (--Broken == 0) { Poise = Def.poise; Finish(20); } Rest(b); }
            else if (Reeling > 0) { if (--Reeling == 0) Finish(24); Rest(b); }
            else if (Move == null) { Stalk(b); if (--rest <= 0 && b.Hero.Mode != HeroMode.Dead && Ready(b)) Begin(b); }
            else
            {
                T++; Act(b, Move.id); if (Move != null && T >= Move.W + Move.A + Move.R) Finish(Mathf.RoundToInt(rng.Range(18f, 44f) * (1 - .25f * Phase) * Def.Pace));
            }
            var p = Pos - Home; p.y = 0; if (p.magnitude > Leash) { p = p.normalized * Leash; Pos.x = Home.x + p.x; Pos.z = Home.z + p.z; }
            Shape(b); if (Away) Body.Clear();
        }

        /// <summary>Keeps the body moving while the world waits during its entrance.</summary>
        public void Parade(Battle b) { Age++; Shape(b); }

        void Begin(Battle b)
        {
            var moves = Def.patterns[Mathf.Min(Phase, Def.patterns.Length - 1)].Split(' '); if (Def.Move(moves[at % moves.Length]).guise && at / moves.Length % 2 == 1) at++; Start(b, Choose(moves[at++ % moves.Length]));      // another shape is something special: only every second round
        }

        protected void Start(Battle b, string id) { Move = Prepared(Def.Move(id)); T = 0; main = null; if (Move.guise) Strain = 0; Open(b, id); b.Emit(EventKind.BossMove, Pigment.None, Pos, foe: id); }
        protected virtual string Choose(string move) => move;
        protected virtual MoveDef Prepared(MoveDef m) => m;

        void Finish(int pause) { Move = null; main = null; T = 0; rest = pause; Hush(); }
        protected void Hush() { Calls.Clear(); Array.Clear(Met, 0, Met.Length); }
        protected void Call(Pigment p) => Calls.Add(p);
        protected void Tell(Battle b, string part, Pigment tint, int count = 0) => b.Emit(EventKind.BossPart, tint, Pos, foe: part, count: count);
        /// <summary>Whether a new stroke came down in this tick, whatever it hit.</summary>
        protected static bool Stroke(Battle b) { foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive) return true; return false; }

        protected Hazard Warn(Battle b, Zone shape, Vector3 at, float yaw, float size, float width, float damage, bool low = false, int delay = 0, int active = 0)
        {
            return Lay(b, shape, at, yaw, size, width, damage, Move.W + delay, active > 0 ? active : Mathf.Max(6, Move.A), low, Move.Blow);
        }

        /// <summary>The same outside of a move. Wait: ticks until it lands. Whatever rolls along the ground and whatever covers all but one place is too much for a dodge.</summary>
        protected static Hazard Lay(Battle b, Zone shape, Vector3 at, float yaw, float size, float width, float damage, int wait, int active, bool low = false, Blow blow = Blow.Plain)
        {
            at.y = 0; var h = new Hazard { Shape = shape, Pos = at, Yaw = yaw, Size = size, Width = width, Damage = damage, Low = low, Windup = wait, Active = active, Blow = low || shape == Zone.Wave || shape == Zone.Ring && width > 5 ? Blow.Sweep : blow }; b.Hazards.Add(h); b.Emit(EventKind.Warn, Pigment.None, at, size: size); return h;
        }

        /// <summary>Pressed: the button behind a stroke, or none for whatever a stroke left behind. Part: the index in Body.</summary>
        public void Hurt(Battle b, float dmg, float poise, Pigment tint, Pigment pressed = Pigment.None, int part = -1)
        {
            if (Dying || Dead || Away) return; bool all = b.Hero.IsDivine && pressed != Pigment.None; if (b.Hero.Blessed && pressed != Pigment.None) b.Hero.Soak(tint); if (Shelled) { if (Bare > 0) Unleash(b, dmg, tint, pressed); else Knock(b, all ? Pigment.W : tint, pressed, part); return; }
            float k = Broken > 0 ? 1.35f : Reeling > 0 ? 1.2f : Attacking ? .8f : 1; if (Lose(b, dmg * k, tint, 0)) Wear(b, poise, tint);
        }

        /// <summary>No strength is left: from here on only a last stroke happens to it.</summary>
        public void Fall(Battle b) { Hp = 0; Dying = true; Bare = Growing = 0; b.Hazards.Clear(); b.Threats.Clear(); Hush(); b.Emit(EventKind.FinalOffer, Tint, Pos, foe: Id); }

        /// <summary>False when this was the end of a phase or of the fight.</summary>
        protected bool Lose(Battle b, float hp, Pigment tint, int how)
        {
            if (Shelled && Round == 0) hp = Mathf.Min(hp, Hp - Def.hp * Last); Hp -= hp; Flash = 7; Tint = tint; if (Hp <= 0 && !Yields(b, tint)) { Hp = 1; b.Emit(EventKind.BossHit, tint, Pos, foe: Id, size: hp, count: how); return false; } b.Emit(EventKind.BossHit, tint, Pos, foe: Id, size: hp, count: how);
            if (Hp <= 0) { Fall(b); return false; }
            if (Shelled || Phase + 1 >= Def.phases.Length || Share >= Def.phases[Phase + 1]) return true; Phase++; at = 0; b.Hazards.Clear(); Hush(); if (Broken == 0) Finish(70); b.Emit(EventKind.BossPhase, tint, Pos, foe: Id, count: Phase); return false;
        }

        protected void Wear(Battle b, float poise, Pigment tint)
        {
            if (Broken > 0 || Shelled) return; Poise -= poise; if (Poise > 0) return; Broken = 190; Reeling = 0; Move = null; main = null; b.Hazards.Clear(); Hush(); b.Emit(EventKind.BossBreak, tint, Pos, foe: Id);
        }

        /// <summary>A counter throws the boss out of whatever it was doing.</summary>
        public void Reel(Battle b, Pigment tint)
        {
            if (Dying || Dead || Broken > 0 || Away || Bare > 0 || Growing > 0) return; Halt(b, GameData.Ticks(Def.reelMs)); b.Emit(EventKind.Reel, tint, Pos, foe: Id); Wear(b, Def.poise * Def.reelPoise, tint); Crack(b, Riposte, tint, Pos + Vector3.up * 1.5f, false);
        }

        protected void Halt(Battle b, int ticks) { Reeling = ticks; Move = null; main = null; b.Hazards.Clear(); Hush(); Flash = 7; }

        /// <summary>The part a stroke counts for first when it touches several.</summary>
        public virtual int Foremost => 0;
        /// <summary>Everything it has in the air, for the warnings.</summary>
        public virtual void Loose(System.Collections.Generic.List<Missile> into) { }
        protected virtual int Aim => main is { Ask: Ask.Leave } ? 74 : 20; protected bool Locked => T >= Move.W - Aim;       // after this the warning no longer follows the player
        protected virtual void Tend(Battle b) { }
        protected Vector3 ToHero(Battle b) { var d = b.Hero.Pos - Pos; d.y = 0; return d; }
        protected void Face(Battle b, float speed) => Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(ToHero(b)), speed);
        protected virtual bool Ready(Battle b) => true;
        protected abstract void Stalk(Battle b);
        protected abstract void Open(Battle b, string move);
        protected abstract void Act(Battle b, string move);
        protected virtual void Rest(Battle b) { }
        protected abstract void Shape(Battle b);
    }
}
