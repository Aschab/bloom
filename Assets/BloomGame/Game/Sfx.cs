using System.Collections.Generic;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Pooled one-shots with per-sound rate limits, plus looping layers.</summary>
    public sealed class Sfx
    {
        readonly AudioSource[] voices = new AudioSource[28]; readonly Dictionary<string, SoundGroup> groups = new(); readonly Dictionary<string, float> last = new(); readonly Dictionary<string, (AudioSource src, float want)> loops = new();
        int next; readonly GameObject go;
        public float Master = .9f;

        public Sfx(ArtCatalog art) { go = new GameObject("Audio"); for (int k = 0; k < voices.Length; k++) { voices[k] = go.AddComponent<AudioSource>(); voices[k].playOnAwake = false; } foreach (var g in art.sounds) groups[g.name] = g; }

        public void Play(string name, float volume = 1, float pitch = 1, float gap = .05f, float pan = 0)
        {
            if (!groups.TryGetValue(name, out var g) || g.clips.Length == 0) return;
            float t = Time.unscaledTime; if (last.TryGetValue(name, out var l) && t - l < gap) return; last[name] = t;
            var v = voices[next]; next = (next + 1) % voices.Length; v.clip = g.clips[Random.Range(0, g.clips.Length)]; v.volume = g.volume * volume * Master; v.pitch = pitch * Random.Range(.94f, 1.06f); v.panStereo = pan; v.Play();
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

        public void Update(float dt) { foreach (var (src, want) in loops.Values) src.volume = Mathf.MoveTowards(src.volume, want * Master, dt * .8f); }
    }
}
