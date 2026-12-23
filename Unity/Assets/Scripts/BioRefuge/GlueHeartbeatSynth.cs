using UnityEngine;

namespace StationInvaders.BioRefuge
{
    /// <summary>
    /// Battement organique de la glue, synthétisé à l'exécution (aucun fichier son tiers).
    /// Deux pulsations graves « boum-boum » par cycle, façon cœur mouillé.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class GlueHeartbeatSynth : MonoBehaviour
    {
        [SerializeField] float cycleSeconds = 1.1f;
        [SerializeField] int sampleRate = 24000;

        void Awake()
        {
            var src = GetComponent<AudioSource>();
            if (src.clip == null) src.clip = BuildClip();
            src.loop = true;
            src.spatialBlend = 0f;
            src.playOnAwake = true;
            if (!src.isPlaying) src.Play();
        }

        AudioClip BuildClip()
        {
            int n = Mathf.CeilToInt(cycleSeconds * sampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sampleRate;
                data[i] = Thump(t, 0f, 58f) + 0.7f * Thump(t, 0.28f, 50f);
            }
            var clip = AudioClip.Create("Glue_Battement_Synth", n, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Thump(float t, float start, float freq)
        {
            float x = t - start;
            if (x < 0f) return 0f;
            float env = Mathf.Exp(-x * 14f) * Mathf.Clamp01(x * 200f);
            return 0.6f * env * Mathf.Sin(2f * Mathf.PI * freq * x * (1f - 0.3f * x));
        }
    }
}
