using UnityEngine;
using UnityEngine.Rendering;

namespace StationInvaders.VenusSkybox
{
    public enum VenusWatch
    {
        Travail = 1,
        Pause = 2,
        Veille = 3
    }

    /// <summary>
    /// Drives the Venus sky and the warm bay light for Station Invaders (T-000824).
    /// - Assigns the Venus skybox material to RenderSettings and uses it as the ambient source.
    /// - Slowly drifts the clouds and makes the bay light breathe (cloud thickness, distant luminous storms),
    ///   never a fake sunrise or sunset (level design v3, section 3).
    /// - Applies one of three watch presets that change INTERIOR ambience only; the sky outside stays the same.
    /// Budget: skybox = 1 draw, lighting = 1 warm directional (bay) + up to 2 point lights.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class VenusSkyEnvironment : MonoBehaviour
    {
        [Header("Sky")]
        public Material skyboxMaterial;
        [Tooltip("Cloud drift around the vertical axis, degrees per second. 0.1 = one turn in one hour.")]
        public float driftDegreesPerSecond = 0.1f;
        [Tooltip("Amplitude of the slow brightness breathing (0.04 = +/-4 %).")]
        [Range(0f, 0.2f)] public float breatheAmplitude = 0.04f;
        [Tooltip("Period of the slow brightness breathing, seconds.")]
        public float breathePeriodSeconds = 90f;
        [Tooltip("Distant luminous storms: occasional soft brightening of sky and bay light.")]
        public bool distantStorms = true;
        public float stormPeriodSeconds = 47f;
        [Range(0f, 0.3f)] public float stormStrength = 0.08f;

        [Header("Lighting")]
        [Tooltip("Warm directional light coming from the panoramic bay (+Y toward the bay, light travels toward -Y).")]
        public Light bayLight;
        public Volume lightingVolume;
        public VenusWatch watch = VenusWatch.Travail;
        public VenusWatchProfile[] watchProfiles;

        static readonly int DriftId = Shader.PropertyToID("_DriftDegrees");
        static readonly int BreatheId = Shader.PropertyToID("_Breathe");

        float baseBayIntensity = -1f;

        void OnEnable()
        {
            ApplySkybox();
            ApplyWatch(watch);
        }

        void OnDisable()
        {
            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetFloat(DriftId, 0f);
                skyboxMaterial.SetFloat(BreatheId, 1f);
            }
            if (bayLight != null && baseBayIntensity >= 0f) bayLight.intensity = baseBayIntensity;
        }

        public void ApplySkybox()
        {
            if (skyboxMaterial == null) return;
            if (RenderSettings.skybox != skyboxMaterial) RenderSettings.skybox = skyboxMaterial;
            RenderSettings.ambientMode = AmbientMode.Skybox;
        }

        /// <summary>Applies a watch preset (interior ambience only).</summary>
        public void ApplyWatch(VenusWatch w)
        {
            watch = w;
            if (watchProfiles == null) return;
            foreach (var p in watchProfiles)
            {
                if (p == null || p.watch != w) continue;
                if (bayLight != null)
                {
                    bayLight.color = p.bayLightColor;
                    bayLight.intensity = p.bayLightIntensity;
                    baseBayIntensity = p.bayLightIntensity;
                }
                RenderSettings.ambientIntensity = p.ambientIntensity;
                if (lightingVolume != null && p.volumeProfile != null) lightingVolume.sharedProfile = p.volumeProfile;
                return;
            }
        }

        void Update()
        {
            float t = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
            float breathe = 1f + breatheAmplitude * Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, breathePeriodSeconds));
            if (distantStorms)
            {
                // Smooth, rare pulses: only the top of a slow sine is kept.
                float s = Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, stormPeriodSeconds) + 1.3f);
                breathe += stormStrength * Mathf.Pow(Mathf.Clamp01(s), 6f);
            }
            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetFloat(DriftId, Mathf.Repeat(t * driftDegreesPerSecond, 360f));
                skyboxMaterial.SetFloat(BreatheId, breathe);
            }
            if (bayLight != null && baseBayIntensity >= 0f)
                bayLight.intensity = baseBayIntensity * Mathf.Lerp(1f, breathe, 0.6f);
        }
    }

    /// <summary>Interior ambience of one watch shift. The exterior Venus sky is not changed by the watch.</summary>
    [System.Serializable]
    public class VenusWatchProfile
    {
        public VenusWatch watch;
        public Color bayLightColor = new Color(1f, 0.86f, 0.66f);
        public float bayLightIntensity = 1.6f;
        public float ambientIntensity = 1f;
        public VolumeProfile volumeProfile;
    }
}
