using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace BloomGame
{
    [Serializable] public sealed class PartDef { public string id, play = "", heat = "", next = ""; public int from, to, back = -1; }
    [Serializable] public sealed class SongDef { public string id; public float first, bar; public int grid = 4, key; public PartDef[] parts; public PartDef Part(string p) => Array.Find(parts, x => x.id == p); }
    [Serializable] public sealed class ScoreDef { public float volume = 1; public SongDef[] songs; public static ScoreDef Parse(string json) => JsonUtility.FromJson<ScoreDef>(json); }

    /// <summary>
    /// Plays songs out of their stems. A song is cut into parts, counted in bars; a part repeats until another is wanted, and the change waits for the grid of the song.
    /// Every part says which layers sound, and which come in with the heat of a fight. A part that carries straight on from the last one is never restarted.
    /// </summary>
    public sealed class Score
    {
        sealed class Line { public string Layer; public float Cool, Hot; public int Shift; }
        sealed class Part { public PartDef Def; public Line[] Lines; }
        sealed class Voice { public AudioSource Source; public string Layer; public double Zero, On, Off; public Line Line; public float Volume; }      // Zero: when the start of the file would have played

        const double Lead = .35, Early = .02, Padding = 1105 / 48000.0; const float Floor = .0004f;      // Padding: silence that an MP3 file starts with. Floor: a voice at zero would be suspended and fall out of step
        readonly ScoreDef def; readonly Dictionary<string, AudioClip> clips = new(); readonly Dictionary<string, Part> parts = new(); readonly List<Voice> voices = new(); readonly Stack<AudioSource> spare = new(); readonly GameObject go;
        SongDef song, wanted; Part part; string want, held; double begin, end; bool hurry; float heat;
        public float Volume = 1, Heat; public Func<double> Clock = () => AudioSettings.dspTime;
        public string Now => part == null ? "" : $"{song.id} {part.Def.id}";
        public bool Silent => part == null;
        /// <summary>Semitones from F to the song that plays, so that the koto of the game is always in tune with it.</summary>
        public int Key => (part != null ? song : wanted)?.key ?? 0;
        /// <summary>Bars since the part began, for things that move with the music.</summary>
        public float Bar => part == null ? 0 : (float)((Clock() - begin) / song.bar);

        public Score(ArtCatalog art, ScoreDef d) { def = d; go = new GameObject("Score"); foreach (var c in art.stems) clips[c.name] = c; }

        static Line[] Read(PartDef p)
        {
            var lines = new List<Line>(); void Add(string text, bool hot) { foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries)) { var a = word.Split('@'); var b = a[0].Split(':'); float v = b.Length > 1 ? float.Parse(b[1], CultureInfo.InvariantCulture) : 1; var l = lines.Find(x => x.Layer == b[0]); if (l == null) lines.Add(l = new Line { Layer = b[0], Shift = a.Length > 1 ? int.Parse(a[1]) - p.from : 0 }); if (!hot) l.Cool = v; l.Hot = v; } }
            Add(p.play, false); Add(p.heat, true); return lines.ToArray();
        }

        Part Find(SongDef s, string id) { string key = s.id + " " + id; if (!parts.TryGetValue(key, out var p)) { var d = s.Part(id) ?? throw new ArgumentException("no part " + key); parts[key] = p = new Part { Def = d, Lines = Read(d) }; } return p; }

        /// <summary>Says what should be heard now. Safe to call every frame. Soon: at the next bar instead of the next line of the song.</summary>
        public void Play(string id, string at, bool soon = false)
        {
            if (string.IsNullOrEmpty(id)) { wanted = null; want = null; held = null; return; } if (wanted?.id != id) wanted = Array.Find(def.songs, s => s.id == id); if (want != at) { want = at; held = null; hurry = soon; }
        }

        /// <summary>Everything at once, without waiting for the heat to rise.</summary>
        public void Blaze() => heat = 1;

        public void Update(float dt)
        {
            double now = Clock(); heat = Mathf.MoveTowards(heat, Heat, dt * .45f);
            if (wanted != song) { if (part != null || voices.Count > 0) { foreach (var v in voices) v.Off = Math.Min(v.Off, now); part = null; } if (Loaded(wanted)) { if (song != null && song != wanted) Unload(song); song = wanted; } }
            else if (song != null && Loaded(song))
            {
                if (part == null) { if (want != null && held != want) { var p = Find(song, want); Enter(p, p.Def.from, now + Lead); } }
                else
                {
                    var next = part; int bar = part.Def.back; double at = end; if (want != null && want != part.Def.id && !(part.Def.next != "" && Leads(part, want))) { next = Find(song, want); bar = next.Def.from; if (!Follows(next)) { int step = hurry ? 1 : song.grid, on = part.Def.from + step * (int)Math.Ceiling((now + Lead * .5 - begin) / (step * (double)song.bar)); if (on < part.Def.to) { at = begin + (on - part.Def.from) * (double)song.bar; if (on >= next.Def.from && on < next.Def.to) bar = on; } } } else if (part.Def.next != "") { next = Find(song, part.Def.next); bar = next.Def.from; }
                    if (at - now < Lead) { if (bar < 0) { foreach (var v in voices) v.Off = Math.Min(v.Off, end); held = part.Def.id; part = null; } else Enter(next, bar, at); }
                }
            }
            for (int k = voices.Count - 1; k >= 0; k--)
            {
                var v = voices[k]; float to = now < v.On ? 0 : now >= v.Off ? 0 : Mathf.Lerp(v.Line.Cool, v.Line.Hot, heat); float speed = now >= v.Off ? 4 : now < v.On + .1 ? 40 : 1.1f; v.Volume = Mathf.MoveTowards(v.Volume, to, dt * speed);
                v.Source.volume = Mathf.Max(Floor, v.Volume * def.volume * Volume); if (now > v.Off && v.Volume <= 0) { v.Source.Stop(); v.Source.clip = null; spare.Push(v.Source); voices.RemoveAt(k); }
            }
        }

        /// <summary>Whether the wanted part belongs to the same ring of parts that is already playing.</summary>
        bool Leads(Part from, string to) { var p = from; for (int k = 0; k < 4 && p.Def.next != ""; k++) { p = Find(song, p.Def.next); if (p.Def.id == to) return true; if (p == from) break; } return false; }
        /// <summary>The song itself goes on into the wanted part, so it may as well be heard to the end of its line.</summary>
        bool Follows(Part p) => !hurry && p.Def.from == part.Def.to && end - Clock() < song.bar * 9;

        /// <summary>Lines up a part so that its bar sounds at one exact moment. Layers that are already there are left alone.</summary>
        void Enter(Part p, int bar, double at)
        {
            var old = new List<Voice>(voices); foreach (var l in p.Lines)
            {
                if (!clips.TryGetValue(song.id + "." + l.Layer, out var clip)) continue; double into = song.first + Padding + (bar + l.Shift) * (double)song.bar, zero = at - into; var same = old.Find(v => v.Layer == l.Layer && v.Off > at && Math.Abs(v.Zero - zero) < .004); if (same != null) { same.Line = l; old.Remove(same); continue; }
                double early = Math.Min(Early, into); var s = spare.Count > 0 ? spare.Pop() : New(); s.clip = clip; s.timeSamples = (int)((into - early) * clip.frequency); s.volume = Floor; s.PlayScheduled(at - early); voices.Add(new Voice { Source = s, Layer = l.Layer, Zero = zero, On = at - early, Off = double.MaxValue, Line = l });
            }
            foreach (var v in old) v.Off = Math.Min(v.Off, at); part = p; begin = at - (bar - p.Def.from) * (double)song.bar; end = begin + (p.Def.to - p.Def.from) * (double)song.bar; hurry = false;
        }

        AudioSource New() { var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; s.priority = 0; s.bypassEffects = s.bypassReverbZones = true; return s; }
        bool Loaded(SongDef s) { if (s == null) return true; bool all = true; foreach (var (name, c) in clips) if (Of(name, s)) { if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); all &= c.loadState is AudioDataLoadState.Loaded or AudioDataLoadState.Failed; } return all; }
        void Unload(SongDef s) { foreach (var (name, c) in clips) if (Of(name, s) && voices.All(v => v.Source.clip != c)) c.UnloadAudioData(); }
        static bool Of(string clip, SongDef s) => clip.Length > s.id.Length && clip[s.id.Length] == '.' && clip.StartsWith(s.id, StringComparison.Ordinal);
    }
}
