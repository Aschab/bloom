using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// His ship is caulked with the Blight, and it never lands. Three old cannons stand on the shore; a stroke loads one with its colour and turns it the way she strikes.
    /// First she only has to hit. Then his crew takes the cannons, and his own shots can be sent back. At last there is no powder left: a cannon fires whoever is thrown into it.
    /// </summary>
    public sealed class Captain : Warden
    {
        const byte First = Battle.Guards + 1; public const float Out = 16.5f; const int Fuse = 48; public float Course; public Pigment Sail = Pigment.R; int shot = 160, crew = 200;
        public Captain(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { Pos = home + Vector3.forward * Out; Sail = Primary(ref rng); }
        protected override float Leash => 18; float Fast => (3.4f + .5f * Phase + .4f * Level) / Out * Mathf.Rad2Deg / 60;
        public override int Spots(Spot[] into) { into[0] = new Spot { Name = "sail", Colour = Sail, Fill = 1, Wanted = true }; int n = 1; foreach (var t in Things) if (t.Is == Kind.Cannon && n < 4) into[n++] = new Spot { Name = "cannon", Colour = t.Step > 0 ? Pigment.K : t.On ? t.Tone : Pigment.W, Fill = t.Step > 0 ? 1 : t.On ? 1 : Phase == 2 ? t.Fill : .3f, Gone = t.Step > 0 }; return n; }

        public override Aid Help(Battle b)
        {
            foreach (var t in Things) if (t.Is == Kind.Ball && t.Step == 8 && Flat(t.At - b.Hero.Pos).magnitude < 8) return new Aid { Any = true, At = Flat(t.At), Near = 7 }; Thing best = null; float near = 1e9f; foreach (var t in Things) if (t.Is == Kind.Cannon && !t.On && Flat(t.At - b.Hero.Pos).sqrMagnitude + (t.Step > 0 ? 200 : 0) is var m && m < near) { near = m; best = t; }
            if (best == null) return new Aid { Any = true, Hold = true, At = Home, Near = 4 }; if (best.Step > 0 || Phase == 2 && best.Fill < 1) { int man = -1; near = 1e9f; for (int i = 0; i < b.Count; i++) if (Battle.Hittable(b.Agents[i]) && Flat(b.Agents[i].Pos - best.At).sqrMagnitude is var m && m < near) { near = m; man = i; } return new Aid { Any = true, At = man >= 0 && near < 20 ? b.Agents[man].Pos : best.At, Near = 2 }; }
            var way = Flat(Lead(best.At) - best.At).normalized; return new Aid { Any = true, At = best.At - way * 1.8f, Face = way, Near = 1.1f, Press = Sail };
        }

        /// <summary>Where the ship will be when a shot from here arrives.</summary>
        Vector3 Lead(Vector3 at) { float t = Flat(Pos - at).magnitude / 26 * 60 + Fuse; return Home + Hero.Dir(Course + Fast * t) * Out; }

        protected override void Play(Battle b)
        {
            if (Many(Kind.Cannon) == 0) for (int k = 0; k < 3; k++) Put(Kind.Cannon, Home + Hero.Dir(30 + k * 120) * 5.5f, 1.2f, Pigment.None, 30 + k * 120).Hot = false; int c = 0; for (int k = 0; k < Things.Count && Sealed; k++) { var t = Things[k]; if (t.Gone) continue; if (t.Is == Kind.Cannon) Serve(b, t, c++); else if (t.Is == Kind.Ball) Fly(b, t); } if (!Sealed) return;
            if (Phase == 1) { if (--shot <= 0 && Flat(b.Hero.Pos - Pos).magnitude > 5) { shot = 190 - 25 * Level; var t = Put(Kind.Ball, Pos + Vector3.up * 2.5f, .8f, Pigment.K); t.Step = 8; t.Way = Flat(b.Hero.Shadow - Pos).normalized; Say(b, "salvo", Pigment.K, Pos); } if (--crew <= 0) { crew = 600; int k = rng.Range(0, 3); if (Alive(b, (byte)(First + k)) == 0) b.Muster("Ashigaru", Home + Hero.Dir(30 + k * 120) * 14, 0, 4, (byte)(First + k), true, 2); } }
        }

        void Serve(Battle b, Thing t, int k)
        {
            if (Phase == 1) { byte g = (byte)(First + k); int n = 0; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != g || !Battle.Hittable(a)) continue; n++; Battle.Send(ref a, t.At, 1, true, 2.2f); } if (n == 0) { if (t.Step > 0) Say(b, "freed", Ink(b), t.At); t.Step = 0; } else if (t.Step > 0 && ++t.Step > 170) { t.Step = 1; float yaw = Hero.YawOf(Flat(b.Hero.Shadow - t.At)); t.Yaw = yaw; Lay(b, Zone.Lane, t.At, yaw, 22, 1.2f, 60, 46, 14); } }
            if (Phase == 2 && t.Fill < 1) { Suck(b, t.At + Vector3.up, 4); for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.State != AgentState.Air || (a.Pos - t.At).magnitude > 1.9f) continue; Load(b, t, a.Tint, a.Pos); Battle.Vanish(ref a); break; } }
            if (t.On) { if (t.T < Fuse) return; t.On = false; t.Fill = 0; var goal = Home + Hero.Dir(Course + Fast * (Flat(Pos - t.At).magnitude / 26 * 60)) * Out; var way = Vector3.Angle(t.Way, Flat(goal - t.At)) < 50 ? Flat(goal - t.At).normalized : t.Way; t.Yaw = Hero.YawOf(way); var s = Put(Kind.Ball, t.At + way * 1.4f + Vector3.up * 1.3f, .7f, t.Tone); s.Way = way; s.Step = 9; Say(b, "fired", t.Tone, t.At); return; }
            if (!Struck(b, t, .3f)) return; if (t.Step > 0 || Phase == 2 && t.Fill < 1) { Thud(b, Ink(b), t.At + Vector3.up); return; } t.On = true; t.T = 0; t.Tone = Ink(b); t.Way = Sent(b, t.At, Lead(t.At), 46); t.Yaw = Hero.YawOf(t.Way); Say(b, "loaded", t.Tone, t.At); if (Level > 0 && Sail == t.Tone && rng.Value < .5f) Sail = Primary(ref rng);
        }
        void Load(Battle b, Thing t, Pigment tint, Vector3 at) { t.Fill = 1; Stuck = Mathf.Min(Stuck, 200); Say(b, "manned", tint == Pigment.None ? Pigment.R : tint, at); }

        void Fly(Battle b, Thing t)
        {
            bool mine = t.Step == 9; t.At += t.Way * ((mine ? 26 : 10.5f) / 60); t.At.y = Mathf.Lerp(t.At.y, mine ? 2 : 1.2f, .05f); if (t.T > 200) { t.Gone = true; return; } if (mine) { Plough(b, t.At, t.Way, 1.5f, t.Tone, 3); if (Flat(t.At - Pos).magnitude > 3.6f) return; t.Gone = true; bool fits = t.Hot || Sail.Suits(t.Tone, t.Tone) || t.Tone.Holds(Sail); Say(b, fits ? "hull" : "dented", t.Tone, t.At); Crack(b, t.Hot ? .17f : (fits ? .30f : .15f) + (Phase == 2 ? .05f : 0), t.Tone, t.At); if (fits && Sealed) { if (!Attacking) Halt(b, 60); Sail = Pigments.Primaries[(System.Array.IndexOf(Pigments.Primaries, Sail) + rng.Range(1, 3)) % 3]; } return; }
            var h = b.Hero; if (Struck(b, t, .5f)) { t.Step = 9; t.T = 0; t.Hot = true; t.Tone = Ink(b); t.Way = Flat(Pos - t.At).normalized; Say(b, "struck", t.Tone, t.At); return; } if (Flat(h.Shadow - t.At).magnitude < 1.25f && h.Pos.y < 2.1f) { int was = h.Evaded; if (h.TakeHit(64 * (1 + .25f * Level) * Def.might, t.At, b, Pos, Blow.Heavy) || h.Evaded != was) t.Gone = true; }
        }
        public override void Joined(Battle b, ref Agent a) { if (Phase != 1 || a.Group is < First or >= First + 3) return; int c = 0; foreach (var t in Things) if (t.Is == Kind.Cannon) { if (c++ == a.Group - First && t.Step == 0) { t.Step = 1; t.On = false; Say(b, "taken", Pigment.K, t.At); } } }
        public override void Felled(Battle b, in Agent a) { if (Phase != 2) return; var t = Nearest(Kind.Cannon, a.Pos); if (t is { Fill: < 1, On: false } && Flat(t.At - a.Pos).magnitude < 4.5f) Load(b, t, a.Tint, a.Pos); }

        protected override void Stalk(Battle b) => Cruise();
        void Cruise() { Course += Fast; Pos = Vector3.MoveTowards(Flat(Pos), Home + Hero.Dir(Course) * Out, .2f); Yaw = Mathf.MoveTowardsAngle(Yaw, Course + 90, 3); }
        protected override void Act(Battle b, string move) { base.Act(b, move); if (Move is { guise: false }) Cruise(); }
        protected override void Rest(Battle b) { if (Bare > 0) Pos = Vector3.MoveTowards(Flat(Pos), Home + Hero.Dir(Course) * 6, .3f); }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, 2, Pos.z, Bare > 0 ? 3.4f : 2.8f)); }
    }
}
