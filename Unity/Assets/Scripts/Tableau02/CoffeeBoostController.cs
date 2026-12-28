using System;
using UnityEngine;
using StationInvaders.Locomotion;
using StationInvaders.Morphing;

namespace StationInvaders.Tableau02
{
    /// <summary>
    /// Pure deterministic state model for the Tableau 2 coffee boost.
    /// Zero Unity scene dependency so it can be verified directly in EditMode tests.
    /// Canon parameters (level design v3): x1.5 locomotion speed, +20% volume scale, ~15 s duration
    /// with smooth decay back to rest.
    /// </summary>
    [Serializable]
    public class CoffeeBoostModel
    {
        public const float DefaultSpeedMultiplier = 1.5f;
        public const float DefaultVolumeBonus = 0.20f;
        public const float DefaultDurationSeconds = 15.0f;
        public const float DefaultDecaySeconds = 2.0f;

        public float PeakSpeedMultiplier { get; private set; }
        public float PeakVolumeBonus { get; private set; }
        public float DurationSeconds { get; private set; }
        public float DecaySeconds { get; private set; }

        public bool IsActive { get; private set; }
        public float RemainingSeconds { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int TriggerCount { get; private set; }

        public CoffeeBoostModel(
            float peakSpeedMultiplier = DefaultSpeedMultiplier,
            float peakVolumeBonus = DefaultVolumeBonus,
            float durationSeconds = DefaultDurationSeconds,
            float decaySeconds = DefaultDecaySeconds)
        {
            PeakSpeedMultiplier = Mathf.Max(1f, peakSpeedMultiplier);
            PeakVolumeBonus = Mathf.Max(0f, peakVolumeBonus);
            DurationSeconds = Mathf.Max(0.5f, durationSeconds);
            DecaySeconds = Mathf.Clamp(decaySeconds, 0f, DurationSeconds * 0.5f);
            Reset();
        }

        /// <summary>
        /// Normalized boost intensity in [0, 1]. Holds at 1.0 during the active plateau and
        /// smoothly decays to 0.0 over the final DecaySeconds.
        /// </summary>
        public float Intensity01
        {
            get
            {
                if (!IsActive || RemainingSeconds <= 0f) return 0f;
                if (DecaySeconds <= 0.0001f || RemainingSeconds >= DecaySeconds) return 1f;
                float u = Mathf.Clamp01(RemainingSeconds / DecaySeconds);
                return u * u * (3f - 2f * u); // smoothstep decay
            }
        }

        /// <summary>Current locomotion speed multiplier (1.0 at rest, up to 1.5 while caffeinated).</summary>
        public float SpeedMultiplier => Mathf.Lerp(1f, PeakSpeedMultiplier, Intensity01);

        /// <summary>Current volume multiplier (1.0 at rest, up to 1.20 = +20% volume while caffeinated).</summary>
        public float VolumeMultiplier => Mathf.Lerp(1f, 1f + PeakVolumeBonus, Intensity01);

        /// <summary>Uniform linear visual scale factor corresponding to VolumeMultiplier^(1/3).</summary>
        public float LinearScaleMultiplier => Mathf.Pow(VolumeMultiplier, 1f / 3f);

        /// <summary>Warm amber-espresso shader tint pulse in [0, 1].</summary>
        public float TintPulse01
        {
            get
            {
                if (!IsActive) return 0f;
                float pulse = 0.65f + 0.35f * Mathf.Sin(ElapsedSeconds * 9.0f);
                return Mathf.Clamp01(Intensity01 * pulse);
            }
        }

        /// <summary>Subtle caffeine micro-jitter amplitude (meters).</summary>
        public float JitterAmplitudeMeters => IsActive ? 0.0018f * Intensity01 : 0f;

        public void TriggerBoost(float durationOverride = -1f)
        {
            if (durationOverride > 0.5f)
            {
                DurationSeconds = durationOverride;
                DecaySeconds = Mathf.Clamp(DecaySeconds, 0f, DurationSeconds * 0.5f);
            }
            IsActive = true;
            RemainingSeconds = DurationSeconds;
            ElapsedSeconds = 0f;
            TriggerCount++;
        }

        /// <summary>
        /// Advances the coffee boost timer by dt seconds.
        /// Returns true on the exact step where the boost expires.
        /// </summary>
        public bool Step(float dt)
        {
            if (!IsActive || dt <= 0f) return false;
            ElapsedSeconds += dt;
            RemainingSeconds -= dt;
            if (RemainingSeconds <= 0f)
            {
                RemainingSeconds = 0f;
                IsActive = false;
                return true;
            }
            return false;
        }

        public void Reset()
        {
            IsActive = false;
            RemainingSeconds = 0f;
            ElapsedSeconds = 0f;
        }
    }

