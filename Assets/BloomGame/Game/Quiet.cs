using UnityEngine;

namespace BloomGame
{
    /// <summary>Automated runs have no window, so they must not make noise either.</summary>
    static class Quiet
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Mute() { if (Application.isBatchMode) { AudioListener.volume = 0; AudioListener.pause = true; } }
    }
}
