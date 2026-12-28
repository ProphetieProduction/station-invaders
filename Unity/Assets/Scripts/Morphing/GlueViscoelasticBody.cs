using System;
using UnityEngine;

namespace StationInvaders.Morphing
{
    /// <summary>
    /// Pure-math viscoelastic sponge / memory-foam solver for the playable glue creature.
    /// Reference feel: B.O.B. + Kirby + memory foam — smushy splat with virtually zero bounce
    /// (overdamped impact absorption) and slow, monotonic, volume-preserving shape recovery.
    /// Designed for zero-allocation execution at 90 Hz on PICO XR and deterministic EditMode testing.
    /// </summary>
    [Serializable]
    public struct GlueViscoelasticParams
    {
        [Tooltip("Nominal spherical rest diameter / height in meters (6 cm).")]
        public float restHeight;

        [Tooltip("Flattened target height in meters (2 cm to slip under 3.8 cm IVA floor handrails).")]
        public float flattenedHeight;

        [Tooltip("Viscoelastic relaxation time constant tau in seconds (0.6 - 1.5 s for slow memory-foam return).")]
        public float recoveryTimeConstant;

        [Tooltip("Overdamped impact damping ratio (>= 1.0 eliminates bounce; 1.25 = dead-soft memory foam).")]
        public float dampingRatio;

        [Tooltip("Velocity-to-compression gain on landing (s/m).")]
        public float impactCompressionGain;

        [Tooltip("Minimum height ratio allowed during maximum impact splat (prevents mesh inversion).")]
        public float minImpactHeightRatio;

        [Tooltip("Maximum height ratio during launch stretch.")]
        public float maxStretchHeightRatio;

        [Tooltip("Coefficient of restitution for vertical landing rebound (0.0 = zero bounce, max < 0.02).")]
        public float restitution;

        [Tooltip("Internal eye/core lag stiffness inside the translucent gel (s^-1).")]
        public float internalLagRate;

        [Tooltip("Maximum internal lag displacement in meters so eyes stay inside the membrane.")]
        public float maxInternalLagMeters;

        public static GlueViscoelasticParams Default => new GlueViscoelasticParams
        {
            restHeight = 0.060f,
            flattenedHeight = 0.020f,
            recoveryTimeConstant = 0.95f,
            dampingRatio = 1.25f,
            impactCompressionGain = 0.24f,
            minImpactHeightRatio = 0.34f,
            maxStretchHeightRatio = 1.32f,
            restitution = 0.0f,
            internalLagRate = 7.5f,
            maxInternalLagMeters = 0.0085f
        };

        /// <summary>Target height ratio when flattened to 2 cm (0.020 / 0.060 = 1/3).</summary>
        public float FlattenHeightRatio => Mathf.Clamp(flattenedHeight / Mathf.Max(0.001f, restHeight), 0.15f, 1f);

        /// <summary>Volume-preserving horizontal scale factor for any vertical height ratio.</summary>
        public static float VolumePreservingRadialScale(float heightRatio)
        {
            float clamped = Mathf.Max(0.15f, heightRatio);
            return 1f / Mathf.Sqrt(clamped);
        }
    }

    /// <summary>
    /// Stateful viscoelastic simulation core (pure C# math, no Unity scene dependency).
    /// </summary>
    public struct GlueViscoelasticState
    {
        /// <summary>Current vertical scale ratio relative to rest height (1.0 = 6 cm, 0.333 = 2 cm).</summary>
        public float heightRatio;

        /// <summary>Current radial (XZ) scale ratio, strictly volume-preserving: radial^2 * heightRatio == 1.</summary>
        public float radialRatio;

        /// <summary>Current impact splat compression impulse (0 = relaxed, >0 = compressed below target).</summary>
        public float impactCompression;

        /// <summary>Current launch stretch impulse (0 = relaxed, >0 = elongated along launch axis).</summary>
        public float launchStretch;

        /// <summary>Current flatten-to-2cm blend (0 = rest 6 cm, 1 = flattened 2 cm).</summary>
        public float flatten01;

        /// <summary>Damped internal lag offset for eyes and core inside the gel (local meters).</summary>
        public Vector3 internalLagOffset;

        /// <summary>Last landing rebound speed (m/s), guaranteed near zero for overdamped memory foam.</summary>
        public float lastReboundSpeed;

        /// <summary>Estimated vertical rebound height (m) for the last landing impact.</summary>
        public float lastReboundHeight;

        public float CurrentVolumeRatio => radialRatio * radialRatio * heightRatio;

        public static GlueViscoelasticState CreateAtRest()
        {
            return new GlueViscoelasticState
            {
                heightRatio = 1f,
                radialRatio = 1f,
                impactCompression = 0f,
                launchStretch = 0f,
                flatten01 = 0f,
                internalLagOffset = Vector3.zero,
                lastReboundSpeed = 0f,
                lastReboundHeight = 0f
            };
        }
    }

