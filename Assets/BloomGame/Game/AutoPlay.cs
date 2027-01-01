using System;
using System.IO;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Plays by itself for captures and timing: -bloomcapture folder [-bloomperson good,early,greed] [-bloomsound yes] [-bloomscript keys] [-bloomarmy n] [-bloomevery ticks] [-bloomticks n] [-bloompaint n] [-bloombusy yes] [-bloomframes 310,522]. With -bloomreport folder it replays a bug report, with -bloomreport file.json it paints that battle again.</summary>
    public sealed class AutoPlay
    {
        readonly Game game; readonly string dir, script, mode, cleared, row, report, way; readonly uint seed; readonly Bot player = new(); readonly int[] only; readonly System.Collections.Generic.List<string> busy; readonly System.Collections.Generic.Queue<int> dead = new(); readonly bool crowd; readonly int every, ticks, paintings, army, at0, wash; int tick, frame, at, shots, idle; RenderTexture rt; Rehearsal act; readonly Person person; readonly bool sound; readonly System.Collections.Generic.List<float> music = new(); readonly System.Diagnostics.Stopwatch watch = new(); readonly System.Collections.Generic.List<double> times = new(4096); readonly Texture2D sync = new(1, 1, TextureFormat.RGB24, false);

        public static AutoPlay FromCommandLine(Game g)
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-bloomcapture"); return i < 0 ? null : new AutoPlay(g, a, a[i + 1]);
        }

        AutoPlay(Game g, string[] a, string d)
        {
            string Arg(string n, string def) { int i = Array.IndexOf(a, n); return i < 0 ? def : a[i + 1]; }
            game = g; dir = d; script = Arg("-bloomscript", ""); every = int.Parse(Arg("-bloomevery", "40")); ticks = int.Parse(Arg("-bloomticks", "900")); paintings = int.Parse(Arg("-bloompaint", "0")); army = int.Parse(Arg("-bloomarmy", "150")); wash = int.Parse(Arg("-bloomwash", "0")); report = Arg("-bloomreport", ""); mode = Arg("-bloommode", report == "" ? "free" : File.Exists(report) ? "painting" : "report"); cleared = Arg("-bloomcleared", ""); row = Arg("-bloomrow", ""); way = Arg("-bloomlast", ""); Store.Profile.owned.AddRange(Arg("-bloomwheel", "").Split(',', StringSplitOptions.RemoveEmptyEntries)); at0 = int.Parse(Arg("-bloomchapter", "0")); seed = uint.Parse(Arg("-bloomseed", "7")); Directory.CreateDirectory(dir); crowd = Arg("-bloomarmy", "") != ""; only = Arg("-bloomframes", "") is { Length: > 0 } list ? Array.ConvertAll(list.Split(','), int.Parse) : null; busy = Arg("-bloombusy", "") != "" ? new() : null;
            int w = int.Parse(Arg("-bloomwidth", "1600")); rt = new RenderTexture(w, w * 9 / 16, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; g.Cam.targetTexture = rt; QualitySettings.vSyncCount = 0; if (every < 5000) Time.captureDeltaTime = 1 / 60f;      // filmed frames come faster than real time, and particles must not notice
            if (Arg("-bloomperson", "") is { Length: > 0 } p) { var v = Array.ConvertAll(p.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); person = new Person(seed, v[0], v[1], v[2]); }
            if (sound = Arg("-bloomsound", "") != "" && AudioRenderer.Start()) { g.Listen(); AudioListener.pause = false; AudioListener.volume = Faint; }
        }

        const float Faint = .001f;      // the renderer has taken the sound away from the speakers; should that ever fail, nobody hears this
        /// <summary>The music of this frame. The other sounds are only written down, so that the page can play each of them by itself.</summary>
        void Record()
        {
            int n = AudioRenderer.GetSampleCountForCaptureFrame(); using var some = new Unity.Collections.NativeArray<float>(n * 2, Unity.Collections.Allocator.Temp); AudioRenderer.Render(some); if (frame > 60) foreach (float v in some) music.Add(v / Faint);
        }

        void WriteSound()
        {
            AudioRenderer.Stop(); game.Listen(dir + "/sounds.csv", Time.frameCount - frame); using var w = new BinaryWriter(File.Create(dir + "/music.wav")); int rate = AudioSettings.outputSampleRate, size = music.Count * 2; void Text(string s) { foreach (char c in s) w.Write((byte)c); }
            Text("RIFF"); w.Write(36 + size); Text("WAVEfmt "); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16); Text("data"); w.Write(size); foreach (float v in music) w.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
        }

        public bool Turns => act != null;
        /// <summary>Takes pictures to show, without figures for testers.</summary>
        public bool Posing => only != null;
        /// <summary>Plays without Tabi's lessons.</summary>
        public bool Alone => mode != "lessons";

        /// <summary>Opens what the capture asked for: free (default), clip (a row of clips.csv as -bloomrow), title, lessons, chapter, journey (with guardians remembered as -bloomcleared general:R:wind), menu (settings, pause or lost, as -bloomcleared), last (a guardian that kneels at once, with -bloomlast rain,T to see that way in that colour), wheel (with a colour and a line as -bloomcleared 4,2), or boss with its name as -bloomcleared (as trial: as from the menu, up to the page after it; a + after it for its second phase, ++ for the third, :.3 to begin with that share of its strength). -bloomchapter 0, 1 or 2 picks the map, and a chapter can start after some of its places are cleared. -bloomwheel names what the wheel has already sold.</summary>
        public void Start()
        {
            switch (mode)
            {
                case "title": game.ShowTitle(); break;
                case "clip": act = new Rehearsal(game, row); break;
                case "report": game.Open(report); break;
                case "painting": game.Recall(report); break;
                case "lessons": var fresh = new RunSave { seed = seed, chapter = at0 }; fresh.cleared.AddRange(cleared.Split(',', StringSplitOptions.RemoveEmptyEntries)); if (fresh.cleared.Count > 0) Store.Profile.known.AddRange(Game.Taught); game.Chapter_(fresh); break;
                case "wheel": var pr = Store.Profile; pr.ink = 1240; pr.tier = 3; if (pr.owned.Count == 0) { pr.owned.AddRange(new[] { "R.boost", "R.boost", "R.a", "R.sun", "R.tremor", "O.boost", "K.b", "B.boost", "B.boost", "B.boost", "B.a", "B.b", "life", "wings" }); pr.off.AddRange(new[] { "B.a", "R.sun" }); pr.beaten.Add("general:0"); } var spot = (cleared == "" ? "4,-1" : cleared).Split(','); game.ShowTitle(); game.Wheel(null, int.Parse(spot[0]), int.Parse(spot[1])); break;
                case "boss": var some = cleared.Split(':'); string who = some[0].TrimEnd('+'); game.Arena(who, some[0].Length - who.Length, seed, wash); if (some.Length > 1) { var foe = game.Battle.Boss; foe.Hp = foe.Def.hp * float.Parse(some[1], System.Globalization.CultureInfo.InvariantCulture); } if (crowd) game.Battle.Population = army; break;
                case "trial": game.Challenge(cleared, seed, wash); break;
                case "last": game.Arena(cleared, 0, seed); break;
                case "journey": var mine = Store.Profile; mine.intro = 9; if (cleared != "") { mine.chapters = 1; foreach (var m in cleared.Split(',')) { var w = m.Split(':'); mine.Remember(w[0], Pigments.Parse(w[1]), w[2]); } } game.ShowTitle(); game.Journey(true); break;
                case "menu": if (cleared is "settings" or "wash") game.ShowTitle(); else game.Chapter_(new RunSave { seed = seed }); game.Menu(cleared); break;
                case "blank": game.Unfold(cleared == "" ? Leaf.Arrive : (Leaf)int.Parse(cleared)); break;
                case "prologue": var from = cleared.Split(','); if (cleared == "") game.Dream(true); else game.Dream(true, 1, int.Parse(from[0]), int.Parse(from[1])); break;
                case "tabi": game.Free(); game.Battle.Population = 0; break;
                case "chapter": var r = new RunSave { seed = seed, chapter = at0 }; r.cleared.AddRange(cleared.Split(',', StringSplitOptions.RemoveEmptyEntries)); game.Chapter_(r); break;
                default: game.Free(); game.Battle.Population = army; break;
            }
        }

        /// <summary>Script letters: R Y B strike, J jump, D dodge, S surf for a second, F goddess, K black ink, P waits for an attack and dodges it, . wait. Without a script it plays on its own.</summary>
        public InputFrame Next(Battle b, float yaw)
        {
            if (act != null) return act.Next(b, yaw); if (game.Story is { } s) return player.Dream(s, b, yaw, script == "" ? "BYR" : script); if (game.Blank is { } bl) return player.Page(bl, b, yaw); if (mode == "tabi") { game.Tabi.Force = (TabiForm)(tick / 100 % 8); tick++; return new InputFrame { Move = tick / 100 % 8 is 1 or 3 or 4 ? new Vector3(.3f, 0, 1).normalized : Vector3.zero, CameraYaw = yaw }; }
            if (mode == "last") return Kneel(b, yaw); tick++; if (game.Replay is { } r) return at < r.Length ? r[at++] : default; if (game.Teacher != null) { b.Hero.Hp = Mathf.Max(b.Hero.Hp, 400); return player.Learn(game.Teacher, b, yaw, game.Chapter); } if (game.Chapter != null) { b.Hero.Hp = Mathf.Max(b.Hero.Hp, 400); return player.Next(b, yaw, game.Chapter); } if (person != null) { b.Hero.Hp = Mathf.Max(b.Hero.Hp, 250); return person.Next(b, yaw); } if (script.Length == 0) return player.Next(b, yaw);
            if (mode == "boss") b.Hero.Hp = Mathf.Max(b.Hero.Hp, 400); var f = new InputFrame { CameraYaw = yaw }; var h = b.Hero; var near = Vector3.zero; float best = 1e9f; for (int k = 0; k < b.Count; k++) { var d = b.Agents[k].Pos - h.Pos; d.y = 0; if (Battle.Hittable(b.Agents[k]) && d.sqrMagnitude < best) { best = d.sqrMagnitude; near = d; } }
            if (best > 16) f.Move = near.normalized; if (tick < 100) return f;
            if (idle > 0) { idle--; f.HoldDodge = holding; if (holding) f.Move = Hero.Dir(h.Yaw + 28); return f; }
            holding = false; if (h.Mode is not (HeroMode.Free or HeroMode.Strike) || (h.Mode == HeroMode.Strike && h.StrikeT < h.S + h.Strike.A)) return f;
            char c = script[at++ % script.Length];
            switch (c) { case 'R': f.R = true; break; case 'Y': f.Y = true; break; case 'B': f.B = true; break; case 'J': f.Jump = true; idle = 12; return f; case 'D': f.Dodge = true; idle = 20; return f; case 'S': f.Dodge = f.HoldDodge = holding = true; idle = 80; return f; case 'F': h.Ripen(); f.Goddess = true; idle = 40; return f; case 'K': h.Ink = 160; h.Rival = h.Pos + near; h.RivalIsBoss = false; idle = 22; return f; case 'P': foreach (var t in b.Threats) if (t.Sure && t.Left is > 0 and < 7) { f.Dodge = true; idle = 26; return f; } at--; f.Move = default; return f; default: idle = 20; return f; }
            idle = 14; return f;
        }
        bool holding;

        /// <summary>Beats the guardian at once and presses the button for the wanted last stroke.</summary>
        InputFrame Kneel(Battle b, float yaw)
        {
            tick++; var f = new InputFrame { CameraYaw = yaw }; if (tick == 90) { b.Hero.Pos = b.Boss.Pos - Hero.Dir(20) * (b.Boss.Def.stand * .8f); b.Hero.Yaw = 20; b.Boss.Fall(b); } if (tick == 90 && way != "") { var w = way.Split(','); b.Offers = new[] { new Offer { Colour = Pigments.Parse(w[1]), Way = w[0], Why = "most" }, new Offer { Colour = Pigment.W, Way = w[0] == "snow" ? "dusk" : "snow", Why = "calm" }, new Offer { Colour = Pigments.Parse(w[1]).Opposite(), Way = w[0] == "tide" ? "wind" : "tide", Why = "opposite" } }; }
            if (tick > 330) { f.R = script is "" or "R"; f.Y = script == "Y"; f.B = script == "B"; } return b.Offers != null ? f : new InputFrame { CameraYaw = yaw };
        }

        /// <summary>Saves several arrangements of the battle just played, the timelapse of the first, and the painting screen.</summary>
        void Paint()
        {
            if (paintings == 0) return; var w = System.Diagnostics.Stopwatch.StartNew(); var view = game.Painting.View; void Shot(string n, float now) { var t = view.Capture(PaintingView.Wide(1600, view.Aspect), now); File.WriteAllBytes($"{dir}/{n}.jpg", t.EncodeToJPG(90)); UnityEngine.Object.Destroy(t); }
            for (uint k = 0; k < paintings; k++) { w.Restart(); var p = game.Painting.Compose(game.Log, 100 + k); double ms = w.Elapsed.TotalMilliseconds; view.Build(p); Debug.Log($"BLOOM painting {k}: {p.composition}, {p.ops.Count} parts, compose {ms:0.0} ms, build {w.Elapsed.TotalMilliseconds - ms:0.0} ms"); Shot($"p{k:00}", 1.01f); if (k == 0) for (int q = 1; q < 6; q++) Shot("t" + q, q * .16f); }
            void Screen(string n) { game.Cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var s = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); s.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = old; File.WriteAllBytes($"{dir}/{n}.jpg", s.EncodeToJPG(90)); UnityEngine.Object.Destroy(s); }
            game.Painting.Show(game.Log, 100, ""); game.Hud.Show(false); for (int k = 1; k < 9; k++) { game.Painting.Advance(1.1f); Screen("s" + k); } game.Painting.Advance(100); Screen("screen");
        }

        /// <summary>Writes down how much goes on in every frame: soldiers beaten in the last half second, blows on their way, zones on the ground, her own strokes, and whether the guardian strikes. Share/Tools/shots.sh looks for the fullest moments in it; the same seed plays the same fight, so -bloomframes can draw just those.</summary>
        void Busy()
        {
            if (busy == null) return; var b = game.Battle; var h = b.Hero; dead.Enqueue(b.Kills); if (dead.Count > 30) dead.Dequeue(); int sure = 0; foreach (var t in b.Threats) if (t.Sure) sure++; bool hers = h.Mode == HeroMode.Strike && h.StrikeT >= h.S && h.StrikeT <= h.S + h.Strike.A + 4; busy.Add($"{frame};{b.Kills - dead.Peek()};{sure};{b.Hazards.Count};{(hers ? 1 : 0)};{(b.Boss is { Move: not null, Dead: false } ? 1 : 0)};{b.Count};{(h.IsDivine ? 1 : 0)}");
        }

        public void AfterFrame()
        {
            frame++; if (sound) Record(); Busy(); bool shot = only != null ? Array.IndexOf(only, frame) >= 0 : frame >= 60 && frame / every > shots; if (shot || every > 5000) { game.Cam.Render(); if (!shot) { var old = RenderTexture.active; RenderTexture.active = rt; sync.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = old; } }   // the read waits for the GPU, so timings are honest
            if (!shot && frame > 130) { double ms = watch.Elapsed.TotalMilliseconds; times.Add(ms); }
            if (shot)
            {
                shots = only != null ? frame : frame / every; var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = old;
                File.WriteAllBytes($"{dir}/{shots:0000}.jpg", t.EncodeToJPG(88)); UnityEngine.Object.Destroy(t);
            }
            if (act != null && frame >= act.Frames) { act.Write(dir); Application.Quit(); return; }
            if (frame >= ticks || game.Over || mode == "painting" && frame > 90 || game.Replay is { } r && at >= r.Length) { Paint(); if (sound) WriteSound(); if (busy != null) File.WriteAllLines(dir + "/busy.csv", busy); times.Sort(); double P(double q) => times.Count == 0 ? 0 : times[(int)((times.Count - 1) * q)]; File.WriteAllText(dir + "/report.txt", $"rendered {every > 5000} frames {times.Count}\nms median {P(.5):0.00} p99 {P(.99):0.00} worst {P(1):0.0}\nagents {game.Battle.Count}\nkills {game.Battle.Kills}\nhp {game.Battle.Hero.Hp}\ntick {game.Battle.Tick} at {game.Battle.Hero.Pos.x:0.00};{game.Battle.Hero.Pos.y:0.00};{game.Battle.Hero.Pos.z:0.00}\n"); Application.Quit(); }
            watch.Restart();
        }
    }
}
