using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Tabi's lessons. Each comes when it is first needed: the world stops for a card that shows and explains it, then the player tries it, and it never comes back once it has worked.
    /// The dodge and the counter stop the world a second time, at the very moment the button counts. Against a guardian there are no lessons: Tabi only calls out a short hint and the fight goes on.
    /// </summary>
    public sealed class Teacher
    {
        public sealed class Lesson
        {
            public string Id; public int Times = 1; public bool Here, Told;      // Here: belongs to a place, so it cannot wait. Told: nothing to try, reading is enough
            public Func<Battle, Chapter, bool> When, Moment; public Func<InputFrame, bool> Press; public Func<SimEvent, Battle, bool> Count; public Func<Battle, Chapter, float> Measure;      // Moment: hold the world here until Press. Progress by events, or by a value that reaches 1
        }

        const int Patience = 1500, Again = 2400, TipTicks = 300, Rest = 100, Gap = 480;
        public static readonly string[] Basics = { "move", "strokes" };
        public readonly Lesson[] Lessons; readonly Lesson black; readonly List<string> known; readonly IList<string> falls; readonly Dictionary<string, int> later = new(), pain = new(); readonly HashSet<string> told = new(), read = new();

        public Lesson Now { get; private set; }
        /// <summary>What Tabi calls out about a guardian right now, as a text key. Nothing waits for it.</summary>
        public string Tip { get; private set; }
        /// <summary>The lesson that was just learned, for a moment of praise.</summary>
        public string Learned { get; private set; }
        /// <summary>The world waits until the card has been read.</summary>
        public bool Reading { get; private set; }
        /// <summary>The world waits for the right button.</summary>
        public bool Holding { get; private set; }
        public bool Frozen => Reading || Holding; public float Progress { get; private set; }
        /// <summary>The colours already used in the lesson about the three strokes, as bits.</summary>
        public int Tried { get; private set; }
        /// <summary>True once after something was learned, so that it can be saved.</summary>
        public bool News; string about; int t, done, pause = 20, praise, clock, tipT, calm; float walked, turned, surfed, lastYaw; Vector3 lastPos;

        public bool Knows(string id) => known.Contains(id);
        /// <summary>Still to be taught, and not put off for a while.</summary>
        bool Due(string id) => !Knows(id) && !(later.TryGetValue(id, out int at) && clock < at);
        bool Ready => Array.TrueForAll(Basics, Knows);

        public Teacher(List<string> alreadyKnown, IList<string> lostTo)
        {
            known = alreadyKnown; falls = lostTo; bool Hit(SimEvent e) => e.Kind == EventKind.StrikeHit; bool Any(InputFrame i) => i.R || i.Y || i.B; bool Brush(SimEvent e, Pigment p) => e.Kind == EventKind.StrikeActive && e.Pigment == p;
            Site Near(Battle b, Chapter c, Func<Site, bool> which, float far) { if (c != null) foreach (var s in c.Sites) if (which(s) && s.Thirsty && Flat(s.Pos - b.Hero.Pos) < far) return s; return null; }
            float Painted(Battle b, Chapter c, string kind) { foreach (var s in c.Sites) if (s.Def.kind == kind && (s.State == SiteState.Done && t > 1 && s.Hold >= 1 && Flat(s.Pos - b.Hero.Pos) < 9 || s.Thirsty && s.Right && s.Hold > .3f)) return 1; return 0; }
            Lesson Easel(string kind) => new() { Id = kind, Here = true, When = (b, c) => Near(b, c, s => s.Def.kind == kind, 18) != null, Measure = (b, c) => Painted(b, c, kind) };
            Lesson Trace(string id, string quest) => new() { Id = id, Told = true, Here = true, When = (b, c) => c is { Arrived: true, Ready: false, Active: null, Done: 0 } && c.Def.quest == quest };
            Lessons = new[]
            {
                new Lesson { Id = "move", When = (b, c) => true, Measure = (b, c) => Mathf.Min(1, walked / 7) * .5f + Mathf.Min(1, turned / 60) * .5f },
                new Lesson { Id = "strokes", When = (b, c) => Foes(b, 7) > 0, Measure = (b, c) => ((Tried & 1) + (Tried >> 1 & 1) + (Tried >> 2 & 1)) / 3f },
                new Lesson { Id = "dodge", When = (b, c) => Incoming(b), Moment = (b, c) => Threat(b), Press = i => i.Dodge, Count = (e, b) => e.Kind == EventKind.PerfectDodge },
                new Lesson { Id = "black", When = (b, c) => b.Hero.Ink > 60 && b.Tick - b.Hero.Evaded > 12 && b.Hero.Mode is HeroMode.Free or HeroMode.Dodge, Moment = (b, c) => b.Hero.Ink > 0 && b.Hero.Mode is HeroMode.Free or HeroMode.Dodge, Press = Any, Count = (e, b) => Brush(e, Pigment.K) },
                Trace("smoke", "banner"), Trace("veins", "well"), Trace("petals", "tree"), Easel("banner"), Easel("well"), Easel("tree"),
                new Lesson { Id = "find", Told = true, Here = true, When = (b, c) => Near(b, c, s => s.Find, 14) != null },
                new Lesson { Id = "mix", When = (b, c) => b.Hero.Tier > 1 && Foes(b, 9) > 4, Count = (e, b) => Hit(e) && e.Pigment.Tier() == 2 },
                new Lesson { Id = "third", When = (b, c) => b.Hero.Tier > 2 && Foes(b, 9) > 4, Count = (e, b) => Hit(e) && e.Pigment.Tier() == 3 },
                new Lesson { Id = "goddess", When = (b, c) => b.Hero.White >= b.Data.Hero.whiteMax && b.Hero.Divine == 0 && b.Hero.Grounded && Foes(b, 12) > 4, Count = (e, b) => e.Kind == EventKind.Ascend },
                new Lesson { Id = "jump", When = (b, c) => Foes(b, 6) > 3, Count = (e, b) => e.Kind == EventKind.StrikeActive && e.Strike.id.StartsWith("Air") },
                new Lesson { Id = "air", When = (b, c) => b.Data.Gift.Wings > 0 && Foes(b, 6) > 3, Count = (e, b) => e.Kind == EventKind.StrikeActive && b.Hero.Climb > 0 },
                new Lesson { Id = "ink", Told = true, When = (b, c) => Array.Exists(b.Hero.Buff, x => x > 0) && b.Kills > 25 },
                new Lesson { Id = "white", When = (b, c) => b.Hero.White > 0 && (Foes(b, 9) > 5 || b.Hero.Hp < b.Hero.MaxHp * .4f && Foes(b, 9) > 1), Count = (e, b) => Brush(e, Pigment.W) },
                new Lesson { Id = "harmony", When = (b, c) => b.Hero.White == 0 && Foes(b, 9) > 7 && b.Kills > 40, Count = (e, b) => e.Kind == EventKind.WhiteGained },
                new Lesson { Id = "surf", When = (b, c) => c is { Arrived: true, Active: null } && Foes(b, 14) == 0, Measure = (b, c) => surfed / 60 },
            };
            black = Array.Find(Lessons, l => l.Id == "black");
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        static int Foes(Battle b, float far) { int n = 0; for (int k = 0; k < b.Count; k++) if (Battle.Hittable(b.Agents[k]) && Flat(b.Agents[k].Pos - b.Hero.Pos) < far) n++; return n; }
        /// <summary>A blow that lands in the next moment: pressing dodge now is a perfect dodge.</summary>
        static bool Threat(Battle b) { if (b.Hero.Safe > 0 || b.Hero.Dodges == 0 || !b.Hero.Grounded || b.Hero.Mode is not (HeroMode.Free or HeroMode.Strike)) return false; foreach (var x in b.Threats) if (x.Sure && x.Left is > 0 and <= 3 && !x.Low) return true; return false; }

        /// <summary>A blow is on its way: time enough to read about it and then meet it.</summary>
        static bool Incoming(Battle b) { if (b.Hero.Safe > 0 || b.Hero.Dodges == 0 || !b.Hero.Grounded) return false; foreach (var x in b.Threats) if (x.Sure && x.Left is > 10 and < 80 && !x.Low) return true; return false; }

        /// <summary>The card was read. Now it is the player's turn.</summary>
        public void Read()
        {
            if (!Reading) return; Reading = false; if (Now.Told) { Learn(Now.Id, false); return; } t = done = Tried = 0; walked = turned = surfed = 0;
        }

        /// <summary>While the world waits for a button: true once the right one was used. Only that input may then reach the battle.</summary>
        public bool Offer(in InputFrame i) { if (!Holding || !Now.Press(i)) return false; Holding = false; calm = 45; return true; }

        /// <summary>Call after every step of battle and chapter. True when it changed something in them that a replay could not know.</summary>
        public bool Step(Battle b, Chapter c)
        {
            clock++; var h = b.Hero; walked += Flat(h.Pos - lastPos) is var m && m < 1 ? m : 0; lastPos = h.Pos; turned += Mathf.Abs(Mathf.DeltaAngle(lastYaw, b.CameraYaw)); lastYaw = b.CameraYaw; if (h.Mode == HeroMode.Surf) surfed++; if (calm > 0) calm--;
            bool polite = !Ready, hold = !Knows("move"), changed = b.Peaceful != polite || c != null && c.Wait != hold; b.Peaceful = polite; if (c != null) c.Wait = hold; if (!Knows("black") && b.Boss == null && h.Hp < h.MaxHp * .5f && h.Mode != HeroMode.Dead) { h.Hp = h.MaxHp * .5f; changed = true; }
            if (praise > 0 && --praise == 0) Learned = null; if (Frozen || h.Mode == HeroMode.Dead) return changed;
            if (b.Boss is { Dead: false } boss) { if (Now != null) { later[Now.Id] = clock + 300; Now = null; } if (boss.Dying) { Tip = null; tipT = 0; } else if (tipT > 0) { if (boss.Advice != about) tipT = Mathf.Min(tipT, 150); if (--tipT == 0) { Tip = null; pause = Rest; } } else if (pause > 0) pause--; else Advise(b, boss); return changed; }
            Tip = null; tipT = 0; if (c is { Finished: true }) { Now = null; return changed; }      // the way on opens in a moment
            bool urgent = Ready && (Due("dodge") && Now?.Id != "dodge" && Incoming(b) || Due("black") && Now?.Id != "black" && black.When(b, c)), here = false; if (Ready && !urgent) foreach (var l in Lessons) here |= l.Here && Now != l && Due(l.Id) && l.When(b, c);
            if ((urgent || here) && Now is { Here: false } && (Now.Moment == null || here && b.Hero.Ink == 0 && Foes(b, 9) == 0)) { later[Now.Id] = clock + 300; Now = null; pause = 0; }      // a blow or a place does not wait for the end of another lesson
            if (Now != null) { Progressing(b, c); return changed; } if (pause > 0) { pause--; if (!urgent && !here) return changed; }
            foreach (var l in Lessons)
            {
                if (!Due(l.Id) || (urgent || here) && !l.Here && l.Moment == null || polite && Array.IndexOf(Basics, l.Id) < 0 || !l.When(b, c)) continue;
                Now = l; Progress = 0; Reading = true; Learned = null; praise = 0; if (!read.Add(l.Id) && !l.Told) Read(); break;      // the card opens once; after that a reminder is enough
            }
            return changed;
        }

        void Progressing(Battle b, Chapter c)
        {
            t++; foreach (var e in b.Events) if (e.Kind == EventKind.StrikeHit && b.Hero.Base.Primary()) Tried |= 1 << (b.Hero.Base.Digit() - 1);
            if (Now.Measure != null) Progress = Mathf.Clamp01(Now.Measure(b, c)); else { foreach (var e in b.Events) if (Now.Count(e, b)) done++; Progress = Mathf.Clamp01(done / (float)Now.Times); }
            if (Progress >= 1) { Learn(Now.Id, true); return; } if (Now.Moment != null && calm == 0 && Now.Moment(b, c)) { Holding = true; return; }
            bool stays = Array.IndexOf(Basics, Now.Id) >= 0 || Now.Here && Now.When(b, c); if (!stays && t > (Now.Id == "dodge" ? 900 : Now.Id == "black" ? 150 : Patience)) { later[Now.Id] = clock + (Now.Moment != null ? 60 : Again); Now = null; pause = 30; }
        }

        void Learn(string id, bool well) { known.Add(id); News = true; if (well) { Learned = id; praise = 70; } Now = null; pause = Array.IndexOf(Basics, id) >= 0 ? 50 : id == "dodge" ? 60 : Gap; }

        /// <summary>Hints about a guardian: what it is doing now, the first time it does it; what has hurt her twice; and all of it again for someone who fell to it before.</summary>
        void Advise(Battle b, Boss boss)
        {
            foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt && boss.Move is { damage: > 0 }) { string key = "tip." + boss.Id + "." + boss.Doing; pain[key] = pain.TryGetValue(key, out int n) ? n + 1 : 1; if (pain[key] == 2 && Say(key, boss)) return; }
            if (boss.Advice is not { } now) return; string id = "tip." + boss.Id + "." + now; if (!Knows(id) || falls.Contains(boss.Id)) Say(id, boss);
        }

        bool Say(string key, Boss boss) { if (!told.Add(key)) return false; if (!Knows(key)) { known.Add(key); News = true; } Tip = key; tipT = TipTicks; about = boss.Advice; return true; }

        /// <summary>The player knows this already.</summary>
        public void Skip() { Reading = Holding = false; if (Now != null) Learn(Now.Id, false); }
    }
}
