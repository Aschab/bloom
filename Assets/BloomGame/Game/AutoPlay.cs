using System;
using System.IO;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Plays by itself for captures and timing: -bloomcapture folder [-bloomscript keys] [-bloomarmy n] [-bloomevery ticks] [-bloomticks n]</summary>
    public sealed class AutoPlay
    {
        readonly Game game; readonly string dir, script; readonly int every, ticks; int tick, at, shots, idle; RenderTexture rt; readonly System.Diagnostics.Stopwatch watch = new(); readonly System.Collections.Generic.List<double> times = new(4096); readonly Texture2D sync = new(1, 1, TextureFormat.RGB24, false);

        public static AutoPlay FromCommandLine(Game g)
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-bloomcapture"); return i < 0 ? null : new AutoPlay(g, a, a[i + 1]);
        }

        AutoPlay(Game g, string[] a, string d)
        {
            string Arg(string n, string def) { int i = Array.IndexOf(a, n); return i < 0 ? def : a[i + 1]; }
            game = g; dir = d; script = Arg("-bloomscript", ""); every = int.Parse(Arg("-bloomevery", "40")); ticks = int.Parse(Arg("-bloomticks", "900")); g.Battle.Population = int.Parse(Arg("-bloomarmy", "150")); Directory.CreateDirectory(dir);
            int w = int.Parse(Arg("-bloomwidth", "1600")); rt = new RenderTexture(w, w * 9 / 16, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; g.Cam.targetTexture = rt; QualitySettings.vSyncCount = 0; g.Hud.CaptureWith(g.Cam);
        }

        public Vector2 Look() => Vector2.zero;

        /// <summary>Script letters: R G B strike, J jump, D dodge, S surf for a second, W white modifier for the next strike, F goddess, . wait. Without a script it plays on its own.</summary>
        public InputFrame Next(Battle b, float yaw)
        {
            tick++; var f = new InputFrame { CameraYaw = yaw }; var h = b.Hero; var near = Vector3.zero; float best = 1e9f;
            for (int k = 0; k < b.Count; k++) { var d = b.Agents[k].Pos - h.Pos; d.y = 0; if (Battle.Hittable(b.Agents[k]) && d.sqrMagnitude < best) { best = d.sqrMagnitude; near = d; } }
            if (best > 16) f.Move = near.normalized;
            if (tick < 100) return f;
            bool threat = false; for (int k = 0; k < b.Count; k++) { ref var a = ref b.Agents[k]; var d = b.Data.Enemies[a.Type]; if (a.State == AgentState.Attack && a.T > d.Windup - 6 && a.T <= d.Windup && (a.Pos - h.Pos).sqrMagnitude < 40) threat = true; }
            if (script.Length == 0)
            {
                if (h.White >= 3 && h.Divine == 0 && tick % 200 < 20) f.Goddess = true;
                if (threat && h.Mode is HeroMode.Free or HeroMode.Strike && h.Dodges > 0) { f.Dodge = true; f.Move = Quaternion.Euler(0, 80, 0) * near.normalized; }
                else if (tick % 9 == 0) { switch ("RRRGBRGBBBRGGGRBRB"[tick / 9 % 18]) { case 'R': f.R = true; break; case 'G': f.G = true; break; default: f.B = true; break; } }
                if (tick % 700 > 610) { f.HoldDodge = true; if (tick % 700 == 611) f.Dodge = true; f.R = f.G = f.B = false; f.Move = Hero.Dir(tick * 1.4f); }
                return f;
            }
            if (idle > 0) { idle--; f.HoldDodge = holding; if (holding) f.Move = Hero.Dir(h.Yaw + 28); return f; }
            holding = false; if (h.Mode is not (HeroMode.Free or HeroMode.Strike) || (h.Mode == HeroMode.Strike && h.StrikeT < h.Strike.S + h.Strike.A)) return f;
            char c = script[at++ % script.Length]; if (c == 'W') { f.White = true; h.White = 3; c = script[at++ % script.Length]; }
            switch (c) { case 'R': f.R = true; break; case 'G': f.G = true; break; case 'B': f.B = true; break; case 'J': f.Jump = true; idle = 12; return f; case 'D': f.Dodge = true; idle = 20; return f; case 'S': f.Dodge = f.HoldDodge = holding = true; idle = 80; return f; case 'F': h.White = 3; f.Goddess = true; idle = 40; return f; case 'K': h.Ink = 60; return f; default: idle = 20; return f; }
            idle = 14; return f;
        }
        bool holding;

        public void AfterFrame()
        {
            bool shot = tick >= 100 && tick / every > shots; if (shot || every > 5000) { game.Cam.Render(); if (!shot) { var old = RenderTexture.active; RenderTexture.active = rt; sync.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = old; } }   // the read waits for the GPU, so timings are honest
            if (!shot && tick > 130) { double ms = watch.Elapsed.TotalMilliseconds; times.Add(ms); }
            if (shot)
            {
                shots = tick / every; var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = old;
                File.WriteAllBytes($"{dir}/{shots:0000}.jpg", t.EncodeToJPG(88)); UnityEngine.Object.Destroy(t);
            }
            if (tick >= ticks) { times.Sort(); double P(double q) => times.Count == 0 ? 0 : times[(int)((times.Count - 1) * q)]; File.WriteAllText(dir + "/report.txt", $"rendered {every > 5000} frames {times.Count}\nms median {P(.5):0.00} p99 {P(.99):0.00} worst {P(1):0.0}\nagents {game.Battle.Count}\nkills {game.Battle.Kills}\nhp {game.Battle.Hero.Hp}\n"); Application.Quit(); }
            watch.Restart();
        }
    }
}
