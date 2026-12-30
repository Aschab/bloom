using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>Tabi's lessons. Each comes at the moment it is first needed and never again once it has worked. The first strokes, the dodge and the counter stop the world until the player has pressed the right thing.</summary>
    public sealed class Teacher
    {
        public sealed class Lesson
        {
            public string Id; public int Times = 1, Tell; public bool Stops, Here;      // Tell: only says something, for so many ticks. Here: belongs to a place, so it cannot wait
            public Func<Battle, Chapter, bool> When; public Func<InputFrame, bool> Press; public Func<SimEvent, Battle, bool> Count; public Func<Battle, Chapter, float> Measure;      // progress by events, or by a value that reaches 1
        }

        const int Patience = 1500, Again = 2400, TipTicks = 420;
        public static readonly string[] Basics = { "move", "look", "red", "yellow", "blue" };
        public readonly Lesson[] Lessons; readonly Lesson black; readonly List<string> known; readonly IList<string> falls; readonly Dictionary<string, int> later = new(), pain = new(); readonly HashSet<string> told = new();

        public Lesson Now { get; private set; }
        /// <summary>A hint about a guardian that is being shown, as a text key.</summary>
        public string Tip { get; private set; }
        /// <summary>The lesson that was just learned, for a moment of praise.</summary>
        public string Learned { get; private set; }
        public bool Frozen { get; private set; } public float Progress { get; private set; }
        /// <summary>True once after something was learned, so that it can be saved.</summary>
        public bool News; int t, done, pause = 40, praise, clock, tipT; float walked, turned, surfed, lastYaw; Vector3 lastPos;

        public bool Knows(string id) => known.Contains(id);
        bool Ready => Array.TrueForAll(Basics, Knows);

        public Teacher(List<string> alreadyKnown, IList<string> lostTo)
        {
            known = alreadyKnown; falls = lostTo; bool Hit(SimEvent e) => e.Kind == EventKind.StrikeHit; bool Any(InputFrame i) => i.R || i.Y || i.B; bool Brush(SimEvent e, Pigment p) => e.Kind == EventKind.StrikeActive && e.Pigment == p;
            Site Easel(Battle b, Chapter c, string kind, float far) { if (c != null) foreach (var s in c.Sites) if (s.Def.kind == kind && s.Thirsty && Flat(s.Pos - b.Hero.Pos) < far) return s; return null; }
            float Painted(Battle b, Chapter c, string kind) { foreach (var s in c.Sites) if (s.Def.kind == kind && (s.State == SiteState.Done && t > 1 && s.Hold >= 1 && Flat(s.Pos - b.Hero.Pos) < 9 || s.Thirsty && s.Right && s.Hold > .3f)) return 1; return 0; }
            Lessons = new[]
            {
                new Lesson { Id = "move", When = (b, c) => true, Measure = (b, c) => walked / 7 },
                new Lesson { Id = "look", When = (b, c) => true, Measure = (b, c) => turned / 60 },
                new Lesson { Id = "red", Times = 2, Stops = true, When = (b, c) => Foes(b, 5.5f) > 0, Press = i => i.R, Count = (e, b) => Hit(e) && b.Hero.Base == Pigment.R },
                new Lesson { Id = "yellow", Times = 2, Stops = true, When = (b, c) => Foes(b, 5.5f) > 0, Press = i => i.Y, Count = (e, b) => Hit(e) && b.Hero.Base == Pigment.Y },
                new Lesson { Id = "blue", Times = 2, Stops = true, When = (b, c) => Foes(b, 5.5f) > 0, Press = i => i.B, Count = (e, b) => Hit(e) && b.Hero.Base == Pigment.B },
                new Lesson { Id = "dodge", Stops = true, When = (b, c) => Threat(b), Press = i => i.Dodge, Count = (e, b) => e.Kind == EventKind.PerfectDodge },
                new Lesson { Id = "black", Stops = true, When = (b, c) => b.Hero.Ink > 60 && b.Tick - b.Hero.Evaded > 12 && b.Hero.Mode is HeroMode.Free or HeroMode.Dodge, Press = Any, Count = (e, b) => Brush(e, Pigment.K) },
                new Lesson { Id = "banner", Here = true, When = (b, c) => Easel(b, c, "banner", 18) != null, Measure = (b, c) => Painted(b, c, "banner") },
                new Lesson { Id = "well", Here = true, When = (b, c) => Easel(b, c, "well", 18) != null, Measure = (b, c) => Painted(b, c, "well") },
                new Lesson { Id = "tree", Here = true, When = (b, c) => Easel(b, c, "tree", 18) != null, Measure = (b, c) => Painted(b, c, "tree") },
                new Lesson { Id = "jump", When = (b, c) => Foes(b, 6) > 3, Count = (e, b) => e.Kind == EventKind.StrikeActive && e.Strike.id.StartsWith("Air") },
                new Lesson { Id = "ink", Tell = 420, When = (b, c) => Array.Exists(b.Hero.Buff, x => x > 0) && b.Kills > 25 },
                new Lesson { Id = "mend", Tell = 420, When = (b, c) => b.Hero.Hp < b.Hero.MaxHp * .4f && b.Hero.White > 0 },
                new Lesson { Id = "white", When = (b, c) => b.Hero.White > 0 && Foes(b, 9) > 5, Count = (e, b) => Brush(e, Pigment.W) },
                new Lesson { Id = "harmony", When = (b, c) => b.Hero.White == 0 && Foes(b, 9) > 7 && b.Kills > 40, Count = (e, b) => e.Kind == EventKind.WhiteGained },
                new Lesson { Id = "surf", When = (b, c) => c is { Arrived: true, Active: null } && Foes(b, 14) == 0, Measure = (b, c) => surfed / 60 },
                new Lesson { Id = "mix", When = (b, c) => b.Hero.Tier > 1 && Foes(b, 9) > 4, Count = (e, b) => Hit(e) && e.Pigment.Tier() == 2 },
                new Lesson { Id = "third", When = (b, c) => b.Hero.Tier > 2 && Foes(b, 9) > 4, Count = (e, b) => Hit(e) && e.Pigment.Tier() == 3 },
                new Lesson { Id = "goddess", When = (b, c) => b.Hero.White >= b.Data.Hero.whiteMax && b.Hero.Divine == 0 && (Foes(b, 12) > 6 || b.Boss != null), Count = (e, b) => e.Kind == EventKind.Ascend },
            };
            black = Array.Find(Lessons, l => l.Id == "black");
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        static int Foes(Battle b, float far) { int n = 0; for (int k = 0; k < b.Count; k++) if (Battle.Hittable(b.Agents[k]) && Flat(b.Agents[k].Pos - b.Hero.Pos) < far) n++; return n; }
        /// <summary>A blow that lands in the next moment: pressing dodge now is a perfect dodge.</summary>
        static bool Threat(Battle b) { if (b.Hero.Safe > 0 || b.Hero.Dodges == 0 || !b.Hero.Grounded || b.Hero.Mode is not (HeroMode.Free or HeroMode.Strike)) return false; foreach (var x in b.Threats) if (x.Sure && x.Left is > 0 and <= 3 && !x.Low) return true; return false; }

        /// <summary>While the world is stopped: true once the right control was used. Only that input may then reach the battle.</summary>
        public bool Offer(in InputFrame i) { if (!Frozen || !Now.Press(i)) return false; Frozen = false; t = 0; return true; }

        /// <summary>Call after every step of battle and chapter. True when it changed something in them that a replay could not know.</summary>
        public bool Step(Battle b, Chapter c)
        {
            clock++; var h = b.Hero; walked += Flat(h.Pos - lastPos) is var m && m < 1 ? m : 0; lastPos = h.Pos; turned += Mathf.Abs(Mathf.DeltaAngle(lastYaw, b.CameraYaw)); lastYaw = b.CameraYaw; if (h.Mode == HeroMode.Surf) surfed++;
            bool polite = !Ready, hold = !Knows("move") || !Knows("look"), changed = b.Peaceful != polite || c != null && c.Wait != hold; b.Peaceful = polite; if (c != null) c.Wait = hold; if (!Knows("black") && h.Hp < h.MaxHp * .5f && h.Mode != HeroMode.Dead) { h.Hp = h.MaxHp * .5f; changed = true; }
            if (praise > 0 && --praise == 0) Learned = null; if (Frozen || h.Mode == HeroMode.Dead) return changed;
            bool urgent = Ready && (!Knows("dodge") && Threat(b) || !Knows("black") && black.When(b, c)), here = false; if (Ready && !urgent) foreach (var l in Lessons) here |= l.Here && !Knows(l.Id) && !(later.TryGetValue(l.Id, out int w) && clock < w) && l.When(b, c);
            if ((urgent || here) && Now is { Stops: false, Here: false }) { later[Now.Id] = clock + 300; Now = null; pause = 0; }      // a blow or a place does not wait for the end of another lesson
            if (Now != null) { Progressing(b, c); return changed; } if (tipT > 0) { if (--tipT == 0 || b.Boss is not { Dead: false, Dying: false }) { tipT = 0; Tip = null; pause = 240; } return changed; } if (pause > 0) { pause--; if (!urgent && !here) return changed; }
            if (b.Boss is { Dead: false } boss) { if (!boss.Dying) Advise(b, boss); if (Tip != null) return changed; }
            foreach (var l in Lessons)
            {
                if (Knows(l.Id) || later.TryGetValue(l.Id, out int at) && clock < at || polite && Array.IndexOf(Basics, l.Id) < 0 || b.Boss is { Dead: false } && l.Id is not ("dodge" or "black" or "goddess" or "mend") || !l.When(b, c)) continue;
                Now = l; t = done = 0; Progress = walked = turned = surfed = 0; Frozen = l.Stops; Learned = null; praise = 0; break;
            }
            return changed;
        }

        void Progressing(Battle b, Chapter c)
        {
            t++; if (Now.Tell > 0) Progress = t / (float)Now.Tell; else if (Now.Measure != null) Progress = Mathf.Clamp01(Now.Measure(b, c)); else { foreach (var e in b.Events) if (Now.Count(e, b)) done++; Progress = Mathf.Clamp01(done / (float)Now.Times); }
            if (Progress >= 1) { Learn(Now.Id, Now.Tell == 0); return; }
            bool basic = Array.IndexOf(Basics, Now.Id) >= 0; if (basic ? false : t > (Now.Id == "dodge" ? 45 : Now.Id == "black" ? 150 : Patience)) { later[Now.Id] = clock + (Now.Stops ? 60 : Again); Now = null; pause = 30; }
        }

        void Learn(string id, bool well) { known.Add(id); News = true; if (well) { Learned = id; praise = 70; } Now = null; pause = Array.IndexOf(Basics, id) >= 0 ? 50 : id == "dodge" ? 0 : 260; }

        /// <summary>Hints about a guardian: what it is doing now, the first time it does it; how to avoid what has hurt her twice; and all of it again for someone who fell to it before.</summary>
        void Advise(Battle b, Boss boss)
        {
            foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt && boss.Move is { damage: > 0 }) { string key = "tip." + boss.Id + "." + boss.Doing; pain[key] = pain.TryGetValue(key, out int n) ? n + 1 : 1; if (pain[key] == 2 && Say(key)) return; }
            if (boss.Advice is not { } now) return; string id = "tip." + boss.Id + "." + now; int fell = 0; foreach (var f in falls) if (f == boss.Id) fell++; if (!Knows(id)) { if (Say(id)) { known.Add(id); News = true; } } else if (fell > 1) Say(id);
        }

        bool Say(string key) { if (!told.Add(key)) return false; Tip = key; tipT = TipTicks; return true; }

        /// <summary>The player knows this already.</summary>
        public void Skip() { if (Tip != null) { Tip = null; tipT = 0; } if (Now == null) return; Frozen = false; Learn(Now.Id, false); }
    }
}
