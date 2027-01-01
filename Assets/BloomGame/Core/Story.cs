using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// What both halves of the prologue are made of: a closed map, short scenes in which she acts by herself, what Tabi says, and what may be pressed.
    /// It only holds what has happened. A line of Tabi waits in Lines until Heard; Cues are what happened in this tick, for pictures and sound.
    /// </summary>
    public abstract class Story
    {
        protected const float Walk = .24f;
        public readonly Plan Plan; public readonly Queue<string> Lines = new(); public readonly List<string> Cues = new();
        public int T, SceneT; public string Scene = "", Hint = ""; protected Vector3 goal; protected float face; protected bool going, looks; int mend; readonly HashSet<string> said = new();
        protected Story(Plan p) => Plan = p;

        public bool Busy => Scene != "";
        public Vector3 this[string mark] => Array.Find(Plan.Def.marks, m => m.id == mark).Pos;
        /// <summary>The line on screen has been read, or its time is over.</summary>
        public void Heard() { if (Lines.Count > 0) Lines.Dequeue(); }

        /// <summary>What the player pressed, as far as this moment allows it.</summary>
        public abstract InputFrame Filter(InputFrame i, Battle b);
        /// <summary>Once after every step of the battle.</summary>
        public abstract void Step(Battle b);
        protected abstract void Act(Battle b);

        /// <summary>Runs a scene to its end at once. What it changes in the world stays the same.</summary>
        public void Skip(Battle b) { Cues.Clear(); string s = Scene; for (int n = 0; n < 6000 && Scene == s && s != ""; n++) { Lines.Clear(); SceneT++; Act(b); if (going) { b.Hero.Pos = goal; going = false; } } Lines.Clear(); }

        /// <summary>In a scene she acts by herself.</summary>
        protected InputFrame Led(in InputFrame i, Battle b) { var f = new InputFrame { CameraYaw = i.CameraYaw }; if (!going) return f; var to = goal - b.Hero.Pos; to.y = 0; if (to.magnitude < .12f) going = false; else f.Move = to.normalized * Mathf.Min(Walk, to.magnitude); return f; }
        protected void Turn(Hero h) { if (looks) h.Yaw = Mathf.MoveTowardsAngle(h.Yaw, face, 4); }

        protected static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        protected static bool Near(Battle b, Vector3 at, float d) => Flat(at - b.Hero.Pos).magnitude < d;
        protected void Say(params string[] lines) { foreach (var l in lines) Lines.Enqueue("intro." + l); }
        /// <summary>The same, but never twice.</summary>
        protected bool Once(params string[] lines) { bool any = false; foreach (var l in lines) if (said.Add(l)) { Say(l); any = true; } return any; }
        protected void Cue(string c) => Cues.Add(c);
        protected void End() { Scene = ""; Cue("end"); }
        protected void Begin(string scene, Battle b, bool hush = true) { Scene = scene; SceneT = 0; going = looks = false; Hint = ""; if (hush) Lines.Clear(); b.Hero.Rest(); Cue("scene"); }

        protected bool At(int t) => SceneT == t;
        /// <summary>Holds a scene at this moment until everything has been said.</summary>
        protected bool Hold(int t) { if (SceneT != t || Lines.Count == 0) return false; SceneT--; return true; }
        protected void Go(Vector3 to) { goal = to; goal.y = 0; going = true; looks = false; }
        protected void Look(Battle b, Vector3 at) { looks = true; face = Hero.YawOf(Flat(at - b.Hero.Pos)); }

        /// <summary>Nobody is beaten here: whatever hurts is mended, as soon as the drops have reached her.</summary>
        protected void Mend(Battle b) { foreach (var e in b.Events) if (e.Kind == EventKind.HeroHurt) mend = 100; if (mend == 52) Cue("mend"); if (mend > 0 && --mend == 0) b.Hero.Heal(b.Hero.MaxHp); }

        /// <summary>The forest is dense: whoever leaves the ground that is open to her is back on it. Shut: roads that are closed, as bits.</summary>
        protected Vector3 Keep(Vector3 at, int shut) { float R(float x, float z) => Plan.Room(new Vector2(at.x + x, at.z + z), shut); float o = R(0, 0); if (o <= 0) return at; var g = new Vector3(R(.2f, 0) - R(-.2f, 0), 0, R(0, .2f) - R(0, -.2f)); return g.sqrMagnitude < 1e-6f ? at : at - g.normalized * o; }
    }
}
