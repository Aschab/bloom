using System;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Every guardian can be chosen from the title and fought on its own, in any order. Each fight is written down with a verdict, so that the ones that work can be told from the ones that do not.</summary>
    public sealed partial class Game
    {
        /// <summary>The fight that is going on.</summary>
        sealed class Trial
        {
            public readonly string Foe; public readonly Fight Now; float open = -1, tipT; int combo; string told = ""; readonly System.Collections.Generic.Dictionary<string, int> pain = new(); public float End = -1; public string Tip;      // Tip: what Tabi says now
            public Trial(string foe, int wash) { Foe = foe; Now = new Fight { who = foe, wash = wash, when = DateTime.Now.ToString("yyyy-MM-dd HH:mm") }; }

            public void Note(Battle b)
            {
                if (b.Boss is not { } o || o.Dead) return; if (!o.Dying && b.Hero.Mode != HeroMode.Dead) Now.seconds += Dt; if (o.Sealed) Now.lost = Mathf.Max(Now.lost, o.Stuck / 60f); Now.combo = combo = Mathf.Max(combo, b.Combo); Now.left = o.Share; if (open >= 0 && (o.Bare == 0 || o.Dying)) { Now.damage.Add(open - o.Share); open = -1; }
                if ((tipT -= Dt) <= 0) Tip = null; if (o.Stuck == 0) told = ""; string id = "tip." + o.Id + "."; if (o.Advice is { } now && now != told && Tip == null) { told = now; Say(id + now); }      // nothing has worked for a while, or it has become something else
                foreach (var e in b.Events) switch (e.Kind) { case EventKind.Blight when e.Count == 4: Now.opened++; open = o.Share; if (Now.found <= 0) Now.found = Now.seconds; break; case EventKind.HeroHurt: Now.hurt++; if (o.Move is { damage: > 0 }) { string k = id + o.Doing; int n = pain[k] = (pain.TryGetValue(k, out int was) ? was : 0) + 1; if (n == 2 && Tip == null) Say(k, o.Move); } break; }
            }
            /// <summary>Attacks that many guardians share have a hint of their own.</summary>
            void Say(string key, MoveDef m = null) { Tip = Loc.Knows(key) || m == null || m.acts == "" ? key : "tip.any." + m.Acts[0].TrimEnd(digits); tipT = 5.5f; }
        }

        /// <summary>All guardians in the order of their worlds, beginning with the valley.</summary>
        static readonly string[][] worlds = { new[] { "general", "wolf", "serpent" }, new[] { "jade", "heron", "peony", "carp", "lions" }, new[] { "wave", "bell", "lantern", "mother", "captain" }, new[] { "stag", "moth", "fox", "weaver", "hill" }, new[] { "falcon", "sundial", "scarab", "prism", "caravan" }, new[] { "mountain", "bride", "monk", "brothers", "wind" }, new[] { "empress", "dance", "hand", "gambler", "eraser" } };
        static readonly char[] digits = "0123456789".ToCharArray(); static readonly string[] verdicts = { "trial.none", "trial.keep", "trial.work", "trial.drop" }; Trial trial; int trialWash;

        static string Clock(float s) => $"{(int)s / 60}:{(int)s % 60:00}";
        /// <summary>The best time and the latest verdict.</summary>
        static string Mark(string who) { float best = 0; int say = 0, tries = 0; foreach (var f in Store.Fights) { if (f.who != who) continue; tries++; if (f.verdict > 0) say = f.verdict; if (f.won && (best == 0 || f.seconds < best)) best = f.seconds; } return tries == 0 ? Loc.Get("trial.new") : (best > 0 ? Clock(best) : Loc.Get("trial.open")) + (say > 0 ? "   " + Loc.Get(verdicts[say]) : ""); }

        static int World(string who) => Mathf.Max(0, Array.FindIndex(worlds, w => Array.IndexOf(w, who) >= 0));
        static bool Beaten(string who) { foreach (var f in Store.Fights) if (f.won && f.who == who) return true; return false; }
        Row Wash() => new() { Label = () => Loc.Get("trial.wash"), Value = () => Loc.Get("wash." + (trialWash + 1)), Adjust = d => trialWash = (trialWash + d + 3) % 3 };

        /// <summary>First the worlds, then the guardians of one of them.</summary>
        void Guardians()
        {
            var p = new Page { Title = Loc.Get("trial.title"), Text = Loc.Get("trial.text"), Back = screens.Pop, At = 1 + (trial != null ? World(trial.Foe) : 0) }; p.Rows.Add(Wash()); for (int k = 0; k < worlds.Length; k++) { int w = k; p.Rows.Add(new Row { Label = () => Loc.Get("trial.world." + w), Value = () => Loc.Get("trial.beaten").Replace("{count}", Array.FindAll(worlds[w], Beaten).Length.ToString()).Replace("{all}", worlds[w].Length.ToString()), Go = () => Guardians(w) }); } p.Rows.Add(Do("common.back", screens.Pop)); screens.Push(p);
        }

        void Guardians(int world)
        {
            var p = new Page { Title = Loc.Get("trial.world." + world), Back = screens.Pop, At = 1 }; p.Rows.Add(Wash()); foreach (var id in worlds[world]) { string who = id; p.Rows.Add(new Row { Label = () => Loc.Get("name." + who), Value = () => Mark(who), Go = () => Meet(who) }); } p.Rows.Add(Do("common.back", screens.Pop)); if (trial != null && World(trial.Foe) == world) p.At = 1 + Array.IndexOf(worlds[world], trial.Foe); screens.Push(p);
        }

        void Meet(string who) => veil.Through(() => { Challenge(who, NextSeed(), trialWash); });

        /// <summary>One guardian at full strength against everything she has learned.</summary>
        public void Challenge(string who, uint s, int wash) { Arena(who, 0, s, wash); trial = new Trial(who, wash); introT = 2.6f; hud.Banner("name." + who, Look.Ink, true); hud.Line("blight." + who); Overture(); }

        /// <summary>Waits until the guardian has fallen or the player has, and lets the moment pass.</summary>
        void Judge(float dt)
        {
            bool won = battle.Boss is null or { Dead: true }, lost = battle.Hero.Mode == HeroMode.Dead; if (trial.End < 0) { if (won || lost) trial.End = won ? 4.5f : 1.8f; return; } if ((trial.End -= dt) > 0) return; trial.End = 1e9f; var f = trial.Now; f.won = won; if (won) f.left = 0; Store.Fights.Add(f); Store.SaveFights(); veil.Through(() => Verdict(f));
        }

        void Verdict(Fight f)
        {
            int w = World(f.who), n = Array.IndexOf(worlds[w], f.who) + 1; string next = n < worlds[w].Length ? worlds[w][n] : worlds[(w + 1) % worlds.Length][0]; string text = $"{Loc.Get("done.time")}  <b>{Clock(f.seconds)}</b>      {Loc.Get("trial.found")}  <b>{(f.opened > 0 ? Clock(f.found) : "–")}</b>\n{Loc.Get("trial.opened")}  <b>{f.opened}</b>      {Loc.Get("done.best")}  <b>{f.combo}</b>";
            screens.Push(new Page { Title = Loc.Get(f.won ? "trial.won" : "trial.lost").Replace("{name}", Loc.Get("name." + f.who)), Text = text, At = 1, Rows = { new Row { Label = () => Loc.Get("trial.verdict"), Value = () => Loc.Get(verdicts[f.verdict]), Adjust = d => { f.verdict = (f.verdict + d + 4) % 4; Store.SaveFights(); } }, Do("trial.again", () => Meet(f.who)), new Row { Label = () => Loc.Get("trial.next").Replace("{name}", Loc.Get("name." + next)), Go = () => Meet(next) }, Do("trial.choose", Guardians), Do("trial.painting", () => Show(() => Verdict(f))), Do("common.title", () => veil.Through(Title)) } });
        }
    }
}
