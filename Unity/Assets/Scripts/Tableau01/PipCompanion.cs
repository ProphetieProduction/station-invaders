using UnityEngine;

namespace StationInvaders.Tableau01
{
    /// <summary>
    /// Pip (Comp/Guardian CP-04), 30 cm orb perched in its niche (T1_pip_niche).
    /// Explicitly carries NO biological bubble (hasBioBubble = false).
    /// Provides expressive non-verbal guidance cues: golden pulse, bobbing, directional nudge
    /// toward the safe IVA handrail route, the plant-in-a-jar biological refuge, and lab R-12 ("notre kid").
    /// </summary>
    [DisallowMultipleComponent]
    public class PipCompanion : MonoBehaviour
    {
        [Header("Canon Constraints")]
        [Tooltip("Pip is synthetic and NEVER projects a biological refuge bubble.")]
        public bool hasBioBubble = false;

        [Header("Targets")]
        public Transform orbVisual;
        public Renderer lensRenderer;
        public Light pulseLight;
        public Transform plantRefugeTarget;
        public Transform handrailSafeTarget;
        public Transform labR12BeaconTarget;

        [Header("Guidance Beam / Pulse")]
        public LineRenderer guidanceBeam;
        public float hoverAmplitude = 0.025f;
        public float hoverFrequency = 1.6f;
        public float baseLightIntensity = 1.4f;
        public float pulseLightIntensity = 3.8f;
        public float pulseDurationSeconds = 2.4f;

        [Header("Non-verbal Audio Cues")]
        public AudioSource voiceAudioSource;
        public AudioClip[] friendlyClips;
        public AudioClip[] alertClips;

        static readonly Color GoldenIdle = new Color(0.98f, 0.78f, 0.28f);
        static readonly Color GoldenPulse = new Color(1.00f, 0.88f, 0.42f);
        static readonly Color AlertAmber = new Color(1.00f, 0.48f, 0.16f);
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Vector3 orbBaseLocalPos;
        Material lensMatInstance;
        Transform currentLookTarget;
        float pulseTimer;
        bool alertMode;
        int friendlyIndex;
        int alertIndex;

        void Awake()
        {
            hasBioBubble = false; // Enforce canon invariant.
            if (orbVisual == null) orbVisual = transform;
            orbBaseLocalPos = orbVisual.localPosition;
            if (lensRenderer != null && lensRenderer.sharedMaterial != null)
            {
                lensMatInstance = new Material(lensRenderer.sharedMaterial);
                lensRenderer.material = lensMatInstance;
            }
            if (guidanceBeam != null)
            {
                guidanceBeam.positionCount = 2;
                guidanceBeam.enabled = false;
            }
        }

        void Update()
        {
            float t = Time.time;

            // Expressive idle bobbing (faster during an active guidance pulse).
            float freq = pulseTimer > 0f ? hoverFrequency * 2.1f : hoverFrequency;
            float amp = pulseTimer > 0f ? hoverAmplitude * 1.45f : hoverAmplitude;
            if (orbVisual != null && orbVisual != transform)
            {
                orbVisual.localPosition = orbBaseLocalPos + new Vector3(0f, Mathf.Sin(t * freq * Mathf.PI) * amp, 0f);
            }

            // Smoothly orient optical lens toward current point of interest.
            Transform lookTarget = currentLookTarget != null ? currentLookTarget : plantRefugeTarget;
            if (lookTarget != null)
            {
                Vector3 dir = lookTarget.position - transform.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion goal = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, goal, Time.deltaTime * 4.5f);
                }
            }

            // Drive golden pulse light & directional guidance beam.
            float pulse01 = 0f;
            if (pulseTimer > 0f)
            {
                pulseTimer = Mathf.Max(0f, pulseTimer - Time.deltaTime);
                float norm = 1f - (pulseTimer / Mathf.Max(0.05f, pulseDurationSeconds));
                pulse01 = Mathf.Sin(norm * Mathf.PI);
            }

            Color col = alertMode ? AlertAmber : Color.Lerp(GoldenIdle, GoldenPulse, pulse01);
            if (pulseLight != null)
            {
                pulseLight.color = col;
                pulseLight.intensity = Mathf.Lerp(baseLightIntensity, pulseLightIntensity, pulse01);
            }

            if (lensMatInstance != null)
            {
                if (lensMatInstance.HasProperty(BaseColorId)) lensMatInstance.SetColor(BaseColorId, col);
                if (lensMatInstance.HasProperty(EmissionColorId))
                {
                    lensMatInstance.EnableKeyword("_EMISSION");
                    lensMatInstance.SetColor(EmissionColorId, col * (1.5f + 2.5f * pulse01));
                }
            }

            if (guidanceBeam != null)
            {
                bool showBeam = pulseTimer > 0f && lookTarget != null;
                guidanceBeam.enabled = showBeam;
                if (showBeam)
                {
                    guidanceBeam.SetPosition(0, transform.position);
                    guidanceBeam.SetPosition(1, Vector3.Lerp(transform.position, lookTarget.position, 0.85f));
                    Color beamCol = new Color(col.r, col.g, col.b, 0.38f * pulse01);
                    guidanceBeam.startColor = beamCol;
                    guidanceBeam.endColor = new Color(col.r, col.g, col.b, 0.02f);
                }
            }
        }

        /// <summary>
        /// Triggers a warm golden pulse toward the plant-in-a-jar refuge (Beat 2 "Appel").
        /// </summary>
        public void GuideTowardPlantRefuge()
        {
            alertMode = false;
            currentLookTarget = plantRefugeTarget;
            pulseTimer = pulseDurationSeconds;
            PlayFriendlyCue();
        }

        /// <summary>
        /// Nudges the player toward the safe 3.8 cm IVA handrail route (Beat 5 "Choix de voie").
        /// </summary>
        public void NudgeTowardHandrailRoute()
        {
            alertMode = false;
            currentLookTarget = handrailSafeTarget != null ? handrailSafeTarget : plantRefugeTarget;
            pulseTimer = pulseDurationSeconds;
            PlayFriendlyCue();
        }

        /// <summary>
        /// Gestures toward lab R-12 high in the nave where "notre kid" was taken (Beat 7 "Sortie").
        /// </summary>
        public void PointTowardLabR12()
        {
            alertMode = false;
            currentLookTarget = labR12BeaconTarget != null ? labR12BeaconTarget : plantRefugeTarget;
            pulseTimer = pulseDurationSeconds * 1.25f;
            PlayFriendlyCue();
        }

        /// <summary>
        /// Emits a brief amber caution pulse when the magnetic cleaner robot gets close.
        /// </summary>
        public void TriggerCleanerWarning()
        {
            alertMode = true;
            pulseTimer = 1.2f;
            PlayAlertCue();
        }

        void PlayFriendlyCue()
        {
            if (voiceAudioSource == null || friendlyClips == null || friendlyClips.Length == 0) return;
            AudioClip clip = friendlyClips[friendlyIndex % friendlyClips.Length];
            friendlyIndex++;
            if (clip != null) voiceAudioSource.PlayOneShot(clip, 0.7f);
        }

        void PlayAlertCue()
        {
            if (voiceAudioSource == null || alertClips == null || alertClips.Length == 0) return;
            AudioClip clip = alertClips[alertIndex % alertClips.Length];
            alertIndex++;
            if (clip != null) voiceAudioSource.PlayOneShot(clip, 0.75f);
        }
    }
}
