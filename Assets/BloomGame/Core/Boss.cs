using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum Zone : byte { Disc, Lane, Fan, Ring, Wave }

    /// <summary>A telegraphed attack on the ground. Size is the radius, or the length of a lane. Width is half a lane, the angle of a fan or half the band of a ring. A wave rolls Size far, Width to either side.</summary>
    public sealed class Hazard
    {
        public Zone Shape; public Vector3 Pos; public float Yaw, Size, Width, Damage, EndSize; public int T, Windup, Active; public bool Low, Done, Mirror;      // Low: can be jumped
        public const float Crest = 1.1f, High = 2.3f; public float Gap, GapYaw; public Pigment Tint;      // a ring may leave an opening this many degrees wide. Tint: riding ink of this colour passes through
        public float Progress => Mathf.Clamp01((float)T / Windup);
        public float Strike => Mathf.Clamp01((T - Windup) / (float)Mathf.Max(1, Active));
        public float Reach => EndSize > 0 ? Mathf.Lerp(Size, EndSize, Strike) : Size;
        public bool Live => T >= Windup && T < Windup + Active;

        /// <summary>The tick at which this reaches a spot. Lanes travel and rings close, so that is later than the first strike.</summary>
        public int Lands(Vector3 p)
        {
            var d = p - Pos; d.y = 0; float u = Shape == Zone.Wave ? Vector3.Dot(d, Hero.Dir(Yaw)) / Size : Shape == Zone.Lane ? (Vector3.Dot(d, Hero.Dir(Yaw)) / Size - .1f) / 1.6f : Shape == Zone.Ring && EndSize > 0 ? (d.magnitude - Size) / (EndSize - Size) : 0; return Windup + (int)(Mathf.Clamp01(u) * Active);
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

    [Serializable] public sealed class MoveDef { public string id; public float windup, active, recovery, damage; public bool guise; public int holds = 4; [NonSerialized] public int W, A, R; public MoveDef Slower(float by) { var m = (MoveDef)MemberwiseClone(); m.W = Mathf.RoundToInt(W * by); return m; } public MoveDef At(WashDef w) { var m = (MoveDef)MemberwiseClone(); m.damage *= w.damage; m.W = Mathf.RoundToInt(W * (1 + w.pace) * .5f); m.R = Mathf.RoundToInt(R * w.pace); return m; } }
    /// <summary>How much harder a guardian is in the second and third wash. Pace: how long it rests.</summary>
    [Serializable] public sealed class WashDef { public float hp = 1, damage = 1, pace = 1, ink = 1; }
    [Serializable] public sealed class BossDef { public string id; public float hp, poise, reelMs, reelPoise, match = 1.5f, perfect = 2.5f, shock = .25f, mark = .1f, stand = 6; public string colour = "R"; public Pigment Pigment => Pigments.Parse(colour); public float[] phases; public string[] patterns, signs; public MoveDef[] moves; [NonSerialized] public int Level; [NonSerialized] public float Pace = 1; [NonSerialized] public BossDef[] Washes; public MoveDef Move(string m) => Array.Find(moves, x => x.id == m); public BossDef In(int wash) => Washes == null ? this : Washes[Mathf.Clamp(wash, 0, Washes.Length - 1)];
        /// <summary>In a pattern, "2:moon" is a move that only comes from the second wash on.</summary>
        public BossDef At(int wash, WashDef w) { var d = (BossDef)MemberwiseClone(); d.Level = wash; d.Pace = w.pace; d.hp *= w.hp; d.poise *= Mathf.Sqrt(w.hp); d.moves = Array.ConvertAll(moves, m => m.At(w)); d.patterns = Array.ConvertAll(patterns, p => string.Join(" ", Array.ConvertAll(Array.FindAll(p.Split(' '), m => m[0] > '9' || m[0] - '1' <= wash), m => m[0] > '9' ? m : m[2..]))); return d; } }

    /// <summary>A part of a guardian that takes colour, for the display. Fill: how much is left, or how much is covered. Wanted: this colour would break something now.</summary>
    public struct Spot { public string Name; public Pigment Colour; public float Fill; public bool Gone, Wanted; }

    /// <summary>
    /// One boss: walks through its pattern, telegraphs, strikes, rests. Subclasses decide where it stands, what each move does and what colour does to it.
    /// Any colour always hurts. One that fits hurts more (match), and a perfect answer much more (perfect), and it staggers (shock).
    /// </summary>
    public abstract partial class Boss
    {
        public readonly BossDef Def; public float Hp, Poise, Yaw; public Vector3 Pos, Home; public int Phase, T, Age, Flash, HitId, Broken, Reeling, Fallen; public MoveDef Move; public bool Dying, Dead; public Pigment Tint = Pigment.K;
        public readonly List<Vector4> Body = new(10);      // everything a brush can touch: x, y, z, radius
        public readonly List<Pigment> Calls = new(3); public readonly bool[] Met = new bool[3]; public bool Forbids;      // colours it shows above its head, which of them were answered, and whether using them is a bad idea
        protected Rng rng; protected Hazard main; int at, rest = 50;

        public string Id => Def.id;
        public Vector3 Target => main?.Pos ?? Pos + Hero.Dir(Yaw) * 6;
        public float Share => Hp / Def.hp;
        /// <summary>How much of it is still covered in the black ooze: all of it when the fight begins, nothing when it has no strength left. Whatever is painted stays clean.</summary>
        public virtual float Foul => Dying || Dead ? 0 : Mathf.Pow(Share, .8f);
        public bool Attacking => Move != null && T < Move.W + Move.A;
        public bool Stunned => Broken > 0 || Reeling > 0;
        public bool Resting => Stunned || Move != null && T >= Move.W + Move.A;
        public string Doing => Stunned ? "broken" : Move?.id ?? "";
        /// <summary>0..1 through the wind-up, 1..2 through the strike, 2..3 through the recovery.</summary>
        public float Beat => Move == null ? 0 : T < Move.W ? (float)T / Move.W : T < Move.W + Move.A ? 1 + (T - Move.W) / (float)Move.A : 2 + (T - Move.W - Move.A) / (float)Mathf.Max(1, Move.R);
        /// <summary>Fills in the parts that take colour and returns how many there are.</summary>
        public virtual int Spots(Spot[] into) => 0;
        /// <summary>The player did more than was needed before meeting it.</summary>
        public virtual void Favour(Battle b) => b.Hero.White = Mathf.Min(b.Data.Hero.whiteMax, b.Hero.White + 1);
        /// <summary>What Tabi could say about this moment, or null. The texts are "tip.{boss}.{advice}".</summary>
        public virtual string Advice => null;
        protected virtual float Leash => 26;
        /// <summary>Whether a blow that takes the last of its strength ends the fight.</summary>
        protected virtual bool Yields(Battle b, Pigment tint) => true;
        /// <summary>Its last stroke is not a killing blow.</summary>
        public virtual bool Gentle => false;

        protected Boss(BossDef d, Vector3 home, uint seed) { Def = d; Hp = d.hp; Poise = d.poise; Pos = Home = home; rng = new Rng(seed); }

        /// <summary>Wash: 0 to 2, how strong it is and how much it can do.</summary>
        public static Boss Make(BossDef d, Vector3 home, uint seed, int wash = 0) { d = d.In(wash); return d.id switch { "general" => new General(d, home, seed), "serpent" => new Serpent(d, home, seed), "wolf" => new Wolf(d, home, seed), "deer" => new Deer(d, home, seed), _ => throw new ArgumentException(d.id) }; }

        public void Step(Battle b)
        {
            Age++; if (Flash > 0) Flash--;
            if (Dead) { Fallen++; Shape(b); return; }
            if (!Dying) { Flow(b); Tend(b); }
            if (Broken > 0) { if (--Broken == 0) { Poise = Def.poise; Finish(20); } Rest(b); }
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

        protected void Start(Battle b, string id) { Move = Prepared(Def.Move(id)); T = 0; main = null; if (Move.guise) { Strain = 0; b.Emit(EventKind.Shift, Tint, Pos, foe: id); } Open(b, id); b.Emit(EventKind.BossMove, Pigment.None, Pos, foe: id); }
        protected virtual string Choose(string move) => move;
        protected virtual MoveDef Prepared(MoveDef m) => m;

        void Finish(int pause) { Move = null; main = null; T = 0; rest = pause; if (!Forbids) Hush(); }
        protected void Hush() { Calls.Clear(); Array.Clear(Met, 0, Met.Length); Forbids = false; }
        protected void Call(Pigment p) => Calls.Add(p);
        protected void Tell(Battle b, string part, Pigment tint, int count = 0) => b.Emit(EventKind.BossPart, tint, Pos, foe: part, count: count);
        /// <summary>Whether a new stroke came down in this tick, whatever it hit.</summary>
        protected static bool Stroke(Battle b) { foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive) return true; return false; }

        protected Hazard Warn(Battle b, Zone shape, Vector3 at, float yaw, float size, float width, float damage, bool low = false, int delay = 0, int active = 0)
        {
            at.y = 0; var h = new Hazard { Shape = shape, Pos = at, Yaw = yaw, Size = size, Width = width, Damage = damage, Low = low, Windup = Move.W + delay, Active = active > 0 ? active : Mathf.Max(6, Move.A) }; b.Hazards.Add(h); b.Emit(EventKind.Warn, Pigment.None, at, size: size); return h;
        }

        /// <summary>Pressed: the button behind a stroke, or none for whatever a stroke left behind. Part: the index in Body.</summary>
        public void Hurt(Battle b, float dmg, float poise, Pigment tint, Pigment pressed = Pigment.None, int part = -1)
        {
            if (Dying || Dead || Away) return; bool all = b.Hero.IsDivine && pressed != Pigment.None; if (b.Hero.Blessed && pressed != Pigment.None) b.Hero.Soak(tint); float k = Broken > 0 ? 1.35f : Reeling > 0 ? 1.2f : Weak; int how = Judge(b, all ? Pigment.W : tint, pressed, part); if (all && how <= 0) how = 1;      // whatever the Goddess paints with holds every colour
            if (how == 1) k *= Def.match; else if (how == 2) { k *= Def.perfect; poise += Def.poise * Def.shock; } else if (how < 0) k *= .6f; if (Lose(b, dmg * k, tint, how)) Wear(b, poise, tint);
        }

        /// <summary>No strength is left: from here on only a last stroke happens to it.</summary>
        public void Fall(Battle b) { Hp = 0; Dying = true; b.Hazards.Clear(); b.Threats.Clear(); Hush(); b.Emit(EventKind.FinalOffer, Tint, Pos, foe: Id); }

        /// <summary>False when this was the end of a phase or of the fight.</summary>
        protected bool Lose(Battle b, float hp, Pigment tint, int how)
        {
            Hp -= hp; Flash = 7; Tint = tint; if (Hp <= 0 && !Yields(b, tint)) { Hp = 1; b.Emit(EventKind.BossHit, tint, Pos, foe: Id, size: hp, count: how); return false; } b.Emit(EventKind.BossHit, tint, Pos, foe: Id, size: hp, count: how);
            if (Hp <= 0) { Fall(b); return false; }
            if (Phase + 1 >= Def.phases.Length || Share >= Def.phases[Phase + 1]) return true; Phase++; at = 0; b.Hazards.Clear(); Hush(); if (Broken == 0) Finish(70); b.Emit(EventKind.BossPhase, tint, Pos, foe: Id, count: Phase); return false;
        }

        protected void Wear(Battle b, float poise, Pigment tint)
        {
            if (Broken > 0) return; Poise -= poise; if (Poise > 0) return; Broken = 190; Reeling = 0; Move = null; main = null; b.Hazards.Clear(); Hush(); b.Emit(EventKind.BossBreak, tint, Pos, foe: Id);
        }

        /// <summary>A counter throws the boss out of whatever it was doing.</summary>
        public void Reel(Battle b, Pigment tint)
        {
            if (Dying || Dead || Broken > 0 || Away) return; float share = Def.reelPoise * Provoked; Halt(b, GameData.Ticks(Def.reelMs)); b.Emit(EventKind.Reel, tint, Pos, foe: Id); Wear(b, Def.poise * share, tint);
        }

        protected void Halt(Battle b, int ticks) { Reeling = ticks; Move = null; main = null; b.Hazards.Clear(); Hush(); Flash = 7; }

        /// <summary>What a colour does here: 0 an ordinary blow, 1 a fitting colour, 2 a perfect answer, -1 one it has grown used to.</summary>
        protected virtual int Judge(Battle b, Pigment tint, Pigment pressed, int part) => 0;
        protected virtual float Provoked => 1;      // how much more a counter shakes it right now
        protected virtual float Weak => Attacking ? .8f : 1;
        protected virtual int Aim => 20; protected bool Locked => T >= Move.W - Aim;       // after this the warning no longer follows the player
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

    /// <summary>
    /// Master of order. His armour is three painted pieces over a fourth: strokes in the colour of a piece crack it, and each lost piece costs him something.
    /// He forbids a colour, paints a cage around the player, and later writes three strokes in the air that can be written back at him.
    /// </summary>
    public sealed partial class General : Boss
    {
        public const int Pieces = 4, Walls = 6; public const float Cage = 7; const int Banned = 540; static readonly string[] names = { "helmet", "shoulders", "gauntlets", "chest" };
        public readonly Pigment[] Plate = new Pigment[Pieces], Wall = new Pigment[Walls]; public readonly float[] Crack = new float[Pieces], Hole = new float[Walls];      // 1: gone
        public Vector3 CageAt; public bool Caged, Inside; public float Speed; Vector3 from, to; int ban, calm, written;

        public General(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; int a = rng.Range(0, 3), s = rng.Range(1, 3); for (int k = 0; k < 3; k++) Plate[k] = Pigments.Primaries[(a + k * s) % 3]; Plate[3] = Pigments.Primaries[rng.Range(0, 3)]; }
        protected override float Leash => 22;
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 13;
        protected override float Weak => base.Weak * (Off(3) ? 1.25f : 1);
        protected override float Provoked => Move?.id == "answer" ? 2 : 1;
        public bool Off(int piece) => Crack[piece] >= 1;
        public bool Bare => Off(0) && Off(1) && Off(2);
        public override string Advice => Guise != "" ? Guise : Caged ? "prison" : Move?.id == "sequence" ? "sequence" : Forbids ? "fan" : Age < 300 ? null : !Bare ? "armour" : !Off(3) ? "chest" : null;
        public override void Favour(Battle b) => Crack[0] = 1;
        public override int Spots(Spot[] into) { for (int k = 0; k < Pieces; k++) into[k] = new Spot { Name = names[k], Colour = k < 3 || Bare ? Plate[k] : Pigment.K, Fill = 1 - Crack[k], Gone = Off(k), Wanted = k == 3 && Bare && !Off(3) }; return Pieces; }

        protected override int Judge(Battle b, Pigment tint, Pigment pressed, int part)
        {
            int k = 0; while (k < 3 && (Off(k) || !Plate[k].Suits(tint, pressed))) k++; if (k == 3 && (!Bare || Off(3) || !Plate[3].Suits(tint, pressed))) return 0;
            Crack[k] += pressed == Pigment.None ? Def.mark * .3f : Def.mark; if (!Off(k)) return 1; Crack[k] = 1; Tell(b, names[k], tint, k); return 2;
        }

        protected override string Choose(string move) => move == "order" && Off(0) ? "slash" : move == "fan" && Forbids ? "leap" : move;
        protected override MoveDef Prepared(MoveDef m) => Off(2) && m.id is "slash" or "double" or "answer" ? m.Slower(1.3f) : m;
        float Blade => Off(1) ? 6.2f : 8;

        protected override void Stalk(Battle b)
        {
            Pos.y = 0; Face(b, 5); var d = ToHero(b); float gap = d.magnitude - 5; Speed = Mathf.Lerp(Speed, d.magnitude > 30 ? 0 : Mathf.Clamp(gap, -2, 5), .1f); Pos += Hero.Dir(Yaw) * (Speed / 60);
        }

        protected override void Open(Battle b, string move)
        {
            Speed = 0;
            switch (move)
            {
                case "slash": main = Warn(b, Zone.Fan, Pos, Yaw, Blade, 130, Move.damage); break;
                case "answer": main = Warn(b, Zone.Fan, Pos, Yaw, Blade + 1, 140, Move.damage); break;
                case "double": main = Warn(b, Zone.Fan, Pos, Yaw, Blade, 130, Move.damage, active: 12); Warn(b, Zone.Fan, Pos, Yaw + 180, Blade, 150, Move.damage, delay: 34, active: 12); break;
                case "leap": from = Pos; to = b.Hero.Pos; main = Warn(b, Zone.Disc, to, 0, 6, 0, Move.damage); break;
                case "order": main = Warn(b, Zone.Lane, Pos, Yaw, 26, 2.6f, Move.damage, active: 34); break;
                case "prison":
                    CageAt = b.Hero.Shadow; CageAt.y = 0; Caged = Inside = true; Array.Clear(Hole, 0, Walls); from = Pos; var away = -ToHero(b); to = CageAt + (away.sqrMagnitude > .1f ? away.normalized : Vector3.forward) * (Cage + 4); main = Warn(b, Zone.Disc, CageAt, 0, Cage + .3f, 0, Move.damage);
                    int c = rng.Range(0, 3); if (Forbids && Pigments.Primaries[c] == Calls[0]) c = (c + 1) % 3; for (int k = 0; k < Walls; k++) Wall[k] = Phase == 0 ? Pigments.Primaries[c] : b.Hero.Tier > 1 ? wheel[(k + c * 2) % 6] : Pigments.Primaries[(k + c) % 3]; break;
                case "sequence": Hush(); written = 0; for (int k = 0; k < 3; k++) Call(Pigments.Primaries[rng.Range(0, 3)]); if (Calls[0] == Calls[1] && Calls[1] == Calls[2]) Calls[1] = Calls[0] == Pigment.R ? Pigment.B : Pigment.R; main = Warn(b, Zone.Disc, Pos, 0, 15, 0, Move.damage); break;
            }
        }

        static readonly Pigment[] wheel = { Pigment.R, Pigment.O, Pigment.Y, Pigment.G, Pigment.B, Pigment.P };

        protected override void Act(Battle b, string move)
        {
            if (move == "prison") { Jail(b); return; } if (move == "sequence") { Face(b, 2); return; } if (move == "edict") { Edict(b); return; }
            if (move == "fan") { Face(b, 4); if (T == Move.W) { Hush(); var used = b.Hero.Base; Call(used.Primary() ? used : Pigments.Primaries[rng.Range(0, 3)]); Forbids = true; ban = Banned; calm = 30; Tell(b, "forbidden", Calls[0]); } return; }
            if (!Locked) { Face(b, 4); if (main != null) { if (move == "leap") main.Pos = to = new Vector3(b.Hero.Pos.x, 0, b.Hero.Pos.z); else { main.Pos = Pos; main.Yaw = Yaw; } } }
            if (move == "leap") Fly(1.6f); if (move is "slash" or "double" or "answer" && T > Move.W && T <= Move.W + 10) Pos += Hero.Dir(Yaw) * .28f;
            if (move == "order" && T == Move.W - 14) { var at = Pos + Hero.Dir(Yaw + 180) * 4 + Hero.Dir(Yaw + 90) * 2; b.SpawnFile(at, 0, 10); b.Summon("Drummer", at + Hero.Dir(Yaw + 180) * 3, 1, 3); }
        }

        void Fly(float short_) { float u = Mathf.Clamp01((T - (Move.W - 26)) / 26f); if (T > Move.W) { Pos.y = 0; return; } var stop = to + (from - to).normalized * short_; stop.y = 0; Pos = Vector3.Lerp(from, stop, u); Pos.y = Mathf.Sin(u * Mathf.PI) * 6; }

        /// <summary>He springs back, waits outside while the player paints a way out, and comes down in the middle.</summary>
        void Jail(Battle b)
        {
            if (T <= 20) { float u = T / 20f; Pos = Vector3.Lerp(from, to, u); Pos.y = Mathf.Sin(u * Mathf.PI) * 2.5f; Face(b, 12); if (T == 20) { from = Pos; to = CageAt; } } else if (T < Move.W - 26) Face(b, 4); else Fly(.5f);
            if (T == Move.W + Move.A) Caged = false;
        }

        protected override void Tend(Battle b)
        {
            if (calm > 0) calm--; if (Forbids && --ban <= 0) Hush(); if (Caged && Move?.id != "prison") Caged = false; bool stroke = Stroke(b); var h = b.Hero; if (Caged && T > 12) Fence(h, b, stroke); if (!stroke || Stunned) return;
            if (Forbids) { if (!h.IsDivine && h.Base == Calls[0] && calm == 0 && !Attacking && ToHero(b).magnitude < 14) { calm = 100; Start(b, "answer"); } return; }
            if (Move?.id != "sequence" || T >= Move.W) return; if (!h.IsDivine) { if (h.Base != Calls[written]) { written = 0; Array.Clear(Met, 0, 3); } if (h.Base != Calls[written]) return; } Met[written++] = true; Tell(b, "", h.Base); if (written < 3) return;
            Tell(b, "sequence", h.Shown); Wear(b, Def.poise * 2, h.Shown);
        }

        static int Side(Vector3 v) => (int)(Mathf.Repeat(Hero.YawOf(v) + 30, 360) / 60) % Walls;

        void Fence(Hero h, Battle b, bool stroke)
        {
            if (!Inside) return; var o = h.Pos - CageAt; o.y = 0; float m = o.magnitude;
            if (stroke)
            {
                var tip = o + Hero.Dir(h.StrikeYaw) * h.Reach; int k = Side(tip); if (tip.magnitude > Cage - .8f && Hole[k] < 1) { Hole[k] = Mathf.Min(1, Hole[k] + (h.Shown == Pigment.K || h.IsDivine ? 1 : Wall[k].Suits(h.Shown, h.Base) ? .5f : .17f)); b.Emit(EventKind.BossPart, h.Shown, CageAt + Hero.Dir(k * 60) * Cage, foe: Hole[k] >= 1 ? "wall" : "", count: k); }
            }
            if (m <= Cage - .7f) return; if (Hole[Side(o)] < 1) { var p = CageAt + o / m * (Cage - .7f); h.Pos = new Vector3(p.x, h.Pos.y, p.z); } else if (m > Cage + .5f) Inside = false;
        }

        protected override void Rest(Battle b) => Pos.y = Mathf.MoveTowards(Pos.y, 0, .3f);
        protected override void Shape(Battle b) { Body.Clear(); Body.Add(new Vector4(Pos.x, Pos.y + 1.2f, Pos.z, 1.3f)); }
    }

    /// <summary>
    /// Master of flow, a long river dragon whose body follows the path of its head. Its head shows a colour before it rushes, and a stroke of that colour stops it dead.
    /// Its scales harden for a while against a colour that is used too often, until the opposite colour shatters them.
    /// </summary>
    public sealed partial class Serpent : Boss
    {
        public const int Links = 32; const float Step = .4f, Gap = 1.36f; const int Trail = 108; public static readonly float[] Girth = new float[Links], Along = new float[Links];      // how thick each link is, and how far behind the head it follows
        static Serpent() { for (int k = 0; k < Links; k++) { Girth[k] = k < 9 ? Mathf.Lerp(1.06f, 1.28f, k / 8f) : Mathf.Lerp(1.28f, .56f, Mathf.Pow((k - 9f) / (Links - 10), 1.35f)); if (k > 0) Along[k] = Along[k - 1] + Gap * Mathf.Min(1.1f, (Girth[k] + Girth[k - 1]) * .5f); } }
        readonly List<Vector3> trail = new(Trail + 12); Vector3 from, to; float turn = 1, lift = 1.6f;
        public readonly Vector4[] Spine = new Vector4[Links];       // x, y, z, yaw. 0 is the head
        public float Low;                                           // 1 when the head rests on the ground
        public Pigment Scale; readonly float[] habit = new float[Pigments.Count]; const float Used = 3.7f; int fade; Vector3 middle; static readonly Pigment[] tones = { Pigment.R, Pigment.Y, Pigment.B, Pigment.O, Pigment.G, Pigment.P };

        public Serpent(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; for (int k = 0; k < Trail; k++) trail.Add(home + new Vector3(Mathf.Sin(k * .13f) * 4, 0, k * Step * .82f)); }
        protected override float Leash => 34;
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 22;
        protected override float Weak => Move?.id == "spiral" && T > Move.W ? 1.3f : base.Weak;
        bool Charging => Move?.id is "rush" or "mirror" && Calls.Count > 0 && T >= Move.W - 28 && T <= Move.W + 36;
        public override string Advice => Guise != "" ? Guise : Move?.id is "rush" or "mirror" ? "rush" : Move?.id == "spiral" ? "spiral" : Scale != Pigment.None ? "scales" : null;
        public override int Spots(Spot[] into) { if (Scale == Pigment.None) return 0; into[0] = new Spot { Name = "scales", Colour = Scale, Fill = 1 }; into[1] = new Spot { Name = "answer", Colour = Scale.Opposite(), Fill = 1, Wanted = true }; return 2; }

        protected override int Judge(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (part == 0 && Charging) { if (Calls[0].Suits(tint, pressed)) { Tell(b, "rush", Calls[0]); Halt(b, 150); return 2; } if (Calls[0].Holds(pressed)) return 1; }
            if (Scale != Pigment.None) { if (tint == Scale) return -1; if (tint == Pigment.W || tint == Scale.Opposite()) { Tell(b, "scales", tint); Scale = Pigment.None; Array.Clear(habit, 0, habit.Length); return 2; } }
            if (tint is Pigment.None or Pigment.K or Pigment.W) return 0; if (pressed != Pigment.None) { for (int k = 0; k < habit.Length; k++) if (k != (int)tint) habit[k] *= .85f; if (++habit[(int)tint] >= Used && Scale == Pigment.None) { Scale = tint; fade = 900; Tell(b, "harden", tint); } } return tint.Tier() > 1 ? 1 : 0;
        }

        protected override void Tend(Battle b) { if (Scale != Pigment.None && --fade <= 0) { Scale = Pigment.None; Array.Clear(habit, 0, habit.Length); } if (Phase > 0 && Age % 420 == 0) b.Summon("Kappa", Home + Hero.Dir(rng.Range(0f, 360f)) * 20, 2, 4); }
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
                case "rush": case "mirror": main = Warn(b, Zone.Lane, Pos, Yaw, 26, 2.3f, Move.damage, active: 36); int c = rng.Range(0, b.Hero.Tier > 1 ? 6 : 3); if (tones[c] == Scale) c = (c + 1) % 3; Call(tones[c]); break;
                case "spiral":
                    middle = new Vector3(Pos.x, 0, Pos.z); float yaw = Hero.YawOf(ToHero(b)); for (int k = 0; k < 4; k++) { yaw += rng.Range(30f, 75f) * (rng.Range(0, 2) == 0 ? 1 : -1); var h = Warn(b, Zone.Ring, middle, 0, 2, .9f, Move.damage, low: true, delay: k * 50, active: 120); h.EndSize = 22; h.Gap = 64; h.GapYaw = yaw; h.Tint = tones[rng.Range(0, 3)]; if (k == 0) main = h; } break;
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
                    Waver(b); if (T == Move.W - 19 && move == "mirror") { float y = Yaw + 90; var h = Warn(b, Zone.Lane, b.Hero.Pos - Hero.Dir(y) * 13, y, 26, 2.3f, Move.damage, active: 30); h.T = Move.W - 62; h.Mirror = true; }
                    if (T >= Move.W && T <= Move.W + 36) Pos = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, (T - Move.W) / 36f));
                    if (T > Move.W + 36) Low = Mathf.MoveTowards(Low, 1, .08f); break;
                case "flood": Flood(b); break;
                case "tail":
                    if (!Locked) { var d = ToHero(b); if (d.magnitude > 6) Swim(13, Hero.YawOf(d), 5); else Face(b, 5); main.Pos = new Vector3(Pos.x, 0, Pos.z); main.Yaw = Yaw; }
                    else if (T < Move.W + Move.A) { Yaw += 360f / (20 + Move.A); Pos += Hero.Dir(Yaw) * .16f; }
                    else Low = Mathf.MoveTowards(Low, 1, .06f); break;
                case "spiral":
                    if (T < Move.W) { float a = T * 6.5f; Pos = Vector3.MoveTowards(Pos, middle + Hero.Dir(a) * Mathf.Lerp(7.5f, .2f, T / (float)Move.W), .9f); Yaw = Mathf.MoveTowardsAngle(Yaw, a + 90, 10); Low = Mathf.MoveTowards(Low, .4f, .02f); } else { Low = Mathf.MoveTowards(Low, 1, .06f); Face(b, 2); } break;
                case "coil":
                    if (T < Move.W + 66) { var c = main.Pos; var d = Pos - c; d.y = 0; float want = Mathf.Max(5, main.Reach); float a = Hero.YawOf(d) + 5.2f; Pos = Vector3.MoveTowards(Pos, c + Hero.Dir(a) * want, .85f); Yaw = Mathf.MoveTowardsAngle(Yaw, a + 90, 9); if (T < Move.W - 25) main.Pos = Vector3.MoveTowards(main.Pos, new Vector3(b.Hero.Pos.x, 0, b.Hero.Pos.z), .1f); }
                    else Low = Mathf.MoveTowards(Low, 1, .06f); break;
            }
        }

        protected override void Rest(Battle b) => Low = Mathf.MoveTowards(Low, 1, .1f);

        protected override void Shape(Battle b)
        {
            var flat = new Vector3(Pos.x, 0, Pos.z); while ((flat - trail[0]).magnitude > Step) trail.Insert(0, trail[0] + (flat - trail[0]).normalized * Step); if (trail.Count > Trail + 10) trail.RemoveRange(Trail, trail.Count - Trail);
            lift = Mathf.Lerp(lift, Mathf.Lerp(2.1f, .75f, Low), .12f); Pos.y = 0; Body.Clear();
            for (int k = 0; k < Links; k++)
            {
                float f = Along[k] / Step; int i = Mathf.Min((int)f, trail.Count - 2); var p = Vector3.Lerp(trail[i], trail[i + 1], f - i); if (k == 0) p = flat; var ahead = i > 1 ? trail[i - 2] : flat; var dir = k == 0 ? Hero.Dir(Yaw) : ahead - trail[Mathf.Min(i + 2, trail.Count - 1)];
                float y = k == 0 ? lift : Mathf.Lerp(.35f + 1.15f * Mathf.Sin(Age * .06f - k * .75f), .45f, Low * .7f); if (k == 1) y = Mathf.Lerp(y, lift, .65f); if (Dead) y -= Fallen * .02f;
                Spine[k] = new Vector4(p.x, y, p.z, dir.sqrMagnitude > .001f ? Hero.YawOf(dir) : Yaw); if (k == 0) { var n = p + Hero.Dir(Yaw) * 1.6f; Body.Add(new Vector4(n.x, y, n.z, 1.9f)); } else if (k % 2 == 0 && k < Links - 4) Body.Add(new Vector4(p.x, Mathf.Max(.4f, y), p.z, Girth[k]));
            }
        }
    }

    /// <summary>
    /// Master of saturation, a white wolf the size of a house. Colour stays on it: each covered part is weaker, and once all of it is covered it shakes everything off, at a price.
    /// What it throws depends on the colours that covered it. While its heart is open, three different colours fill it with white.
    /// </summary>
    public sealed partial class Wolf : Boss
    {
        public float HeadLow, Walk, Crouch, Leap; public int Paw; Vector3 from, to; float turn = 1; readonly List<Hazard> echoes = new();
        public const int Parts = 5; static readonly string[] names = { "claws", "legs", "eyes", "tail", "back" }; public readonly float[] Soak = new float[Parts]; public readonly Pigment[] Dye = new Pigment[Parts];
        public Wolf(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }
        protected override float Leash => 24;
        bool Heart => Move?.id == "heart" && T > Move.W;
        protected override float Weak => Heart ? 1.35f : base.Weak;
        protected override int Aim => Full(2) ? 46 : 20;
        public bool Full(int part) => Soak[part] >= 1;
        bool Covered { get { foreach (float x in Soak) if (x < 1) return false; return true; } }
        float Wet { get { float n = 0; foreach (float x in Soak) n += x; return n / Parts; } }
        public override string Advice => Guise != "" ? Guise : Heart ? "heart" : Wet > .7f ? "shake" : Age > 300 ? "paint" : null;
        public override int Spots(Spot[] into) { for (int k = 0; k < Parts; k++) into[k] = new Spot { Name = names[k], Colour = Dye[k], Fill = Soak[k] }; return Parts; }
        static int Part(int body) => body < 0 ? -1 : body < 2 ? 0 : body < 4 ? 1 : body == 4 ? 4 : body == 5 ? 3 : 2;

        protected override int Judge(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (Heart && pressed != Pigment.None && tint != Pigment.K) { for (int k = 0; k < Calls.Count; k++) if (Calls[k].Suits(tint, pressed) && !Met[k]) { Met[k] = true; Tell(b, "", Calls[k]); } if (Calls.Count > 0 && Met[0] && Met[1] && Met[2]) { Tell(b, "heart", Pigment.W); Wear(b, Def.poise * 2, Pigment.W); return 2; } }
            if (tint is Pigment.None or Pigment.K || Move?.id == "shake") return 0; int p = Part(part); bool fresh = p >= 0 && !Full(p); if (!fresh) { p = 0; for (int k = 1; k < Parts; k++) if (Soak[k] < Soak[p]) p = k; }      // paint that finds no room runs down to the driest part
            bool was = Full(p); Soak[p] = Mathf.Min(1, Soak[p] + (pressed == Pigment.None ? Def.mark * .3f : Def.mark)); Dye[p] = tint; if (!was && Full(p)) Tell(b, names[p], tint, p); return fresh ? 1 : 0;
        }

        protected override void Tend(Battle b) { if (!Stunned && !Attacking && Melt <= 0 && Covered) Start(b, "shake"); }

        /// <summary>The paint flies off as what it is made of: red bursts, yellow shoots out in lines, blue rolls over the ground.</summary>
        void Shake(Battle b)
        {
            int r = 0, y = 0, u = 0; foreach (var d in Dye) { if (d == Pigment.W) continue; if (d.Holds(Pigment.R)) r++; if (d.Holds(Pigment.Y)) y++; if (d.Holds(Pigment.B)) u++; } int least = Mathf.Min(r, Mathf.Min(y, u)); var top = r >= y && r >= u ? Pigment.R : y >= u ? Pigment.Y : Pigment.B; float turn = rng.Range(0f, 45f);
            void Throw(Zone z, Vector3 at, float yaw, float size, float width, int wait, int active, Pigment p, bool low = false, float end = 0) { var h = Warn(b, z, at, yaw, size, width, Move.damage, low, active: active); h.Windup = wait; h.EndSize = end; h.Tint = p; }
            if (r > least) for (int k = 0; k < 7; k++) Throw(Zone.Disc, k == 0 ? b.Hero.Shadow : b.Hero.Shadow + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(4f, 11f), 0, 3.1f, 0, 60 + k * 9, 10, Pigment.R);
            if (y > least) for (int k = 0; k < 8; k++) Throw(Zone.Lane, Pos, turn + k * 45, 24, 1.1f, 62, 22, Pigment.Y);
            if (u > least) Throw(Zone.Ring, Pos, 0, 3, 1.1f, 60, 100, Pigment.B, true, 26);
            Array.Clear(Soak, 0, Parts); Array.Clear(Dye, 0, Parts); Tell(b, "shake", top); Lose(b, Def.hp * .06f, top, 2);
        }
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 19;
        public Vector3 Foot(int k) => Pos + Hero.Dir(Yaw) * (k < 2 ? 2.7f : -2.6f) + Hero.Dir(Yaw + 90) * (k % 2 == 0 ? 1.35f : -1.35f);

        protected override void Stalk(Battle b)
        {
            Ease(0, 0); var d = ToHero(b); float m = d.magnitude; if (Age % 300 == 0) turn = -turn; Face(b, m > 16 ? 3 : 1.6f); float go = Mathf.Clamp((m - 9.5f) * .9f, -2.5f, 8) * (Full(1) ? .6f : 1);
            var v = Hero.Dir(Yaw) * go + Hero.Dir(Yaw + 90) * (turn * 2.2f); Pos += v / 60; Walk += v.magnitude / 60;
        }

        void Ease(float head, float crouch) { HeadLow = Mathf.Lerp(HeadLow, head, .09f); Crouch = Mathf.Lerp(Crouch, crouch, .09f); }
        Vector3 Near(Battle b, float reach) { var d = ToHero(b); return Pos + Vector3.ClampMagnitude(d, reach); }

        protected override void Open(Battle b, string move)
        {
            float claw = Move.damage * (Full(0) ? .7f : 1); Paw = Vector3.Dot(ToHero(b), Hero.Dir(Yaw + 90)) > 0 ? 0 : 1; echoes.Clear();
            switch (move)
            {
                case "paw": main = Warn(b, Zone.Disc, Near(b, 10), 0, 5.5f, 0, claw); break;
                case "sweep": main = Warn(b, Zone.Fan, Pos, Yaw, Full(3) ? 10.5f : 14, 165, claw, low: true); break;
                case "bite": main = Warn(b, Zone.Lane, Pos, Yaw, Full(1) ? 13 : 17, 2.4f, Move.damage, active: 18); break;
                case "lanes": float a = rng.Range(20f, 70f); for (int k = 0; k < 2; k++) { float y = Yaw + (k == 0 ? a : -a); var h = Warn(b, Zone.Lane, b.Hero.Pos - Hero.Dir(y) * 20, y, 40, 2.5f, Move.damage, delay: k * 60, active: 24); if (k == 0) main = h; else echoes.Add(h); } break;
                case "reflection": main = Warn(b, Zone.Disc, Near(b, 11), 0, 5.5f, 0, claw, active: 14); for (int k = 1; k < 3; k++) { var h = Warn(b, Zone.Disc, main.Pos, 0, 5.5f, 0, claw, delay: k * 51, active: 14); h.Mirror = true; echoes.Add(h); } break;
                case "heart": foreach (var p in Pigments.Primaries) Call(p); break;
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
                    if (!Locked) { Face(b, 3); main.Pos = Pos; main.Yaw = Yaw; from = Pos; to = Pos + Hero.Dir(Yaw) * (Full(1) ? 5 : 8); } if (T >= Move.W && T <= Move.W + 18) Pos = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, (T - Move.W) / 18f)); Ease(T > Move.W - 10 ? 1 : .1f, T < Move.W ? .8f : .7f); break;
                case "howl": Ease(-1, 0); if (T == Move.W) for (int k = 0; k < 2; k++) b.Summon("ShadowWolf", b.Hero.Pos + Hero.Dir(Yaw + (k == 0 ? 70 : -70)) * 15, 4, 10); break;
                case "moon": Moon(b); break;
                case "shake": Ease(.5f, .8f); if (T == Move.W) Shake(b); break;
                case "lanes": Ease(-.2f, .9f); Face(b, 1); break;
                case "heart": Ease(-.8f, 1); break;      // rears its head back and shows the eclipse on its chest
            }
        }

        protected override void Rest(Battle b) => Ease(1, 1);

        protected override void Shape(Battle b)
        {
            Body.Clear(); for (int k = 0; k < 4; k++) { var f = Foot(k); Body.Add(new Vector4(f.x, .6f, f.z, 1.45f)); }
            Body.Add(new Vector4(Pos.x, Mathf.Lerp(3.6f, 2.2f, Crouch), Pos.z, 2.3f)); var back = Pos - Hero.Dir(Yaw) * 5; Body.Add(new Vector4(back.x, 1.7f, back.z, 1.2f)); if (HeadLow > .5f) { var m = Pos + Hero.Dir(Yaw) * 6.2f; Body.Add(new Vector4(m.x, 1, m.z, 2)); }
        }
    }
}
