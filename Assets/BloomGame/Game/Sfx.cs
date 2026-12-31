using System.Collections.Generic;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Pooled one-shots with per-sound rate limits, and looping layers. Songs are played by Score.cs.</summary>
    public sealed class Sfx
    {
        sealed class Layer { public AudioSource Source; public float Want, Speed; }
        readonly AudioSource[] voices = new AudioSource[28]; readonly Dictionary<string, SoundGroup> groups = new(); readonly Dictionary<string, float> last = new(); readonly Dictionary<string, Layer> layers = new(); readonly AudioSource mouth;
        int next; readonly GameObject go;
        public float Master = .9f;

        public Sfx(ArtCatalog art) { go = new GameObject("Audio"); for (int k = 0; k < voices.Length; k++) voices[k] = Voice(); mouth = Voice(); foreach (var g in art.sounds) groups[g.name] = g; }
        AudioSource Voice() { var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }

        bool Ready(string name, float gap, out SoundGroup g)
        {
            if (!groups.TryGetValue(name, out g) || g.clips.Length == 0) return false; float t = Time.unscaledTime; if (last.TryGetValue(name, out var l) && t - l < gap) return false; last[name] = t; return true;
        }

        public void Play(string name, float volume = 1, float pitch = 1, float gap = .05f, float pan = 0, bool exact = false, int take = -1)
        {
            if (!Ready(name, gap, out var g)) return;
            var v = voices[next]; next = (next + 1) % voices.Length; v.clip = g.clips[take < 0 ? Random.Range(0, g.clips.Length) : take % g.clips.Length]; v.volume = g.volume * volume * Master; v.pitch = exact ? pitch : pitch * Random.Range(.94f, 1.06f); v.panStereo = pan; v.Play();
        }

        /// <summary>Sumi has one mouth: pain interrupts effort, effort never interrupts pain.</summary>
        public void Say(string name, float volume = 1, float gap = .35f, bool urgent = false)
        {
            if (mouth.isPlaying && !urgent || !Ready(name, gap, out var g)) return; mouth.clip = g.clips[Random.Range(0, g.clips.Length)]; mouth.volume = g.volume * volume * Master; mouth.pitch = Random.Range(.98f, 1.03f); mouth.Play();
        }

        Layer Open(string name)
        {
            if (!groups.TryGetValue(name, out var g) || g.clips.Length == 0) return null; var s = Voice(); s.clip = g.clips[0]; s.loop = true; s.volume = 0; s.Play(); return layers[name] = new Layer { Source = s };
        }

        public void Loop(string name, float volume, float speed = .8f)
        {
            if (!layers.TryGetValue(name, out var l) && (volume <= 0 || (l = Open(name)) == null)) return; l.Want = volume * groups[name].volume; l.Speed = speed;
        }

        public void Update(float dt) { foreach (var l in layers.Values) l.Source.volume = Mathf.MoveTowards(l.Source.volume, Master * l.Want, dt * l.Speed); }
    }
}
