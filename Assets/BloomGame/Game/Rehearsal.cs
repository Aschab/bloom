using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>
    /// Acts out one lesson for the camera and writes down which button was pressed when. Share/Tools/clips.sh films every row of ArtSource/clips.csv this way and makes the clips on the lesson cards.
    /// Script: R Y B strike, W before one of them holds white, J jump, D meet the next blow (dodge, or jump if it rolls low), S surf, F the Goddess, N the colours that are needed now, U walk up to the target, E walk away from it, M walk on, L look around, V follow a vein, H wait until a guardian begins a move, . wait a little.
    /// </summary>
    public sealed class Rehearsal
    {
        [Serializable] sealed class Press { public string key; public float at, to; }
        [Serializable] sealed class Notes { public float seconds; public List<Press> presses = new(); }
        public const int Start = 60;      // the first frame that is filmed
        readonly Game game; readonly string script; readonly Notes notes = new(); readonly Dictionary<string, Press> held = new(); readonly bool hud; int at, wait, tick, age; string queue = ""; char now = '.'; Site easel; bool white, struck;

        /// <summary>Row: id;map;tier;white;place;who;boss;moves;phase;seconds;hud;near;turn;script. Place is x,z,yaw or the name of a site, with a distance to it; a guardian brings its own. Moves are the guardian's, or "empty" for a map without camps and "full" for a well that is ready. Turn is how far the camera stands aside, and how far it looks up or down. Who are soldiers in front of her.</summary>
        public Rehearsal(Game g, string row)
        {
            var c = row.Split(';'); float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); game = g; int map = int.Parse(c[1]); string place = c[4], boss = c[6]; notes.seconds = F(c[9]); hud = c[10] == "1"; var view = c[12].Split('/'); script = c[13];
            var p = place.Split(','); bool site = p.Length < 3 && boss == ""; g.Stage(map, site ? p[0] : "", boss, c[7], int.Parse(c[8]), F(c[11])); var b = g.Battle; b.Hero.Tier = int.Parse(c[2]); b.Hero.White = int.Parse(c[3]); Vector3 pos; float yaw;
            if (site) { easel = g.Chapter[p[0]]; float far = p.Length > 1 ? F(p[1]) : 7; var way = p[0].StartsWith("tree") ? -QuestView.Wind : Vector3.forward; if (p[0].StartsWith("well") && far > 20) { var v = g.Chapter.Plan.Veins[Array.IndexOf(g.Chapter.Sites, easel)]; int k = v.Length / 4; pos = new Vector3(v[k].x, 0, v[k].y); way = new Vector3(v[k + 2].x, 0, v[k + 2].y) - pos; } else pos = easel.Pos - way * far; yaw = Hero.YawOf(way); }
            else if (boss != "") { pos = b.Hero.Pos; yaw = 0; }
            else { pos = new Vector3(F(p[0]), 0, F(p[1])); yaw = F(p[2]); }
            b.Hero.Pos = pos; b.Hero.Yaw = yaw; int row_ = 0; foreach (var part in c[5].Split('/', StringSplitOptions.RemoveEmptyEntries)) { var w = part.Split('@'); b.SpawnBlock(pos + Hero.Dir(yaw) * F(w[1]), yaw + 180, w[0], (byte)(90 + row_++), false); } g.Aim(pos, yaw + F(view[0]), view.Length > 1 ? F(view[1]) : 0, hud);
        }

        void Key(string k, int ticks) { float t = (tick - Start) / 60f; if (held.TryGetValue(k, out var p) && p.to >= t - .02f) { p.to = t + ticks / 60f; return; } p = new Press { key = k, at = t, to = t + ticks / 60f }; held[k] = p; notes.presses.Add(p); }
        void Do(char c, int ticks) { now = c; wait = ticks; age = 0; struck = false; }

        /// <summary>Where she is headed: a guardian, something to paint, or the nearest soldier.</summary>
        Vector3 Target(Battle b, out float gap)
        {
            var h = b.Hero.Pos; var d = Vector3.forward * 99; gap = 0; if (b.Boss is { } o && o.Body.Count > 0) { foreach (var p in o.Body) { var v = (Vector3)p - h; v.y = 0; if (v.magnitude - p.w < d.magnitude - gap) { d = v; gap = p.w; } } return d; } if (easel is { Thirsty: true }) { d = easel.Pos - h; d.y = 0; gap = easel.Find ? .4f : 1.2f; return d; }
            for (int k = 0; k < b.Count; k++) if (Battle.Hittable(b.Agents[k]) && (b.Agents[k].Pos - h).sqrMagnitude < d.sqrMagnitude) { d = b.Agents[k].Pos - h; d.y = 0; } return d;
        }

        /// <summary>The strokes that would do something now: written back, breaking a cage, cracking a plate, or the colour of what waits for paint.</summary>
        string Needed(Battle b)
        {
            if (easel != null && easel.Thirsty) return easel.Find ? "R" : easel.Pigment.Recipe(); if (b.Boss is not { } o) return "R"; if (o is General { Caged: true } g) return g.Wall[(int)(Mathf.Repeat(b.Hero.Yaw + 30, 360) / 60) % General.Walls].Recipe();
            if (o.Forbids) return o.Calls[0] == Pigment.R ? "B" : "R"; for (int k = 0; k < o.Calls.Count; k++) if (!o.Met[k]) return o.Calls[k].Recipe(); var s = new Spot[5]; int n = o.Spots(s); for (int k = 0; k < n; k++) if (s[k].Wanted && !s[k].Gone) return s[k].Colour.Recipe(); for (int k = 0; k < n; k++) if (o is General && !s[k].Gone && s[k].Colour != Pigment.K) return s[k].Colour.Recipe(); return "RYB"[tick / 20 % 3].ToString();
        }

        public InputFrame Next(Battle b, float yaw)
        {
            tick++; age++; var h = b.Hero; h.Hp = Mathf.Max(h.Hp, 600); var f = new InputFrame { CameraYaw = yaw }; var d = Target(b, out float gap); var to = d.normalized; if (tick < Start + 8) return f;
            if (wait > 0) { wait--; Going(ref f, b, to, d.magnitude - gap, yaw); if (now == 's' && h.Mode == HeroMode.Strike && h.StrikeT >= h.S + h.Strike.A) wait = 0; if (wait > 0) return f; }
            if (h.Mode is not (HeroMode.Free or HeroMode.Strike) || h.Mode == HeroMode.Strike && h.StrikeT < h.S + h.Strike.A) return f; if (queue == "" && at >= script.Length) return f;
            char c = queue != "" ? queue[0] : script[at++]; if (queue != "") queue = queue[1..]; if (c == 'N') { queue = Needed(b) + queue; c = queue[0]; queue = queue[1..]; } if (c == 'W') { white = true; c = script[at++]; }
            switch (c)
            {
                case 'R': case 'Y': case 'B': f.R = c == 'R'; f.Y = c == 'Y'; f.B = c == 'B'; f.Move = to; if (h.Ink > 0) Key("Move", 14); f.White = white; if (white) Key("White", 26); white = false; Key(f.R ? "Red" : f.Y ? "Yellow" : "Blue", 9); Do('s', 40); break;
                case 'J': f.Jump = true; Key("Jump", 9); Do('j', 13); break;
                case 'F': f.Goddess = true; Key("Goddess", 16); Do('.', 55); break;
                case 'S': f.Dodge = f.HoldDodge = true; f.Move = Hero.Dir(h.Yaw); Key("Dodge", 100); Do('S', 100); break;
                case 'D': Do('D', 260); break; case 'H': Do('H', 240); break; case 'U': Do('U', 150); break; case 'E': Do('E', 60); break; case 'M': Do('M', 70); break; case 'L': Do('L', 64); break; case 'V': Do('V', 330); break; default: Do('.', 12); break;
            }
            return f;
        }

        void Going(ref InputFrame f, Battle b, Vector3 to, float left, float yaw)
        {
            var h = b.Hero; switch (now)
            {
                case 'S': f.HoldDodge = true; f.Move = easel != null && left > 6 ? to : Hero.Dir(h.Yaw); break;
                case 'U': if (Meet(ref f, b, to)) { now = 'D'; break; } if (left < 1.9f) { wait = 0; break; } f.Move = to; Key("Move", 3); break;
                case 'E': f.Move = -to; Key("Move", 3); break; case 'M': f.Move = easel != null ? to : Hero.Dir(h.Yaw); Key("Move", 3); break; case 'L': f.CameraYaw = yaw + 2.4f * Mathf.Sin(age * .098f); Key("Look", 3); break;
                case 'V': var v = game.Chapter.Plan.Veins[Array.IndexOf(game.Chapter.Sites, easel)]; int best = 0; for (int k = 0; k < v.Length; k++) if ((v[k] - new Vector2(h.Pos.x, h.Pos.z)).sqrMagnitude < (v[best] - new Vector2(h.Pos.x, h.Pos.z)).sqrMagnitude) best = k; var next = v[Mathf.Min(best + 2, v.Length - 1)]; var way = new Vector3(next.x, 0, next.y) - h.Pos; way.y = 0; if (way.magnitude > 2) { f.Move = way.normalized; Key("Move", 3); } break;
                case 'H': if (b.Boss is { Move: not null } o && o.T > o.Move.W - 24) wait = 0; break;
                case 'D': if (struck) { if (age > 22) wait = 0; } else Meet(ref f, b, to); break;
            }
        }

        /// <summary>Dodges or jumps the blow that is about to land, if there is one.</summary>
        bool Meet(ref InputFrame f, Battle b, Vector3 to)
        {
            foreach (var t in b.Threats)
            {
                if (!t.Sure || t.Left <= 0 || t.Left >= (t.Low ? 17 : 7)) continue; struck = true; age = 0;
                if (t.Low) { f.Jump = true; Key("Jump", 9); } else { f.Dodge = true; f.Move = b.Boss != null ? Hero.Dir(Hero.YawOf(to) + 78) : to; Key("Dodge", 9); } return true;
            }
            return false;
        }

        public void Write(string folder) { foreach (var p in notes.presses) p.to = Mathf.Min(p.to, notes.seconds); notes.presses.RemoveAll(p => p.at >= notes.seconds || p.to <= 0); File.WriteAllText(folder + "/keys.json", JsonUtility.ToJson(notes)); }
        public int Frames => Start + Mathf.RoundToInt(notes.seconds * 60);
    }
}
