using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum SiteState : byte { Hidden, Open, Fighting, Waiting, Done }
    public enum NewsKind : byte { Opened, Wave, Boss, Cleared, Done, Reward, Finished, Lost }

    [Serializable] public sealed class SiteDef { public string id, kind, reward, pigment = ""; public float x, z, radius; public Vector3 Pos => new(x, 0, z); }
    [Serializable] public sealed class PropDef { public string id; public float x, z, yaw, s = 1, r; }      // r: blocks the way
    [Serializable] public sealed class CampDef { public float x, z, yaw; public string who; }
    [Serializable] public sealed class ChapterDef
    {
        public string id; public float halfX, halfZ, startX, startZ; public int wellsNeeded = 2; public int[] population; public string[] arrival, waves; public SiteDef[] sites; public CampDef[] camps; public PropDef[] props = Array.Empty<PropDef>();
        /// <summary>Gives a battle the size and obstacles of this place.</summary>
        public void Shape(Battle b) { b.Half = new Vector2(halfX, halfZ); b.Blocks = Array.ConvertAll(Array.FindAll(props, p => p.r > 0), p => new Vector3(p.x, p.z, p.r)); }
        public static ChapterDef Parse(string json) => JsonUtility.FromJson<ChapterDef>(json);
    }

    public sealed class Site { public SiteDef Def; public SiteState State; public int Wave, Left, Total; public float Hold; public Vector3 Pos => Def.Pos; public Pigment Pigment => Def.pigment == "" ? Pigment.None : Pigments.Parse(Def.pigment); }
    public struct News { public NewsKind Kind; public Site Site; }

    /// <summary>The course of one chapter: arrival, the bridge, the wells, the river, the lake. Runs after every battle step and never touches a scene.</summary>
    public sealed class Chapter
    {
        public const float HoldTicks = 120;
        public readonly ChapterDef Def; public readonly Site[] Sites; public readonly List<News> News = new(8); public readonly Queue<Site> Rewards = new(); public readonly uint Seed; public readonly List<string> Cleared = new();
        public bool Arrived, Finished, Lost; public int Shield;      // Shield: a quiet moment after a victory
        int arrival;

        public Chapter(ChapterDef d, uint seed) { Def = d; Seed = seed; Sites = Array.ConvertAll(d.sites, s => new Site { Def = s }); }
        public Site this[string id] => Array.Find(Sites, s => s.Def.id == id);
        public Site Active { get { foreach (var s in Sites) if (s.State is SiteState.Fighting or SiteState.Waiting) return s; return null; } }
        public int Wells { get { int n = 0; foreach (var s in Sites) if (s.Def.kind == "well" && s.State == SiteState.Done) n++; return n; } }
        /// <summary>How many strokes of a phrase mix: the General guards the secondary colours, the Serpent the tertiary ones.</summary>
        int Tier { get { int n = 1; foreach (var s in Sites) if (s.State == SiteState.Done && (s.Def.kind is "general" or "serpent")) n++; return n; } }
        bool Is(string id) => this[id].State == SiteState.Done;
        byte Group(Site s) => (byte)(200 + Array.IndexOf(Sites, s));
        public uint RewardSeed(Site s) { uint h = Seed * 2654435761; foreach (char c in s.Def.id) h = (h ^ c) * 16777619; return h; }

        /// <summary>Puts a fresh or continued chapter into the battle.</summary>
        public void Enter(Battle b)
        {
            Def.Shape(b); b.Hero.Tier = Tier; b.Rank = 0; b.Population = 0; var last = Cleared.Count > 0 ? this[Cleared[^1]] : null;
            b.Hero.Pos = last != null ? last.Pos + new Vector3(0, 0, -6) : new Vector3(Def.startX, 0, Def.startZ); Arrived = last != null; for (int k = 0; k < Def.camps.Length; k++) { var c = Def.camps[k]; var at = new Vector3(c.x, 0, c.z); if ((at - b.Hero.Pos).magnitude > 24) b.SpawnBlock(at, c.yaw, c.who, (byte)(20 + k), true); }
            Open(b); Shield = 180;
        }

        public void Load(IEnumerable<string> cleared) { foreach (var id in cleared) { var s = this[id]; if (s == null || s.State == SiteState.Done) continue; s.State = SiteState.Done; Cleared.Add(id); } }

        void Tell(NewsKind k, Site s) => News.Add(new News { Kind = k, Site = s });

        void Open(Battle b)
        {
            foreach (var s in Sites)
            {
                if (s.State != SiteState.Hidden) continue;
                bool open = s.Def.kind switch { "general" => Arrived, "well" => Is("bridge"), "serpent" => Wells > 0, "wolf" => Wells >= Def.wellsNeeded && Is("river"), _ => false };
                if (open) { s.State = SiteState.Open; Tell(NewsKind.Opened, s); }
            }
        }

        public void Step(Battle b)
        {
            News.Clear(); if (Finished || Lost) return;
            if (b.Hero.Mode == HeroMode.Dead && b.Hero.ModeT > 110) { Lost = true; Tell(NewsKind.Lost, null); return; }
            if (Shield > 0) Shield--; int rank = Mathf.Min(3, Wells + (Is("river") ? 1 : 0)); b.Rank = rank; var active = Active;
            if (!Arrived) { Arrive(b); return; }
            int want = Def.population[Mathf.Min(rank + (Is("bridge") ? 1 : 0), Def.population.Length - 1)]; if (active != null) want = active.Def.kind switch { "well" => want / 3, "wolf" => 0, _ => want / 3 }; if (Shield > 0) want /= 4; b.Population = want;
            if (active == null) { foreach (var s in Sites) if (s.State == SiteState.Open && Within(b, s, s.Def.radius) && (s.Def.kind != "wolf" || Hold(b, s, 90))) { Begin(b, s); break; } return; }
            if (active.Def.kind == "well") Well(b, active); else if (b.Boss is { Dead: true, Fallen: > 150 } || b.Boss == null) Complete(b, active);
        }

        static bool Within(Battle b, Site s, float r) { var d = b.Hero.Pos - s.Pos; d.y = 0; return d.magnitude < r; }
        static bool Hold(Battle b, Site s, float ticks) { bool inside = Within(b, s, s.Def.radius); s.Hold = Mathf.Clamp(s.Hold + (inside ? 1 / ticks : -.02f), 0, 1); return s.Hold >= 1; }

        void Arrive(Battle b)
        {
            if (Def.arrival.Length == 0) { Arrived = true; Open(b); return; }
            if (b.Left(10) > 3) return; if (arrival == Def.arrival.Length) { Arrived = true; Shield = 60; Open(b); return; }
            var at = new Vector3(Def.startX, 0, Def.startZ + 20 + arrival * 4); if (b.Hero.Pos.z > at.z - 6) at.z = b.Hero.Pos.z + 16; b.SpawnBlock(at, 180, Def.arrival[arrival++], 10, false); Tell(NewsKind.Wave, null);
        }

        void Begin(Battle b, Site s)
        {
            s.State = SiteState.Fighting; s.Hold = 0;
            if (s.Def.kind != "well") { b.ClearAround(s.Pos, 12); b.Boss = Boss.Make(Array.Find(b.Data.Bosses, x => x.id == s.Def.kind), s.Pos, RewardSeed(s)); Tell(NewsKind.Boss, s); return; }
            Wave(b, s);
        }

        void Wave(Battle b, Site s)
        {
            var from = b.Hero.Pos - s.Pos; from.y = 0; float yaw = Hero.YawOf(from.sqrMagnitude > 1 ? from : Vector3.back) + (s.Wave == 1 ? 60 : s.Wave == 2 ? -60 : 0);
            b.SpawnBlock(b.Keep(s.Pos - Hero.Dir(yaw) * 11, 0), yaw, Def.waves[s.Wave], Group(s), false); s.Wave++; s.Total = s.Left = b.Left(Group(s)); Tell(NewsKind.Wave, s);
        }

        void Well(Battle b, Site s)
        {
            s.Left = b.Left(Group(s));
            if (s.State == SiteState.Fighting) { if (s.Left <= 3) { if (s.Wave < Def.waves.Length) Wave(b, s); else { s.State = SiteState.Waiting; Shield = 600; Tell(NewsKind.Cleared, s); } } return; }
            if (Hold(b, s, HoldTicks)) Complete(b, s);
        }

        void Complete(Battle b, Site s)
        {
            s.State = SiteState.Done; s.Hold = 1; Cleared.Add(s.Def.id); b.Hero.Heal(b.Hero.MaxHp * .3f + b.Build.Mend); Shield = 420; Tell(NewsKind.Done, s);
            if (Tier > b.Hero.Tier) { b.Hero.Tier = Tier; b.Emit(EventKind.Learn, Tier == 2 ? Pigment.O : Pigment.M, b.Hero.Pos, count: Tier); }
            if (s.Def.kind == "wolf") { Finished = true; Tell(NewsKind.Finished, s); return; }
            Rewards.Enqueue(s); Tell(NewsKind.Reward, s); Open(b);
        }
    }
}
