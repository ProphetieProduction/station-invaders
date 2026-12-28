using System;
using UnityEngine;
using StationInvaders.CleanerBot;

namespace StationInvaders.Tableau02
{
    public enum CoffeePuddleLureState
    {
        Ready,
        ActiveLure,
        BeingCleaned,
        Cleaned
    }

    /// <summary>
    /// Pure deterministic model for the Tableau 2 coffee lure puddle.
    /// Encapsulates caffeine-gated deployment, duration clamping (8-10 s canon),
    /// robot diversion tracking, and cleaning completion.
    /// </summary>
    [Serializable]
    public class CoffeePuddleLureModel
    {
        public const float MinLureDurationSeconds = 8.0f;
        public const float DefaultLureDurationSeconds = 9.0f;
        public const float MaxLureDurationSeconds = 10.0f;

        public CoffeePuddleLureState State { get; private set; } = CoffeePuddleLureState.Ready;
        public float LureDurationSeconds { get; private set; }
        public float RemainingCleanSeconds { get; private set; }
        public bool RequiresCaffeine { get; set; }
        public int ActivationCount { get; private set; }

        public CoffeePuddleLureModel(float durationSeconds = DefaultLureDurationSeconds, bool requiresCaffeine = true)
        {
            LureDurationSeconds = Mathf.Clamp(durationSeconds, MinLureDurationSeconds, MaxLureDurationSeconds);
            RequiresCaffeine = requiresCaffeine;
        }

        /// <summary>
        /// Attempts to deploy/activate the coffee lure puddle.
        /// Returns true if the lure transitions to ActiveLure.
        /// </summary>
        public bool TryActivate(bool glueIsCaffeinated, bool forceDirect = false)
        {
            if (State == CoffeePuddleLureState.ActiveLure || State == CoffeePuddleLureState.BeingCleaned)
                return false;
            if (!forceDirect && RequiresCaffeine && !glueIsCaffeinated)
                return false;

            State = CoffeePuddleLureState.ActiveLure;
            RemainingCleanSeconds = LureDurationSeconds;
            ActivationCount++;
            return true;
        }

        /// <summary>Marks that the magnetic cleaner robot has reached the puddle and begun cleaning.</summary>
        public void BeginCleaning()
        {
            if (State != CoffeePuddleLureState.ActiveLure) return;
            State = CoffeePuddleLureState.BeingCleaned;
            RemainingCleanSeconds = LureDurationSeconds;
        }

        /// <summary>
        /// Steps the cleaning countdown. Returns true on the step where cleaning finishes.
        /// </summary>
        public bool StepCleaning(float dt)
        {
            if (State != CoffeePuddleLureState.BeingCleaned || dt <= 0f) return false;
            RemainingCleanSeconds = Mathf.Max(0f, RemainingCleanSeconds - dt);
            if (RemainingCleanSeconds <= 0f)
            {
                State = CoffeePuddleLureState.Cleaned;
                return true;
            }
            return false;
        }

        public void MarkCleaned()
        {
            RemainingCleanSeconds = 0f;
            State = CoffeePuddleLureState.Cleaned;
        }

        public void ResetToReady()
        {
            RemainingCleanSeconds = 0f;
            State = CoffeePuddleLureState.Ready;
        }
    }

    /// <summary>
    /// Floor coffee lure puddle (T2_puddle_decoy) or player-triggered spill while caffeinated.
    /// Emits a high-priority cleanable lure signal to MagneticCleanerBot, diverting it off its main
    /// patrol lane for ~8-10 seconds to investigate and clean the spill, opening the safe corridor.
    /// </summary>
    [DisallowMultipleComponent]
    public class CoffeePuddleLure : MonoBehaviour
    {
        [Header("References")]
        public Transform playerGlue;
        public CoffeeBoostController coffeeBoostController;
        public MagneticCleanerBot magneticCleanerBot;
        public Transform puddleVisual;
        public Renderer puddleRenderer;

        [Header("Lure Parameters")]
        [Tooltip("Duration (seconds) the magnetic cleaner robot spends cleaning this coffee puddle (8-10 s).")]
        [Range(8f, 10f)] public float lureDurationSeconds = CoffeePuddleLureModel.DefaultLureDurationSeconds;
        [Tooltip("Radius within which the caffeinated glue automatically spills/activates this floor lure.")]
        public float playerTriggerRadius = 0.45f;
        [Tooltip("Require the glue to have absorbed coffee from H22 before activating this lure.")]
        public bool requiresCaffeine = true;
        [Tooltip("Allow automatic reset after cleaning so the player can re-use the tactic if needed.")]
        public bool reusableAfterCleaning = true;
        public float reuseCooldownSeconds = 3.0f;