    public static class GlueViscoelasticSolver
    {
        /// <summary>
        /// Registers a landing impact along the surface normal.
        /// Absorbs kinetic energy as overdamped viscoelastic compression with practically zero bounce.
        /// </summary>
        public static void RegisterImpact(
            ref GlueViscoelasticState state,
            in GlueViscoelasticParams p,
            float normalImpactSpeed,
            float gravity = 2.4f)
        {
            float v = Mathf.Max(0f, normalImpactSpeed);
            if (v <= 1e-4f) return;

            float maxCompression = Mathf.Max(0f, 1f - p.minImpactHeightRatio);
            // Smooth saturating splat curve: gentle hops feel smushy, fast drops saturate cleanly without inversion.
            float delta = maxCompression * (1f - Mathf.Exp(-v * p.impactCompressionGain * 2.2f));
            state.impactCompression = Mathf.Clamp(Mathf.Max(state.impactCompression, delta), 0f, maxCompression);
            state.launchStretch = 0f;

            // Overdamped memory-foam absorption: effective restitution collapses to ~0 when dampingRatio >= 1.
            float overdampFactor = p.dampingRatio >= 1f ? 0f : Mathf.Exp(-Mathf.PI * p.dampingRatio / Mathf.Sqrt(1f - p.dampingRatio * p.dampingRatio));
            float effectiveRestitution = Mathf.Clamp01(p.restitution) * overdampFactor;
            state.lastReboundSpeed = v * effectiveRestitution;
            state.lastReboundHeight = gravity > 1e-4f
                ? (state.lastReboundSpeed * state.lastReboundSpeed) / (2f * gravity)
                : 0f;

            // Push eyes/core slightly downward into the gel on impact.
            float lagDown = Mathf.Clamp(delta * p.restHeight * 0.35f, 0f, p.maxInternalLagMeters);
            state.internalLagOffset = Vector3.ClampMagnitude(
                state.internalLagOffset + new Vector3(0f, -lagDown, 0f),
                p.maxInternalLagMeters);

            RecomputeScales(ref state, in p, 0f);
        }

        /// <summary>
        /// Registers a Lone Echo push-off / launch impulse, giving a brief soft elongation.
        /// </summary>
        public static void RegisterLaunch(
            ref GlueViscoelasticState state,
            in GlueViscoelasticParams p,
            float launchSpeed)
        {
            float v = Mathf.Max(0f, launchSpeed);
            float maxStretch = Mathf.Max(0f, p.maxStretchHeightRatio - 1f);
            state.launchStretch = Mathf.Clamp(maxStretch * (1f - Mathf.Exp(-v * 0.45f)), 0f, maxStretch);
            state.impactCompression *= 0.25f;
            RecomputeScales(ref state, in p, 0f);
        }

        /// <summary>
        /// Advances the viscoelastic state by dt seconds.
        /// Recovery follows an exact exponential Kelvin-Voigt / memory-foam relaxation curve (monotonic, zero overshoot).
        /// </summary>
        public static void Step(
            ref GlueViscoelasticState state,
            in GlueViscoelasticParams p,
            float dt,
            float targetFlatten01,
            float externalInflate01 = 0f,
            Vector3 localAcceleration = default)
        {
            if (dt <= 0f) return;

            float tau = Mathf.Clamp(p.recoveryTimeConstant, 0.2f, 3.0f);
            // Overdamped relaxation slows down slightly as dampingRatio rises above 1.
            float effectiveTau = tau * Mathf.Max(1f, p.dampingRatio * 0.85f);
            float decay = Mathf.Exp(-dt / effectiveTau);

            // Monotonic exponential recovery toward rest (zero oscillation, zero bounce).
            state.impactCompression *= decay;
            if (state.impactCompression < 1e-5f) state.impactCompression = 0f;

            // Launch stretch relaxes faster than impact splat so the glue rounds out smoothly mid-air.
            float stretchDecay = Mathf.Exp(-dt / Mathf.Max(0.18f, tau * 0.35f));
            state.launchStretch *= stretchDecay;
            if (state.launchStretch < 1e-5f) state.launchStretch = 0f;

            // Flatten-to-2cm transition uses smooth exponential approach (fast to duck under a handrail, soft to recover).
            float clampedTarget = Mathf.Clamp01(targetFlatten01);
            float flattenTau = clampedTarget > state.flatten01 ? 0.14f : Mathf.Max(0.35f, tau * 0.65f);
            float flattenAlpha = 1f - Mathf.Exp(-dt / flattenTau);
            state.flatten01 = Mathf.Lerp(state.flatten01, clampedTarget, flattenAlpha);

            // Internal lag for eyes and glowing core inside the gel.
            Vector3 targetLag = Vector3.ClampMagnitude(-localAcceleration * 0.0012f, p.maxInternalLagMeters);
            float lagAlpha = 1f - Mathf.Exp(-dt * Mathf.Max(1f, p.internalLagRate));
            state.internalLagOffset = Vector3.Lerp(state.internalLagOffset, targetLag, lagAlpha);
            state.internalLagOffset = Vector3.ClampMagnitude(state.internalLagOffset, p.maxInternalLagMeters);

            RecomputeScales(ref state, in p, externalInflate01);
        }