    /// <summary>
    /// Tableau 2 coffee boost gameplay controller attached to the H22 coffee dispenser (T2_coffee_dispenser)
    /// or a scene coordinator. When the Venusian glue contacts the dispenser spout, applies:
    ///   - x1.5 locomotion speed multiplier on GlueSurfaceLocomotion
    ///   - +20% visual volume scale + subtle caffeine jitter on GlueViscoelasticBody
    ///   - Warm amber-espresso shader tint pulse (~15 s with smooth decay back to normal)
    /// </summary>
    [DisallowMultipleComponent]
    public class CoffeeBoostController : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Player glue transform (auto-resolved at Start if unassigned).")]
        public Transform playerGlue;
        public GlueSurfaceLocomotion glueLocomotion;
        public GlueViscoelasticBody glueViscoelasticBody;
        [Tooltip("Exact dispenser contact point (H22 spout). Defaults to this transform.")]
        public Transform dispenserSpout;

        [Header("Boost Parameters (Canon Tableau 2)")]
        [Tooltip("Proximity radius around H22 spout to absorb a coffee drop (meters).")]
        public float contactTriggerRadius = 0.36f;
        public float speedMultiplier = CoffeeBoostModel.DefaultSpeedMultiplier;
        public float volumeBonus = CoffeeBoostModel.DefaultVolumeBonus;
        public float durationSeconds = CoffeeBoostModel.DefaultDurationSeconds;
        public float decaySeconds = CoffeeBoostModel.DefaultDecaySeconds;
        [Tooltip("Minimum seconds between automatic dispenser contact triggers.")]
        public float retriggerCooldownSeconds = 2.0f;

        [Header("Visual & Audio Feedback")]
        public Color espressoAmberTint = new Color(0.76f, 0.44f, 0.16f, 0.85f);
        public Color espressoEmissionTint = new Color(0.88f, 0.48f, 0.14f, 1.0f);
        public AudioSource sfxAudioSource;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public CoffeeBoostModel Model { get; private set; }
        public bool IsCaffeinated => Model != null && Model.IsActive;
        public float CurrentSpeedMultiplier => Model != null ? Model.SpeedMultiplier : 1f;
        public float CurrentVolumeMultiplier => Model != null ? Model.VolumeMultiplier : 1f;

        public event Action OnBoostStarted;
        public event Action OnBoostEnded;

        float baseLocomotionMultiplier = 1f;
        bool hasCapturedBaseVisual;
        Vector3 baseVisualScale = Vector3.one;
        Vector3 baseVisualLocalPos = Vector3.zero;
        Renderer[] cachedGlueRenderers = Array.Empty<Renderer>();
        MaterialPropertyBlock tintBlock;
        float retriggerCooldown;
        AudioClip proceduralSipClip;

        void Awake()
        {
            Model = new CoffeeBoostModel(speedMultiplier, volumeBonus, durationSeconds, decaySeconds);
            tintBlock = new MaterialPropertyBlock();
            if (dispenserSpout == null) dispenserSpout = transform;
            EnsureAudio();
        }

        void Start()
        {
            ResolveGlueReferences();
        }

        void OnDisable()
        {
            RestoreGlueVisualsAndSpeed();
        }

        void ResolveGlueReferences()
        {
            if (glueLocomotion == null)
                glueLocomotion = FindFirstObjectByType<GlueSurfaceLocomotion>();
            if (glueViscoelasticBody == null)
                glueViscoelasticBody = FindFirstObjectByType<GlueViscoelasticBody>();
            if (playerGlue == null)
            {
                if (glueViscoelasticBody != null) playerGlue = glueViscoelasticBody.transform;
                else if (glueLocomotion != null) playerGlue = glueLocomotion.transform;
            }
            if (glueLocomotion != null)
                baseLocomotionMultiplier = Mathf.Max(0.1f, glueLocomotion.speedMultiplier);

            CaptureBaseVisualIfNeeded();
        }

        void CaptureBaseVisualIfNeeded()
        {
            if (hasCapturedBaseVisual) return;
            Transform target = GetVisualTarget();
            if (target == null) return;
            baseVisualScale = target.localScale;
            baseVisualLocalPos = target.localPosition;
            cachedGlueRenderers = target.GetComponentsInChildren<Renderer>(true);
            hasCapturedBaseVisual = true;
        }

        Transform GetVisualTarget()
        {
            if (glueViscoelasticBody != null && glueViscoelasticBody.visualRoot != null)
                return glueViscoelasticBody.visualRoot;
            return playerGlue;
        }

