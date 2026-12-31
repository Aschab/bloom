using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Wears the Blight as a mask, and has eight more of them. Whoever hits the right one hits it.
    /// First nine masks change places in front of nine gates. Then nine soldiers wear them, and the fox is the one who runs away. At last it sits in a gate and throws fire: sent through a gate of its own colour, the fire comes out behind the fox.
    /// </summary>
    public sealed class Fox : Warden
    {
        public const int Doors = 9; const byte First = Battle.Guards + 1; public bool Hidden = true; public int Scene, Door; int clock, swaps, real, fire = 90;      // Scene: 0 gone, 1 showing itself, 2 changing places, 3 waiting for her
        public Fox(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 12; protected override Vector3 Muzzle => Phase == 2 ? Flat(Pos) : Home;
        public override int Spots(Spot[] into) { if (Phase == 2) { Thing f = null; foreach (var t in Things) if (t.Is == Kind.Ball) f = t; into[0] = new Spot { Name = "fire", Colour = f?.Tone ?? Pigment.K, Fill = 1, Wanted = f != null }; return 1; } into[0] = new Spot { Name = Phase == 1 ? "masks" : Scene == 3 ? "choose" : "watch", Colour = Pigment.W, Fill = Many(Kind.Mask) / 9f, Wanted = Scene == 3 }; return 1; }
        Vector3 Slot(int k) => Home + Hero.Dir(k * 40) * 5.6f; public Vector3 GateAt(int k) => Home + Hero.Dir(k * 40) * 11;

        public override Aid Help(Battle b)
        {
            if (Phase == 0) { if (Scene == 3) foreach (var t in Things) if (t.Is == Kind.Mask && t.On && !t.Gone) return new Aid { Any = true, At = Flat(t.At), Near = 1.4f }; return new Aid { Any = true, Hold = true, At = Home, Near = 3 }; }
            if (Phase == 1) { for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First + real && Battle.Hittable(b.Agents[i])) return new Aid { Any = true, At = b.Agents[i].Pos, Near = 2.2f }; return new Aid { Any = true, Hold = true, At = Home, Near = 5 }; }
            foreach (var t in Things) if (t.Is == Kind.Ball && !t.On && !t.Gone && Flat(t.At - b.Hero.Pos).magnitude < 3.6f) { Thing g = Way(t, b.Hero.Pos); return new Aid { Any = true, Now = t.T % 9 == 0, At = Flat(b.Hero.Pos) + Hero.Dir(0) * .1f, Near = 1, Face = Flat(g.At - t.At).normalized }; } return new Aid { Any = true, Hold = true, At = Home, Near = 1.5f };
        }
        Thing Way(Thing ball, Vector3 from) { Thing best = null; float least = 1e9f; foreach (var g in Things) if (g.Is == Kind.Gate && g.Tone == ball.Tone && Vector3.Angle(Flat(g.At - from), Flat(ball.At - from)) is var x && x < least) { least = x; best = g; } return best; }

        protected override void Play(Battle b)
        {
            if (Many(Kind.Gate) == 0) for (int k = 0; k < Doors; k++) { var g = Put(Kind.Gate, GateAt(k), 1.6f, Pigments.Primaries[k % 3], k * 40); g.Step = k; } clock++; switch (Phase) { case 0: Shuffle(b); break; case 1: Troop(b); break; default: Fires(b); break; }
        }

        // ------------------------------------------------------------ nine masks
        void Shuffle(Battle b)
        {
            Hidden = true; foreach (var t in Things) if (t.Is == Kind.Mask) { var goal = Slot(t.Step) + Vector3.up * (1.5f + .15f * Mathf.Sin(t.T * .07f + t.Step)); var o = Flat(goal - t.At); var side = new Vector3(-o.z, 0, o.x) * .5f; t.At = Vector3.MoveTowards(t.At, goal + side * Mathf.Clamp01(o.magnitude * .3f - .2f), .32f + .05f * Level); t.Hot = Scene == 1 && t.On; }
            switch (Scene)
            {
                case 0: if (clock < 60) return; Clear(Kind.Mask); real = rng.Range(0, Doors); for (int k = 0; k < Doors; k++) { var t = Put(Kind.Mask, GateAt(k) + Vector3.up * 1.5f, .8f, Pigment.W); t.Step = k; t.On = k == real; } Say(b, "masks", Pigment.W, Slot(real)); To(1); break;
                case 1: if (clock > 100) { swaps = 0; To(2); } break;
                case 2: int pace = 40 - 6 * Level; if (clock % pace != 0) break; if (swaps++ >= 5 + 2 * Level) { Say(b, "choose", Pigment.W, Home); To(3); break; } for (int n = 0; n < 2; n++) { int i = n == 0 ? Of(true) : rng.Range(0, Doors), j = (i + rng.Range(1, 4)) % Doors; Swap(i, j); } break;
                case 3: if (clock > 620) { To(0); break; } foreach (var t in Things) if (t.Is == Kind.Mask && Struck(b, t, .1f) && Best(b, t)) { if (t.On) { Pos = Flat(t.At); Found(b, t.At); return; } t.Gone = true; Say(b, "paper", Pigment.K, t.At); Supply(.03f); Lay(b, Zone.Disc, t.At, 0, 4.2f, 0, 58 * (1 + .25f * Level), 26, 10); if (Many(Kind.Mask) < 6) To(0); return; } break;
            }
        }
        void To(int scene) { Scene = scene; clock = 0; }
        int Of(bool on) { foreach (var t in Things) if (t.Is == Kind.Mask && t.On == on && !t.Gone) return t.Step; return 0; }
        void Swap(int i, int j) { foreach (var t in Things) if (t.Is == Kind.Mask && !t.Gone) { if (t.Step == i) t.Step = j; else if (t.Step == j) t.Step = i; } }
        /// <summary>A wide stroke covers several masks: the one closest to where it points is meant.</summary>
        bool Best(Battle b, Thing t) { var at = b.Hero.Pos + b.Hero.Forward * 2; float mine = Flat(t.At - at).sqrMagnitude; foreach (var o in Things) if (o.Is == Kind.Mask && !o.Gone && o != t && Flat(o.At - at).sqrMagnitude < mine) return false; return true; }
        void Found(Battle b, Vector3 at) { Hidden = false; Clear(Kind.Mask); To(0); Say(b, "unmasked", Ink(b), at); Halt(b, 110); Crack(b, .34f, Ink(b), at); }

        // ------------------------------------------------------------ nine soldiers
        void Troop(Battle b)
        {
            Hidden = true; if (Scene == 0) { if (clock < 120) return; real = rng.Range(0, Doors); for (int k = 0; k < Doors; k++) { b.Muster("Ashigaru", Slot(k), k * 40, 1, (byte)(First + k), false, 1); var t = Put(Kind.Mask, Slot(k) + Vector3.up * 2, .42f, Pigment.W); t.Step = k; } for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group is >= First and < First + Doors) b.Agents[i].Hp = 260; Say(b, "masks", Pigment.W, Home); To(3); return; }
            bool there = false; foreach (var t in Things) { if (t.Is != Kind.Mask) continue; bool on = false; for (int i = 0; i < b.Count && !on; i++) { ref var a = ref b.Agents[i]; if (a.Group != First + t.Step || !Battle.Hittable(a)) continue; on = true; t.At = Vector3.Lerp(t.At, a.Pos + Hero.Dir(a.Yaw) * .32f + Vector3.up * 1.62f, .5f); t.Yaw = a.Yaw; if (t.Step != real) continue; there = true; if (a.Flash > 0 && clock > 20) { Pos = Flat(a.Pos); var at = a.Pos; Battle.Vanish(ref a); Found(b, at + Vector3.up); return; } var away = Flat(a.Pos - b.Hero.Pos); if (away.magnitude < 9) { var to = Home + Vector3.ClampMagnitude(Flat(a.Pos + away.normalized * 6 + Hero.Dir(clock * .6f) * 3 - Home), 10); Battle.Send(ref a, to, 1.25f + .1f * Level); } } if (!on) t.Gone = true; }
            if (!there && clock > 30) { if (clock > 30 && Scene == 3) Found(b, Home + Vector3.up); }
        }
        public override void Felled(Battle b, in Agent a) { if (Phase == 1 && a.Group >= First && a.Group < First + Doors && a.Group != First + real) { Say(b, "paper", Pigment.K, a.Pos + Vector3.up); Crack(b, .012f, a.Tint, a.Pos, false); } }

        // ------------------------------------------------------------ fire around the corner
        void Fires(Battle b)
        {
            Hidden = false; Pos = Vector3.MoveTowards(Flat(Pos), GateAt(Door), .7f); Yaw = Hero.YawOf(ToHero(b)); if (--fire <= 0 && Many(Kind.Ball) < 1 + Level / 2 && (Move == null || Resting)) { fire = 90; var t = Put(Kind.Ball, Pos + Vector3.up * 1.4f, .8f, Pigments.Primaries[(Door + rng.Range(1, 3)) % 3]); t.Way = Flat(b.Hero.Pos - Pos).normalized; Say(b, "thrown", t.Tone, t.At); }
            var h = b.Hero; for (int k = 0; k < Things.Count; k++)
            {
                var t = Things[k]; if (t.Is != Kind.Ball || t.Gone) continue; if (!t.On) { var d = Flat(h.Shadow - t.At); if (d.magnitude > 2.5f) t.Way = Hero.Dir(Mathf.MoveTowardsAngle(Hero.YawOf(t.Way), Hero.YawOf(d), 2.4f)); } t.At += t.Way * ((t.On ? 21 : 7.6f + .8f * Level) / 60); t.At.y = Mathf.Lerp(t.At.y, 1.2f, .1f); if (t.T > 420) { t.Gone = true; continue; }
                if (!t.On) { if (Struck(b, t, .4f)) { t.On = true; t.T = 0; t.Way = h.Forward; float least = 19; foreach (var g in Things) if (g.Is == Kind.Gate && Vector3.Angle(h.Forward, Flat(g.At - t.At)) is var x && x < least) { least = x; t.Way = Flat(g.At - t.At).normalized; } Say(b, "struck", t.Tone, t.At); continue; } if (Flat(h.Shadow - t.At).magnitude < 1.15f && h.Pos.y < 2.1f) { int was = h.Evaded; if (h.TakeHit(56 * (1 + .25f * Level) * Def.might, t.At, b, Pos) || h.Evaded != was) t.Gone = true; } continue; }
                Plough(b, t.At, t.Way, 1.5f, t.Tone, 2); if (Flat(t.At - Home).magnitude < 10.4f) continue; Thing door = null; foreach (var g in Things) if (g.Is == Kind.Gate && Flat(g.At - t.At).magnitude < 2.7f) door = g; if (door == null) { if (Flat(t.At - Home).magnitude > 16) t.Gone = true; continue; }
                if (door.Tone == t.Tone) { t.Gone = true; Say(b, "behind", t.Tone, door.At + Vector3.up * 1.4f); var at = Pos + Vector3.up * 1.5f; Door = (Door + rng.Range(2, 8)) % Doors; Halt(b, 50); Crack(b, .26f, t.Tone, at); return; } int over = (door.Step + 4 + rng.Range(0, 2)) % Doors; t.At = GateAt(over) + Vector3.up * 1.3f; t.On = false; t.T = 0; t.Way = Flat(h.Pos - t.At).normalized; Say(b, "wrongway", Pigment.K, door.At + Vector3.up * 1.4f);
            }
            for (int i = 0; i < b.Count && Sealed; i++) { ref var a = ref b.Agents[i]; if (a.State != AgentState.Air || a.Bodies <= 0 || Flat(a.Pos - Home).magnitude is < 9.6f or > 12.4f) continue; foreach (var g in Things) if (g.Is == Kind.Gate && Flat(g.At - a.Pos).magnitude < 1.7f) { a.Bodies = 0; Say(b, "behind", a.Tint, g.At + Vector3.up); Crack(b, .04f, a.Tint == Pigment.None ? Pigment.R : a.Tint, Pos + Vector3.up * 1.4f); break; } }
        }
        protected override void Turned(Battle b) { To(0); fire = 100; Door = rng.Range(0, Doors); for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group is >= First and < First + Doors) b.Agents[i].Group = 0; }
        protected override void Stalk(Battle b) { if (Phase < 2) { Pos = Vector3.MoveTowards(Flat(Pos), Home, .4f); Hop = 0; } }
        protected override void Rest(Battle b) { base.Rest(b); Hidden = false; }
        protected override void Shape(Battle b) { Pos.y = 0; if (Growing > 0) Hidden = false; Body.Clear(); if (!Hidden) Body.Add(new Vector4(Pos.x, Hop + 1.4f, Pos.z, Bare > 0 ? 2.1f : 1.4f)); }
    }
}
