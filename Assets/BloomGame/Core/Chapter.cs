using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomGame.Core
{
    public enum SiteState : byte { Hidden, Open, Fighting, Waiting, Done }
    public enum NewsKind : byte { Opened, Wave, Boss, Cleared, Done, Reward, Finished, Lost, Painted }      // Painted: a stroke reached something that waits for colour

    /// <summary>A place where something is to be done: a side quest, something hidden, or where the guardian waits.</summary>
    public sealed class Site
    {
        public SiteDef Def; public SiteState State; public int Wave, Left, Total; public float Hold; public bool Right;      // Right: the last stroke on it had its colour
        public Vector3 Pos => Def.Pos; public Pigment Pigment => Def.pigment == "" ? Pigment.None : Pigments.Parse(Def.pigment);
        public bool Find => Def.kind is "jar" or "shrine" or "scroll";
        public bool Canvas => Find || Def.kind is "banner" or "tree";      // painted as it stands. A well has to be won first
        /// <summary>Takes colour from strokes right now.</summary>
        public bool Thirsty => Canvas && State == SiteState.Open || Def.kind == "well" && State == SiteState.Waiting;
    }

    public struct News { public Pigment Pigment; public NewsKind Kind; public Site Site; }

    /// <summary>The course of one chapter: the way in, side quests in any order, then the guardian. Runs after every battle step and never touches a scene.</summary>
    public sealed class Chapter
    {
        public const float HoldTicks = 420, Seen = 80, Forgotten = 118;      // HoldTicks: a well also fills by itself while she stands beside it. Seen: how far away a camp is set up
        public readonly Plan Plan; public readonly Site[] Sites; public readonly List<News> News = new(8); public readonly Queue<Site> Rewards = new(); public readonly List<string> Cleared = new();
        public bool Arrived, Finished, Lost, Wait; public int Shield;      // Shield: a quiet moment after a victory. Wait: the army holds back while Tabi explains how to walk
        sealed class Camp { public Vector3 At; public float Yaw; public string Who; public byte Group; public bool Here, Over; public Site Of; }
        readonly List<Camp> camps = new(); int arrival, clock; bool quiet;

        public Chapter(Plan p)
        {
            Plan = p; Sites = Array.ConvertAll(p.Sites, s => new Site { Def = s }); for (int k = 0; k < Def.camps.Length; k++) { var c = Def.camps[k]; camps.Add(new Camp { At = new Vector3(c.x, 0, c.z), Yaw = c.yaw, Who = c.who, Group = (byte)(20 + k) }); }
            foreach (var s in Sites) if (s.Canvas && s.Def.guard != "") camps.Add(new Camp { At = s.Pos + new Vector3(0, 0, -5), Yaw = 180, Who = s.Def.guard, Group = Group(s), Of = s });
        }

        public ChapterDef Def => Plan.Def;
        public Site this[string id] => Array.Find(Sites, s => s.Def.id == id);
        public Site Gate => Sites[^1];
        public Site Active { get { foreach (var s in Sites) if (s.State is SiteState.Fighting or SiteState.Waiting) return s; return null; } }
        public int Done { get { int n = 0; foreach (var s in Sites) if (s.Def.kind == Def.quest && s.State == SiteState.Done) n++; return n; } }
        public bool Ready => Done >= Def.needed;
        /// <summary>How many strokes of a phrase mix here: the General guards the secondary colours, the Serpent the tertiary ones.</summary>
        int Tier => Mathf.Min(3, Def.Index + 1);
        byte Group(Site s) => (byte)(200 + Array.IndexOf(Sites, s));
        public uint RewardSeed(Site s) { uint h = (Plan.Seed + (uint)Def.Index * 7919) * 2654435761; foreach (char c in s.Def.id) h = (h ^ c) * 16777619; return h; }

        /// <summary>The pool of cards a finished place offers. A chapter can keep one for the quest that opens the way to its guardian.</summary>
        public string Reward(Site s)
        {
            if (s.Def.reward != "" || s.Def.kind != Def.quest) return s.Def.reward; int n = 0;
            foreach (var id in Cleared) if (this[id] is { } c && c.Def.kind == Def.quest && ++n == Def.needed) return c == s ? Def.reward : ""; return "";
        }

        /// <summary>Puts a fresh or continued chapter into the battle.</summary>
        public void Enter(Battle b)
        {
            Plan.Shape(b); b.Hero.Tier = Mathf.Max(Tier, b.Data.Gift.Tier); b.Population = 0; b.Breath = Def.breath; Rank(b); var last = Cleared.Count > 0 ? this[Cleared[^1]] : null;
            b.Hero.Pos = last != null ? last.Pos + new Vector3(0, 0, -6) : new Vector3(Def.startX, 0, Def.startZ); Arrived = last != null || Def.arrival.Length == 0; foreach (var c in camps) c.Over = c.Of is { State: SiteState.Done } || (c.At - b.Hero.Pos).magnitude < 22; Settle(b); Open(b); Shield = 180;
        }

        public void Load(IEnumerable<string> cleared) { foreach (var id in cleared) { var s = this[id]; if (s == null || s.State == SiteState.Done) continue; s.State = SiteState.Done; Cleared.Add(id); } Finished = Gate.State == SiteState.Done; }

        void Rank(Battle b) => b.Rank = Def.Index == 0 ? 0 : Mathf.Min(3, Def.Index + (Ready ? 1 : 0));
        void Tell(NewsKind k, Site s) => News.Add(new News { Kind = k, Site = s });

        void Open(Battle b)
        {
            if (!Arrived) return; foreach (var s in Sites) if (s.State == SiteState.Hidden && (s != Gate || Ready)) { s.State = SiteState.Open; Tell(NewsKind.Opened, s); }
        }

        public void Step(Battle b)
        {
            News.Clear(); if (Finished || Lost) return;
            if (b.Hero.Mode == HeroMode.Dead && b.Hero.ModeT > 110) { Lost = true; Tell(NewsKind.Lost, null); return; }
            if (Shield > 0) Shield--; if (++clock % 20 == 0) Settle(b); if (!Arrived) { Arrive(b); return; } Paint(b); var active = Active;
            int want = Def.population[Mathf.Min(Done, Def.population.Length - 1)]; if (active != null) want = active == Gate && Gate.Def.kind == "wolf" ? 0 : want / 3; if (Shield > 0) want /= 4; b.Population = quiet ? 0 : want;
            if (active == null) { foreach (var s in Sites) if (s.State == SiteState.Open && !s.Canvas && Within(b, s, s.Def.radius) && (s.Def.kind != "wolf" || Hold(b, s, 90))) { Begin(b, s); break; } return; }
            if (active != Gate) Well(b, active); else if (b.Boss is { Dead: true, Fallen: > 150 } || b.Boss == null) Complete(b, active);
        }

        /// <summary>Sends every camp home, so that a lesson can be filmed on an empty map.</summary>
        public void Disband() { camps.Clear(); quiet = true; }

        /// <summary>Camps are set up when she comes near and struck again when she leaves without having woken them, so that a big map never holds more soldiers than are seen.</summary>
        void Settle(Battle b)
        {
            foreach (var c in camps)
            {
                if (c.Over) continue; var d = c.At - b.Hero.Pos; d.y = 0; float m = d.magnitude; bool peace = b.Boss is not { Dead: false };
                if (!c.Here) { if (m < Seen && peace && Arrived && b.Count < Battle.Max - 90) { b.SpawnBlock(c.At, c.Yaw, c.Who, c.Group, true); c.Here = true; } continue; }
                if (b.Left(c.Group) == 0) c.Over = true; else if (m > Forgotten && b.Dismiss(c.Group)) c.Here = false;
            }
        }

        /// <summary>Strokes colour banners, trees and wells. The colour they ask for fills them in three strokes; any other colour works too, only slower. Hidden things take any colour.</summary>
        void Paint(Battle b)
        {
            for (int k = 0, told = b.Events.Count; k < told; k++)
            {
                var e = b.Events[k]; if (e.Kind != EventKind.StrikeActive) continue;
                foreach (var s in Sites)
                {
                    if (!s.Thirsty) continue; var d = s.Pos - e.Pos; d.y = 0; float m = d.magnitude, near = s.Def.kind == "well" ? 2.8f : 1.4f; if (m > e.Size + near || m > near + 1.4f && e.Strike.Shape != Shape.Disc && Mathf.Abs(Mathf.DeltaAngle(e.Yaw, Hero.YawOf(d))) > 75) continue;
                    s.Right = s.Find || e.Pigment == s.Pigment || e.Pigment == Pigment.W || b.Hero.IsDivine; s.Hold = Mathf.Min(1, s.Hold + (s.Find ? s.Def.kind == "scroll" ? .5f : 1 : s.Right ? .34f : .09f)); News.Add(new News { Kind = NewsKind.Painted, Site = s, Pigment = e.Pigment }); if (s.Hold >= 1) Complete(b, s);
                }
            }
        }

        static bool Within(Battle b, Site s, float r) { var d = b.Hero.Pos - s.Pos; d.y = 0; return d.magnitude < r; }
        static bool Hold(Battle b, Site s, float ticks) { bool inside = Within(b, s, s.Def.radius); s.Hold = Mathf.Clamp(s.Hold + (inside ? 1 / ticks : -.02f), 0, 1); return s.Hold >= 1; }

        void Arrive(Battle b)
        {
            if (Wait || b.Left(10) > 3) return; if (arrival == Def.arrival.Length) { Arrived = true; Shield = 60; Open(b); return; }
            var at = new Vector3(Def.startX, 0, Def.startZ + 20 + arrival * 4); if (b.Hero.Pos.z > at.z - 6) at.z = b.Hero.Pos.z + 16; b.SpawnBlock(at, 180, Def.arrival[arrival++], 10, false); Tell(NewsKind.Wave, null);
        }

        void Begin(Battle b, Site s)
        {
            s.State = SiteState.Fighting; s.Hold = 0; if (s != Gate) { Wave(b, s); return; }
            b.ClearAround(s.Pos, 12); b.Boss = Boss.Make(Array.Find(b.Data.Bosses, x => x.id == s.Def.kind), s.Pos, RewardSeed(s)); if (Done > Def.needed) b.Boss.Favour(b); Tell(NewsKind.Boss, s);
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
            var h = b.Hero; s.State = SiteState.Done; s.Hold = 1; Cleared.Add(s.Def.id); Tell(NewsKind.Done, s);
            switch (s.Def.kind)
            {
                case "jar": b.Harvest += Def.questInk * 2; h.Soak(b.Rng.Value < .34f ? Pigment.R : b.Rng.Value < .5f ? Pigment.Y : Pigment.B); break;
                case "shrine": h.Heal(h.MaxHp * .5f); h.White = Mathf.Min(b.Data.Hero.whiteMax, h.White + 1); break;
                case "scroll": break;
                default: h.Heal(s.Canvas ? h.MaxHp * .08f : h.MaxHp * .3f + b.Build.Mend); if (s != Gate) b.Harvest += Def.questInk; Shield = Mathf.Max(Shield, s.Canvas ? 150 : 420); break;
            }
            if (s == Gate) { Finished = true; int next = Def.Index + 2; if (next <= 3) b.Emit(EventKind.Learn, next == 2 ? Pigment.O : Pigment.M, h.Pos, count: next); Tell(NewsKind.Finished, s); } if (Reward(s) != "") Rewards.Enqueue(s); Tell(NewsKind.Reward, s); Rank(b); Open(b);
        }
    }
}
