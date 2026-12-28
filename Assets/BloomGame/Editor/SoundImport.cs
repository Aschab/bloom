using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BloomGame.EditorTools
{
    /// <summary>
    /// Fills every sound slot of Sounds.csv. A file in Share/Audio named after a slot replaces its placeholder: perfect.wav, or hit_1.wav and hit_2.wav for variations.
    /// </summary>
    public static class SoundImport
    {
        const string Source = "Share/Audio/", Folder = "Assets/BloomGame/Audio/", Table = "Assets/BloomGame/Editor/Sounds.csv"; static readonly string[] kinds = { ".wav", ".ogg", ".mp3", ".aif", ".aiff" };

        static string[] Files(string dir) => Directory.Exists(dir) ? Directory.GetFiles(dir).Where(f => kinds.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f, StringComparer.Ordinal).ToArray() : new string[0];
        static string[][] Rows() => File.ReadAllLines(Table).Skip(1).Where(l => l.Length > 0).Select(l => l.Split(';')).ToArray();
        static bool Fits(string file, string slot) { string n = Path.GetFileNameWithoutExtension(file); return n == slot || n.StartsWith(slot + "_") && int.TryParse(n[(slot.Length + 1)..], out _); }

        /// <summary>Copies what was dropped into Share/Audio. Call before the asset database refreshes.</summary>
        public static void Copy()
        {
            var slots = Rows().Select(r => r[0]).ToArray(); var from = Files(Source); if (from.Length > 0) Directory.CreateDirectory(Folder);
            foreach (var f in from) { if (!slots.Any(s => Fits(f, s))) { Debug.LogError($"BLOOM sound {Path.GetFileName(f)} matches no slot in Sounds.csv"); continue; } string to = Folder + Path.GetFileName(f); if (!File.Exists(to) || File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(to)) { File.Copy(f, to, true); File.SetLastWriteTimeUtc(to, DateTime.UtcNow); } }
            foreach (var f in Files(Folder)) if (!File.Exists(Source + Path.GetFileName(f))) AssetDatabase.DeleteAsset(f);
        }

        public static SoundGroup[] Groups()
        {
            foreach (var f in Files("Assets/ThirdParty/UltimateGameMusic").Concat(Files(Folder).Where(f => Path.GetFileName(f).StartsWith("music.")))) Stream(f);
            var pack = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/ThirdParty" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray(); var own = Files(Folder);
            return Rows().Select(r =>
            {
                var clips = own.Where(f => Fits(f, r[0])).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray(); if (clips.Length == 0) clips = pack.Where(c => r[3].Split(',').Any(c.name.StartsWith)).ToArray(); if (clips.Length == 0) Debug.LogError("BLOOM no sound for " + r[0]);
                return new SoundGroup { name = r[0], volume = float.Parse(r[1], System.Globalization.CultureInfo.InvariantCulture), clips = clips };
            }).ToArray();
        }

        /// <summary>Music streams from disk; otherwise every track would sit uncompressed in memory.</summary>
        static void Stream(string f)
        {
            var i = (AudioImporter)AssetImporter.GetAtPath(f); var s = i.defaultSampleSettings; if (s.loadType == AudioClipLoadType.Streaming) return; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .6f; i.defaultSampleSettings = s; i.SaveAndReimport();
        }
    }
}