        public static void RecomputeScales(
            ref GlueViscoelasticState state,
            in GlueViscoelasticParams p,
            float externalInflate01)
        {
            float baseTargetHeight = Mathf.Lerp(1f, p.FlattenHeightRatio, state.flatten01);
            if (externalInflate01 > 0f)
            {
                baseTargetHeight = Mathf.Lerp(baseTargetHeight, 1.35f, Mathf.Clamp01(externalInflate01));
            }

            float h = baseTargetHeight - state.impactCompression + state.launchStretch;
            float minH = Mathf.Min(p.minImpactHeightRatio, p.FlattenHeightRatio);
            h = Mathf.Clamp(h, minH, Mathf.Max(p.maxStretchHeightRatio, 1.40f));

            state.heightRatio = h;
            // Exact volume preservation for squash/flatten: r^2 * h == 1.
            state.radialRatio = GlueViscoelasticParams.VolumePreservingRadialScale(h);
        }

        /// <summary>Current physical height of the glue in meters.</summary>
        public static float CurrentHeightMeters(in GlueViscoelasticState state, in GlueViscoelasticParams p)
        {
            return p.restHeight * state.heightRatio;
        }

        /// <summary>Current horizontal diameter of the glue in meters.</summary>
        public static float CurrentDiameterMeters(in GlueViscoelasticState state, in GlueViscoelasticParams p)
        {
            return p.restHeight * state.radialRatio;
        }

        /// <summary>
        /// Checks whether the glue currently fits under a low obstacle such as the 3.8 cm IVA floor handrail.
        /// At 6 cm rest height: blocked. Flattened to 2 cm: passes with comfortable margin.
        /// </summary>
        public static bool CanPassUnderClearance(
            in GlueViscoelasticState state,
            in GlueViscoelasticParams p,
            float clearanceMeters,
            float safetyMarginMeters = 0.002f)
        {
            return CurrentHeightMeters(in state, in p) + safetyMarginMeters <= clearanceMeters;
        }
    }

    /// <summary>
    /// MonoBehaviour driver that binds <see cref="GlueViscoelasticSolver"/> to the playable glue visual,
    /// shader material properties (StationInvaders/GlueSquishy), internal eye/core lag, and locomotion events.
    /// </summary>
    [DisallowMultipleComponent]
    public class GlueViscoelasticBody : MonoBehaviour
    {
        [Header("Viscoelastic memory-foam parameters")]
        public GlueViscoelasticParams parameters = GlueViscoelasticParams.Default;

        [Header("Scene bindings (auto-discovered if empty)")]
        public Transform visualRoot;
        public Transform internalCore;
        public Transform[] internalEyes;
        public GlueMorphController morphController;

        [Header("Shader integration")]
        [Tooltip("Push viscoelastic squash, flatten and refuge calm parameters to StationInvaders/GlueSquishy via MaterialPropertyBlock.")]
        public bool driveShaderProperties = true;

        public GlueViscoelasticState State => state;
        public float CurrentHeightMeters => GlueViscoelasticSolver.CurrentHeightMeters(in state, in parameters);
        public float CurrentDiameterMeters => GlueViscoelasticSolver.CurrentDiameterMeters(in state, in parameters);
        public float VolumeRatio => state.CurrentVolumeRatio;
        public float RefugeCalm01 { get; set; }

        GlueViscoelasticState state = GlueViscoelasticState.CreateAtRest();
        Renderer[] renderers;
        MaterialPropertyBlock propertyBlock;
        Vector3 prevPosition;
        Vector3 prevVelocity;
        Vector3 coreRestLocalPos;
        Vector3[] eyeRestLocalPos;
        bool initialized;

        static readonly int SquashAmountId = Shader.PropertyToID("_SquashAmount");
        static readonly int FlattenAmountId = Shader.PropertyToID("_FlattenAmount");
        static readonly int ImpactHeightRatioId = Shader.PropertyToID("_ImpactHeightRatio");
        static readonly int HorizontalSpreadId = Shader.PropertyToID("_HorizontalSpread");
        static readonly int RefugeCalmId = Shader.PropertyToID("_RefugeCalm01");

        void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (initialized) return;
            initialized = true;

