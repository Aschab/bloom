using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum Beat : byte { Dark, Follow, Brush, Paths, Deer, Fight, Hand, Done }

    /// <summary>
    /// The First Stroke: she wakes in the dark, finds Tabi and her brush, takes back three pigments in any order, and gives a deer its colours again.
    /// It holds what has happened and what may be pressed. A scene is a short stretch in which she acts by herself; Tabi's lines wait in Lines until Heard.
    /// </summary>
    public sealed class Prologue
    {
        /// <summary>Trees that stand across a road until it opens. Way: where the road leads.</summary>
        public struct Gate { public string When; public Vector3 Pos; public float Way; }
        public readonly List<Gate> Gates = new();
        public const int Lanterns = 3, Roots = 3; const int Lit = 300; const float Walk = .24f;
        /// <summary>Ticks until she has been painted and may move.</summary>
        public const int Born = 346;
        /// <summary>In the first scene: when the tree begins to fold, and when the crane that comes out of it flies ahead.</summary>
        public const int Folds = 310, Flies = Folds + 180; const int All = 7;
        public readonly Plan Plan; public readonly Queue<string> Lines = new(); public readonly List<string> Cues = new();      // Cues: what happened in this tick, for pictures and sound
        public Beat Beat { get; private set; }
        public int T, Got, Did;      // Got: pigments that came back to her, Did: those she has used where they belong. Bits as in Bit
        public int Lights;      // ticks since Tabi has said that something is missing: from then on lights well up and lead to the colours
        public string Scene = ""; public int SceneT;
        public bool Armed, Current; public Vector3 Guide, Calf, Source; public float Lead, Seen;      // Current: the stream runs over the broken crossing. Guide: where the fox runs, Calf: the small deer. Source: what a pigment is about to come out of. Seen: how far the walk has uncovered the land
        public readonly int[] Light = new int[Lanterns]; public readonly float[] Cut = new float[Roots]; public bool Steady;      // Steady: the lanterns no longer go out
        public string Hint = ""; int still, idle, wait, told, failed, dry, ran, stand; int side = 1; Vector3 goal; float face; bool going, looks; readonly float[][] miles; float trail; int steps;

        public Prologue(Plan p) { Plan = p; miles = Array.ConvertAll(p.Roads, l => { var m = new float[l.Length]; for (int k = 1; k < l.Length; k++) m[k] = m[k - 1] + (l[k] - l[k - 1]).magnitude; return m; }); trail = Length(0); Guide = On(0, 0); for (int k = 0; k < p.Roads.Length; k++) if (p.Def.roads[k].when != "") { if (p.Def.roads[k].when[0] != '!') Bar(k, false); Bar(k, true); } }

        /// <summary>Finds where a road that can be shut leaves the open ground.</summary>
        void Bar(int road, bool end)
        {
            var l = Plan.Roads[road]; string when = Plan.Def.roads[road].when; int own = 0; for (int k = 0; k < Plan.Roads.Length; k++) if (Plan.Def.roads[k].when == when) own |= 1 << k; float half = Plan.Def.roads[road].width + Plan.Def.verge;
            for (int k = 1; k < l.Length; k++) { var a = l[end ? l.Length - k : k - 1]; var b = l[end ? l.Length - k - 1 : k]; for (int q = 0; q < 6; q++) { var at = Vector2.Lerp(a, b, q / 6f); if (Plan.Room(at, own) < 1.6f) continue; var pos = new Vector3(at.x, 0, at.y); if (!Gates.Exists(g => g.When == when && Flat(g.Pos - pos).magnitude < half * 2)) Gates.Add(new Gate { When = when, Pos = pos, Way = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg }); return; } }
        }

        /// <summary>The trail she came on grows shut behind her once she holds the brush. When a pigment comes back, the path she took to it closes too; the short way home opens when she has used it. So nobody walks off without having painted.</summary>
        public bool Open(string when) => when switch { "" => true, "trail" => Beat < Beat.Paths && !(Scene == "take" && SceneT > Washed), _ => when[0] == '!' ? !(Has(Leads(when)) && !Knows(Leads(when))) : Knows(Leads(when)) };
        public static Pigment Leads(string when) => when == "trail" ? Pigment.None : Pigments.Parse(when.TrimStart('!'));
        /// <summary>The pigment she holds and has not used yet. There is never more than one.</summary>
        public Pigment Task { get { foreach (var p in Pigments.Primaries) if (Has(p) && !Knows(p)) return p; return Pigment.None; } }
        /// <summary>What is left to paint with it, 0 to 2.</summary>
        public bool Target(int k, out Vector3 at) { var p = Task; at = p == Pigment.B ? this[!Current ? "ripple" : side > 0 ? "deckB" : "deckA"] : p == Pigment.Y ? this["lantern" + k] : p == Pigment.R ? this["root" + k] : default; return p == Pigment.B ? k == 0 : p == Pigment.Y ? Light[k] == 0 : p == Pigment.R && Cut[k] < 1; }
        public Vector3 Aim(Vector3 from) { float far = 1e9f; var best = from; for (int k = 0; k < 3; k++) if (Target(k, out var at) && Flat(at - from).magnitude < far) { far = Flat(at - from).magnitude; best = at; } return best; }
        public string Count { get { if (Task is Pigment.None or Pigment.B) return ""; int left = 0; for (int k = 0; k < 3; k++) if (Target(k, out _)) left++; return $"{3 - left} / 3"; } }
        const int Washed = 221; int Shut { get { int s = 0; for (int k = 0; k < Plan.Roads.Length; k++) if (!Open(Plan.Def.roads[k].when)) s |= 1 << k; return s; } }

        /// <summary>The forest is dense: whoever leaves the clearing or a path is back on it.</summary>
        Vector3 Keep(Vector3 at) { int shut = Shut; float R(float x, float z) => Plan.Room(new Vector2(at.x + x, at.z + z), shut); float o = R(0, 0); if (o <= 0) return at; var g = new Vector3(R(.2f, 0) - R(-.2f, 0), 0, R(0, .2f) - R(0, -.2f)); return g.sqrMagnitude < 1e-6f ? at : at - g.normalized * o; }

        /// <summary>The deer stays in the open, clear of the trees.</summary>
        Vector3 InTheOpen(Vector3 at) { var g = Plan.Def.glades[1]; var mid = new Vector3(g.x, at.y, g.z); return mid + Vector3.ClampMagnitude(at - mid, g.r - 3.5f); }

        public static int Bit(Pigment p) => p == Pigment.R ? 1 : p == Pigment.Y ? 2 : p == Pigment.B ? 4 : 0;
        public bool Has(Pigment p) => (Got & Bit(p)) != 0; public bool Knows(Pigment p) => (Did & Bit(p)) != 0;
        public Vector3 this[string mark] => Array.Find(Plan.Def.marks, m => m.id == mark).Pos;
        public bool Busy => Scene != "";
        public string Colours { get { var s = new List<string>(3); if (Has(Pigment.B)) s.Add("blue"); if (Has(Pigment.Y)) s.Add("yellow"); if (Has(Pigment.R)) s.Add("red"); return string.Join(" ", s); } }
        public Deer Deer { get; private set; }

        /// <summary>Puts her where a saved prologue goes on: beside the pool with what she had, or before the deer.</summary>
        public void Load(int got, int did, Battle b)
        {
            did &= got; int left = got & ~did; if ((left & left - 1) != 0) { did = got; left = 0; }      // older saves could leave several pigments unused
            Beat = Beat.Paths; Armed = true; Seen = 1; Got = got; Did = did; for (int k = 0; k < Lanterns; k++) Light[k] = Knows(Pigment.Y) ? Lit : 0; Steady = Knows(Pigment.Y); if (Knows(Pigment.R)) Array.Fill(Cut, 1); b.Fordable = Current = Knows(Pigment.B); Lead = trail; Guide = On(0, Lead); dry = 9; Lights = 9999; b.Hero.Pos = Task switch { Pigment.B => this["bridge"], Pigment.Y => this["fire"], Pigment.R => Shade, _ => this["brush"] + Vector3.back * 7 }; b.Hero.Yaw = left == 0 ? 0 : Hero.YawOf(Flat(Aim(b.Hero.Pos) - b.Hero.Pos)); Equip(b);
        }

        void Equip(Battle b) { b.Hero.Palette = Got; b.Hero.Grip = Got & 1; b.Hero.Tier = 2; }

        // ------------------------------------------------------------ what may be pressed
        /// <summary>What the player pressed, as far as this moment allows it. In a scene she acts by herself.</summary>
        public InputFrame Filter(InputFrame i, Battle b)
        {
            if (Busy)
            {
                var f = new InputFrame { CameraYaw = i.CameraYaw }; if (!going) return f; var to = goal - b.Hero.Pos; to.y = 0; if (to.magnitude < .12f) going = false; else f.Move = to.normalized * Mathf.Min(Walk, to.magnitude); return f;
            }
            if (Beat == Beat.Dark) return new InputFrame { CameraYaw = i.CameraYaw, Move = T < Born || i.Move.magnitude < .25f ? Vector3.zero : i.Move.normalized * Walk };      // always the same pace, so that her steps on the water are a beat
            if (Beat == Beat.Brush && i.Jump && Near(b, this["brush"], 3.4f)) { Play("take", b); return new InputFrame { CameraYaw = i.CameraYaw }; }
            if (!Armed) return new InputFrame { CameraYaw = i.CameraYaw, Move = i.Move }; i.Goddess = false; if (!Has(Pigment.B)) i.HoldDodge = false;
            if (Task == Pigment.B && Current && i.HoldDodge && b.Hero.Mode == HeroMode.Free && Near(b, this["ripple"], 24)) i.Dodge = true; return i;      // the hint says hold, so holding is enough
        }

        static bool Near(Battle b, Vector3 at, float d) { at -= b.Hero.Pos; at.y = 0; return at.magnitude < d; }
        void Say(params string[] lines) { foreach (var l in lines) Lines.Enqueue("intro." + l); }
        void Cue(string c) => Cues.Add(c);
        /// <summary>The line on screen has been read, or its time is over.</summary>
        public void Heard() { if (Lines.Count > 0) Lines.Dequeue(); }

        void To(Beat b) { Beat = b; T = 0; idle = 0; Hint = ""; Cue("beat"); }
        void Play(string scene, Battle b) { Scene = scene; SceneT = 0; going = looks = false; Hint = ""; if (scene is not ("take" or "yellow")) Lines.Clear(); b.Hero.Rest(); Cue("scene"); }
        void End() { Scene = ""; Cue("end"); }

        /// <summary>Runs a scene to its end at once. What it changes in the world stays the same.</summary>
        public void Skip(Battle b) { Cues.Clear(); string s = Scene; for (int n = 0; n < 6000 && Scene == s && s != ""; n++) { Lines.Clear(); SceneT++; Act(b); if (going) { b.Hero.Pos = goal; going = false; } } Lines.Clear(); }

        // ------------------------------------------------------------ every tick
        public void Step(Battle b)
        {
            Cues.Clear(); T++; var h = b.Hero; h.Hp = Mathf.Max(h.Hp, h.MaxHp * .35f); if (Busy) { SceneT++; Act(b); if (looks) h.Yaw = Mathf.MoveTowardsAngle(h.Yaw, face, 4); h.Pos = Keep(h.Pos); return; } b.Fordable = Current; h.Pos = Keep(h.Pos); idle = h.Vel.sqrMagnitude < .5f && h.Mode == HeroMode.Free ? idle + 1 : 0;
            switch (Beat)
            {
                case Beat.Dark: Hint = T > Born + 420 && idle > 200 ? "move" : ""; if (Near(b, this["tree"], 2.6f)) Play("tree", b); break;
                case Beat.Follow: Follow(b); break;
                case Beat.Brush: if (T == 30) Say("brush.01"); Hint = Near(b, this["brush"], 3.4f) ? "take" : ""; break;
                case Beat.Paths: Paths(b); break;
                case Beat.Fight: Fight(b); break;
            }
        }

        void Follow(Battle b)
        {
            var h = b.Hero; float gap = Flat(Guide - h.Pos).magnitude; if (gap < 5.5f) stand = 1; else if (gap > 8.5f) stand = 0; if (stand == 1) Lead = Mathf.Min(trail + 6, Lead + Mathf.Max(7.8f, h.Vel.magnitude + 1.2f) / 60); Guide = On(0, Lead); Seen = Mathf.Max(Seen, Along(0, h.Pos, out float off) * (off < 14 ? 1 : 0) / trail); ran = h.Sprint > 90 ? ran + 1 : ran;
            if (told == 0 && (ran >= 40 || Seen > .42f)) { told = 1; Say("follow.01"); } if (Seen > .74f && told == 1) { told = 2; Say("follow.02"); } Hint = idle > 420 ? "move" : "";
            if (Near(b, this["brush"], 21) || Seen > .985f) { Seen = 1; Lead = trail; To(Beat.Brush); }
        }

        /// <summary>The road that leads to a pigment. The next one leads home.</summary>
        public static int Road(Pigment p) => p == Pigment.B ? 2 : p == Pigment.Y ? 4 : 6;
        public float Length(int road) => miles[road][^1];
        /// <summary>A point so many metres along a road, and how far along it somebody is. Off: how far beside it.</summary>
        public Vector3 On(int road, float far) { var m = miles[road]; var l = Plan.Roads[road]; int k = 1; while (k < l.Length - 1 && m[k] < far) k++; float u = Mathf.Clamp01((far - m[k - 1]) / Mathf.Max(.01f, m[k] - m[k - 1])); var p = Vector2.Lerp(l[k - 1], l[k], u); return new Vector3(p.x, 0, p.y); }
        public float Along(int road, Vector3 at, out float off) { off = 1e9f; float far = 0; var l = Plan.Roads[road]; for (int k = 1; k < l.Length; k++) { float d = Plan.Segment(new Vector2(at.x, at.z), l[k - 1], l[k], out float u); if (d < off) { off = d; far = Mathf.Lerp(miles[road][k - 1], miles[road][k], u); } } return far; }
        /// <summary>Where she stands when the maple gives her its red.</summary>
        public Vector3 Shade => this["maple"] + Flat(this["grove"] - this["maple"]).normalized * 8;
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // ------------------------------------------------------------ the three pigments
        void Paths(Battle b)
        {
            var h = b.Hero; if (dry < 9) { if (dry == 0 && T > 300) dry = 1; if (dry == 0) foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive) dry = 1; if (dry > 0 && ++dry == 9) Say("brush.02", "brush.03", "brush.04"); Hint = dry == 0 && T > 70 ? "swing" : ""; }
            else { Hint = ""; if (!Lines.Contains("intro.brush.02") && !Lines.Contains("intro.brush.03")) Lights++; }
            if (!Has(Pigment.B) && Near(b, this["bridge"], 2.6f)) { Play("blue", b); return; }
            if (!Has(Pigment.R) && Near(b, Shade, 5.5f)) { Play("red", b); return; }
            if (!Has(Pigment.Y) && Near(b, this["fire"], 7)) { if (++wait == 1) { Say("yellow.01"); Cue("scatter"); } bool calm = h.Vel.sqrMagnitude < .3f && h.Grounded && h.Mode == HeroMode.Free; if (!calm && still > 20) Cue("scatter"); still = calm ? still + 1 : 0; Hint = still == 0 && wait > 150 ? "still" : ""; if (still >= 90 || wait > 420) { Play("yellow", b); return; } } else if (!Has(Pigment.Y)) { wait = Mathf.Min(wait, 1); still = 0; }
            if (Has(Pigment.B) && !Knows(Pigment.B)) Stream(b); if (Has(Pigment.Y) && !Knows(Pigment.Y)) Lamps(b); if (Has(Pigment.R) && !Knows(Pigment.R)) Grove(b);
            if (Did == All && Near(b, this["brush"], 18) && h.Grounded) { To(Beat.Deer); Play("deer", b); }
        }

        void Learn(Pigment p, params string[] lines) { Did |= Bit(p); Cue("did " + p); Cue("save"); Say(lines); }

        void Stream(Battle b)
        {
            var h = b.Hero; bool here = Near(b, this["ripple"], 24); if (!Current) { if (here) Hint = "blue"; if (Struck(b, Pigment.B, this["ripple"], 2.5f)) { Current = true; Cue("current"); } return; }
            if (here) Hint = h.Mode == HeroMode.Surf ? "" : "surf"; int now = h.Pos.x > this["ripple"].x ? 1 : -1; bool land = Plan.Banks.Dry(h.Pos) > .3f; if (land && h.Grounded) { if (now != side) { Learn(Pigment.B, "blue.02"); return; } side = now; }
        }

        void Lamps(Battle b)
        {
            if (Near(b, this["fire"], 16)) Hint = "yellow"; int on = 0; bool lost = false; for (int k = 0; k < Lanterns; k++) if (Light[k] > 0 && !Steady && --Light[k] == 0) lost = true; if (lost) { Cue("dark"); Array.Clear(Light, 0, Lanterns); if (++failed >= 2) Steady = true; }
            for (int k = 0; k < Lanterns; k++) if (Struck(b, Pigment.Y, this["lantern" + k], .8f) && Light[k] == 0) { Cue("lit " + k); Light[k] = Lit; for (int j = 0; j < Lanterns; j++) if (Light[j] > 0) Light[j] = Lit; } foreach (int l in Light) if (l > 0) on++; if (on < Lanterns) return; Steady = true; Learn(Pigment.Y, "yellow.02");
        }

        void Grove(Battle b)
        {
            if (Near(b, this["grove"], 16)) Hint = "hold"; int open = 0; for (int k = 0; k < Roots; k++) { if (Cut[k] < 1 && Struck(b, Pigment.R, this["root" + k], 1.6f)) { bool big = b.Hero.Strike.id == "HR"; Cut[k] = Mathf.Min(1, Cut[k] + (big ? 1 : .2f)); Cue((Cut[k] >= 1 ? "cut " : "nick ") + k); } if (Cut[k] >= 1) open++; } if (open == Roots) Learn(Pigment.R, "red.03");
        }

        /// <summary>Whether a stroke of this colour came down on something in this tick.</summary>
        static bool Struck(Battle b, Pigment p, Vector3 at, float radius)
        {
            foreach (var e in b.Events) if (e.Kind == EventKind.StrikeActive && b.Hero.Base == p && e.Pigment != Pigment.None) { var d = Flat(at - e.Pos); float m = d.magnitude - radius; if (m < e.Size && (m < 1.4f || e.Strike.Shape == Shape.Disc || Mathf.Abs(Mathf.DeltaAngle(e.Yaw, Hero.YawOf(d))) < Mathf.Max(e.Strike.angle * .5f, 26))) return true; }
            return false;
        }

        // ------------------------------------------------------------ the deer
        /// <summary>The deer runs at her until she has dodged at the last moment and struck back once. Whatever hurts is mended, and the more often it goes wrong the more Tabi helps.</summary>
        public bool Drill => Deer is { Drill: true }; public int Missed { get; private set; }
        /// <summary>Time runs slowly just before the blow. Waits: the world stands still at the right moment until she dodges.</summary>
        public bool Slows { get; private set; } public bool Waits { get; private set; } int mend, stepped = -99; bool passed; const int Kind = 2, Kinder = 4;

        /// <summary>While the world waits: true once she dodges. Only that input may then reach the battle.</summary>
        public bool Offer(in InputFrame i) { if (!Waits || !i.Dodge) return false; Waits = false; return true; }

        void Practise(Battle b)
        {
            var h = b.Hero; var d = Deer; h.Forgive(); d.Calm = T < 150; if (T == 30) Say("drill.01"); foreach (var e in b.Events) if (e.Kind == EventKind.CounterHit) { d.Drill = Slows = Waits = false; Lines.Clear(); Say("drill.02", "drill.03"); Blots(b); T = 0; return; } else if (e.Kind == EventKind.Dodge) stepped = b.Tick;
            foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt) Help(Missed == 0 ? "help.01" : Missed == 1 ? "help.02" : Missed == Kinder - 1 ? "help.04" : Missed % 2 == 0 ? "help.03" : "help.05");
            bool over = d.Move != null && d.T > d.Move.W + d.Move.A; if (over && !passed && h.Ink == 0 && h.Mercy == 0) Help(b.Tick - stepped < 100 ? "help.early" : "help.away"); passed = over; if (h.Ink is > 0 and < 60) h.Ink = 60;      // the brush stays loaded until she has used it
            Slows = Waits = false; if (Missed < Kind || h.Safe > 0 || h.Dodges == 0 || !h.Grounded || h.Mode is not (HeroMode.Free or HeroMode.Strike)) return; foreach (var x in b.Threats) if (x.Sure && x.Left > 0) { Slows |= x.Left < 26; Waits |= Missed >= Kinder && x.Left <= 3; }
        }

        readonly HashSet<string> helped = new();
        /// <summary>A line from Tabi, instead of whatever is still waiting to be said. He never repeats himself: for the same mistake again he finds other words, and at last he only mends.</summary>
        void Help(string line) { Missed++; Lines.Clear(); foreach (var l in new[] { line, "help.03", "help.05" }) if (helped.Add(l)) { Say(l); return; } }

        void Fight(Battle b)
        {
            var d = Deer; d.Pos = InTheOpen(d.Pos); foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt) mend = 100; if (mend == 52) Cue("mend"); if (mend > 0 && --mend == 0) b.Hero.Heal(b.Hero.MaxHp);      // the drops need a moment to reach her
             if (Drill) { Practise(b); Hint = d.Calm ? "" : b.Hero.Ink > 0 ? "black" : "dodge"; return; }
            if (d.Dead) { if (d.Fallen > 150 && b.Curtain == 0) { To(Beat.Hand); Calf = d.Pos; Play("hand", b); } return; } if (d.Dying) { Hint = ""; return; }
            Hint = d.Covered ? b.Hero.White > 0 ? "white" : "three" : T < 420 ? "mix" : d.Move?.id is "rush" && b.Hero.Ink == 0 && T < 3000 ? "dodge" : b.Hero.Ink > 0 ? "black" : "";
        }

        // ------------------------------------------------------------ scenes
        bool At(int t) => SceneT == t;
        /// <summary>Holds a scene at this moment until everything has been said.</summary>
        bool Hold(int t) { if (SceneT != t || Lines.Count == 0) return false; SceneT--; return true; }
        void Go(Vector3 to) { goal = to; goal.y = 0; going = true; looks = false; }
        void Look(Battle b, Vector3 at) { looks = true; face = Hero.YawOf(Flat(at - b.Hero.Pos)); }

        void Act(Battle b)
        {
            var h = b.Hero; switch (Scene)
            {
                case "tree":
                    if (At(1)) Look(b, this["tree"]); if (At(60)) Cue("reach"); if (At(110)) Say("tree.01"); if (Hold(150)) return; if (At(151)) Go(this["tree"] + Flat(h.Pos - this["tree"]).normalized * 1.35f); if (At(200)) { Look(b, this["tree"]); Cue("her hand"); }
                    if (At(250)) { Cue("touch"); Say("tree.02", "tree.03", "tree.04", "tree.05"); } if (Hold(300)) return; if (At(Folds)) Cue("fold"); if (At(Folds + 90)) Cue("rise"); if (At(Flies)) Cue("fly"); if (At(Flies + 50)) { End(); To(Beat.Follow); Lead = 7; Guide = On(0, Lead); } break;
                case "take":
                    if (At(1)) Look(b, this["brush"]); if (At(45)) Go(this["brush"] + new Vector3(-.15f, 0, -1.15f)); if (At(115)) { h.Pos = this["brush"] + new Vector3(-.15f, 0, -1.15f); Look(b, this["brush"] + Vector3.right * .3f); Cue("grasp"); } if (At(165)) { Armed = true; Cue("loose"); Equip(b); } if (At(213)) Cue("drop"); if (At(Washed)) Cue("wash");
                    if (At(345)) Cue("ways"); if (At(480)) { End(); To(Beat.Paths); Cue("save"); } break;
                case "blue": Take(b, Pigment.B, "blue.01", new Vector3(-1.4f, .06f, 0) + this["ripple"], this["bridge"] + Vector3.left * .4f); break;
                case "yellow": if (At(1)) { var way = Flat(this["fire"] - h.Pos); Source = h.Pos + (way.magnitude > 1.5f ? way.normalized : h.Forward) * 3.6f + Vector3.up * 1.35f; } Take(b, Pigment.Y, null, Source, null); break;
                case "red": Take(b, Pigment.R, "red.01", this["maple"] + Vector3.up * 4.2f, Shade); break;
                case "deer":
                    if (At(1)) { Go(this["brush"] + new Vector3(0, 0, -7)); Cue("breathe"); } if (At(150)) { Look(b, this["deer"]); Cue("rub"); } if (At(260)) Say("deer.01", "deer.02", "deer.03"); if (Hold(320)) return; if (At(330)) Cue("outline"); if (At(400)) { Go(this["deer"] + Vector3.back * 7); Say("deer.04", "deer.05", "deer.06"); } if (Hold(520)) return; if (At(520) && going) { SceneT--; return; }
                    if (At(530)) { Look(b, this["deer"]); Cue("crane"); } if (At(560)) Cue("swell"); if (At(640)) { Cue("shed"); Shed(b); } if (At(700)) { End(); To(Beat.Fight); } break;
                case "hand":
                    if (At(1)) { looks = false; Look(b, Calf); } var gap = Flat(h.Pos - Calf); if (At(91) && gap.magnitude > 1.25f) { Calf += gap.normalized * (1.6f / 60); Look(b, Calf); SceneT--; return; }
                    if (At(100)) Cue("kneel"); if (At(170)) { Cue("hand"); Say("restore.01"); } if (Hold(330)) return; if (At(340)) Cue("lift"); if (At(580)) { Scene = ""; To(Beat.Done); } break;
            }
        }

        public const int Call = 150, Flows = 215, Filled = 600, Turns = 720;      // moments of the scene in which a pigment comes back
        /// <summary>
        /// A pigment comes back to the brush. First the picture settles on her and on what holds the colour, until Tabi has spoken. Then she reaches out, the colour wakes, climbs into the bristles in three long streams, and the land remembers it. Last she turns to what waits to be painted.
        /// </summary>
        void Take(Battle b, Pigment p, string line, Vector3 from, Vector3? stand)
        {
            if (At(1)) { Source = from; if (stand is { } to) Go(to); } if (At(2) && going && ++steps < 420) { SceneT--; return; } if (At(2)) { steps = 0; going = false; } if (At(3)) { Look(b, from); Cue("face " + p); } if (At(60) && line != null) Say(line); if (Hold(Call - 1)) return;
            if (At(Call)) Cue("call " + p); if (SceneT >= Flows && SceneT < Flows + 330 && (SceneT - Flows) % 110 == 0) Cue("ribbon " + p + " " + (SceneT - Flows) / 110); if (SceneT > Flows + 140 && SceneT < Filled && SceneT % 44 == 0) Cue("drink " + p);
            if (At(Filled)) { Got |= Bit(p); Equip(b); Cue("got " + p); } if (At(Filled + 40) && p == Pigment.R) Say("red.02"); if (Hold(Turns)) return; if (At(Turns + 1)) { Look(b, Aim(b.Hero.Pos)); Cue("target"); } if (At(Turns + 100)) { End(); still = wait = 0; side = 1; Cue("save"); }
        }

        void Shed(Battle b)
        {
            Deer = (Deer)Boss.Make(Array.Find(b.Data.Bosses, x => x.id == "deer"), this["deer"], Plan.Seed); b.Boss = Deer; b.Hero.White = 0; Deer.Drill = Deer.Calm = true; Missed = 0; Equip(b);
        }

        void Blots(Battle b) { for (int k = 0; k < 6; k++) b.SpawnBlock(InTheOpen(Deer.Pos + Hero.Dir(k * 60 + 30) * 3.5f), 180, "Blot 1", 1, false); Cue("blots"); }
    }
}
