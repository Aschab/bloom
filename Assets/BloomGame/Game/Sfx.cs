using System.Collections.Generic;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Pooled one-shots with per-sound rate limits, plus looping layers.</summary>
    public sealed class Sfx
    {
        readonly AudioSource[] voices = new AudioSource[28]; readonly Dictionary<string, SoundGroup> groups = new(); readonly Dictionary<string, float> last = new(); readonly Dictionary<string, (AudioSource src, float want)> loops = new();
        int next; readonly GameObject go;
        public float Master = .9f, Music = .6f; string track;

        public Sfx(ArtCatalog art) { go = new GameObject("Audio"); for (int k = 0; k < voices.Length; k++) { voices[k] = go.AddComponent<AudioSource>(); voices[k].playOnAwake = false; } foreach (var g in art.sounds) groups[g.name] = g; }

        public void Play(string name, float volume = 1, float pitch = 1, float gap = .05f, float pan = 0, bool exact = false)
        {
            if (!groups.TryGetValue(name, out var g) || g.clips.Length == 0) return;
            float t = Time.unscaledTime; if (last.TryGetValue(name, out var l) && t - l < gap) return; last[name] = t;
            var v = voices[next]; next = (next + 1) % voices.Length; v.clip = g.clips[Random.Range(0, g.clips.Length)]; v.volume = g.volume * volume * Master; v.pitch = exact ? pitch : pitch * Random.Range(.94f, 1.06f); v.panStereo = pan; v.Play();
        }

        public void Loop(string name, float volume)
        {
            if (!loops.TryGetValue(name, out var s))
            {
                if (volume <= 0 || !groups.TryGetValue(name, out var g) || g.clips.Length == 0) return;
                s.src = go.AddComponent<AudioSource>(); s.src.clip = g.clips[0]; s.src.loop = true; s.src.volume = 0; s.src.Play();
            }
            loops[name] = (s.src, volume * groups[name].volume);
        }

        public void Update(float dt) { foreach (var (name, (src, want)) in loops) src.volume = Mathf.MoveTowards(src.volume, (name.StartsWith("music.") || name == "drums" ? Music : Master) * want, dt * .8f); }

        /// <summary>Fades to one music track. Empty for silence.</summary>
        public void Track(string name) { if (track == name) return; if (!string.IsNullOrEmpty(track)) Loop("music." + track, 0); track = name; if (!string.IsNullOrEmpty(name)) Loop("music." + name, 1); }
    }
}
