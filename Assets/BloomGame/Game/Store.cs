using System;
using System.Collections.Generic;
using System.IO;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    [Serializable] public sealed class Settings { public float sound = .9f, music = .6f, shake = 1, look = 1, text = 1; public bool flashes = true, rumble = true, hints = true, teach = true, invert; }

    /// <summary>A run in progress, written after every cleared place. Cleared belongs to the current chapter. Ink: what this run has earned so far; it is already in the profile.</summary>
    [Serializable] public sealed class RunSave { public uint seed; public int chapter, wash; public float hp = 1e9f, seconds, ink; public int kills, best; public List<string> cleared = new(); public string chronicle = ""; public List<int> route = new();      // route: the maps in the order of this run. Empty in older saves, which went through them as they are written
        public int Stage => route.Count == 0 ? chapter : Mathf.Max(0, route.IndexOf(chapter)); }

    [Serializable] public sealed class Work { public string title, date; [NonSerialized] public string File; }

    /// <summary>Everything kept between sessions: settings, the profile with its ink, one run, and the gallery. Off during automated runs, so they never touch the player's files.</summary>
    public static class Store
    {
        const int Lessons = 2;      // raise this when Tabi has something new to say about everything
        public static bool Off; public static string Dir; public static Settings Settings = new(); public static Profile Profile = new();

        public static void Open()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-bloomdata"); Dir = i >= 0 ? a[i + 1] : Application.persistentDataPath; if (i < 0 && Array.IndexOf(a, "-bloomcapture") >= 0) Off = true;
            if (!Off) Settings = Read<Settings>("settings.json") ?? new Settings(); if (!Off) Profile = Read<Profile>("profile.json") ?? new Profile();
            Profile.tier = Mathf.Max(Profile.tier, Profile.chapters > 0 || Profile.known.Contains("third") ? 3 : Profile.known.Contains("mix") ? 2 : 1);      // builds before the three maps never wrote down the colours a player had learned
            if (Profile.lessons < Lessons) { Profile.lessons = Lessons; Profile.known.Clear(); }
        }

        public static void SaveSettings() => Write("settings.json", JsonUtility.ToJson(Settings, true));
        public static void SaveProfile() => Write("profile.json", JsonUtility.ToJson(Profile, true));
        public static RunSave Run => Off ? null : Read<RunSave>("run.json");
        public static void SaveRun(RunSave r) => Write("run.json", JsonUtility.ToJson(r));
        public static void DropRun() { if (!Off) File.Delete(Path.Combine(Dir, "run.json")); }

        /// <summary>Back to the very first start. What was there is moved aside and not deleted. False when that did not work.</summary>
        public static bool Reset()
        {
            if (!Off) try
            {
                string to = Path.Combine(Dir, "Before reset", DateTime.Now.ToString("yyyyMMdd_HHmmss")); Directory.CreateDirectory(to); foreach (var f in new[] { "run.json", "profile.json", "settings.json" }) if (File.Exists(Path.Combine(Dir, f))) File.Move(Path.Combine(Dir, f), Path.Combine(to, f)); if (Directory.Exists(Shelf)) Directory.Move(Shelf, Path.Combine(to, "Gallery"));
            }
            catch (Exception e) { Debug.LogWarning("Could not reset: " + e.Message); return false; }
            Settings = new Settings(); Profile = new Profile { lessons = Lessons }; return true;
        }

        // ------------------------------------------------------------ fights against single guardians, also as a table for a spreadsheet
        [Serializable] sealed class Book { public List<Fight> fights = new(); }
        static Book book;
        public static List<Fight> Fights => (book ??= (Off ? null : Read<Book>("trials.json")) ?? new Book()).fights;
        public static void SaveFights()
        {
            var words = new[] { "", "keep", "work", "drop" }; string N(float x) => x.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture); var t = new System.Text.StringBuilder("when,guardian,wash,won,seconds,first opening,openings,longest without progress,damage per opening,hits taken,best combo,strength left,verdict\n"); foreach (var f in Fights) t.Append($"{f.when},{f.who},{f.wash + 1},{(f.won ? "yes" : "no")},{N(f.seconds)},{N(f.found)},{f.opened},{N(f.lost)},{string.Join(" ", f.damage.ConvertAll(x => N(x * 100) + "%"))},{f.hurt},{f.combo},{N(f.left * 100)}%,{words[f.verdict]}\n"); Write("trials.json", JsonUtility.ToJson(book, true)); Write("trials.csv", t.ToString());
        }

        static T Read<T>(string name) where T : class
        {
            var p = Path.Combine(Dir, name); if (!File.Exists(p)) return null;
            try { return JsonUtility.FromJson<T>(File.ReadAllText(p)); } catch (Exception e) { Debug.LogWarning("Could not read " + name + ": " + e.Message); return null; }
        }

        /// <summary>Writes beside the old file first, so a crash never leaves half a save.</summary>
        static void Write(string name, string text)
        {
            if (Off) return;
            try { var p = Path.Combine(Dir, name); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p + ".new", text); if (File.Exists(p)) File.Delete(p); File.Move(p + ".new", p); } catch (Exception e) { Debug.LogWarning("Could not write " + name + ": " + e.Message); }
        }

        // ------------------------------------------------------------ gallery: name.json is the painting, name.work its label, name.jpg a preview
        static string Shelf => Path.Combine(Dir, "Gallery");

        public static void Hang(Painting p, Texture2D preview, string title)
        {
            if (Off) return; string n = "Gallery/" + DateTime.Now.ToString("yyyyMMdd_HHmmss"); Write(n + ".json", p.ToJson()); Write(n + ".work", JsonUtility.ToJson(new Work { title = title, date = DateTime.Now.ToString("d MMM yyyy") }));
            try { File.WriteAllBytes(Path.Combine(Dir, n + ".jpg"), preview.EncodeToJPG(88)); } catch (Exception e) { Debug.LogWarning("Could not write preview: " + e.Message); }
        }

        public static List<Work> Gallery()
        {
            var list = new List<Work>(); if (Off || !Directory.Exists(Shelf)) return list; var files = Directory.GetFiles(Shelf, "*.work"); Array.Sort(files, StringComparer.Ordinal); Array.Reverse(files);
            foreach (var f in files) if (Read<Work>("Gallery/" + Path.GetFileName(f)) is { } w && File.Exists(Path.ChangeExtension(f, ".json"))) { w.File = Path.ChangeExtension(f, null); list.Add(w); }
            return list;
        }

        public static Painting Load(Work w) { try { return Painting.FromJson(File.ReadAllText(w.File + ".json")); } catch (Exception e) { Debug.LogWarning("Could not open painting: " + e.Message); return null; } }
        public static Texture2D Preview(Work w) { var t = new Texture2D(2, 2); if (File.Exists(w.File + ".jpg")) t.LoadImage(File.ReadAllBytes(w.File + ".jpg")); return t; }
    }
}
