using System.Collections;
using UnityEngine;

namespace StationInvaders.UI
{
    /// <summary>
    /// Start of Chapter 1 (sample-collection airlock, level design v3 section 6.1). Fades in from black,
    /// applies the comfort options chosen in the menu and records that the chapter started.
    /// No text and no tutorial: the chapter itself is told by gaze, sound and movement.
    /// </summary>
    public class Chapter1Arrival : MonoBehaviour
    {
        public CanvasGroup fadeGroup;
        public float fadeSeconds = 1.6f;

        public static bool Started { get; private set; }
        public bool FadeDone { get; private set; }

        void Start()
        {
            Started = true;
            ComfortSettings.ApplyToScene();
            Debug.Log("[Chapter1] Chapter 1 started: sample-collection airlock.");
            StartCoroutine(FadeIn());
        }

        IEnumerator FadeIn()
        {
            float seconds = ComfortSettings.ReducedMotion ? 0.3f : fadeSeconds;
            if (fadeGroup != null) fadeGroup.alpha = 1f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                if (fadeGroup != null) fadeGroup.alpha = 1f - Mathf.Clamp01(t / seconds);
                yield return null;
            }
            if (fadeGroup != null) fadeGroup.alpha = 0f;
            FadeDone = true;
        }
    }
}
