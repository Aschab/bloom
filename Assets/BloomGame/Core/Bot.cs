using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>Plays the game by itself, well enough to finish a chapter. Used by tests, captures and timing.</summary>
    public sealed class Bot
    {
        int tick, surf; Vector3 over;      // over: the way she rides across a river

        /// <summary>The way out of a place no dodge helps in, or nothing.</summary>
        public static Vector3 Out(Battle b)
        {
            bool Bad(Vector3 p) { foreach (var h in b.Hazards) if (h.Ask == Ask.Leave && !h.Done && h.T >= 0 && h.T < h.Windup + h.Active && h.Covers(p)) return true; for (int k = 0; k < b.Count; k++) { ref var a = ref b.Agents[k]; if (a.State == AgentState.Attack && b.Data.Enemies[a.Type].Blow == Blow.Sweep && b.Reach(a).Covers(p, .4f)) return true; } return false; }
            var me = b.Hero.Pos; me.y = 0; if (!Bad(me)) return Vector3.zero; for (float r = 1.5f; r < 22; r += 1.5f) for (int k = 0; k < 16; k++) { var way = Hero.Dir(k * 22.5f); if (!Bad(me + way * r) && !Bad(me + way * (r + .8f))) return way; } return Hero.Dir(b.Tick);
        }

        /// <summary>A blow that has to be met now with a dodge, or leapt over.</summary>
        static bool Near(Battle b, Ask ask) { foreach (var t in b.Threats) if (t.Sure && (ask == Ask.Leap ? t.Ask == Ask.Leap && t.Left is > 8 and < 19 : t.Ask is Ask.Meet or Ask.Dodge && t.Left is > 0 and < 6)) return true; return false; }

        /// <summary>Rides across a river that lies between her and where she wants to go.</summary>
        static bool Ahead(Battle b, Vector3 way) { for (int k = 0; k < 4; k++) if (b.Deep(b.Hero.Pos + way * (k * 1.5f))) return true; return false; }

        public InputFrame Next(Battle b, float yaw, Chapter c = null)
        {
            var f = Plain(b, yaw, c); var h = b.Hero; if (b.Banks == null || b.Offers != null) return f; if (h.Mode is HeroMode.Surf or HeroMode.Dodge && over != Vector3.zero && Ahead(b, over)) return new InputFrame { CameraYaw = yaw, Move = over, HoldDodge = true };
            over = Vector3.zero; if (h.Mode != HeroMode.Free || !h.Grounded || h.Dodges == 0 || f.Move.sqrMagnitude < .2f || !Ahead(b, f.Move.normalized)) return f; over = f.Move.normalized; if (b.Banks.Dry(h.Pos) < 1.5f) over = -b.Banks.Inland(h.Pos) * .8f + over * .6f; over.Normalize(); return new InputFrame { CameraYaw = yaw, Move = over, Dodge = true, HoldDodge = true };
        }

        InputFrame Plain(Battle b, float yaw, Chapter c)
        {
            tick++; var f = new InputFrame { CameraYaw = yaw }; var h = b.Hero; Vector3 near = Vector3.zero; float best = 1e9f; bool threat = false;
            if (b.Offers != null) { if (b.Choosing && b.Tick % 30 == 0) switch (b.Kills % 3) { case 0: f.R = true; break; case 1: f.Y = true; break; default: f.B = true; break; } return f; }
            for (int k = 0; k < b.Count; k++)
            {
                ref var a = ref b.Agents[k]; if (!Battle.Hittable(a)) continue; var d = a.Pos - h.Pos; d.y = 0; float w = d.sqrMagnitude * (c?.Active is { Def: { kind: "well" } } && a.Group == 0 ? 6 : 1); if (w < best) { best = w; near = d; }
            }
            if (b.Boss is { Dead: false } boss) { best = 1e9f; foreach (var p in boss.Body) { var d = (Vector3)p - h.Pos; d.y = 0; float m = Mathf.Max(0, d.magnitude - p.w); if (m * m < best) { best = m * m; near = d; } } }
            threat = Near(b, Ask.Meet); if (h.Grounded && h.Mode is HeroMode.Free or HeroMode.Strike or HeroMode.Surf && Near(b, Ask.Leap) && b.Boss is not Wave { Away: false, Sealed: true, Band: not Pigment.K }) { f.Jump = true; return f; }
            var flee = Out(b); if (flee != Vector3.zero && tick > 60 && !(b.Boss is { Sealed: true, Away: false } g && g.Help(b).Leap)) { f.Move = flee; int left = 99; foreach (var t in b.Threats) if (t.Sure && t.Ask == Ask.Leave) left = Mathf.Min(left, t.Left); if (h.Sharp && (threat || left < (h.Mode == HeroMode.Free ? 14 : 34))) f.Dodge = true; return f; }
            f = Decide(b, yaw, c, f, near, best, threat); if (!f.HoldDodge && !f.Dodge && h.Mode == HeroMode.Free && Shut(b, h.Pos + f.Move * 1.6f)) f.Move = Vector3.zero; return f;
        }

        /// <summary>Ground nobody should walk into now.</summary>
        static bool Shut(Battle b, Vector3 p) { p.y = 0; foreach (var h in b.Hazards) if (h.Ask == Ask.Leave && !h.Done && h.T >= h.Windup - 40 && h.T < h.Windup + h.Active && h.Covers(p)) return true; return false; }

        InputFrame Decide(Battle b, float yaw, Chapter c, InputFrame f, Vector3 near, float best, bool threat)
        {
            var h = b.Hero;
            if (b.Boss is { Sealed: true, Away: false } foe && foe.Help(b) is { Any: true } aid && tick > 60) return Solve(b, foe, aid, f, threat);
            var goal = Goal(b, c, best); if (goal != Vector3.zero) near = goal;
            if (goal != Vector3.zero || best > 9) f.Move = near.normalized; if (tick < 60) return f;
            if (h.Ripe && tick % 40 == 0) f.Goddess = true;
            if (threat && h.Mode is HeroMode.Free or HeroMode.Strike && h.Dodges > 0) { f.Dodge = true; f.Move = Quaternion.Euler(0, 80, 0) * near.normalized; return f; }
            if (goal != Vector3.zero) { if (goal.magnitude > 14) { surf = 30; if (h.Mode == HeroMode.Free) f.Dodge = true; } if (surf-- > 0) f.HoldDodge = true; if (best > 30) return f; }
            foreach (var s in c?.Sites ?? System.Array.Empty<Site>()) if (s.Thirsty && (s.Pos - h.Pos).magnitude < 5.5f) { var way = s.Pos - h.Pos; way.y = 0; if (way.magnitude > .4f) f.Move = way.normalized * (way.magnitude > 3.2f ? 1 : .3f); string recipe = s.Pigment.Recipe(); if (tick % 18 == 0) switch (recipe[tick / 18 % recipe.Length]) { case 'R': f.R = true; break; case 'Y': f.Y = true; break; default: f.B = true; break; } return f; }
            if (tick % 9 == 0 && best < 100) switch ("RRRYBRYBBBRYYYBRRYYBRBBYYRB"[tick / 9 % 27]) { case 'R': f.R = true; break; case 'Y': f.Y = true; break; default: f.B = true; break; }
            if (c == null && tick % 700 > 610) { f.HoldDodge = true; if (tick % 700 == 611) f.Dodge = true; f.R = f.Y = f.B = false; f.Move = Hero.Dir(tick * 1.4f); }
            return f;
        }

        /// <summary>Does what helps against the shell of a guardian, and stays alive while it does.</summary>
        InputFrame Solve(Battle b, Boss foe, in Aid aid, InputFrame f, bool threat)
        {
            var h = b.Hero; var way = aid.At - h.Pos; way.y = 0; float far = way.magnitude; if (h.Ripe && tick % 40 == 0) f.Goddess = true; if (far > aid.Near) f.Move = way.normalized;
            if (threat && h.Mode is HeroMode.Free or HeroMode.Strike && h.Dodges > 0) { f.Dodge = true; if (f.Move == Vector3.zero) f.Move = Quaternion.Euler(0, 80, 0) * h.Forward; return f; }
            if (aid.Ride || far > 15) { f.HoldDodge = true; if (h.Mode == HeroMode.Free) f.Dodge = true; if (aid.Ride) return f; } if (aid.Hold) return f; if (far <= aid.Near) f.Move = aid.Face != Vector3.zero ? aid.Face * .3f : way.normalized * .15f;
            if (aid.Leap) { if (far > aid.Near + 2) return f; if (h.Grounded) { f.Jump = h.Mode == HeroMode.Free && tick % 6 == 0; return f; } if (h.Vel.y > 3.5f || tick % 7 != 0) return f; } else if (far > aid.Near + 1.2f || !aid.Now && tick % 9 != 0) return f; string say = aid.Press == Pigment.None ? "RRYBBRYYBR" : aid.Press.Recipe();
            if (aid.Press != want || h.Phrase == 0) { want = aid.Press; said = aid.Press == Pigment.None ? said : 0; } char c = say[said++ % say.Length]; f.R = c == 'R'; f.Y = c == 'Y'; f.B = c == 'B'; return f;
        }
        int said; Pigment want;

        int since; string held = "";

        /// <summary>Plays like Next, but does what Tabi asks as soon as Tabi asks it, and does not dodge or counter before being told how.</summary>
        public InputFrame Learn(Teacher t, Battle b, float yaw, Chapter c)
        {
            var n = t.Now; if (n == null || t.Reading) { var f = Next(b, yaw, c); if (!t.Knows("dodge") && !f.HoldDodge) f.Dodge = false; if (!t.Knows("black") && b.Hero.Ink > 0) f.R = f.Y = f.B = false; return f; } if (held != n.Id) { held = n.Id; since = 0; } else since++; var i = new InputFrame { CameraYaw = yaw }; bool On(int every, int at = 0) => since % every == at; if (!t.Holding && n.Id is not ("move" or "surf")) i.Move = Next(b, yaw, c).Move;
            switch (n.Id)
            {
                case "move": i.Move = Vector3.forward; i.CameraYaw = yaw + 2; break;
                case "strokes": i.R = On(60); i.Y = On(60, 20); i.B = On(60, 40); break;
                case "mix": i.R = On(60); i.Y = On(60, 20); break;
                case "third": i.R = On(80); i.B = On(80, 20) || On(80, 40); break;
                case "white": i.R = On(60); i.Y = On(60, 20); i.B = On(60, 40); break;
                case "jump": i.Jump = On(90); i.R = On(90, 10); break;
                case "air": i.Jump = On(90); i.Y = On(90, 8); i.B = On(90, 30); break;
                case "dodge": if (!t.Holding) { i = Next(b, yaw, c); if (!i.HoldDodge) i.Dodge = false; } else i.Dodge = true; break;
                case "black": i.R = t.Holding || On(30); break;
                case "surf": i.Dodge = On(120); i.HoldDodge = true; i.Move = Hero.Dir(since * 2); break;
                case "goddess": i.Goddess = On(30); break;
                default: return Next(b, yaw, c);
            }
            return i;
        }

        int road = -1, bend, stroke;

        /// <summary>Plays the prologue. Order is the way through the three pigments, for example "BYR".</summary>
        public InputFrame Dream(Prologue p, Battle b, float yaw, string order)
        {
            tick++; var f = new InputFrame { CameraYaw = yaw }; var h = b.Hero; if (p.Busy) return f; Vector3 To(Vector3 at) { at -= h.Pos; at.y = 0; return at; } void Go(Vector3 at) { var d = To(at); f.Move = d.normalized * Mathf.Min(1, d.magnitude); }
            void Along(int r, bool back = false) { var l = p.Plan.Roads[r]; if (road != r) { road = r; bend = 0; } var at = l[back ? l.Length - 1 - bend : bend]; if (To(new Vector3(at.x, 0, at.y)).magnitude < 2.5f && bend < l.Length - 1) bend++; Go(new Vector3(at.x, 0, at.y)); }
            switch (p.Beat)
            {
                case Beat.Dark: Go(p["tree"]); return f;
                case Beat.Follow: Along(0); return f;
                case Beat.Brush: Go(p["brush"]); f.Jump = tick % 30 == 0; return f;
                case Beat.Fight:
                    if (!(p.Deer.Covered && !p.Deer.Dying)) return Next(b, yaw); var to = To(p.Deer.Pos); if (to.magnitude > 4) { Go(p.Deer.Pos); return f; } f.Move = to.normalized * .2f; if (tick % 24 != 0) return f; switch (stroke++ % 3) { case 0: f.R = true; break; case 1: f.Y = true; break; default: f.B = true; break; } return f;
            }
            if (p.Beat == Beat.Paths) { if (p.Hint == "swing") { f.R = f.Y = f.B = tick % 20 == 0; return f; } if (p.Lines.Count > 0) return f; }      // listens before it walks on
            if (road is 2 or 4 or 6 && p.Knows(road == 2 ? Pigment.B : road == 4 ? Pigment.Y : Pigment.R)) { road++; bend = 0; } if (road is 3 or 5 or 7) { var e = p.Plan.Roads[road][^1]; if (To(new Vector3(e.x, 0, e.y)).magnitude < 3) road = -1; else { Along(road); return f; } }
            foreach (char c in order)
            {
                var k = Pigments.Parse(c.ToString()); if (p.Knows(k)) continue; int way = Prologue.Road(k); var goal = k == Pigment.R ? p.Shade : p[k == Pigment.B ? "bridge" : "fire"];
                if (!p.Has(k)) { if (k == Pigment.Y && To(goal).magnitude < 6) return f; if (To(goal).magnitude < 7) Go(goal); else Along(way); return f; }
                if (k == Pigment.B) { if (!p.Current) { f.Move = To(p["ripple"]).normalized * .1f; f.B = tick % 40 == 0; } else { float past = h.Pos.x - p["ripple"].x; f.Move = Vector3.left; f.HoldDodge = past > -9; f.Dodge = h.Mode == HeroMode.Free && past > -1 && tick % 30 == 0; } return f; }
                if (k == Pigment.Y) { for (int n = 0; n < Prologue.Lanterns; n++) if (p.Light[n] == 0) { var d = To(p["lantern" + n]); f.Move = d.normalized * (d.magnitude > 4.5f ? 1 : .1f); f.Y = d.magnitude < 5 && tick % 12 == 0; return f; } return f; }
                for (int n = 0; n < Prologue.Roots; n++) if (p.Cut[n] < 1) { var d = To(p["root" + n]); f.Move = d.normalized * (d.magnitude > 4 ? 1 : .1f); if (d.magnitude < 5) { f.R = tick % 90 == 0; f.HoldR = tick % 90 < 70; } return f; } return f;
            }
            Go(p["brush"]); return f;
        }

        /// <summary>Plays the second half of the prologue.</summary>
        public InputFrame Page(Blank p, Battle b, float yaw)
        {
            if (p.Busy || p.Leaf == Leaf.Done) { tick++; return new InputFrame { CameraYaw = yaw }; } if (p.Leaf != Leaf.Arrive) return Next(b, yaw); tick++; var to = p.Centre - b.Hero.Pos; to.y = 0; return new InputFrame { CameraYaw = yaw, Move = to.normalized };
        }

        /// <summary>Where the chapter wants the player next, or zero while there is something to fight here.</summary>
        static Vector3 Goal(Battle b, Chapter c, float nearest)
        {
            if (c == null || !c.Arrived) return Vector3.zero; var h = b.Hero; Vector3 To(Site s) { var d = s.Pos - h.Pos; d.y = 0; return d; }
            if (c.Active is { } a) { if (a.State == SiteState.Waiting) return To(a).magnitude > 4.5f ? To(a) : Vector3.forward * .01f; return To(a).magnitude > 30 ? To(a) : Vector3.zero; }
            Site pick = null; if (c.Ready) pick = c.Gate; else foreach (var s in c.Sites) if (s.State == SiteState.Open && !s.Find && (pick == null || To(s).magnitude < To(pick).magnitude)) pick = s; if (pick == null) return Vector3.zero;
            return To(pick).magnitude > 4 ? To(pick) : Vector3.forward * .01f;
        }
    }
}
