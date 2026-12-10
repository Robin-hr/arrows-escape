using System.Collections.Generic;
using UnityEngine;

namespace ArrowEscape.View
{
    /// <summary>
    /// Step 19: the composed Candy Pop sound set (kalimba move notes, sparkle stars, bubble buttons, the victory jingle…),
    /// rendered offline and shipped as raw 16-bit mono 44.1 kHz PCM in <c>Resources/Audio/*.bytes</c>. Clips are still
    /// created at runtime (so they can be destroyed and rebuilt freely); the procedural synths remain as fallbacks.
    /// </summary>
    public static class DesignedSounds
    {
        private static readonly Dictionary<string, float[]> cache = new Dictionary<string, float[]>();

        /// <summary>Samples for a designed sound, or null when the asset is missing.</summary>
        public static float[] Samples(string name)
        {
            if (cache.TryGetValue(name, out var found)) return found;
            float[] samples = null;
            var asset = Resources.Load<TextAsset>("Audio/" + name);
            if (asset != null)
            {
                byte[] b = asset.bytes; int n = b.Length / 2; samples = new float[n];
                for (int i = 0; i < n; i++) samples[i] = (short)(b[2 * i] | (b[2 * i + 1] << 8)) / 32768f;
                Resources.UnloadAsset(asset);
            }
            cache[name] = samples;
            return samples;
        }

        /// <summary>Designed move note for a pentatonic step (0..10).</summary>
        public static float[] Note(int step) => Samples("exit_" + Mathf.Clamp(step, 0, 10).ToString("00"));
    }
}
