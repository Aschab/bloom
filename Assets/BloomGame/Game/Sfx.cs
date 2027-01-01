using System.Collections.Generic;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Pooled one-shots with per-sound rate limits, and looping layers. Songs are played by Score.cs.</summary>
    public sealed class Sfx
    {
        sealed class Layer { public AudioSource Source; public float Want, Speed; }
        readonly AudioSource[] voices = new AudioSource[48]; readonly Dictionary<string, SoundGroup> groups = new(); readonly Dictionary<string, float> last = new(); readonly Dictionary<string, Layer> layers = new(); readonly AudioSource mouth;
        readonly GameObject go; static float Now => Time.captureDeltaTime > 0 ? Time.frameCount * Time.captureDeltaTime : Time.unscaledTime;      // a film takes longer to make than to watch
        public float Master = .9f;
        /// <summary>Semitones from F to the song that plays: everything a koto plays is turned to it.</summary>
        public int Key;
        /// <summary>Every sound as it was played and what it was for (frame;slot;file;volume;speed;side;why), for Share/Tools/listen.sh. While somebody writes it, nothing but the music is heard.</summary>
        public List<string> Diary; public string Why = "";

        public Sfx(ArtCatalog art) { go = new GameObject("Audio"); for (int k = 0; k < voices.Length; k++) voices[k] = Voice(); mouth = Voice(); Object.FindAnyObjectByType<AudioListener>().gameObject.AddComponent<Limiter>(); foreach (var g in art.sounds) groups[g.name] = g; }
        AudioSource Voice() { var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }

        bool Ready(string name, float gap, out SoundGroup g)
        {
            if (!groups.TryGetValue(name, out g) || g.clips.Length == 0) return false; float t = Now; if (last.TryGetValue(name, out var l) && t - l < gap) return false; last[name] = t; return true;
        }

        /// <summary>The moment so many seconds from now, for sounds that have to fall exactly.</summary>
        public static double In(float seconds) => AudioSettings.dspTime + seconds;

        /// <summary>False when the same sound was heard less than gap seconds ago. At: when it should sound (see In), 0 for now.</summary>
        public bool Play(string name, float volume = 1, float pitch = 1, float gap = .05f, float pan = 0, bool exact = false, int take = -1, double at = 0)
        {
            if (!Ready(name, gap, out var g)) return false;
            var v = Free(); v.clip = g.clips[take < 0 ? Random.Range(0, g.clips.Length) : take % g.clips.Length]; v.volume = g.volume * volume * Master; v.pitch = exact ? pitch : pitch * Random.Range(.94f, 1.06f); v.panStereo = pan; Write(name, v, at); if (at > 0) v.PlayScheduled(at); else v.Play(); return true;
        }

        /// <summary>The koto, in tune with the song. Take: which of its chords, or any of them.</summary>
        public bool Koto(string name, float volume = 1, int take = -1, float gap = .05f) => Play(name, volume, Mathf.Pow(2, Key / 12f), gap, 0, true, take);

        /// <summary>Sumi has one mouth: pain interrupts effort, effort never interrupts pain.</summary>
        public void Say(string name, float volume = 1, float gap = .35f, bool urgent = false)
        {
            if (mouth.isPlaying && !urgent || !Ready(name, gap, out var g)) return; mouth.clip = g.clips[Random.Range(0, g.clips.Length)]; mouth.volume = g.volume * volume * Master; mouth.pitch = Random.Range(.98f, 1.03f); Write(name, mouth); mouth.Play();
        }

        /// <summary>A voice that has nothing to say, or the one that is nearest to its end: what is cut off in the middle clicks, and a fight has dozens of sounds at once.</summary>
        AudioSource Free() { AudioSource best = null; float least = float.MaxValue; foreach (var v in voices) { if (!v.isPlaying) return v; float left = (v.clip.length - v.time) / v.pitch; if (left < least) { least = left; best = v; } } return best; }

        void Write(string name, AudioSource v, double at = 0) { if (Diary == null) return; Diary.Add(System.FormattableString.Invariant($"{Time.frameCount + (at > 0 ? Mathf.RoundToInt((float)(at - AudioSettings.dspTime) * 60) : 0)};{name};{v.clip.name};{v.volume:0.000};{v.pitch:0.000};{v.panStereo:0.00};{Why}")); v.volume = 0; }

        Layer Open(string name)
        {
            if (!groups.TryGetValue(name, out var g) || g.clips.Length == 0) return null; var s = Voice(); s.clip = g.clips[0]; s.loop = true; s.volume = 0; s.Play(); return layers[name] = new Layer { Source = s };
        }

        public void Loop(string name, float volume, float speed = .8f)
        {
            if (!layers.TryGetValue(name, out var l) && (volume <= 0 || (l = Open(name)) == null)) return; float want = volume * groups[name].volume; if (Diary != null && Mathf.Abs(want - l.Want) > (want <= 0 ? 0 : .02f)) Diary.Add(System.FormattableString.Invariant($"{Time.frameCount};{name};{l.Source.clip.name};{want * Master:0.000};0;0;loop")); else if (Diary != null) return; l.Want = want; l.Speed = speed;
        }

        public void Update(float dt) { if (Diary == null) foreach (var l in layers.Values) l.Source.volume = Mathf.MoveTowards(l.Source.volume, Master * l.Want, dt * l.Speed); }
    }
}
