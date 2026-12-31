using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>One moment of the camera during a last stroke. At: seconds since the stroke began. Yaw is counted from the line between her and the guardian, on goes from her (0) to the guardian (1), far and high are metres for a guardian of ordinary size.</summary>
    [Serializable] public sealed class ShotDef { public float at, yaw, pitch, far = 9, high = 1.5f, on = .5f, glide; }

    /// <summary>A picture on a scroll. An @ before the name: drawn by a recipe instead of an image. Tint: a colour of its own.</summary>
    [Serializable] public sealed class SceneArt { public string art; public float x = .5f, y, h = .4f; public bool flip; public string tint = ""; }

    /// <summary>One way to play the last stroke: her pose, the weather, the camera, the picture on its scroll. The rules read only the first line.</summary>
    [Serializable] public sealed class FinaleDef
    {
        public string id = "", need = ""; public float per = 1, through; public int late, hold = 170; public bool gentle;      // need: what in a fight calls for it, per: how much of that is a lot. through: how far past the guardian the stroke carries her, 2 is the other side. late: ticks between the stroke and what it does. gentle: fit for the deer
        public string weather = ""; public float sun = .16f, rise = .26f, dark; public ShotDef[] shots = Array.Empty<ShotDef>(); public DrawDef[] draw = Array.Empty<DrawDef>(); public SceneArt[] scene = Array.Empty<SceneArt>();
        public string Strike => "last." + id;
    }

    /// <summary>A colour, the way it would be painted, and why it is offered.</summary>
    public struct Offer { public Pigment Colour; public string Way, Why; }

    /// <summary>What one fight against a guardian was like. Decides which last strokes it offers.</summary>
    public sealed class Duel
    {
        public readonly int[] Used = new int[Pigments.Count]; public int Ticks, Wounds, Counters, Perfects, Combo, Rides, Divine; public float Low = 1; public Pigment Last;

        public void Note(Battle b)
        {
            Ticks++; var h = b.Hero; Combo = Mathf.Max(Combo, b.Combo); Low = Mathf.Min(Low, h.Hp / h.MaxHp); if (h.Mode == HeroMode.Surf) Rides++; if (h.IsDivine) Divine++;
            foreach (var e in b.Events) switch (e.Kind)
                {
                    case EventKind.StrikeActive when e.Pigment != Pigment.None: Used[(int)e.Pigment]++; Last = e.Pigment; break;
                    case EventKind.HeroHurt: Wounds++; break; case EventKind.CounterHit: Counters++; break; case EventKind.PerfectDodge: Perfects++; break;
                }
        }

        public float this[string what] => what switch { "combo" => Combo, "seconds" => Ticks / 60f, "wounds" => Wounds, "counters" => Counters, "perfects" => Perfects, "calm" => Wounds == 0 ? 1 : 0, "divine" => Divine / 60f, "rides" => Rides / 60f, _ => 0 };

        /// <summary>The colours of the wheel from most to least used. Ties go to the one that comes first.</summary>
        public List<Pigment> Ranking() { var l = new List<Pigment>(); for (int k = 1; k < Pigments.Count; k++) if (((Pigment)k).Opposite() != Pigment.None) l.Add((Pigment)k); l.Sort((a, b) => Used[(int)b] != Used[(int)a] ? Used[(int)b].CompareTo(Used[(int)a]) : a.CompareTo(b)); return l; }
    }

    public sealed partial class Battle
    {
        public const int Settle = 78, Swell = 34;      // ticks: before a choice counts, and between the choice and the stroke
        Duel duel = new(); int finaleT, curtain;
        /// <summary>The three last strokes on offer, one for each attack button: red, yellow, blue. Null while there is nothing to choose.</summary>
        public Offer[] Offers; public int Chosen = -1;
        public bool Choosing => Offers != null && Chosen < 0 && finaleT > Settle;
        /// <summary>Ticks in which she only holds her last pose.</summary>
        public int Curtain => curtain;
        /// <summary>What earlier fights offered, newest last, so that nothing comes back soon: w:way, c:colour, y:reason.</summary>
        public readonly List<string> Past = new(); public int Hour = 12;

        /// <summary>The world waits while the player chooses how to remember the guardian. Then she paints it.</summary>
        void Finale(in InputFrame i)
        {
            finaleT++; Offers ??= Offered(); if (Chosen < 0)
            {
                int k = i.R ? 0 : i.Y ? 1 : i.B ? 2 : -1; if (k < 0 || finaleT <= Settle) return;      // whoever was still striking when the guardian fell has not chosen anything
                Chosen = k; finaleT = 0; Boss.Tint = Offers[k].Colour; Emit(EventKind.FinalPick, Offers[k].Colour, Boss.Pos, foe: Boss.Id, count: k); return;
            }
            var o = Offers[Chosen]; var way = Data.Finale(o.Way); if (finaleT < Swell) return;
            if (finaleT == Swell)
            {
                var to = Flat(Boss.Pos - Hero.Pos); to = to.sqrMagnitude > .1f ? to.normalized : Hero.Forward; Hero.Pos = Walls != null ? Keep(Flat(Boss.Pos) - to * Boss.Def.stand, 0) : Flat(Boss.Pos) - to * Boss.Def.stand; Hero.Finish(Data.Strikes[way.Strike], o.Colour, to, way.through * Boss.Def.stand, way.late + way.hold, this); Emit(EventKind.FinalStroke, o.Colour, Boss.Pos, to, foe: Boss.Id, size: Hero.StrikeLands + way.late); return;
            }
            Hero.Step(new InputFrame { CameraYaw = i.CameraYaw }, this); if (finaleT < Swell + Hero.StrikeLands + way.late) return;
            Boss.Dead = true; curtain = way.hold; Emit(EventKind.BossDown, o.Colour, Boss.Pos, foe: Boss.Id); finaleT = 0; duel = new Duel();
            for (int k = 0; k < Count; k++) { ref var a = ref Agents[k]; if (!Hittable(a) || Flat(a.Pos - Boss.Pos).magnitude > 34) continue; a.Hp = 0; a.Tint = o.Colour; Kills++; Emit(EventKind.Kill, o.Colour, a.Pos, count: a.Type); Toss(ref a, Flat(a.Pos - Boss.Pos).normalized * 9 + Vector3.up * 8); }
        }

        /// <summary>Red: the colour used most. Blue: the one across the wheel. Yellow, in the middle: whatever else this fight was about.</summary>
        Offer[] Offered()
        {
            var rank = duel.Ranking(); var main = duel.Used[(int)rank[0]] > 0 ? rank[0] : Boss.Tint.Opposite() != Pigment.None ? Boss.Tint : Pigment.R; var other = main.Opposite(); var (third, why) = Third(rank, main, other);
            var ways = new List<(float worth, string id)>(); foreach (var w in Data.Finales) if (w.gentle || !Boss.Gentle) ways.Add((Mathf.Min(1.4f, duel[w.need] / w.per) * Rng.Range(.7f, 1.3f) + Rng.Range(0f, .5f) - 2.4f * Seen("w:" + w.id), w.id)); ways.Sort((a, b) => a.worth != b.worth ? b.worth.CompareTo(a.worth) : string.CompareOrdinal(a.id, b.id));
            return new[] { new Offer { Colour = main, Way = ways[0].id, Why = "most" }, new Offer { Colour = third, Way = ways[1].id, Why = why }, new Offer { Colour = other, Way = ways[2].id, Why = "opposite" } };
        }

        int Seen(string tag) { int n = 0; foreach (var p in Past) if (p == tag) n++; return n; }

        (Pigment, string) Third(List<Pigment> rank, Pigment main, Pigment other)
        {
            Pigment best = Pigment.None; string why = ""; float most = -99;
            void Try(Pigment p, string reason, float worth) { if (p == main || p == other || p == Pigment.None) return; worth = worth * Rng.Range(.7f, 1.3f) - .9f * Seen("c:" + p) - .5f * Seen("y:" + reason); if (worth > most) { most = worth; best = p; why = reason; } }
            if (duel.Wounds == 0 && duel.Ticks > 900) Try(Pigment.W, "calm", 1.3f); if (duel.Low < .22f) Try(Pigment.V, "close", 1.2f); if (duel.Counters > 2) Try(Pigment.K, "counters", .5f + .1f * duel.Counters);
            for (int k = 1; k < rank.Count && duel.Used[(int)rank[k]] > 0 && k < 3; k++) Try(rank[k], "second", .8f - .15f * k); Try(Boss.Def.Pigment, "own", .75f); Try(Hour < 5 || Hour > 20 ? Pigment.I : Hour < 9 ? Pigment.M : Hour < 17 ? Pigment.A : Pigment.O, "hour", .6f);
            int from = Rng.Range(0, rank.Count); for (int n = 0, k = from; n < rank.Count; n++, k = (k + 1) % rank.Count) if (duel.Used[(int)rank[k]] == 0 && rank[k] != main && rank[k] != other) { Try(rank[k], "never", .65f); break; }
            return best != Pigment.None ? (best, why) : (rank[^1] == main || rank[^1] == other ? rank[^3] : rank[^1], "never");
        }

        /// <summary>What to remember of these offers for the next fights.</summary>
        public static void Remember(List<string> past, Offer[] offers) { foreach (var o in offers) { past.Add("w:" + o.Way); past.Add("c:" + o.Colour); } past.Add("y:" + offers[1].Why); while (past.Count > 14) past.RemoveAt(0); }
    }
}
