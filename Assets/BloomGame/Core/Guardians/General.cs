using System;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Commands the Blight. Three companies of his army feed his shell: as long as one stands, he does. Beat a company and a third of the shell is gone; what they lose he orders anew.
    /// He calls them up one after the other, each on its own side of the field, and they stand there and feed him. Then they close ranks behind their parasols and march in a ring. At last he sends them at the player, and a company whose charge is dodged at the last moment runs into its own master.
    /// </summary>
    public sealed partial class General : Boss
    {
        public const int Walls = 6, Companies = 3, Strong = 10; public const float Cage = 7; const byte First = Battle.Guards + 1, Turncoats = Battle.Guards + 9;
        public readonly Pigment[] Wall = new Pigment[Walls]; public readonly float[] Hole = new float[Walls];      // 1: gone
        public Vector3 CageAt; public bool Caged, Inside; public float Speed; Vector3 from, to; int written;
        public readonly Vector3[] Stand = new Vector3[Companies]; public readonly int[] Men = new int[Companies]; readonly float[] due = new float[Companies]; readonly int[] gone = new int[Companies]; int calling; readonly bool[] here = new bool[Companies];      // due: how much of the shell hangs on this company
        public int Charging = -1; bool mustered; float ring, share; Vector3 start; float along;

        public General(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Yaw = 180;
        protected override float Leash => 22;
        protected override bool Ready(Battle b) => ToHero(b).magnitude < 15 && !Calling;
        /// <summary>The companies are not all there yet, and he has no time for her.</summary>
        public bool Calling => mustered && calling < Companies * Every; int Every => Round == 0 ? 130 : 40;
        public override int Spots(Spot[] into) { for (int k = 0; k < Companies; k++) into[k] = new Spot { Name = "company", Colour = Pigment.K, Fill = Men[k] / (float)Strong, Gone = !here[k] }; return Companies; }
        public override Aid Help(Battle b) { int best = -1; float near = 1e9f; for (int k = 0; k < Companies; k++) if (Men[k] > 0 && (Stand[k] - b.Hero.Pos).magnitude is var m && m < near) { near = m; best = k; } return new Aid { Any = best >= 0, At = best < 0 ? Pos : Stand[best], Near = 1.5f }; }

        // ------------------------------------------------------------ the companies
        Vector3 Slot(int k, int n)
        {
            if (Charging == k) { var f = Hero.Dir(main?.Yaw ?? Yaw); return start + f * (along - 1.6f * (n / 4)) + Hero.Dir((main?.Yaw ?? Yaw) + 90) * ((n % 4 - 1.5f) * 1.5f); }
            var o = Hero.Dir(ring + k * 120); return Pos + o * ((Phase == 1 ? 12 : 15.5f) + 1.5f * (n / 5)) + new Vector3(o.z, 0, -o.x) * ((n % 5 - 2) * 1.5f);
        }

        void Raise(Battle b, int k) { here[k] = true; due[k] = 1f / Companies; var o = Hero.Dir(ring + k * 120); b.Muster(Phase == 1 ? "Parasol" : "Ashigaru", Pos + o * (Phase == 1 ? 12.5f : 16), Hero.YawOf(o), Strong, (byte)(First + k)); Men[k] = Strong; }

        void Lead(Battle b)
        {
            if (Charging >= 0 && Move?.id != "charge") Charging = -1;      // something interrupted him, so nobody runs any more
            if (!mustered) { mustered = true; calling = 0; Array.Clear(here, 0, Companies); Array.Clear(due, 0, Companies); return; }
            if (Calling) { if (++calling % Every == Every / 2) { int k = calling / Every; Raise(b, k); Tell(b, "muster", Pigment.K, k); } Speed = 0; Face(b, 3); } ring += Phase == 1 ? .16f : .04f; Array.Clear(Men, 0, Companies); for (int k = 0; k < Companies; k++) Stand[k] = Vector3.zero;
            for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group is < First or >= First + Companies || !Battle.Hittable(a)) continue; int k = a.Group - First; Battle.Send(ref a, Slot(k, Men[k]), Charging == k && T >= Move.W ? 6 : Phase == 1 ? 1.5f : 1.2f); Men[k]++; Stand[k] += a.Pos; }
            for (int k = 0; k < Companies; k++) { if (Men[k] > 0) { Stand[k] = Flat(Stand[k] / Men[k]); continue; } if (!here[k]) continue; here[k] = false; gone[k] = Age; if (due[k] <= 0) continue; Tell(b, "company", b.Hero.Shown, k); Crack(b, due[k] + .001f, b.Hero.Shown, Pos + Vector3.up * 1.4f); due[k] = 0; if (!Sealed) return; }
        }

        public override void Felled(Battle b, in Agent a) { if (a.Group is < First or >= First + Companies || a.Ally) return; int k = a.Group - First; float x = Mathf.Min(.012f, due[k]); due[k] -= x; Crack(b, x, a.Tint, a.Pos, false); }

        /// <summary>Whoever ran past her with the point of the spear forward has nobody left to run at but him.</summary>
        protected override void Dodged(Battle b, Hazard h)
        {
            int k = Charging; if (k < 0 || h != main || Men[k] == 0) return; var c = b.Hero.LastPigment == Pigment.None ? Pigment.R : b.Hero.LastPigment; share = due[k] / Men[k] + .001f; due[k] = 0; here[k] = false; gone[k] = Age; Charging = -1; Stuck = 0; Tell(b, "turned", c, k);
            for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First + k || !Battle.Hittable(a)) continue; a.Group = Turncoats; b.Turn(ref a, c); } Halt(b, 40);
        }

        void Traitors(Battle b) { for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Ally && a.State != AgentState.Dead) Battle.Send(ref a, Pos, 2.6f, true, 2); } }
        public override void Joined(Battle b, ref Agent a) { if (!a.Ally) return; a.Ally = false; var c = a.Tint; b.Fell(ref a, c, Flat(a.Pos - Pos).normalized); Crack(b, share, c, a.Pos + Vector3.up); }

        protected override void Opened(Battle b) { Caged = false; Charging = -1; Array.Clear(here, 0, Companies); for (int i = 0; i < b.Count; i++) b.Agents[i].Ally = false; }
        protected override void Turned(Battle b) { mustered = false; ring = Hero.YawOf(ToHero(b)) + 60; }

        protected override void Tend(Battle b)
        {
            Lead(b); if (!Sealed) return; Traitors(b); if (Caged && Move?.id != "prison") Caged = false; bool stroke = Stroke(b); var h = b.Hero; if (Caged && T > 12) Fence(h, b, stroke);
            if (!stroke || Move?.id != "sequence" || T >= Move.W) return; if (!h.IsDivine) { if (h.Base != Calls[written]) { written = 0; Array.Clear(Met, 0, 3); } if (h.Base != Calls[written]) return; } Met[written++] = true; Tell(b, "", h.Base); if (written < 3) return;
            Tell(b, "sequence", h.Shown); Halt(b, 130); Crack(b, .34f, h.Shown, Pos + Vector3.up * 2);
        }

        // ------------------------------------------------------------ his blade
        protected override string Choose(string move) { if (move != "charge") return move; int best = -1; for (int k = 0; k < Companies; k++) if (Men[k] > 0 && (best < 0 || Men[k] > Men[best])) best = k; Charging = best; return best < 0 ? "order" : move; }

        protected override void Stalk(Battle b)
        {
            Pos.y = 0; Face(b, 5); if (Calling) { Speed = 0; return; } var d = ToHero(b); float gap = d.magnitude - (Phase == 1 ? 9 : 5); Speed = Mathf.Lerp(Speed, d.magnitude > 30 ? 0 : Mathf.Clamp(gap, -2, 5) * (Phase == 1 ? .45f : 1), .1f); Pos += Hero.Dir(Yaw) * (Speed / 60);
        }

        protected override void Open(Battle b, string move)
        {
            Speed = 0; if (move != "charge") Charging = -1;
            switch (move)
            {
                case "slash": main = Warn(b, Zone.Fan, Pos, Yaw, 8, 130, Move.damage); break;
                case "double": main = Warn(b, Zone.Fan, Pos, Yaw, 8, 130, Move.damage, active: 12); Warn(b, Zone.Fan, Pos, Yaw + 180, 8, 150, Move.damage, delay: 34, active: 12); break;
                case "leap": from = Pos; to = b.Hero.Pos; main = Warn(b, Zone.Disc, to, 0, 6, 0, Move.damage); break;
                case "charge": start = Stand[Charging]; along = 0; main = Warn(b, Zone.Lane, start, Hero.YawOf(Flat(b.Hero.Pos - start)), 34, 3.1f, Move.damage, active: 50); main.Size = 40; break;
                case "prison":
                    CageAt = b.Hero.Shadow; CageAt.y = 0; Caged = Inside = true; Array.Clear(Hole, 0, Walls); from = Pos; var away = -ToHero(b); to = CageAt + (away.sqrMagnitude > .1f ? away.normalized : Vector3.forward) * (Cage + 4); main = Warn(b, Zone.Disc, CageAt, 0, Cage + .3f, 0, Move.damage);
                    int c = rng.Range(0, 3); for (int k = 0; k < Walls; k++) Wall[k] = Phase == 0 ? Pigments.Primaries[c] : b.Hero.Tier > 1 ? wheel[(k + c * 2) % 6] : Pigments.Primaries[(k + c) % 3]; break;
                case "sequence": Hush(); written = 0; for (int k = 0; k < 3; k++) Call(Primary(ref rng)); if (Calls[0] == Calls[1] && Calls[1] == Calls[2]) Calls[1] = Calls[0] == Pigment.R ? Pigment.B : Pigment.R; main = Warn(b, Zone.Disc, Pos, 0, 15, 0, Move.damage); break;
            }
        }

        static readonly Pigment[] wheel = { Pigment.R, Pigment.O, Pigment.Y, Pigment.G, Pigment.B, Pigment.P };

        protected override void Act(Battle b, string move)
        {
            if (move == "prison") { Jail(b); return; } if (move == "sequence") { Face(b, 2); return; } if (move == "edict") { Edict(b); return; }
            if (move == "charge") { Face(b, 4); if (!Locked) { start = Vector3.MoveTowards(start, Stand[Charging], .2f); main.Pos = start; main.Yaw = Hero.YawOf(Flat(b.Hero.Pos - start)); } if (T >= Move.W) along = Mathf.Min(40, along + 40f / 50); if (T == Move.W + Move.A) Charging = -1; return; }
            if (!Locked) { Face(b, 4); if (main != null) { if (move == "leap") main.Pos = to = new Vector3(b.Hero.Pos.x, 0, b.Hero.Pos.z); else { main.Pos = Pos; main.Yaw = Yaw; } } }
            if (move == "leap") Fly(1.6f); if (move is "slash" or "double" && T > Move.W && T <= Move.W + 10) Pos += Hero.Dir(Yaw) * .28f;
            if (move == "order" && T == Move.W) Order(b);
        }

        /// <summary>He calls up the company that fell first. If all of them stand, ordinary soldiers come.</summary>
        void Order(Battle b)
        {
            int k = -1; for (int n = 0; n < Companies; n++) if (!here[n] && Age - gone[n] > (Level > 0 ? 480 : 720) && (k < 0 || gone[n] < gone[k])) k = n; if (k >= 0) { Raise(b, k); Supply(1f / Companies); Tell(b, "muster", Pigment.K, k); return; }
            var at = Pos + Hero.Dir(Yaw + 180) * 4 + Hero.Dir(Yaw + 90) * 2; b.SpawnFile(at, 0, 10); b.Summon("Drummer", at + Hero.Dir(Yaw + 180) * 3, 1, 3);
        }

        void Fly(float short_) { float u = Mathf.Clamp01((T - (Move.W - 26)) / 26f); if (T > Move.W) { Pos.y = 0; return; } var stop = to + (from - to).normalized * short_; stop.y = 0; Pos = Vector3.Lerp(from, stop, u); Pos.y = Mathf.Sin(u * Mathf.PI) * 6; }

        /// <summary>He springs back, waits outside while the player paints a way out, and comes down in the middle.</summary>
        void Jail(Battle b)
        {
            if (T <= 20) { float u = T / 20f; Pos = Vector3.Lerp(from, to, u); Pos.y = Mathf.Sin(u * Mathf.PI) * 2.5f; Face(b, 12); if (T == 20) { from = Pos; to = CageAt; } } else if (T < Move.W - 26) Face(b, 4); else Fly(.5f);
            if (T == Move.W + Move.A) Caged = false;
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
        protected override void Shape(Battle b) { Body.Clear(); Body.Add(new Vector4(Pos.x, Pos.y + 1.2f, Pos.z, Bare > 0 ? 1.8f : 1.3f)); }
    }
}
