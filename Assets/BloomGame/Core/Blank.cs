using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum Leaf : byte { Arrive, Thirds, Gather, Doll, Tale, Done }

    /// <summary>
    /// The second half of the prologue: a page that is still empty. Tabi brings back what else she has forgotten: the colours out of three strokes, what the awakened leave behind, and how to meet every kind of blow.
    /// What she remembers gives the page one of its colours back. At the end he tells her what has happened to the world.
    /// </summary>
    public sealed class Blank : Story
    {
        public const int Needed = 3, Crowd = 9; public const byte Group = 70; const float Inner = 15;
        public Leaf Leaf { get; private set; } public Daruma Doll { get; private set; } public int Lights;      // Lights: what has come back so far, as bits
        public readonly List<Pigment> Found = new(6);      // the third colours she has struck with
        public float Seen; int lesson = -1, tries, since, spoke, lull, opened; const int Listen = 160;      // Listen: how long the doll waits while Tabi explains its next blow
         bool told, open; Pigment last;

        public Blank(Plan p) : base(p) { }
        /// <summary>Goes on where it was left.</summary>
        public void Load(Leaf at, Battle b) { Leaf = at; Lights = at switch { Leaf.Arrive or Leaf.Thirds => 0, Leaf.Gather => 1, Leaf.Doll => 3, _ => 7 }; if (at > Leaf.Arrive) b.Hero.Pos = Centre + Vector3.back * 9; }
        public void Equip(Battle b) { b.Hero.Palette = 7; b.Hero.Grip = 1; b.Hero.Tier = Leaf == Leaf.Arrive ? 2 : 3; b.Peaceful = Leaf < Leaf.Gather; }
        public Vector3 Centre => this["centre"];

        void To(Leaf l, Battle b) { Leaf = l; T = 0; Hint = ""; told = false; Equip(b); Cue("leaf"); Cue("save"); }
        void Return(int k) { if ((Lights >> k & 1) != 0) return; Lights |= 1 << k; Cue("light " + k); }

        public override InputFrame Filter(InputFrame i, Battle b) { if (Busy) return Led(i, b); i.Goddess = false; return i; }

        public override void Step(Battle b)
        {
            Cues.Clear(); T++; var h = b.Hero; h.Hp = Mathf.Max(h.Hp, h.MaxHp * .35f); if (Busy) { SceneT++; Act(b); Turn(h); h.Pos = Keep(h.Pos, 0); return; } h.Pos = Keep(h.Pos, 0); Mend(b);
            switch (Leaf)
            {
                case Leaf.Arrive: if (T == 1) Begin("arrive", b); else { Hint = T > 500 && h.Vel.sqrMagnitude < .5f ? "move" : ""; if (Near(b, Centre, 11)) To(Leaf.Thirds, b); } break;
                case Leaf.Thirds: Thirds(b); break;
                case Leaf.Gather: Gather(b); break;
                case Leaf.Doll: if (Doll == null) Begin("doll", b); else Teach(b); break;      // both also begin here when the game goes on from a save
                case Leaf.Tale: Begin("tale", b); break;
            }
        }

        // ------------------------------------------------------------ colours out of three strokes
        void Thirds(Battle b)
        {
            if (T == 10) Say("third.01", "third.02"); if (!told && T > 60 && Lines.Count == 0) { told = true; Say("third.03"); Fill(b, 0); Cue("drawn"); } if (!told) return;
            foreach (var e in b.Events) if (e.Kind == EventKind.StrikeHit && e.Pigment.Tier() == 3 && !Found.Contains(e.Pigment) && Found.Count < 6) { Found.Add(e.Pigment); Cue("found " + e.Pigment); if (Found.Count == 1) Once("third.04"); }
            Hint = Found.Count < Needed ? "third" : ""; if (Found.Count < Needed) { Refill(b, Crowd); return; } if (T > 0) { Once("third.05"); Return(0); To(Leaf.Gather, b); }
        }
        public string Count => Leaf == Leaf.Thirds ? $"{Mathf.Min(Needed, Found.Count)} / {Needed}" : Leaf == Leaf.Gather && told ? $"{Mathf.Min(Needed, Kinds)} / {Needed}" : "";

        // ------------------------------------------------------------ what they leave behind
        /// <summary>How many colours of ink work on her at once. The best she has had counts.</summary>
        public int Kinds { get; private set; }
        void Gather(Battle b)
        {
            if (T == 60) Say("ink.01", "ink.02", "ink.03", "ink.04"); if (!told && T > 90 && Lines.Count == 0) { told = true; Fill(b, 1); Cue("drawn"); } if (!told) { Kinds = 0; return; }
            int n = 0; foreach (int x in b.Hero.Buff) if (x > 0) n++; if (n > Kinds) { Kinds = n; Cue("kind " + n); if (n == 1) Once("ink.05"); }
            Hint = Kinds < Needed ? "gather" : ""; if (Kinds < Needed) { Refill(b, Crowd + 3); return; } if (!Once("ink.06") && Lines.Count == 0) { Return(1); b.Disband(); To(Leaf.Doll, b); Begin("doll", b); }
        }

        void Refill(Battle b, int least) { if (b.Left(Group) >= 4 || ++lull < 50) return; lull = 0; Fill(b, Leaf == Leaf.Gather ? 1 : 0, least); Cue("drawn"); }
        /// <summary>Soldiers that are still only outlines rise out of the paper around the middle.</summary>
        void Fill(Battle b, int round, int n = Crowd) { for (int k = 0; k < 3; k++) { float a = 60 + k * 120 + round * 40 + T; var at = Centre + Hero.Dir(a) * 6.5f; if (Flat(at - b.Hero.Pos).magnitude < 4) at = Centre + Hero.Dir(a + 180) * 7; b.SpawnBlock(at, Hero.YawOf(b.Hero.Pos - at), "Ashigaru " + n / 3, Group, false); } }

        // ------------------------------------------------------------ every kind of blow
        /// <summary>The blow it shows now, as its place in Daruma.Steps, and how it can be met. The hint says it, Tabi explains it once.</summary>
        static readonly string[] advice = { "meet", "dodge2", "leave", "leap", "orb", "orb2", "orb3" };

        void Teach(Battle b)
        {
            var d = Doll; b.Hero.Forgive(); if (d.Dead) { if (d.Fallen > 150 && b.Curtain == 0) { Return(2); To(Leaf.Tale, b); Begin("tale", b); } return; } if (d.Dying) { Hint = ""; return; }
            if (d.Teaching && d.Lesson != lesson && !d.Resting) { lesson = d.Lesson; tries = 0; since = spoke = T; Lines.Clear(); if (lesson == 1) Once("doll.crack"); Once("doll." + advice[lesson]); } if (Lines.Count > 1 && T - since < 480) spoke = T; if (Lines.Count > 0 && T - spoke < Listen) d.Hush = 12; if (d.Tries > tries) { tries = d.Tries; if (tries == 2) Once("again." + advice[Mathf.Min(lesson, advice.Length - 1)]); }
            foreach (var e in b.Events) switch (e.Kind)
                {
                    case EventKind.Blight when e.Count == 4: opened++; if (opened == 1) { Lines.Clear(); Once("doll.open"); } break;
                    case EventKind.Blight when e.Count == 5 && opened == 1: Once("doll.close", "doll.mixed"); break;
                    case EventKind.Spite when Lines.Count == 0: Once("doll.spite"); break;
                }
            open = d.Bare > 0; Hint = open ? "all" : d.Teaching && lesson >= 0 ? d.Orb is { } t ? "orb " + Pigments.Of(t.Mask).Recipe() : lesson < 4 && !d.Resting ? b.Hero.Ink > 0 ? "black" : advice[lesson] : "" : b.Hero.Ink > 0 ? "black" : d.Orb is { } u ? "orb " + Pigments.Of(u.Mask).Recipe() : "";
        }

        protected override void Act(Battle b)
        {
            switch (Scene)
            {
                case "arrive": if (At(1)) { Cue("page"); Go(b.Hero.Pos + Vector3.forward * 4); } if (At(110)) Say("arrive.01", "arrive.02", "arrive.03"); if (Hold(200)) return; if (At(230)) End(); break;
                case "doll":
                    if (At(1)) { Go(Centre + Vector3.back * 8); Cue("dark"); } if (At(2) && going && T < 400) { SceneT--; return; } if (At(3)) { Look(b, Centre + Vector3.forward * 4); Say("doll.01"); } if (Hold(60)) return; if (At(70)) Cue("falls");
                    if (At(100)) { Doll = (Daruma)Boss.Make(Array.Find(b.Data.Bosses, x => x.id == "daruma"), Centre + Vector3.forward * 4, Plan.Seed); b.Boss = Doll; Cue("lands"); } if (Doll != null) Doll.Hush = 30; if (At(150)) Say("doll.02", "doll.03"); if (Hold(210)) return; if (At(230)) End(); break;
                case "tale":
                    if (At(1)) { Go(Centre + Vector3.back * 6); Cue("rest"); } if (At(2) && going && T < 400) { SceneT--; return; } if (At(3)) { Look(b, Centre + Vector3.forward * 30); Cue("sit"); } if (At(70)) Say("tale.01", "tale.02", "tale.03"); if (Hold(150)) return; if (At(151)) { Cue("rise"); Say("tale.04", "tale.05", "tale.06"); } if (Hold(240)) return; if (At(250)) { Cue("look"); Say("tale.07"); } if (Hold(330)) return; if (At(430)) { Scene = ""; To(Leaf.Done, b); } break;
            }
        }
    }
}
