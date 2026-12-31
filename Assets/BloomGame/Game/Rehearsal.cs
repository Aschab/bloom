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
    /// Script: R Y B strike, H before one of them keeps the button held, T before one strikes out of a dodge, W before one holds white, P rests until the brush glints, J jump, D dodge the next blow, S surf, F the Goddess, N the colours of what waits for paint, U walk up to the target, M walk on, L look around, V follow a vein, . wait a little.
    /// </summary>
    public sealed class Rehearsal
    {
        [Serializable] sealed class Press { public string key; public float at, to; }
        [Serializable] sealed class Notes { public float seconds; public List<Press> presses = new(); }
        public const int Start = 60;      // the first frame that is filmed
        readonly Game game; readonly string script; readonly Notes notes = new(); readonly Dictionary<string, Press> held = new(); readonly bool hud; int at, wait, tick, age; string queue = ""; char now = '.'; Site easel; bool white, struck; char kept;

        /// <summary>Row: id;map;tier;white;place;who;state;seconds;hud;near;turn;own;script. Place is x,z,yaw or the name of a site, with a distance to it. State is "empty" for a map without camps and "full" for a well that is ready. Turn is how far the camera stands aside, and how far it looks up or down. Who are soldiers in front of her, own is what the wheel has sold.</summary>
        public Rehearsal(Game g, string row)
        {
            var c = row.Split(';'); float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); game = g; int map = int.Parse(c[1]); string place = c[4]; notes.seconds = F(c[7]); hud = c[8] == "1"; var view = c[10].Split('/'); script = c[12]; Store.Profile.owned = new List<string>(c[11].Split(',', StringSplitOptions.RemoveEmptyEntries));
            var p = place.Split(','); bool site = p.Length < 3; g.Stage(map, site ? p[0] : "", c[6], F(c[9])); var b = g.Battle; b.Hero.Tier = int.Parse(c[2]); b.Hero.White = int.Parse(c[3]); Vector3 pos; float yaw;
            if (site) { easel = g.Chapter[p[0]]; float far = p.Length > 1 ? F(p[1]) : 7; var way = p[0].StartsWith("tree") ? -QuestView.Wind : Vector3.forward; if (p[0].StartsWith("well") && far > 20) { var v = g.Chapter.Plan.Veins[Array.IndexOf(g.Chapter.Sites, easel)]; int k = v.Length / 4; pos = new Vector3(v[k].x, 0, v[k].y); way = new Vector3(v[k + 2].x, 0, v[k + 2].y) - pos; } else pos = easel.Pos - way * far; yaw = Hero.YawOf(way); }
            else { pos = new Vector3(F(p[0]), 0, F(p[1])); yaw = F(p[2]); }
            b.Hero.Pos = pos; b.Hero.Yaw = yaw; int row_ = 0; foreach (var part in c[5].Split('/', StringSplitOptions.RemoveEmptyEntries)) { var w = part.Split('@'); b.SpawnBlock(pos + Hero.Dir(yaw) * F(w[1]), yaw + 180, w[0], (byte)(90 + row_++), false); } g.Aim(pos, yaw + F(view[0]), view.Length > 1 ? F(view[1]) : 0, hud);
        }

        void Key(string k, int ticks) { float t = (tick - Start) / 60f; if (held.TryGetValue(k, out var p) && p.to >= t - .02f) { p.to = t + ticks / 60f; return; } p = new Press { key = k, at = t, to = t + ticks / 60f }; held[k] = p; notes.presses.Add(p); }
        void Do(char c, int ticks) { now = c; wait = ticks; age = 0; struck = false; }

        /// <summary>Where she is headed: something to paint, or the nearest soldier.</summary>
        Vector3 Target(Battle b, out float gap)
        {
            var h = b.Hero.Pos; var d = Vector3.forward * 99; gap = 0; if (easel is { Thirsty: true }) { d = easel.Pos - h; d.y = 0; gap = easel.Find ? .4f : 1.2f; return d; }
            for (int k = 0; k < b.Count; k++) if (Battle.Hittable(b.Agents[k]) && (b.Agents[k].Pos - h).sqrMagnitude < d.sqrMagnitude) { d = b.Agents[k].Pos - h; d.y = 0; } return d;
        }

        public InputFrame Next(Battle b, float yaw)
        {
            tick++; age++; var h = b.Hero; h.Hp = Mathf.Max(h.Hp, 600); var f = new InputFrame { CameraYaw = yaw }; var d = Target(b, out float gap); var to = d.normalized; if (tick < Start + 8) return f;
            if (wait > 0) { wait--; Going(ref f, b, to, d.magnitude - gap, yaw); if (now == 's' && h.Mode == HeroMode.Strike && h.StrikeT >= h.S + h.Strike.A) wait = 0; if (wait > 0) return f; }
            if (h.Mode is not (HeroMode.Free or HeroMode.Strike) || h.Mode == HeroMode.Strike && h.StrikeT < h.S + h.Strike.A) return f; if (queue == "" && at >= script.Length) return f;
            char c = queue != "" ? queue[0] : script[at++]; if (queue != "") queue = queue[1..]; if (c == 'N') { queue = (easel is { Thirsty: true, Find: false } ? easel.Pigment.Recipe() : "R") + queue; c = queue[0]; queue = queue[1..]; } if (c == 'W') { white = true; c = script[at++]; } if (c is 'H' or 'T') { kept = script[at++]; if (c == 'T') { f.Dodge = true; f.Move = to; Key("Dodge", 9); Do('T', 60); return f; } }
            switch (c == 'H' ? kept : c)
            {
                case 'R': case 'Y': case 'B': Tap(ref f, c == 'H' ? kept : c); f.Move = to; if (h.Ink > 0) Key("Move", 14); f.White = white; if (white) Key("White", 26); white = false; Do(c == 'H' ? 'H' : 's', c == 'H' ? 150 : 40); break;
                case 'J': f.Jump = true; Key("Jump", 9); Do('j', 13); break;
                case 'F': f.Goddess = true; Key("Goddess", 16); Do('.', 55); break;
                case 'S': f.Dodge = f.HoldDodge = true; f.Move = Hero.Dir(h.Yaw); Key("Dodge", 100); Do('S', 100); break;
                case 'D': Do('D', 260); break; case 'U': Do('U', 150); break; case 'M': Do('M', 70); break; case 'L': Do('L', 64); break; case 'P': Do('P', 110); break; case 'V': Do('V', 330); break; default: Do('.', 12); break;
            }
            return f;
        }

        void Tap(ref InputFrame f, char c) { f.R = c == 'R'; f.Y = c == 'Y'; f.B = c == 'B'; Key(c == 'R' ? "Red" : c == 'Y' ? "Yellow" : "Blue", 9); }

        void Going(ref InputFrame f, Battle b, Vector3 to, float left, float yaw)
        {
            var h = b.Hero; switch (now)
            {
                case 'H': bool heavy = h.Mode == HeroMode.Strike && h.Strike.id[0] == 'H'; if (heavy) { if (h.StrikeT >= h.S + h.Strike.A) wait = 0; break; } f.HoldR = kept == 'R'; f.HoldY = kept == 'Y'; f.HoldB = kept == 'B'; Key(kept == 'R' ? "Red" : kept == 'Y' ? "Yellow" : "Blue", 3); break;
                case 'T': f.Move = to; if (age < 10) break; Tap(ref f, kept); Do('s', 40); break;
                case 'P': if (h.Poised) wait = Mathf.Min(wait, 5); break;
                case 'S': f.HoldDodge = true; f.Move = easel != null && left > 6 ? to : Hero.Dir(h.Yaw); break;
                case 'U': if (Meet(ref f, b, to)) { now = 'D'; break; } if (left < 1.9f) { wait = 0; break; } f.Move = to; Key("Move", 3); break;
                case 'M': f.Move = easel != null ? to : Hero.Dir(h.Yaw); Key("Move", 3); break; case 'L': f.CameraYaw = yaw + 2.4f * Mathf.Sin(age * .098f); Key("Look", 3); break;
                case 'V': var v = game.Chapter.Plan.Veins[Array.IndexOf(game.Chapter.Sites, easel)]; int best = 0; for (int k = 0; k < v.Length; k++) if ((v[k] - new Vector2(h.Pos.x, h.Pos.z)).sqrMagnitude < (v[best] - new Vector2(h.Pos.x, h.Pos.z)).sqrMagnitude) best = k; var next = v[Mathf.Min(best + 2, v.Length - 1)]; var way = new Vector3(next.x, 0, next.y) - h.Pos; way.y = 0; if (way.magnitude > 2) { f.Move = way.normalized; Key("Move", 3); } break;
                case 'D': if (struck) { if (age > 22) wait = 0; } else Meet(ref f, b, to); break;
            }
        }

        /// <summary>Dodges the blow that is about to land, if there is one.</summary>
        bool Meet(ref InputFrame f, Battle b, Vector3 to)
        {
            foreach (var t in b.Threats)
            {
                if (!t.Sure || t.Left <= 0 || t.Left >= 7) continue; struck = true; age = 0; f.Dodge = true; f.Move = to; Key("Dodge", 9); return true;
            }
            return false;
        }

        public void Write(string folder) { foreach (var p in notes.presses) p.to = Mathf.Min(p.to, notes.seconds); notes.presses.RemoveAll(p => p.at >= notes.seconds || p.to <= 0); File.WriteAllText(folder + "/keys.json", JsonUtility.ToJson(notes)); }
        public int Frames => Start + Mathf.RoundToInt(notes.seconds * 60);
    }
}
