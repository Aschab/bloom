using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>What would help against a guardian right now, for whoever plays by itself. Near: how close to go. Press: with which colour, or any. Ride: on the brush. Hold: be there and do not strike. Now: strike in this very moment. Leap: from the air. Face: the way the stroke has to go.</summary>
    public struct Aid { public bool Any, Ride, Hold, Now, Leap; public Vector3 At, Face; public float Near; public Pigment Press; }

    /// <summary>
    /// The Blight: a black shell nothing gets through. Every guardian lives with it in its own way, and that way is how it comes off.
    /// Discovery and execution: it is sealed, and only its own riddle takes the shell away. Exploitation: it lies open for a few seconds and every stroke counts many times. Transformation: the shell grows back, and the riddle has changed.
    /// </summary>
    public abstract partial class Boss
    {
        public const float Thin = .36f, Rind = .10f, Last = .25f, Riposte = .05f; public const int Growth = 80;      // Thin: from here on it shows golden cracks. Rind: strokes alone never get below this. Last: what the first opening leaves of its strength
        public float Shell; public int Bare, Growing, Round, Stuck, Volley; int flurry; float echo; Pigment hue;      // Bare: ticks it still lies open. Round: how often it did. Stuck: ticks since something worked. Volley: small hits in this opening
        public bool Shelled => Def.window > 0;
        public bool Sealed => Shelled && Bare == 0 && Growing == 0 && !Dying && !Dead;
        /// <summary>0 while the shell is thick, towards 1 when the next blow may break it.</summary>
        public float Cracks => Sealed ? Mathf.Clamp01(1 - Shell / Thin) : 0;
        public float Window => Bare / (float)Mathf.Max(1, GameData.Ticks(Def.window * 1000));

        // ------------------------------------------------------------ what a guardian decides
        /// <summary>A stroke on the shell itself. Gives back how much of it dissolves: usually nothing.</summary>
        protected virtual float Probe(Battle b, Pigment tint, Pigment pressed, int part) => 0;
        /// <summary>A soldier was thrown against it. His own army always does a little.</summary>
        public virtual void Pelt(Battle b, ref Agent a) => Crack(b, .006f, a.Tint, a.Pos, false);
        /// <summary>A soldier was beaten, came down after a flight, arrived where the guardian sent him, or blew up.</summary>
        public virtual void Felled(Battle b, in Agent a) { }
        public virtual void Landed(Battle b, ref Agent a) { }
        public virtual void Joined(Battle b, ref Agent a) { }
        public virtual void Blasted(Battle b, Vector3 at, float radius, Pigment tint) { }
        /// <summary>One of its attacks was dodged at the last moment.</summary>
        protected virtual void Dodged(Battle b, Hazard h) { }
        /// <summary>It lies open now: whatever fed it lets go.</summary>
        protected virtual void Opened(Battle b) { }
        /// <summary>It has closed again and begins the next form of its riddle.</summary>
        protected virtual void Turned(Battle b) { }
        public virtual Aid Help(Battle b) => default;

        // ------------------------------------------------------------ the shell
        void Knock(Battle b, Pigment tint, Pigment pressed, int part)
        {
            var at = part >= 0 && part < Body.Count ? (Vector3)Body[part] : Pos + Vector3.up; float soft = Sealed && tint != Pigment.None ? Probe(b, tint, pressed, part) : 0; if (Bare > 0) return; if (soft > 0) Crack(b, soft, tint, at, false); else if (pressed != Pigment.None) Thud(b, tint, at);
        }
        protected void Thud(Battle b, Pigment tint, Vector3 at) => b.Emit(EventKind.Blight, tint, at, foe: Id, size: Shell);

        /// <summary>Some of the shell is gone. Right: this is how it is done, and only this opens it.</summary>
        protected void Crack(Battle b, float amount, Pigment tint, Vector3 at, bool right = true)
        {
            if (!Sealed || amount <= 0) return; float was = Shell; Shell = right ? Mathf.Max(0, Shell - amount) : Mathf.Min(Shell, Mathf.Max(Rind, Shell - amount)); if (right) Stuck = 0; if (Shell < .004f) Shell = 0;
            b.Emit(EventKind.Blight, tint, at, size: Shell, count: right ? 2 : 1, foe: Id); if (Shell == 0) Burst(b, tint); else if (was > Thin && Shell <= Thin) b.Emit(EventKind.Blight, tint, Pos, size: Shell, count: 3, foe: Id);
        }

        /// <summary>It is fed: the shell grows thicker again.</summary>
        protected void Supply(float amount) { if (Sealed) Shell = Mathf.Min(1, Shell + amount); }

        /// <summary>The shell bursts. Everyone around is thrown off their feet, and for a few seconds nobody gets in the way.</summary>
        void Burst(Battle b, Pigment tint)
        {
            Bare = GameData.Ticks(Def.window * 1000); Reeling = Broken = Volley = flurry = Stuck = 0; hue = tint; Tint = tint; Move = null; main = null; T = 0; b.Hazards.Clear(); Hush(); Opened(b); b.Disband(); b.Storm(Pos, 24, tint); b.Hero.Refresh(); b.Hero.Kindled(.25f); b.Emit(EventKind.Blight, tint, Pos, count: 4, foe: Id);
        }

        /// <summary>Every stroke goes on hitting: the more colours it is made of and the more kinds of ink she carries, the longer.</summary>
        void Unleash(Battle b, float dmg, Pigment tint, Pigment pressed)
        {
            if (tint != Pigment.None) hue = tint; int tier = tint == Pigment.W ? 4 : Mathf.Max(1, tint.Tier()); if (pressed != Pigment.None) { echo = dmg * .07f; flurry = Mathf.Min(64, flurry + 6 + 3 * tier + b.Hero.Colours); } Lose(b, dmg, tint, pressed == Pigment.None ? 0 : tier > 1 ? 2 : 1);
        }

        void Revel(Battle b)
        {
            Rest(b); if (--Bare <= 0) { Close(b); return; } if (flurry <= 0 || flurry < 24 && Bare % 2 == 0) return;
            flurry--; Volley++; b.Combo++; b.ComboT = 150; var p = Body.Count > 0 ? Body[rng.Range(0, Body.Count)] : new Vector4(Pos.x, 1, Pos.z, 1); var at = (Vector3)p + new Vector3(rng.Range(-.7f, .7f), rng.Range(-.4f, .8f), rng.Range(-.7f, .7f)) * p.w; b.Emit(EventKind.Flurry, hue, at, count: Volley);
            if (Volley % 30 == 0) b.Fountain(Pos, 8.5f, hue); Hp = Mathf.Max(Round == 0 ? Def.hp * Last : 0, Hp - echo); if (Hp <= 0) { Tint = hue; Fall(b); }
        }

        void Close(Battle b)
        {
            Bare = 0; Round++; Phase = Mathf.Min(Round, Def.patterns.Length - 1); at = 0; Growing = Growth; Shell = 0; flurry = 0; Turned(b); b.Emit(EventKind.Blight, Pigment.K, Pos, count: 5, foe: Id); var ring = Lay(b, Zone.Ring, Pos, 0, 2, 1.2f, 40, Growth, 46, true); ring.EndSize = 17;
        }
        void Regrow(Battle b) { Growing--; Shell = 1 - Growing / (float)Growth; if (Growing == 0) { Shell = 1; Finish(30); } }

        protected static Pigment Primary(ref Rng r) => Pigments.Primaries[r.Range(0, 3)];
        /// <summary>Whether a stroke of this tick covers a place.</summary>
        protected static bool Reached(Battle b, Vector3 at, float radius) => Battle.Covers(b.Hero, at, radius);
        protected static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        protected static readonly Pigment[] Mixtures = { Pigment.O, Pigment.G, Pigment.P };
    }
}