        void EnsureAudio()
        {
            if (sfxAudioSource == null)
            {
                sfxAudioSource = gameObject.AddComponent<AudioSource>();
                sfxAudioSource.spatialBlend = 1f;
                sfxAudioSource.playOnAwake = false;
                sfxAudioSource.volume = 0.45f;
                sfxAudioSource.minDistance = 0.5f;
                sfxAudioSource.maxDistance = 6f;
            }
            proceduralSipClip = BuildWarmSipClip();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (playerGlue == null) ResolveGlueReferences();
            if (retriggerCooldown > 0f) retriggerCooldown = Mathf.Max(0f, retriggerCooldown - dt);

            // Proximity contact check with H22 coffee dispenser spout.
            if (playerGlue != null && dispenserSpout != null && retriggerCooldown <= 0f)
            {
                float dist = Vector3.Distance(playerGlue.position, dispenserSpout.position);
                if (dist <= contactTriggerRadius)
                {
                    TriggerCoffeeBoost();
                }
            }

            if (Model.IsActive)
            {
                bool ended = Model.Step(dt);
                ApplyBoostToGlue();
                if (ended)
                {
                    RestoreGlueVisualsAndSpeed();
                    OnBoostEnded?.Invoke();
                }
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == null || retriggerCooldown > 0f) return;
            if (playerGlue != null && (other.transform == playerGlue || other.transform.IsChildOf(playerGlue)))
            {
                TriggerCoffeeBoost();
            }
        }

        /// <summary>
        /// Activates (or refreshes) the 15-second coffee boost immediately.
        /// </summary>
        public void TriggerCoffeeBoost()
        {
            if (Model == null)
                Model = new CoffeeBoostModel(speedMultiplier, volumeBonus, durationSeconds, decaySeconds);

            ResolveGlueReferences();
            bool wasActive = Model.IsActive;
            Model.TriggerBoost(durationSeconds);
            retriggerCooldown = retriggerCooldownSeconds;
            ApplyBoostToGlue();

            if (sfxAudioSource != null && proceduralSipClip != null)
                sfxAudioSource.PlayOneShot(proceduralSipClip, 0.8f);

            if (!wasActive)
                OnBoostStarted?.Invoke();
        }

        void ApplyBoostToGlue()
        {
            if (glueLocomotion != null)
                glueLocomotion.speedMultiplier = baseLocomotionMultiplier * Model.SpeedMultiplier;

            Transform target = GetVisualTarget();
            if (target != null && hasCapturedBaseVisual)
            {
                float lin = Model.LinearScaleMultiplier;
                target.localScale = baseVisualScale * lin;

                float j = Model.JitterAmplitudeMeters;
                if (j > 0f)
                {
                    float t = Model.ElapsedSeconds * 28f;
                    Vector3 jitter = new Vector3(
                        Mathf.Sin(t * 1.13f) * j,
                        Mathf.Abs(Mathf.Sin(t * 1.71f)) * j * 0.6f,
                        Mathf.Cos(t * 0.97f) * j);
                    target.localPosition = baseVisualLocalPos + jitter;
                }
                else
                {
                    target.localPosition = baseVisualLocalPos;
                }
            }

            ApplyShaderTintPulse(Model.TintPulse01);
        }

        void ApplyShaderTintPulse(float pulse01)
        {
            if (cachedGlueRenderers == null || cachedGlueRenderers.Length == 0) return;
            for (int i = 0; i < cachedGlueRenderers.Length; i++)
            {
                Renderer r = cachedGlueRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(tintBlock);
                if (pulse01 > 0.001f)
                {
                    Color warm = Color.Lerp(new Color(0.95f, 0.82f, 0.45f, 0.82f), espressoAmberTint, pulse01 * 0.65f);
                    tintBlock.SetColor(BaseColorId, warm);
                    tintBlock.SetColor(ColorId, warm);
                    tintBlock.SetColor(EmissionColorId, espressoEmissionTint * (0.45f * pulse01));
                }
                else
                {
                    tintBlock.Clear();
                }
                r.SetPropertyBlock(tintBlock);
            }
        }

        void RestoreGlueVisualsAndSpeed()
        {
            if (glueLocomotion != null)
                glueLocomotion.speedMultiplier = baseLocomotionMultiplier;

            Transform target = GetVisualTarget();
            if (target != null && hasCapturedBaseVisual)
            {
                target.localScale = baseVisualScale;
                target.localPosition = baseVisualLocalPos;
            }

            ApplyShaderTintPulse(0f);
        }

        static AudioClip BuildWarmSipClip()
        {
            const int sr = 22050;
            const float dur = 0.22f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] samples = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float hz = Mathf.Lerp(320f, 680f, u * u);
                phase += 2f * Mathf.PI * hz / sr;
                float env = Mathf.Sin(u * Mathf.PI);
                samples[i] = Mathf.Sin(phase) * env * 0.30f;
            }
            AudioClip clip = AudioClip.Create("CoffeeBoostSip", n, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
