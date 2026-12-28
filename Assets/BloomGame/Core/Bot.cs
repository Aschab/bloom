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

        /// <summary>Where the chapter wants the player next, or zero while there is something to fight here.</summary>
        static Vector3 Goal(Battle b, Chapter c, float nearest)
        {
            if (c == null || !c.Arrived) return Vector3.zero; var h = b.Hero; Vector3 To(Site s) { var d = s.Pos - h.Pos; d.y = 0; return d; }
            if (c.Active is { } a) { if (a.State == SiteState.Waiting) return To(a).magnitude > 3 ? To(a) : Vector3.forward * .01f; return To(a).magnitude > 30 ? To(a) : Vector3.zero; }
            Site pick = null; foreach (var s in c.Sites) if (s.State == SiteState.Open && (pick == null || s.Def.kind == "serpent" || pick.Def.kind != "serpent" && To(s).magnitude < To(pick).magnitude)) pick = s; if (pick == null) return Vector3.zero;
            return To(pick).magnitude > 3 ? To(pick) : Vector3.forward * .01f;
        }
    }
}