        static readonly Color ColorDormant = new Color(0.28f, 0.16f, 0.08f, 0.55f);
        static readonly Color ColorActive = new Color(0.36f, 0.19f, 0.07f, 0.95f);
        static readonly Color ColorEmissionActive = new Color(0.65f, 0.32f, 0.08f, 1.0f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public CoffeePuddleLureModel Model { get; private set; }
        public CoffeePuddleLureState State => Model != null ? Model.State : CoffeePuddleLureState.Ready;

        public event Action<CoffeePuddleLure> OnLureActivated;
        public event Action<CoffeePuddleLure> OnLureCleaned;

        Vector3 baseVisualScale = Vector3.one;
        MaterialPropertyBlock propBlock;
        float reuseTimer;

        void Awake()
        {
            Model = new CoffeePuddleLureModel(lureDurationSeconds, requiresCaffeine);
            propBlock = new MaterialPropertyBlock();
            if (puddleVisual == null) puddleVisual = transform;
            baseVisualScale = puddleVisual.localScale;
            if (puddleRenderer == null) puddleRenderer = GetComponentInChildren<Renderer>();
        }

        void Start()
        {
            ResolveReferences();
            if (magneticCleanerBot != null)
                magneticCleanerBot.OnLureCleaned += HandleBotFinishedCleaning;
            ApplyVisualState();
        }

        void OnDestroy()
        {
            if (magneticCleanerBot != null)
                magneticCleanerBot.OnLureCleaned -= HandleBotFinishedCleaning;
        }

        void ResolveReferences()
        {
            if (coffeeBoostController == null)
                coffeeBoostController = FindFirstObjectByType<CoffeeBoostController>();
            if (magneticCleanerBot == null)
                magneticCleanerBot = FindFirstObjectByType<MagneticCleanerBot>();
            if (playerGlue == null && coffeeBoostController != null)
                playerGlue = coffeeBoostController.playerGlue;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (playerGlue == null || magneticCleanerBot == null) ResolveReferences();

            if (Model.State == CoffeePuddleLureState.Cleaned && reusableAfterCleaning)
            {
                reuseTimer -= dt;
                if (reuseTimer <= 0f)
                {
                    Model.ResetToReady();
                    ApplyVisualState();
                }
                return;
            }

            if (Model.State == CoffeePuddleLureState.Ready && playerGlue != null)
            {
                bool caffeinated = coffeeBoostController != null && coffeeBoostController.IsCaffeinated;
                Vector3 delta = playerGlue.position - transform.position;
                delta.y = 0f;
                if (delta.magnitude <= playerTriggerRadius && (!requiresCaffeine || caffeinated))
                {
                    ActivateLure(forceDirect: false);
                }
            }
            else if (Model.State == CoffeePuddleLureState.ActiveLure && magneticCleanerBot != null)
            {
                if (magneticCleanerBot.State == MagneticCleanerState.CleanLure)
                {
                    Model.BeginCleaning();
                    ApplyVisualState();
                }
            }
            else if (Model.State == CoffeePuddleLureState.BeingCleaned)
            {
                // Shrink puddle smoothly as the magnetic cleaner robot scrubs it.
                float ratio = Mathf.Clamp01(
                    magneticCleanerBot != null
                        ? magneticCleanerBot.ActiveLureRemaining / Mathf.Max(0.1f, Model.LureDurationSeconds)
                        : Model.RemainingCleanSeconds / Mathf.Max(0.1f, Model.LureDurationSeconds));
                if (puddleVisual != null)
                {
                    float s = Mathf.Lerp(0.35f, 1.15f, ratio);
                    puddleVisual.localScale = new Vector3(baseVisualScale.x * s, baseVisualScale.y, baseVisualScale.z * s);
                }
            }
        }

        /// <summary>
        /// Activates this floor puddle as a high-priority lure and notifies MagneticCleanerBot.
        /// </summary>
        public bool ActivateLure(bool forceDirect = false)
        {
            if (Model == null)
                Model = new CoffeePuddleLureModel(lureDurationSeconds, requiresCaffeine);

            bool caffeinated = coffeeBoostController != null && coffeeBoostController.IsCaffeinated;
            if (!Model.TryActivate(caffeinated, forceDirect))
                return false;

            if (magneticCleanerBot != null)
            {
                magneticCleanerBot.NotifyCleanableLure(transform.position, Model.LureDurationSeconds);
            }

            ApplyVisualState();
            OnLureActivated?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Relocates and activates this lure puddle at a player-triggered floor position while caffeinated.
        /// </summary>
        public bool DeployAt(Vector3 worldFloorPos, bool forceDirect = false)
        {
            transform.position = new Vector3(worldFloorPos.x, 0f, worldFloorPos.z);
            Model.ResetToReady();
            return ActivateLure(forceDirect);
        }

        void HandleBotFinishedCleaning(Vector3 cleanedPos)
        {
            if (Model.State != CoffeePuddleLureState.ActiveLure && Model.State != CoffeePuddleLureState.BeingCleaned)
                return;
            Vector3 d = cleanedPos - transform.position;
            d.y = 0f;
            if (d.magnitude > 0.65f) return;

            Model.MarkCleaned();
            reuseTimer = reuseCooldownSeconds;
            ApplyVisualState();
            OnLureCleaned?.Invoke(this);
        }

        void ApplyVisualState()
        {
            if (puddleVisual != null)
            {
                switch (Model.State)
                {
                    case CoffeePuddleLureState.ActiveLure:
                        puddleVisual.localScale = new Vector3(baseVisualScale.x * 1.15f, baseVisualScale.y, baseVisualScale.z * 1.15f);
                        break;
                    case CoffeePuddleLureState.Cleaned:
                        puddleVisual.localScale = new Vector3(baseVisualScale.x * 0.25f, baseVisualScale.y, baseVisualScale.z * 0.25f);
                        break;
                    default:
                        puddleVisual.localScale = baseVisualScale;
                        break;
                }
            }

            if (puddleRenderer != null && propBlock != null)
            {
                puddleRenderer.GetPropertyBlock(propBlock);
                bool active = Model.State == CoffeePuddleLureState.ActiveLure || Model.State == CoffeePuddleLureState.BeingCleaned;
                Color col = active ? ColorActive : ColorDormant;
                propBlock.SetColor(BaseColorId, col);
                propBlock.SetColor(ColorId, col);
                propBlock.SetColor(EmissionColorId, active ? ColorEmissionActive * 0.45f : Color.black);
                puddleRenderer.SetPropertyBlock(propBlock);
            }
        }
    }
}
