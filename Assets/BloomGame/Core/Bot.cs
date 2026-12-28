using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>Plays the game by itself, well enough to finish a chapter. Used by tests, captures and timing.</summary>
    public sealed class Bot
    {
        int tick, surf;

        public InputFrame Next(Battle b, float yaw, Chapter c = null)
        {
            tick++; var f = new InputFrame { CameraYaw = yaw }; var h = b.Hero; Vector3 near = Vector3.zero; float best = 1e9f; bool threat = false;
            if (b.Boss is { Dying: true }) { if (tick % 40 == 0) f.R = true; if (tick % 40 == 15) f.B = true; return f; }
            for (int k = 0; k < b.Count; k++)
            {
                ref var a = ref b.Agents[k]; if (!Battle.Hittable(a)) continue; var d = a.Pos - h.Pos; d.y = 0; float w = d.sqrMagnitude * (c?.Active is { Def: { kind: "well" } } && a.Group == 0 ? 6 : 1); if (w < best) { best = w; near = d; }
                var e = b.Def(a); if (a.State == AgentState.Attack && a.T > e.Windup - 6 && a.T <= e.Windup && d.sqrMagnitude < 40) threat = true;
            }
            if (b.Boss is { Dead: false } boss) { best = 1e9f; foreach (var p in boss.Body) { var d = (Vector3)p - h.Pos; d.y = 0; float m = Mathf.Max(0, d.magnitude - p.w); if (m * m < best) { best = m * m; near = d; } } }
            foreach (var z in b.Hazards) if (z.T > z.Windup - 6 && z.T <= z.Windup + 1 && z.Covers(h.Pos)) threat = true;
            var goal = Goal(b, c, best); if (goal != Vector3.zero) near = goal;
            if (goal != Vector3.zero || best > 9) f.Move = near.normalized; if (tick < 60) return f;
            if (h.White >= 3 && h.Divine == 0 && tick % 200 < 20) f.Goddess = true;
            if (threat && h.Mode is HeroMode.Free or HeroMode.Strike && h.Dodges > 0) { f.Dodge = true; f.Move = Quaternion.Euler(0, 80, 0) * near.normalized; return f; }
            if (goal != Vector3.zero) { if (goal.magnitude > 14) { surf = 30; if (h.Mode == HeroMode.Free) f.Dodge = true; } if (surf-- > 0) f.HoldDodge = true; if (best > 30) return f; }
            if (tick % 9 == 0 && best < 100) switch ("RRRGBRGBBBRGGGRBRB"[tick / 9 % 18]) { case 'R': f.R = true; break; case 'G': f.G = true; break; default: f.B = true; break; }
            if (c == null && tick % 700 > 610) { f.HoldDodge = true; if (tick % 700 == 611) f.Dodge = true; f.R = f.G = f.B = false; f.Move = Hero.Dir(tick * 1.4f); }
            return f;
        }

        string held = ""; int since;

        /// <summary>Takes the lessons: waits until the world stops, presses the right thing, then keeps at it.</summary>
        public InputFrame Learn(Tutorial t, float yaw)
        {
            var i = new InputFrame { CameraYaw = yaw }; string id = t.Now.Id; since = t.Frozen || id != held ? 0 : since + 1; if (t.Frozen) held = id; if (held != id) return i; bool On(int every, int at = 0) => since % every == at;
            switch (id)
            {
                case "move": i.Move = Vector3.forward; break;
                case "look": i.CameraYaw = yaw + (t.Frozen ? 6 : 2); break;
                case "red": i.R = On(20); break;
                case "green": i.G = On(20); break;
                case "blue": i.B = On(20); break;
                case "mix": i.B = On(60); i.R = On(60, 20); break;
                case "harmony": i.R = On(60); i.G = On(60, 20); i.B = On(60, 40); break;
                case "white": i.White = true; i.R = On(60); break;
                case "jump": i.Jump = On(90); i.R = On(90, 10); break;
                case "dodge": i.Dodge = t.Frozen; break;
                case "black": i.R = On(60); break;
                case "surf": i.Dodge = t.Frozen; i.HoldDodge = true; i.Move = Hero.Dir(since * 3); break;
                case "goddess": i.Goddess = t.Frozen; i.R = On(30, 20); break;
            }
            return i;
        }

        /// <summary>Where the chapter wants the player next, or zero while there is something to fight here.</summary>
        static Vector3 Goal(Battle b, Chapter c, float nearest)
        {
            if (c == null || !c.Arrived) return Vector3.zero; var h = b.Hero; Vector3 To(Site s) { var d = s.Pos - h.Pos; d.y = 0; return d; }
            if (c.Active is { } a) { if (a.State == SiteState.Waiting) return To(a).magnitude > 4 ? To(a) : Vector3.forward * .01f; return To(a).magnitude > 30 ? To(a) : Vector3.zero; }
            Site pick = null; foreach (var s in c.Sites) if (s.State == SiteState.Open && (pick == null || s.Def.kind == "serpent" || pick.Def.kind != "serpent" && To(s).magnitude < To(pick).magnitude)) pick = s; if (pick == null) return Vector3.zero;
            return To(pick).magnitude > 4 ? To(pick) : Vector3.forward * .01f;
        }
    }
}
