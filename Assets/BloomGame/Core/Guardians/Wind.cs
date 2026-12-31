using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Has no body of its own. The Blight blows about in it like dust, and that is all there is to see: leaves that turn, soldiers who stumble. Paint sticks to it.
    /// First three strokes make it visible for a while. Then it only comes low enough for whoever leaps. At last it carries soldiers around in a circle, and every one struck out of it flies into its eye.
    /// </summary>
    public sealed class Wind : Warden
    {
        public const int Coats = 3; const byte First = Battle.Guards + 1; public int Worn, Coat, Held; public Pigment Dress = Pigment.W; public float High = 1.6f, Spin; float orbit; int gather = 40;      // Worn: ticks the paint still holds. Held: soldiers in its circle
        public Wind(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        protected override float Leash => 20; public float Seen => Bare > 0 || Growing > 0 || Dying ? 1 : Worn > 0 ? Mathf.Clamp01(Worn / 60f) : Coat * .25f;
        public override int Spots(Spot[] into) { into[0] = Phase == 2 ? new Spot { Name = "circle", Colour = Pigment.K, Fill = Held / 8f } : new Spot { Name = Worn > 0 ? "seen" : "unseen", Colour = Worn > 0 ? Dress : Pigment.W, Fill = Worn > 0 ? Worn / 480f : Coat / (float)Coats, Wanted = Worn > 0 }; return 1; }

        public override Aid Help(Battle b)
        {
            if (Phase == 0) return new Aid { Any = true, At = Flat(Pos), Near = 2.4f }; if (Phase == 1) return new Aid { Any = true, Leap = true, At = Flat(Pos), Near = 2 }; int best = -1; float near = 1e9f; for (int i = 0; i < b.Count; i++) if (b.Agents[i].Group == First && Battle.Hittable(b.Agents[i]) && Flat(b.Agents[i].Pos - b.Hero.Pos).sqrMagnitude is var m && m < near) { near = m; best = i; } return best < 0 ? new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 6 } : new Aid { Any = true, At = b.Agents[best].Pos, Near = 2.2f };
        }

        protected override float Probe(Battle b, Pigment tint, Pigment pressed, int part)
        {
            if (pressed == Pigment.None || Phase == 2) return 0; if (!Once(b)) return .0008f; Dress = Ink(b); if (Phase == 1) { if (!Aloft(b)) return 0; Worn = 200; Say(b, "pinned", tint, Pos + Vector3.up * High); Crack(b, .105f + .015f * tint.Tier(), tint, Pos + Vector3.up * High); return .0008f; }
            if (Worn > 0) { Say(b, "torn", tint, Pos + Vector3.up * High); Crack(b, .05f + .02f * tint.Tier(), tint, Pos + Vector3.up * High); return .0008f; } Coat++; if (Coat < Coats) { Say(b, "sticks", tint, Pos + Vector3.up * High, Coat); return .01f; } Coat = 0; Worn = 480 - 70 * Level; Say(b, "visible", tint, Pos + Vector3.up * High); return .02f;
        }
        public override void Pelt(Battle b, ref Agent a) { if (a.Tint != Pigment.None) Dress = a.Tint; if (Phase == 0 && Worn == 0) Worn = 150; Crack(b, .02f, a.Tint, a.Pos, false); }
        public override void Felled(Battle b, in Agent a) { if (Phase == 2 && a.Group == First) Fling(b, a.Tint, a.Pos); }
        void Fling(Battle b, Pigment tint, Vector3 at) { b.Emit(EventKind.BossPart, tint, at + Vector3.up, Flat(Pos - at).normalized, foe: "flung"); Crack(b, .085f, tint, Pos + Vector3.up * 2); }

        protected override void Play(Battle b)
        {
            Spin += 6; if (Worn > 0) { Worn--; if (Worn == 0) Say(b, "washed", Pigment.K, Pos); } High = Mathf.MoveTowards(High, Phase == 1 ? 3.3f : 1.6f, .03f); if (Age % 9 == 0) Say(b, "gust", Pigment.G, Pos); if (Age % 70 == 0) for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group == First || !Battle.Hittable(a) || a.State == AgentState.Air || b.Def(a).Cost > 1 || Flat(a.Pos - Pos).magnitude > 2.8f) continue; var o = Flat(a.Pos - Pos).normalized; a.State = AgentState.Stagger; a.T = 0; a.Vel = (o + new Vector3(-o.z, 0, o.x)) * 6; a.Drag = 14; }
            if (Phase != 2) return; Held = 0; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != First || !Battle.Hittable(a)) continue; if (a.Black && a.Flash > 0 && a.Tint != Pigment.None && a.State != AgentState.Air) { var tint = a.Tint; var at = a.Pos; Battle.Vanish(ref a); Fling(b, tint, at); if (!Sealed) return; continue; } Battle.Send(ref a, Flat(Pos) + Hero.Dir(Spin * .28f + Held * 45) * 4.8f, 2.6f, true, .4f); Held++; }
            if (Held > 2 || --gather > 0) return; gather = 170; int n = b.Gather(Flat(Pos), 26, 8 - Held, First); if (n + Held < 8) b.Muster("Ashigaru", Flat(Pos) + Hero.Dir(Spin) * 5, 0, 8 - n - Held, First, true, 4); Say(b, "inhales", Pigment.K, Pos);
        }

        protected override void Stalk(Battle b) { orbit += .012f; float far = Phase == 1 ? 3.5f : 6 + 2 * Mathf.Sin(orbit * 1.7f); var goal = Flat(b.Hero.Pos) + Hero.Dir(orbit * 57) * far; var d = Flat(goal - Pos); Yaw = Mathf.MoveTowardsAngle(Yaw, Hero.YawOf(d), 5); Pos += Vector3.ClampMagnitude(d, 1) * ((Worn > 0 ? 2.4f : 3.9f) / 60); }
        protected override void Act(Battle b, string move) { base.Act(b, move); if (Move is { guise: false } && !leaps && !rushes && !Resting) Stalk(b); }
        protected override void Rest(Battle b) { base.Rest(b); High = Mathf.MoveTowards(High, 1.4f, .1f); }
        protected override void Turned(Battle b) { Worn = Coat = Held = 0; gather = 30; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + High, Pos.z, Bare > 0 ? 2.4f : 1.7f)); }
    }
}
