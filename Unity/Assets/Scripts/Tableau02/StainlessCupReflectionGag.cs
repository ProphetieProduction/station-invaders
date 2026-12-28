using System;
using UnityEngine;
using StationInvaders.Morphing;

namespace StationInvaders.Tableau02
{
    /// <summary>
    /// Comedic RF2 reflection gag on the curved stainless coffee cup (SM_SI_Dress_Coffee_Cup_RF2_01).
    /// When the Venusian glue gets close to the cup on the H22 galley counter and looks at its own
    /// cute B.O.B./Kirby translucent reflection, triggers a playful non-verbal double-take:
    /// subtle viscoelastic startle squish, cup specular glint pulse, and a soft chime.
    /// </summary>
    [DisallowMultipleComponent]
    public class StainlessCupReflectionGag : MonoBehaviour
    {
        [Header("References")]
        public Transform playerGlue;
        public Camera viewCamera;
        public GlueViscoelasticBody glueViscoelasticBody;
        public Renderer cupRenderer;
        public AudioSource sfxAudioSource;

        [Header("RF2 Detection")]
        [Tooltip("Maximum distance (meters) from the cup to notice the reflection.")]
        public float triggerDistance = 0.42f;
        [Tooltip("Minimum dot product between viewer forward and direction to the cup.")]
        [Range(0f, 1f)] public float lookDotThreshold = 0.45f;
        [Tooltip("Cooldown (seconds) before the double-take can replay if the player leaves and returns.")]
        public float cooldownSeconds = 8.0f;

        [Header("Double-Take Impulse")]
        public float startleSplatSpeed = 0.28f;
        public float glintDurationSeconds = 0.75f;

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public int TriggerCount { get; private set; }
        public bool HasTriggeredOnce => TriggerCount > 0;
        public bool IsGlinting => glintTimer > 0f;

        public event Action OnReflectionGagTriggered;

        MaterialPropertyBlock propBlock;
        AudioClip proceduralDoubleTakeClip;
        float cooldownTimer;
        float glintTimer;
        bool wasLookingAtCup;

        void Awake()
        {
            propBlock = new MaterialPropertyBlock();
            if (cupRenderer == null) cupRenderer = GetComponentInChildren<Renderer>();
            EnsureAudio();
        }

        void Start()
        {
            ResolveReferences();
        }

        void ResolveReferences()
        {
            if (glueViscoelasticBody == null)
                glueViscoelasticBody = FindFirstObjectByType<GlueViscoelasticBody>();
            if (playerGlue == null && glueViscoelasticBody != null)
                playerGlue = glueViscoelasticBody.transform;
            if (viewCamera == null)
                viewCamera = Camera.main;
        }

        void EnsureAudio()
        {
            if (sfxAudioSource == null)
            {
                sfxAudioSource = gameObject.AddComponent<AudioSource>();
                sfxAudioSource.spatialBlend = 1f;
                sfxAudioSource.playOnAwake = false;
                sfxAudioSource.volume = 0.38f;
                sfxAudioSource.minDistance = 0.4f;
                sfxAudioSource.maxDistance = 4f;
            }
            proceduralDoubleTakeClip = BuildDoubleTakeChime();
        }

        /// <summary>
        /// Pure geometric check: returns true when the viewer is within maxDistance of the cup
        /// and looking toward it with dot >= minLookDot. Testable in EditMode.
        /// </summary>
        public static bool EvaluateLookAtCup(
            Vector3 viewerPos,
            Vector3 viewerForward,
            Vector3 cupPos,
            float maxDistance,
            float minLookDot)
        {
            Vector3 toCup = cupPos - viewerPos;
            float dist = toCup.magnitude;
            if (dist <= 0.0001f || dist > maxDistance) return false;
            if (viewerForward.sqrMagnitude < 1e-6f) return false;
            float dot = Vector3.Dot(viewerForward.normalized, toCup / dist);
            return dot >= minLookDot;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (playerGlue == null) ResolveReferences();
            if (cooldownTimer > 0f) cooldownTimer = Mathf.Max(0f, cooldownTimer - dt);

            if (glintTimer > 0f)
            {
                glintTimer = Mathf.Max(0f, glintTimer - dt);
                ApplyGlint(glintTimer / Mathf.Max(0.05f, glintDurationSeconds));
            }

            if (playerGlue == null) return;

            Vector3 viewerPos = viewCamera != null ? viewCamera.transform.position : playerGlue.position + Vector3.up * 0.04f;
            Vector3 viewerFwd = viewCamera != null ? viewCamera.transform.forward : playerGlue.forward;

            // Check distance from glue body (so VR head lean still matches glue on counter).
            float glueDist = Vector3.Distance(playerGlue.position, transform.position);
            bool looking = glueDist <= triggerDistance
                && EvaluateLookAtCup(viewerPos, viewerFwd, transform.position, triggerDistance + 0.35f, lookDotThreshold);

            if (looking && !wasLookingAtCup && cooldownTimer <= 0f)
            {
                TriggerDoubleTake();
            }

            wasLookingAtCup = looking;
        }

        /// <summary>
        /// Plays the comedic RF2 double-take reaction.
        /// </summary>
        public void TriggerDoubleTake()
        {
            TriggerCount++;
            cooldownTimer = cooldownSeconds;
            glintTimer = glintDurationSeconds;

            if (glueViscoelasticBody != null)
            {
                // Soft memory-foam double-take squish (zero bounce, playful reaction).
                glueViscoelasticBody.NotifyLanding(startleSplatSpeed);
            }

            if (sfxAudioSource != null && proceduralDoubleTakeClip != null)
            {
                sfxAudioSource.PlayOneShot(proceduralDoubleTakeClip, 0.8f);
            }

            ApplyGlint(1f);
            OnReflectionGagTriggered?.Invoke();
        }

        void ApplyGlint(float normalized)
        {
            if (cupRenderer == null || propBlock == null) return;
            cupRenderer.GetPropertyBlock(propBlock);
            float wave = Mathf.Sin(normalized * Mathf.PI);
            propBlock.SetColor(EmissionColorId, new Color(0.95f, 0.86f, 0.68f) * (wave * 0.85f));
            cupRenderer.SetPropertyBlock(propBlock);
        }

        static AudioClip BuildDoubleTakeChime()
        {
            const int sr = 22050;
            const float dur = 0.26f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                // Two-note playful "oh?!" chirp
                float hz = u < 0.45f ? Mathf.Lerp(540f, 760f, u / 0.45f) : Mathf.Lerp(680f, 980f, (u - 0.45f) / 0.55f);
                phase += 2f * Mathf.PI * hz / sr;
                float env = Mathf.Sin(u * Mathf.PI);
                data[i] = Mathf.Sin(phase) * env * 0.26f;
            }
            AudioClip clip = AudioClip.Create("RF2ReflectionDoubleTake", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