            if (morphController == null) morphController = GetComponent<GlueMorphController>();
            if (visualRoot == null)
            {
                Transform found = transform.Find("Glue_Squishy");
                visualRoot = found != null ? found : (transform.childCount > 0 ? transform.GetChild(0) : transform);
            }

            if (internalCore == null && visualRoot != null) internalCore = visualRoot.Find("Glue_Core");
            if (internalCore != null) coreRestLocalPos = internalCore.localPosition;

            if ((internalEyes == null || internalEyes.Length == 0) && visualRoot != null)
            {
                var list = new System.Collections.Generic.List<Transform>(4);
                string[] names = { "Glue_Eye_L", "Glue_Eye_R", "Glue_EyeHighlight_L", "Glue_EyeHighlight_R" };
                for (int i = 0; i < names.Length; i++)
                {
                    Transform t = visualRoot.Find(names[i]);
                    if (t != null) list.Add(t);
                }
                internalEyes = list.ToArray();
            }

            if (internalEyes != null && internalEyes.Length > 0)
            {
                eyeRestLocalPos = new Vector3[internalEyes.Length];
                for (int i = 0; i < internalEyes.Length; i++)
                    if (internalEyes[i] != null) eyeRestLocalPos[i] = internalEyes[i].localPosition;
            }

            renderers = visualRoot != null ? visualRoot.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
            propertyBlock = new MaterialPropertyBlock();
            state = GlueViscoelasticState.CreateAtRest();
            prevPosition = transform.position;
            prevVelocity = Vector3.zero;
        }

        /// <summary>Called on landing from flight or a drop (e.g. from handrail H21).</summary>
        public void NotifyLanding(float normalImpactSpeed, float gravity = 2.4f)
        {
            InitializeIfNeeded();
            GlueViscoelasticSolver.RegisterImpact(ref state, in parameters, normalImpactSpeed, gravity);
            PushShaderProperties();
        }

        /// <summary>Called on Lone Echo grab-and-push launch.</summary>
        public void NotifyLaunch(float launchSpeed)
        {
            InitializeIfNeeded();
            GlueViscoelasticSolver.RegisterLaunch(ref state, in parameters, launchSpeed);
            PushShaderProperties();
        }

        /// <summary>True when the glue's current physical height passes under a given clearance (e.g. 0.038 m).</summary>
        public bool CanPassUnderClearance(float clearanceMeters, float safetyMarginMeters = 0.002f)
        {
            return GlueViscoelasticSolver.CanPassUnderClearance(in state, in parameters, clearanceMeters, safetyMarginMeters);
        }

        void LateUpdate()
        {
            InitializeIfNeeded();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            Vector3 velocity = (transform.position - prevPosition) / dt;
            Vector3 worldAccel = (velocity - prevVelocity) / dt;
            Vector3 localAccel = transform.InverseTransformDirection(worldAccel);
            prevPosition = transform.position;
            prevVelocity = velocity;

            float targetFlatten = morphController != null ? morphController.Flatten01 : 0f;
            float inflate01 = morphController != null ? morphController.Inflate01 : 0f;

            GlueViscoelasticSolver.Step(ref state, in parameters, dt, targetFlatten, inflate01, localAccel);
            ApplyInternalLag();
            PushShaderProperties();
        }

        void ApplyInternalLag()
        {
            // Keep eyes and glowing core nestled softly inside the translucent body with subtle inertia lag.
            if (internalCore != null)
            {
                Vector3 scaledRest = new Vector3(
                    coreRestLocalPos.x * state.radialRatio,
                    coreRestLocalPos.y * state.heightRatio,
                    coreRestLocalPos.z * state.radialRatio);
                internalCore.localPosition = scaledRest + state.internalLagOffset * 0.85f;
            }

            if (internalEyes != null && eyeRestLocalPos != null)
            {
                for (int i = 0; i < internalEyes.Length; i++)
                {
                    if (internalEyes[i] == null) continue;
                    Vector3 r = eyeRestLocalPos[i];
                    Vector3 scaledRest = new Vector3(r.x * state.radialRatio, r.y * state.heightRatio, r.z * state.radialRatio);
                    internalEyes[i].localPosition = scaledRest + state.internalLagOffset;
                }
            }
        }

        void PushShaderProperties()
        {
            if (!driveShaderProperties || renderers == null || propertyBlock == null) return;
            float squashNorm = Mathf.Clamp01(state.impactCompression / Mathf.Max(0.05f, 1f - parameters.minImpactHeightRatio));
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetFloat(SquashAmountId, squashNorm);
                propertyBlock.SetFloat(FlattenAmountId, state.flatten01);
                propertyBlock.SetFloat(ImpactHeightRatioId, state.heightRatio);
                propertyBlock.SetFloat(HorizontalSpreadId, state.radialRatio);
                propertyBlock.SetFloat(RefugeCalmId, Mathf.Clamp01(RefugeCalm01));
                r.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
