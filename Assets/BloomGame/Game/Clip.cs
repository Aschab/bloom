using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BloomGame
{
    /// <summary>A short film from the game itself, with the buttons that were pressed in it. Share/Tools/clips.sh films them into Resources/Lessons and writes the buttons beside each.</summary>
    public sealed class Clip
    {
        [Serializable] sealed class Press { public string key; public float at, to; }
        [Serializable] sealed class Notes { public float seconds; public Press[] presses = Array.Empty<Press>(); }
        readonly VideoPlayer player; readonly RenderTexture screen; Notes notes = new(); string shown = "";
        public readonly RawImage Picture; public bool Any => player.clip;
        /// <summary>The buttons pressed in it, in the order they come.</summary>
        public string Keys { get; private set; } = "";

        public Clip(Transform parent)
        {
            screen = new RenderTexture(640, 360, 0) { name = "Clip" }; Picture = new GameObject("Clip", typeof(RawImage)).GetComponent<RawImage>(); Picture.transform.SetParent(parent, false); Picture.texture = screen; Picture.raycastTarget = false; Picture.enabled = false;
            player = new GameObject("Clip").AddComponent<VideoPlayer>(); player.playOnAwake = false; player.isLooping = true; player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = screen; player.audioOutputMode = VideoAudioOutputMode.None; player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; player.skipOnDrop = true;
        }

        public void Dispose() => screen.Release();
        public void Stop() { Picture.enabled = false; shown = ""; if (player.clip) player.Stop(); player.clip = null; }

        /// <summary>Plays the clip of this name from its beginning, or shows nothing when there is none.</summary>
        public void Play(string id)
        {
            if (id == shown) return; Stop(); shown = id; var clip = Resources.Load<VideoClip>("Lessons/" + id); var said = Resources.Load<TextAsset>("Lessons/" + id + ".keys"); notes = said ? JsonUtility.FromJson<Notes>(said.text) : new Notes(); Keys = string.Join(" ", notes.presses.Select(p => p.key).Where(k => k is not ("Move" or "Look")).Distinct().Take(4));
            var old = RenderTexture.active; RenderTexture.active = screen; GL.Clear(false, true, Look.Paper); RenderTexture.active = old; Picture.enabled = clip; player.clip = clip; if (clip) player.Play();
        }

        /// <summary>How strongly a button is pressed at this moment of the clip, from 0 to 1.</summary>
        public float Lit(string key) { float now = player.clip ? (float)player.time : 0; foreach (var p in notes.presses) if (p.key == key && now >= p.at && now <= p.to + .12f) return now <= p.to ? 1 : 1 - (now - p.to) / .12f; return 0; }
    }
}
