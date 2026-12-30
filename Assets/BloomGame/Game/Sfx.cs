using System.Collections.Generic;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Pooled one-shots with per-sound rate limits, looping layers, and songs in two layers that play in step.</summary>
    public sealed class Sfx
    {
        sealed class Layer { public AudioSource Source; public float Want, Speed; public bool Song; }
        readonly AudioSource[] voices = new AudioSource[28]; readonly Dictionary<string, SoundGroup> groups = new(); readonly Dictionary<string, float> last = new(); readonly Dictionary<string, Layer> layers = new(); readonly AudioSource mouth;
        int next; readonly GameObject go; string track;
        public float Master = .9f, Music = .6f;

        public Sfx(ArtCatalog art) { go = new GameObject("Audio"); for (int k = 0; k < voices.Length; k++) voices[k] = Voice(); mouth = Voice(); foreach (var g in art.sounds) groups[g.name] = g; }
        AudioSource Voice() { var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }

        bool Ready(string name, float gap, out SoundGroup g)
        {
            if (!groups.TryGetValue(name, out g) || g.clips.Length == 0) return false; float t = Time.unscaledTime; if (last.TryGetValue(name, out var l) && t - l < gap) return false; last[name] = t; return true;
        }

        public void Play(string name, float volume = 1, float pitch = 1, float gap = .05f, float pan = 0, bool exact = false)
        {
            if (!Ready(name, gap, out var g)) return;
            var v = voices[next]; next = (next + 1) % voices.Length; v.clip = g.clips[Random.Range(0, g.clips.Length)]; v.volume = g.volume * volume * Master; v.pitch = exact ? pitch : pitch * Random.Range(.94f, 1.06f); v.panStereo = pan; v.Play();
        }

        /// <summary>Sumi has one mouth: pain interrupts effort, effort never interrupts pain.</summary>
        public void Say(string name, float volume = 1, float gap = .35f, bool urgent = false)
        {
            if (mouth.isPlaying && !urgent || !Ready(name, gap, out var g)) return; mouth.clip = g.clips[Random.Range(0, g.clips.Length)]; mouth.volume = g.volume * volume * Master; mouth.pitch = Random.Range(.98f, 1.03f); mouth.Play();
        }

        Layer Open(string name, bool song, double at)
        {
            if (!groups.TryGetValue(name, out var g) || g.clips.Length == 0) return null; var s = Voice(); s.clip = g.clips[0]; s.loop = true; s.volume = 0; if (song) s.PlayScheduled(at); else s.Play(); return layers[name] = new Layer { Source = s, Song = song };
        }

        public void Loop(string name, float volume, float speed = .8f)
        {
            if (!layers.TryGetValue(name, out var l) && (volume <= 0 || (l = Open(name, false, 0)) == null)) return; l.Want = volume * groups[name].volume; l.Speed = speed;
        }

        /// <summary>Fades to one song. Beat is how loud its drums and bass are. Empty for silence.</summary>
        public void Track(string name, float beat)
        {
            if (track != name)
            {
                if (!string.IsNullOrEmpty(track)) { Loop("music." + track, 0); Loop($"music.{track}.beat", 0); } track = name; if (string.IsNullOrEmpty(name)) return;
                double at = AudioSettings.dspTime + .15; foreach (var n in new[] { "music." + name, $"music.{name}.beat" }) if (!layers.ContainsKey(n)) Open(n, true, at);
            }
            if (string.IsNullOrEmpty(name)) return; Loop("music." + name, 1); Loop($"music.{name}.beat", beat, .5f);
        }

        public void Update(float dt)
        {
            foreach (var l in layers.Values) l.Source.volume = Mathf.MoveTowards(l.Source.volume, (l.Song ? Music : Master) * l.Want, dt * l.Speed);
            string silent = null; foreach (var (name, l) in layers) if (l.Song && l.Want <= 0 && l.Source.volume <= 0 && !name.EndsWith(".beat") && name != "music." + track) silent = name; if (silent != null) foreach (var n in new[] { silent, silent + ".beat" }) if (layers.Remove(n, out var l)) Object.Destroy(l.Source);      // the next time it plays it starts from the beginning
        }
    }
}
