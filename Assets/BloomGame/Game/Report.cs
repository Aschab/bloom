using System;
using System.IO;
using System.Linq;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Bug reports: the last minute of play in a folder. The player saves one from the pause menu or with F8; the game saves one by itself when something impossible happens. Nothing is ever sent anywhere.</summary>
    public sealed partial class Game
    {
        const int KeepAutomatic = 12; Recorder recorder; string odd, crash; readonly System.Collections.Generic.HashSet<string> told = new(); InputFrame[] replay; public InputFrame[] Replay => replay; string Folder => Path.Combine(Store.Dir, "Reports");

        void Listen() { recorder = new Recorder(data, plan); Application.logMessageReceived += Hear; }
        void Hear(string text, string stack, LogType type) { if (type is LogType.Exception or LogType.Error or LogType.Assert) crash ??= text + "\n" + stack; }

        /// <summary>Saves a report the first time each kind of problem shows up.</summary>
        void Watch()
        {
            string what = odd ?? (crash == null ? null : "error: " + crash); odd = crash = null; if (what == null || Store.Off || !told.Add(what.Split('\n')[0])) return;
            if (Report(what, "auto") != null && mode != Mode.Title) hud.Note(Loc.Get("report.auto")); try { foreach (var old in Directory.GetDirectories(Folder, "*_auto").OrderByDescending(d => d, StringComparer.Ordinal).Skip(KeepAutomatic)) Directory.Delete(old, true); } catch (IOException) { }
        }

        /// <summary>Writes state.bin (replays exactly with -bloomreport), trace.csv, scroll.json, info.txt, screen.jpg and the player log. Returns the folder.</summary>
        string Report(string what, string kind)
        {
            if (Store.Off) return null;
            try
            {
                var dir = Path.Combine(Folder, DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + kind); Directory.CreateDirectory(dir); using (var f = File.Create(Path.Combine(dir, "state.bin"))) recorder.Save(f); File.WriteAllText(Path.Combine(dir, "trace.csv"), recorder.Table()); File.WriteAllText(Path.Combine(dir, "scroll.json"), log.ToJson());
                var h = battle.Hero; File.WriteAllText(Path.Combine(dir, "info.txt"), $"what      {what}\nmode      {mode}{(teacher?.Now != null ? ", lesson " + teacher.Now.Id : "")}\nplace     {plan.Def.id} {plan.Seed}: {(chapter == null ? "-" : string.Join(", ", chapter.Sites.Select(s => s.Def.id + " " + s.State)))}\ncards     {string.Join(", ", battle.Build.Taken)}\ngirl      {h.Pos} {h.Mode} hp {h.Hp:0} grounded {h.Grounded}\nboss      {battle.Boss?.Id ?? "-"} {battle.Boss?.Hp:0} {battle.Boss?.Doing}\nkills     {battle.Kills}, soldiers {battle.Count}, rank {battle.Rank}, tick {battle.Tick}\nspeed     {fps:0} fps\nbuild     {Application.version} {Application.buildGUID} layout {State.Layout:x}\nmachine   {SystemInfo.operatingSystem}, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}\nsettings  {JsonUtility.ToJson(Store.Settings)}\n");
                var rt = RenderTexture.GetTemporary(1280, 720, 24); var was = Cam.targetTexture; Cam.targetTexture = rt; Cam.Render(); Cam.targetTexture = was; var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes(Path.Combine(dir, "screen.jpg"), t.EncodeToJPG(85)); Destroy(t);
                if (File.Exists(Application.consoleLogPath)) File.Copy(Application.consoleLogPath, Path.Combine(dir, "log.txt"), true); return dir;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { told.Add("error: " + e.Message); Debug.LogWarning("Could not save a report: " + e.Message); return null; }
        }

        void Complain()
        {
            var dir = Report("saved by the player", "player"); sfx.Play("ui_go");
            screens.Push(dir == null ? new Page { Title = Loc.Get("report.title"), Text = Loc.Get("report.failed"), Back = screens.Pop, Rows = { Do("common.back", screens.Pop) } } : new Page { Title = Loc.Get("report.title"), Text = Loc.Get("report.text"), Back = screens.Pop, Rows = { Do("report.open", () => Application.OpenURL("file://" + Uri.EscapeUriString(dir))), Do("common.back", screens.Pop) } });
        }

        /// <summary>Continues a saved report from its oldest copy. AutoPlay then feeds it the recorded inputs.</summary>
        public void Open(string dir)
        {
            using var f = File.OpenRead(Path.Combine(dir, "state.bin")); var (b, c, inputs, there) = Recorder.Load(f, rules, world); Fresh(c != null ? Mode.Chapter : Mode.Free, 1, there); battle = b; chapter = c; replay = inputs; run = new RunSave(); log = Chronicle.FromJson(File.ReadAllText(Path.Combine(dir, "scroll.json"))); from = wake = b.Hero.Pos; valley.Reset(c); rig.Cut(from + Vector3.up * 1.25f, inputs.Length > 0 ? inputs[0].CameraYaw : 0, 18, 7.5f); Debug.Log($"BLOOM report: {inputs.Length} ticks from {b.Tick}");
        }

        /// <summary>Loads a battle's record without its fight, to paint it again.</summary>
        public void Recall(string file) { Fresh(Mode.Free, 1); var text = File.ReadAllText(file); if (text.Contains("\"chronicle\"")) text = JsonUtility.FromJson<RunSave>(text).chronicle; log = Chronicle.FromJson(text); }
    }
}
