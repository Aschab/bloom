using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>What a guardian can do with an army, and what the player can do with it to a guardian: soldiers who carry Blight, who are sent somewhere, who are thrown, who change sides.</summary>
    public sealed partial class Battle
    {
        public const byte Guards = 100; public const float Tough = 1.5f;      // groups from here to 199 belong to a guardian, and those soldiers stand more
        /// <summary>A wave takes him along and drops him further on. It does not hurt him.</summary>
        public void Carry(ref Agent a, Vector3 way) { Toss(ref a, way * 9 + Vector3.up * 4.5f); a.Bodies = 0; }

        /// <summary>The guardian lies open: her strokes come faster and reach further, and nobody interrupts.</summary>
        public bool Wild => Boss is { Bare: > 0 };

        /// <summary>Whether the stroke that comes down now covers a place on the ground or in the air, over its whole swing.</summary>
        public static bool Covers(Hero h, Vector3 at, float radius) => h.Strike != null && h.Mode == HeroMode.Strike && Touches(h, at, radius, 1, h.Strike.sweep);

        /// <summary>Soldiers of a guardian's own, black with Blight or not.</summary>
        public void Muster(string who, Vector3 at, float yaw, int n, byte group, bool black = true, int files = 5)
        {
            int from = Count; SpawnBlock(Keep(Flat(at), 0), yaw, who + " " + n, group, false, files); for (int k = from; k < Count; k++) { Agents[k].Black = black; Agents[k].Hp *= Tough; Agents[k].Cool = 90 + (int)(Agents[k].Phase * 120); Emit(EventKind.Summon, Pigment.None, Agents[k].Pos, count: -1); }
        }

        /// <summary>The nearest soldiers of the roaming army answer a guardian. Returns how many.</summary>
        public int Gather(Vector3 at, float within, int n, byte group)
        {
            int got = 0; for (; got < n; got++)
            {
                int best = -1; float near = within * within; for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (a.Group != 0 || a.Asleep || !Hittable(a) || Def(a).Cost > 1 || a.State is AgentState.Air or AgentState.Down) continue; float m = Flat(a.Pos - at).sqrMagnitude; if (m < near) { near = m; best = k; } }
                if (best < 0) break; ref var x = ref Agents[best]; x.Group = group; x.Black = true; x.Hp = Mathf.Max(x.Hp, Def(x).Hp * Tough); Emit(EventKind.Summon, Pigment.None, x.Pos, count: -1);
            }
            return got;
        }

        /// <summary>Sends a soldier somewhere. Errand: tell the guardian when he is there, and let nothing distract him.</summary>
        public static void Send(ref Agent a, Vector3 to, float pace = 1, bool errand = false, float near = 1) { to.y = 0; a.Lure = to; a.LureT = 12; a.Pace = pace; a.Errand = errand; a.Near = near; }

        /// <summary>He is gone without a trace: taken in by the guardian.</summary>
        public static void Vanish(ref Agent a) { a.Hp = 0; Set(ref a, AgentState.Dead); }

        /// <summary>He is beaten by something other than her brush.</summary>
        public void Fell(ref Agent a, Pigment tint, Vector3 dir) { if (!Hittable(a)) return; if (tint is Pigment.None or Pigment.K) tint = Pigment.R; Hurt(ref a, 9999, 999, Effect.Launch, dir, .8f, tint, a.Pos - dir, true); }

        /// <summary>He changes sides: he keeps the colour that turned him and runs at his master.</summary>
        public void Turn(ref Agent a, Pigment tint) { a.Ally = true; a.Black = false; a.Tint = tint; a.Daze = a.Root = 0; a.Pos.y = 0; a.T = 0; a.State = AgentState.March; Emit(EventKind.Touch, tint, a.Pos, Vector3.up, size: 1, count: a.Type); }

        /// <summary>Everyone near is thrown high into the air, and lies there for a while.</summary>
        public void Storm(Vector3 at, float radius, Pigment tint)
        {
            for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (!Hittable(a) || a.Asleep) continue; var o = Flat(a.Pos - at); float m = o.magnitude; if (m > radius) continue; a.Tint = tint; a.Flash = 8; a.Daze = 260; if (Def(a).Cost > 1) { Set(ref a, AgentState.Stagger); continue; } float near = 1 - m / radius; Toss(ref a, (m > .1f ? o / m : Hero.Dir(k * 37)) * (5 + 7 * near) + Vector3.up * (8 + 7 * near)); }
        }

        /// <summary>Colour spouts out of an open guardian and takes the soldiers around with it.</summary>
        public void Fountain(Vector3 at, float radius, Pigment tint)
        {
            Emit(EventKind.Blast, tint, Flat(at), size: radius); int hits = 0; for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (!Hittable(a)) continue; var o = Flat(a.Pos - at); if (o.magnitude > radius) continue; hits++; Hurt(ref a, 130, 90, Effect.Lift, o.sqrMagnitude > .01f ? o.normalized : Hero.Forward, .9f, tint, at, true); }
            if (hits > 0) { Combo += hits; ComboT = 150; }
        }

        /// <summary>A guardian's own soldiers become part of the roaming army.</summary>
        public void Disband() { for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (a.Group is < Guards or >= 200) continue; a.Group = 0; a.Black = a.Errand = false; a.LureT = 0; } }

        /// <summary>Walks where he was sent. False when he has no orders.</summary>
        bool Sent(ref Agent a, int index, EnemyDef d, float want)
        {
            if (a.LureT <= 0) return false; a.LureT--; var way = Flat(a.Lure - a.Pos); float far = way.magnitude; if (far < a.Near) { a.Vel = Vector3.MoveTowards(a.Vel, Vector3.zero, .8f); a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, want, 5); if ((a.Errand || a.Ally) && Boss != null) { Boss.Joined(this, ref a); if (a.State == AgentState.Dead) return true; } }
            else { a.Vel = Vector3.MoveTowards(a.Vel, way / far * Mathf.Min(d.Speed * a.Pace, far * 4), 1.1f); a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, Hero.YawOf(way), 9); }
            if (Banks != null && !d.Swims) a.Vel = Banks.Along(a.Pos, a.Vel); a.Pos += a.Vel / 60; if (!a.Ally) Separate(ref a, index, d); a.State = Flat(a.Vel).magnitude > .9f ? AgentState.March : AgentState.Wait; return true;
        }

        /// <summary>A soldier in flight meets the guardian: he was thrown at his own master.</summary>
        void Meet(ref Agent a)
        {
            if (Boss is not { Dying: false, Dead: false }) return; foreach (var p in Boss.Body) if ((a.Pos + Vector3.up - (Vector3)p).sqrMagnitude < (p.w + .7f) * (p.w + .7f)) { var out_ = Flat(a.Pos - (Vector3)p).normalized; Emit(EventKind.BodyHit, a.Tint, a.Pos + Vector3.up); a.Bodies = 0; a.Vel = out_ * 4 + Vector3.up * 3; if (Boss.Bare > 0) Boss.Hurt(this, Data.Crowd.bodyHit * 2, 0, a.Tint); else Boss.Pelt(this, ref a); return; }
        }
    }
}
