using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>One brush mark on the battlefield, in metres. Surf marks with the same Run form one path. Foe names a heavy enemy the stroke landed on, Hits how many it touched.</summary>
    [Serializable] public struct Mark { public int Tick, Run; public Pigment Pigment; public Shape Shape; public Vector2 Pos; public float Yaw, Reach, Angle; public byte Weight, Hits; public string Foe; }

    /// <summary>Something worth a place in the painting: a boss defeated, a perfect dodge, a counter, a long combo. Size counts how many it touched.</summary>
    [Serializable] public struct Deed { public int Tick; public string Name; public Pigment Pigment; public Vector2 Pos; public float Size; }

    /// <summary>Remembers a battle for the painter. Paintings are composed from this and nothing else.</summary>
    public sealed class Chronicle
    {
        [Serializable] sealed class File { public List<Mark> marks, surfs, falls; public List<Deed> deeds; public List<string> names; public List<float> values; public int ticks, run; }

        public readonly List<Mark> Marks = new(4096), Surfs = new(1024), Falls = new(2048);      // Falls: where soldiers were struck down
        public readonly List<Deed> Deeds = new(64);
        public readonly Dictionary<string, float> Stats = new();
        public int Ticks;
        int strikeId, strikeMark = -1, run, offset, rideAt; bool surfing;

        public float this[string stat] => Stats.TryGetValue(stat, out var v) ? v : 0;
        public void Count(string stat, float n = 1) => Stats[stat] = this[stat] + n;
        static Vector2 Flat(Vector3 v) => new(v.x, v.z);

        public void Do(string name, Pigment p, Vector3 at, float size = 1) { Deeds.Add(new Deed { Tick = Ticks, Name = name, Pigment = p, Pos = Flat(at), Size = size }); Count(name); }

        public string ToJson() => JsonUtility.ToJson(new File { marks = Marks, surfs = Surfs, falls = Falls, deeds = Deeds, names = new List<string>(Stats.Keys), values = new List<float>(Stats.Values), ticks = Ticks, run = run });

        public static Chronicle FromJson(string json)
        {
            var f = JsonUtility.FromJson<File>(json); var c = new Chronicle { run = f.run, Ticks = f.ticks, offset = f.ticks }; c.Marks.AddRange(f.marks); c.Surfs.AddRange(f.surfs); c.Falls.AddRange(f.falls); c.Deeds.AddRange(f.deeds); for (int k = 0; k < f.names.Count; k++) c.Stats[f.names[k]] = f.values[k]; return c;
        }

        /// <summary>Call once after every battle step.</summary>
        public void Observe(Battle b)
        {
            Ticks = offset + b.Tick; var h = b.Hero;
            foreach (var e in b.Events)
                switch (e.Kind)
                {
                    case EventKind.StrikeActive when e.Pigment != Pigment.None:
                        strikeId = e.StrikeId; strikeMark = Marks.Count;
                        Marks.Add(new Mark { Tick = Ticks, Pigment = e.Pigment, Shape = e.Strike.Shape, Pos = Flat(e.Pos), Yaw = e.Yaw, Reach = e.Size, Angle = e.Strike.angle, Weight = 24 }); break;
                    case EventKind.StrikeHit when e.StrikeId == strikeId && strikeMark >= 0:
                        var m = Marks[strikeMark]; m.Weight = (byte)(e.Pigment is Pigment.W or Pigment.K ? 210 : e.Strike.stop >= 65 ? 155 : 96); m.Hits = (byte)Mathf.Min(250, m.Hits + e.Count); if (e.Foe != null) m.Foe = e.Foe; Marks[strikeMark] = m; break;
                    case EventKind.Kill: Count("kills"); Falls.Add(new Mark { Tick = Ticks, Pigment = e.Pigment, Pos = Flat(e.Pos), Weight = 12 }); if (b.Data.Enemies[e.Count].Cost > 1) Do(b.Data.Enemies[e.Count].Key, e.Pigment, e.Pos); break;
                    case EventKind.BossDown: Do(e.Foe, e.Pigment, e.Pos); if (strikeMark >= 0) { var end = Marks[strikeMark]; end.Weight = 250; end.Foe = e.Foe; Marks[strikeMark] = end; } break;
                    case EventKind.Ascend: Do("goddess", Pigment.W, e.Pos); break;
                    case EventKind.PerfectDodge: Do("perfect", h.LastPigment, e.Pos); break;
                    case EventKind.CounterHit: Do("counter", Pigment.K, e.Pos, e.Count); break;
                    case EventKind.Great: Do("great", e.Pigment, e.Pos, e.Count); break;
                    case EventKind.Flow when e.Count >= 100: Do("flow", e.Pigment, e.Pos, e.Count); break;
                    case EventKind.WhiteGained: Count("white"); break;
                    case EventKind.HeroHurt: Count("hurt"); break; case EventKind.Jump: Count("jumps"); break;
                    case EventKind.HeroDead: Do("falls", Pigment.K, e.Pos); break;
                }
            bool on = h.Mode == HeroMode.Surf; if (on && !surfing) { run++; rideAt = Surfs.Count; } if (!on && surfing && Surfs.Count - rideAt >= 16) { var mid = Surfs[(rideAt + Surfs.Count) / 2]; Do("ride", mid.Pigment, new Vector3(mid.Pos.x, 0, mid.Pos.y), Mathf.Round((Surfs.Count - rideAt) * 8 / 60f)); } surfing = on;
            if (on) { Count("surf", 1 / 60f); if (Ticks % 8 == 0) Surfs.Add(new Mark { Tick = Ticks, Run = run, Pigment = h.LastPigment == Pigment.None ? Pigment.K : h.LastPigment, Pos = Flat(h.Pos), Weight = 40 }); }
            Stats["combo"] = Mathf.Max(this["combo"], b.Combo); Stats["seconds"] = Ticks / 60f;
        }

        /// <summary>Adds each pigment's share of the brushwork (r, y, b, o, g, p and so on) and the share of time spent surfing, how long it lasted and how many fell per minute.</summary>
        public void Weigh()
        {
            float sum = 0; var by = new float[Pigments.Count]; foreach (var m in Marks) { by[(int)m.Pigment] += m.Weight; sum += m.Weight; }
            for (int k = 1; k < Pigments.Count; k++) Stats[((Pigment)k).ToString().ToLowerInvariant()] = sum > 0 ? by[k] / sum : 0;
            Stats["surfing"] = Ticks > 0 ? this["surf"] * 60 / Ticks : 0; Stats["minutes"] = Ticks / 3600f; Stats["pace"] = Ticks > 600 ? this["kills"] * 3600 / Ticks : 0;
        }

        /// <summary>Pigments from most to least used.</summary>
        public Pigment[] Ranking()
        {
            var p = new Pigment[Pigments.Count - 1]; for (int k = 0; k < p.Length; k++) p[k] = (Pigment)(k + 1);
            Array.Sort(p, (a, b) => { int c = this[b.ToString().ToLowerInvariant()].CompareTo(this[a.ToString().ToLowerInvariant()]); return c != 0 ? c : a.CompareTo(b); }); return p;
        }
    }
}
