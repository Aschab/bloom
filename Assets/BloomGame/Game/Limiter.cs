using UnityEngine;

namespace BloomGame
{
    /// <summary>
    /// Keeps the sum of all sounds under full scale. Without it the loud moments of a fight are cut off flat, and that crackles.
    /// It hears everything a few milliseconds early, so that it can turn down gently before a peak instead of bending it.
    /// </summary>
    public sealed class Limiter : MonoBehaviour
    {
        const float Top = .94f, Fast = .04f; const int Ahead = 160;      // Fast: how much of the way the gain goes in one sample, enough to arrive within Ahead
        readonly float[] late = new float[Ahead * 8]; int at, hold; float gain = 1, want = 1, recover;

        void Awake() => recover = 1f / (AudioSettings.outputSampleRate * .35f);

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (channels > 8) return; for (int k = 0; k < data.Length; k += channels)
            {
                float peak = 0; for (int c = 0; c < channels; c++) peak = Mathf.Max(peak, Mathf.Abs(data[k + c]));
                float need = peak > Top ? Top / peak : 1; if (need <= want) { want = need; hold = Ahead; } else if (hold > 0) hold--; else want = Mathf.Min(1, want + recover); gain += (want - gain) * Fast;
                for (int c = 0; c < channels; c++) { int q = at * channels + c; float now = late[q]; late[q] = data[k + c]; data[k + c] = Mathf.Clamp(now * gain, -1, 1); } at = (at + 1) % Ahead;
            }
        }
    }
}
