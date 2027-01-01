using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>What a thing in the field is, which decides how it looks.</summary>
    public enum Kind : byte { Shot, Ball, Boulder, Stone, Lamp, Lure, Mirror, Gate, Cannon, Card, Seed, Plant, Tree, Feather, Mask, Ice, Rock, Cord, Wagon, Surge, Orb }

    /// <summary>Something a guardian has put into the field: it lies there, stands or flies, and most of it answers to the brush. Step, On, Hot and Fill mean what its guardian wants them to.</summary>
    public sealed class Thing { public Kind Is; public Vector3 At, Way, Was, Went; public Pigment Tone; public float Size, Fill, Yaw; public int T, Step, Mask, All; public bool On, Hot, Gone; public bool Soft => Is is not (Kind.Shot or Kind.Lamp or Kind.Gate or Kind.Cord) && !(Is == Kind.Orb && On); }      // Soft: a stroke turns towards it by itself. Mask: the colours an orb still holds (Pigments.Bit), All: those it came with

    /// <summary>
    /// A guardian whose attacks are written in data and whose riddle is played with things in the field. A move says in "acts" which patterns it is made of; a shape of paint plays one after the other until it is worn out.
    /// Subclasses only hold what is theirs: the riddle (Play, Probe, Pelt), how they walk and what their body is.
    /// </summary>
    public abstract class Warden : Boss
    {
        public readonly List<Thing> Things = new(64); readonly List<Thing> spare = new(64); public float Hop; protected bool stroke; protected Vector3 from, to; int aims, lastHit = -1; float wander;      // Hop: how high it is above the ground. aims: how the attack follows the player until it is locked: 1 turns, 2 walks after her
        protected Warden(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Yaw = 180; }

        // ------------------------------------------------------------ things
        protected Thing Put(Kind k, Vector3 at, float size, Pigment tone = Pigment.None, float yaw = 0)
        {
            Thing t; if (spare.Count > 0) { t = spare[^1]; spare.RemoveAt(spare.Count - 1); } else t = new Thing(); t.Is = k; t.At = at; t.Size = size; t.Tone = tone; t.Yaw = yaw; t.Way = Vector3.zero; t.Fill = 0; t.T = t.Step = t.Mask = t.All = 0; t.On = t.Hot = t.Gone = false; Things.Add(t); return t;
        }
        protected int Many(Kind k) { int n = 0; foreach (var t in Things) if (t.Is == k && !t.Gone) n++; return n; }
        protected Thing Nearest(Kind k, Vector3 at) { Thing best = null; float near = 1e9f; foreach (var t in Things) if (t.Is == k && !t.Gone && Flat(t.At - at).sqrMagnitude is var m && m < near) { near = m; best = t; } return best; }
        protected void Clear(Kind k) { foreach (var t in Things) if (t.Is == k) t.Gone = true; }
        void Tidy() { int n = 0; for (int k = 0; k < Things.Count; k++) { var t = Things[k]; if (t.Gone) spare.Add(t); else Things[n++] = t; } Things.RemoveRange(n, Things.Count - n); }

        /// <summary>Whether a new stroke covers this thing.</summary>
        protected bool Struck(Battle b, Thing t, float more = 0) => stroke && !t.Gone && Reached(b, t.At, t.Size + more);
        protected static bool Fits(Battle b, Pigment want) => want == Pigment.None || want.Suits(b.Hero.Shown, b.Hero.Base) || b.Hero.IsDivine || b.Hero.Shown == Pigment.K;
        /// <summary>The colour she paints with, and never none.</summary>
        protected static Pigment Ink(Battle b) => b.Hero.Shown is Pigment.None or Pigment.K ? b.Hero.Base == Pigment.None ? Pigment.R : b.Hero.Base : b.Hero.Shown;
        /// <summary>Whether this is the first time a stroke touches it: some strokes hit several times.</summary>
        protected bool Once(Battle b) { if (b.Hero.StrikeId == lastHit) return false; lastHit = b.Hero.StrikeId; return true; }
        protected static void Say(Battle b, string part, Pigment tint, Vector3 at, int count = 0) => b.Emit(EventKind.BossPart, tint, at, b.Hero.Forward, foe: part, count: count);
        /// <summary>The way a stroke sends something: where the brush points, or at a goal that lies nearly there.</summary>
        protected static Vector3 Sent(Battle b, Vector3 at, Vector3 goal, float help) { var f = b.Hero.Forward; var d = Flat(goal - at); return Vector3.Angle(f, d) < help ? d.normalized : f; }
        /// <summary>How far a point lies beside a line that begins at a place and runs one way. Behind it: far away.</summary>
        protected static float Beside(Vector3 at, Vector3 way, Vector3 p, float reach) { var o = Flat(p - at); float u = Vector3.Dot(o, way); return u < 0 || u > reach ? 1e9f : (o - way * u).magnitude; }

        /// <summary>Whoever flies through the air close to this place is drawn in.</summary>
        protected static void Suck(Battle b, Vector3 at, float radius) { for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.State != AgentState.Air || a.Bodies <= 0) continue; var d = at - a.Pos; if (d.magnitude > radius) continue; var v = d.normalized * Mathf.Max(12, a.Vel.magnitude); a.Vel = Vector3.Lerp(a.Vel, v, .22f); } }

        /// <summary>Knocks everyone along a line off his feet and says how many.</summary>
        protected static int Plough(Battle b, Vector3 at, Vector3 way, float radius, Pigment tint, int most = 9) { int n = 0; for (int i = 0; i < b.Count && n < most; i++) { ref var a = ref b.Agents[i]; if (!Battle.Hittable(a) || a.State == AgentState.Air || Flat(a.Pos - at).sqrMagnitude > radius * radius) continue; n++; b.Fell(ref a, tint, (way + Hero.Dir(Hero.YawOf(way) + (i % 2 == 0 ? 70 : -70)) * .8f).normalized); } return n; }

        /// <summary>Whether this stroke came out of the air. Some of them only land on the ground.</summary>
        protected static bool Aloft(Battle b) => !b.Hero.Grounded || b.Hero.Leapt;

        protected static int Alive(Battle b, byte group) => b.Left(group);

        // ------------------------------------------------------------ every tick
        protected sealed override void Tend(Battle b)
        {
            stroke = Stroke(b); foreach (var t in Things) { t.T++; t.Went = t.At - t.Was; t.Was = t.At; if (t.Is == Kind.Shot) Drift(b, t); else if (t.Is == Kind.Orb) Roll(b, t); } if (!Away) Play(b); Tidy();
        }
        /// <summary>The riddle, while the shell is closed and it has its own body.</summary>
        protected abstract void Play(Battle b);

        public override void Loose(System.Collections.Generic.List<Missile> into) { foreach (var t in Things) if (!t.Gone && t.T > 1 && (t.Is == Kind.Shot || t is { Is: Kind.Ball or Kind.Boulder, On: false, Hot: false } && t.Went.sqrMagnitude > .001f)) into.Add(new Missile { At = t.At, Way = Flat(t.Went), Blow = t.Is == Kind.Ball ? Blow.Plain : Blow.Heavy }); }

        /// <summary>A small shot. A stroke wipes it off the paper.</summary>
        void Drift(Battle b, Thing t)
        {
            var h = b.Hero; t.At += t.Way / 60; if (t.T > 300) { t.Gone = true; return; } if (stroke && Reached(b, t.At, t.Size)) { t.Gone = true; b.Emit(EventKind.Touch, h.Shown, t.At, t.Way.normalized, size: .5f, count: -1); return; } if (h.Pos.y > 1.6f || Flat(h.Shadow - t.At).sqrMagnitude > (t.Size + .35f) * (t.Size + .35f)) return;
            int was = h.Evaded; if (h.TakeHit(t.Fill, t.At, b, Pos, Blow.Heavy) || h.Evaded != was) t.Gone = true;
        }
        protected void Shoot(Vector3 at, float yaw, float speed, Pigment tone, float damage, float size = .5f) { if (Things.Count > 150) return; at.y = 1; var t = Put(Kind.Shot, at, size, tone, yaw); t.Way = Hero.Dir(yaw) * speed; t.Fill = damage * Def.might; }

        /// <summary>An orb of one, two or three colours follows her slowly. A stroke takes the colours it is made of, each one drives it back a little, and the last one sends it home. Colours it does not hold do nothing. It can be dodged like everything that flies.</summary>
        void Roll(Battle b, Thing t)
        {
            var h = b.Hero; if (t.Hot) { if (Move == null || Away) { t.Gone = true; return; } t.At = Flat(Pos) + Flat(t.Way) + Vector3.up * (Hop + Crown); if (--t.Step <= 0) { t.Hot = false; t.T = 2; t.Way = Flat(h.Shadow - t.At).normalized * t.Yaw; } return; }
            if (t.On) { var home = Flat(Pos - t.At); t.Way = home.normalized * 25; t.At += t.Way / 60; t.At.y = Mathf.Lerp(t.At.y, 1.8f, .06f); if (home.magnitude < Def.stand * .5f) { t.Gone = true; Answered(b, t); } return; }
            var d = Flat(h.Shadow - t.At); float pace = t.Yaw; t.At.y = Mathf.Lerp(t.At.y, 1.25f, .05f); bool met = h.Mode == HeroMode.Strike && d.magnitude < 2.3f && ((h.Shown.Bits() | h.Base.Bits()) & t.Mask) != 0;      // a stroke of its own colour is on the way: it must not be quicker than the brush
            if (t.Step > 0) { t.Step--; t.At += t.Way / 60; t.Way *= .9f; } else { t.Way = Vector3.RotateTowards(Flat(t.Way).normalized, d.normalized, .030f, 1) * pace; if (!met) t.At += t.Way / 60; }
            if (t.T > 720) { t.Gone = true; Say(b, "orbgone", t.Tone, t.At); return; }
            if (stroke && t.At.y < 2.6f && Reached(b, t.At, t.Size + .5f) && (b.Hero.Shown != Pigment.None || b.Hero.IsDivine))
            {
                int brush = h.IsDivine || h.Shown == Pigment.K ? 7 : h.Shown.Bits() | h.Base.Bits(), takes = t.Mask & brush; t.Way = (d.sqrMagnitude > .01f ? -d.normalized : h.Forward) * (takes != 0 ? 11 : 3); t.Step = takes != 0 ? 26 : 8; Excuse(h.StrikeId); if (takes == 0) { Say(b, "orbwrong", Ink(b), t.At); return; }
                t.Mask &= ~takes; if (t.Mask != 0) { Say(b, "orbhit", Ink(b), t.At); return; } t.On = true; t.Tone = Ink(b); Say(b, "orbback", t.Tone, t.At, t.All); return;
            }
            if (met || t.Step > 0 || h.Pos.y > 1.8f || t.At.y > 2.4f || d.sqrMagnitude > (t.Size + .35f) * (t.Size + .35f)) return; int was = h.Evaded; if (h.TakeHit(t.Fill, t.At, b, Pos, Blow.Heavy) || h.Evaded != was) { t.Gone = true; Say(b, "orbgone", t.Tone, t.At); }
        }
        /// <summary>An orb came home.</summary>
        protected virtual void Answered(Battle b, Thing orb) => Crack(b, .05f + .04f * Pigments.Parts(orb.All), orb.Tone, Pos + Vector3.up * 1.5f);
        /// <summary>It grows above the guardian while the attack is prepared, so that its colours can be read before it flies. Mask: red 1, yellow 2, blue 4.</summary>
        protected Thing Launch(Vector3 beside, int mask, float damage, int wait, float speed = 4.4f) { var t = Put(Kind.Orb, Flat(Pos) + beside + Vector3.up * (Hop + Crown), .8f, Pigments.Of(mask), speed); t.Way = beside; t.Hot = true; t.Step = wait; t.Fill = damage * Def.might; t.Mask = t.All = mask; return t; }
        public Thing Orb { get { foreach (var t in Things) if (t is { Is: Kind.Orb, On: false, Gone: false }) return t; return null; } }
        protected virtual float Crown => 4;      // how high above the ground its orbs are made

        protected override void Opened(Battle b) { foreach (var t in Things) t.Gone = true; Hop = 0; }

        // ------------------------------------------------------------ how it moves
        /// <summary>How far from her it likes to be, and how fast it walks there.</summary>
        protected virtual float Near => 7; protected virtual float Pace => 3; protected virtual float Turning => 2.6f;
        protected override void Stalk(Battle b) => Prowl(b);
        protected void Prowl(Battle b) { Face(b, Turning); wander += .01f; float gap = ToHero(b).magnitude - Near; Pos += Hero.Dir(Yaw) * (Mathf.Clamp(gap, -Pace * .6f, Pace) / 60) + Hero.Dir(Yaw + 90) * (Mathf.Sin(wander) * Pace * .35f / 60); Hop = Mathf.MoveTowards(Hop, 0, .1f); }
        protected override void Rest(Battle b) => Hop = Mathf.MoveTowards(Hop, 0, .15f);

        // ------------------------------------------------------------ attacks out of the data
        protected override void Open(Battle b, string move) { aims = 0; leaps = rushes = false; if (Move.guise) return; foreach (var act in Move.Acts) if (!Flies(act)) Pattern(b, act, Move.W); }
        /// <summary>Shots leave when the attack lands, everything else is drawn on the ground first.</summary>
        static bool Flies(string act) => act.Contains("bloom") || act.Contains("spray");
        /// <summary>How a pattern can be met, unless the data says otherwise with a sign in front of it: "=" plain, "!" heavy, "~" no dodge gets through.</summary>
        static Blow Nature(string act) => act switch { "disc" or "leap" or "slam" or "hull" or "star" or "jaws" => Blow.Sweep, "rush" or "hunt" or "doors" or "spin" or "rows" or "fly" => Blow.Heavy, _ => Blow.Plain };

        protected override void Act(Battle b, string move)
        {
            if (Move.guise) { Recite(b); return; } if (T == Move.W) foreach (var act in Move.Acts) if (Flies(act)) Pattern(b, act, 0);
            if (aims == 1 && !Locked) { Face(b, 4); main.Pos = Muzzle; main.Yaw = Mathf.MoveTowardsAngle(main.Yaw, Hero.YawOf(Flat(b.Hero.Pos) - Muzzle), 4); } else if (aims == 2 && !Locked) { Face(b, 4); main.Pos = to = Flat(b.Hero.Pos); } else if (aims == 0) Face(b, 1);
            if (leaps) { float u = Mathf.Clamp01((T - (Move.W - Flight)) / (float)Flight); if (T <= Move.W) { Pos = Vector3.Lerp(from, to, u); Hop = Mathf.Sin(u * Mathf.PI) * Peak; } else Hop = Mathf.MoveTowards(Hop, 0, .4f); }
            if (rushes) { if (!Locked) { from = Flat(Pos); to = from + Hero.Dir(main.Yaw) * main.Size; } if (T >= Move.W && T <= Move.W + Move.A) { var was = Pos; Pos = Vector3.Lerp(from, to, (T - Move.W) / (float)Move.A); Rushed(b, was, (to - from).normalized); } }
        }
        /// <summary>It runs, and this is where it is in this tick.</summary>
        protected virtual void Rushed(Battle b, Vector3 was, Vector3 way) { }
        /// <summary>Where its attacks come from, and how many ticks a leap takes.</summary>
        protected virtual Vector3 Muzzle => Flat(Pos); protected virtual int Flight => 28; protected virtual float Peak => 5; protected bool leaps, rushes;

        /// <summary>A shape of paint plays its patterns one after the other. Harder washes leave less time between them.</summary>
        void Recite(Battle b)
        {
            int t = T - Move.W; if (t == 0) beat = next = 0; if (t < next || t > Move.A - 150) return; var act = Move.Acts[verse % Move.Acts.Length]; if (Area(act) && b.Hazards.Exists(h => h.Ask == Ask.Leave && !h.Done && h.T < h.Windup + h.Active)) return;      // two areas at once could leave no way out
            verse++; next = t + Mathf.RoundToInt(Move.every * (Level > 1 ? .76f : Level > 0 ? .88f : 1)); Pattern(b, act, 74); if (Level > 1 && beat++ % 3 == 1) Pattern(b, "rain3", 88);
        }
        int next, beat; static bool Area(string act) => Nature(act.TrimStart('=', '!', '~').TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9')) == Blow.Sweep || act == "spot";

        /// <summary>One pattern of an attack, for example "rain7": a name and how many. Wait: ticks until it lands.</summary>
        protected void Pattern(Battle b, string act, int wait)
        {
            char mark = act[0]; if (mark is '=' or '!' or '~') act = act[1..]; int cut = act.Length; while (cut > 0 && char.IsDigit(act[cut - 1])) cut--; int n = cut < act.Length ? int.Parse(act[cut..]) : 0; var me = Flat(b.Hero.Shadow); var p = Muzzle; float dmg = Move.damage; int A = Mathf.Max(6, Move.A); bool shape = Move.guise; float toward = Hero.YawOf(me - p); var blow = mark switch { '=' => Blow.Plain, '!' => Blow.Heavy, '~' => Blow.Sweep, _ => Nature(act[..cut]) };
            Hazard Do(Zone z, Vector3 at, float yaw, float size, float width, int late, int active, bool low = false) => Lay(b, z, at, yaw, size, width, dmg, wait + late, active, low, blow); Hazard h;
            switch (act[..cut])
            {
                // at her
                case "lane": main = Do(Zone.Lane, p, toward, 24, 1.5f, 0, shape ? 16 : A); aims = 1; break;
                case "lanes": for (int k = 0; k < n; k++) { h = Do(Zone.Lane, p, toward + (k - (n - 1) * .5f) * 22, 24, 1.2f, k * 9, 16); if (k == n / 2) main = h; } break;
                case "fan": main = Do(Zone.Fan, p, toward, 11, n > 0 ? n : 100, 0, shape ? 14 : A); aims = 1; break;
                case "disc": main = Do(Zone.Disc, me, 0, n > 0 ? n : 5, 0, 0, shape ? 10 : A); aims = 2; to = me; break;
                case "leap": main = Do(Zone.Disc, me, 0, n > 0 ? n : 5, 0, 0, 10); aims = 2; leaps = true; from = p; to = me; break;
                case "rush": main = Do(Zone.Lane, p, toward, n > 0 ? n : 20, 2, 0, A); aims = 1; rushes = true; from = p; to = p + Hero.Dir(toward) * main.Size; break;
                case "hunt": for (int k = 0; k < n; k++) Do(Zone.Disc, me + b.Hero.Vel * (.32f * k) + Hero.Dir(k * 137) * (k == 0 ? 0 : .8f), 0, 2.8f, 0, k * 20, 9); break;
                case "hull": var by = Hero.Dir(rng.Range(0f, 360f)); main = Do(Zone.Lane, me - by * 22, Hero.YawOf(by), 44, 4.4f, 24, 36); break;
                // around itself
                case "slam": main = Do(Zone.Disc, p, 0, n > 0 ? n : 7, 0, 0, 10); break;
                case "ring": for (int k = 0; k < Mathf.Max(1, n); k++) { h = Do(Zone.Ring, p, 0, 2, 1.1f, k * 42, 82, true); h.EndSize = 21; if (k == 0) main = h; } break;
                case "doors": float gap = toward + rng.Range(60f, 130f) * (rng.Range(0, 2) * 2 - 1); for (int k = 0; k < Mathf.Max(2, n); k++) { h = Do(Zone.Ring, shape ? me : p, 0, shape ? 19 : 2, 1, k * 48, 110); h.EndSize = shape ? 1.5f : 23; h.Gap = 80; h.GapYaw = gap + k * 130; } break;
                case "star": float first = rng.Range(0f, 60f); for (int k = 0; k < Mathf.Max(6, n); k++) Do(Zone.Lane, p, first + k * 360f / Mathf.Max(6, n), 25, 1.4f, 0, 18); break;
                case "spin": float start = rng.Range(0f, 360f); for (int k = 0; k < Mathf.Max(8, n); k++) Do(Zone.Lane, p, start + k * 360f / Mathf.Max(8, n), 24, 1.6f, k * 9, 14); break;
                // over the field
                case "close": h = Do(Zone.Ring, me, 0, 18, 1.1f, 0, 76, true); h.EndSize = 1; main = h; break;
                case "rain": for (int k = 0; k < n; k++) Do(Zone.Disc, k == 0 ? me : me + Hero.Dir(k * 137.5f + Age) * (2.4f + k * 1.25f), 0, 2.8f, 0, k * 8, 9); break;
                case "rows": float yaw = rng.Range(0f, 360f); for (int k = -3; k < 4; k++) Do(Zone.Lane, me + Hero.Dir(yaw + 90) * (k * 4.3f) - Hero.Dir(yaw) * 20, yaw, 40, 1.9f, k % 2 == 0 ? 0 : 42, 16); break;
                case "grid": float turn = rng.Range(0f, 90f); for (int k = 0; k < 8; k++) { float y = turn + (k < 4 ? 0 : 90); Do(Zone.Lane, me + Hero.Dir(y + 90) * ((k % 4 - 1.5f) * 6) - Hero.Dir(y) * 18, y, 36, 1.3f, k < 4 ? 0 : 34, 14); } break;
                case "jaws": float bite = rng.Range(0f, 180f); for (int k = 0; k < 2; k++) { var s = Hero.Dir(bite + 90 + k * 180); Do(Zone.Lane, me + s * 5.6f - Hero.Dir(bite) * 20, bite, 40, 4.4f, 0, 14); Do(Zone.Lane, me + s * .1f - Hero.Dir(bite) * 20, bite, 40, 1.2f, 40, 12); } break;
                case "fly": for (int k = 0; k < n; k++) { h = Do(Zone.Lane, p, toward + (k - (n - 1) * .5f) * 30, 22, 1.5f, (k * 2 + 1) % n * 14, 22); if (k == n / 2) main = h; } break;
                case "wave": h = Do(Zone.Wave, me - Hero.Dir(toward) * 20, toward, 40, 18, 0, 108); Dye(h); main = h; break;
                case "waves": for (int k = 0; k < 2; k++) { h = Do(Zone.Wave, me - Hero.Dir(toward + k * 90) * 20, toward + k * 90, 40, 18, k * 58, 108); Dye(h); } break;
                case "spot": main = Do(Zone.Ring, me + Hero.Dir(rng.Range(0f, 360f)) * rng.Range(5f, 8f), 0, 18.4f, 15.3f, 34, 12); break;
                // small shots, slow enough to walk between
                case "bloom": float open = Age * 7; for (int k = 0; k < n; k++) Shoot(p + Hero.Dir(open + k * 360f / n) * 1.5f, open + k * 360f / n, 4.6f, tones(k), dmg); break;
                case "spray": for (int k = 0; k < n; k++) Shoot(p + Hero.Dir(toward) * 1.5f, toward + (k - (n - 1) * .5f) * 9, 7.5f, tones(k), dmg); break;
                // the digit names the colours, red 1, yellow 2, blue 4: orb5 is purple. 8 any two of them, without a digit any one. orbs: one of each
                case "orb": int one = rng.Range(0, 3); Launch(default, n == 0 ? 1 << one : n == 8 ? 7 ^ 1 << one : n, dmg, wait); break;
                case "orbs": for (int k = 0; k < 3; k++) Launch(Hero.Dir(toward + (k - 1) * 90) * 1.9f, 1 << k, dmg, wait + k * 16, 3.6f + .4f * k); break;
                default: throw new ArgumentException("No pattern " + act);
            }
            void Dye(Hazard w) { if (Level > 0 && shape) w.Tint = Primary(ref rng); } Pigment tones(int k) => Pigments.Primaries[(k / 2 + Age) % 3];
        }
    }
}
