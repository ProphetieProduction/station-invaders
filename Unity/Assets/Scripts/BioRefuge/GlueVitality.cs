using System;
using UnityEngine;

namespace StationInvaders.BioRefuge
{
    /// <summary>
    /// Énergie vitale de la glue (jauge interne invisible, level design v3 §7.2).
    /// Dans une zone de refuge, l'énergie reste stable (ou remonte doucement si elle avait baissé).
    /// Hors zone, elle baisse progressivement ; vers 0, la glue ralentit puis est ramenée
    /// en douceur au dernier refuge sûr. Pas de mort.
    /// </summary>
    [DisallowMultipleComponent]
    public class GlueVitality : MonoBehaviour
    {
        [Header("Énergie")]
        [Range(0f, 1f)] [SerializeField] float energy = 1f;
        [Tooltip("Secondes hors refuge pour passer de 1 à 0 (≈ 20 s avant le malaise fort).")]
        [SerializeField] float secondsOutsideToEmpty = 20f;
        [Tooltip("Vitesse de récupération de l'énergie dans un refuge (par seconde).")]
        [SerializeField] float recoveryPerSecond = 0.25f;

        [Header("Ralentissement")]
        [Tooltip("Multiplicateur de vitesse quand l'énergie est à 0.")]
        [Range(0.05f, 1f)] [SerializeField] float minSpeedMultiplier = 0.35f;

        [Header("Retour au dernier refuge")]
        [SerializeField] bool returnWhenEmpty = true;
        [SerializeField] float returnDuration = 3f;

        Vector3 lastSafePosition;
        bool hasSafePosition;
        bool returning;
        float returnT;
        Vector3 returnFrom;

        /// <summary>Énergie vitale entre 0 et 1.</summary>
        public float Energy => energy;
        /// <summary>Vrai si la glue est actuellement dans une zone de refuge.</summary>
        public bool InRefuge { get; private set; }
        /// <summary>Malaise entre 0 (pleine forme) et 1 (énergie épuisée).</summary>
        public float Distress => 1f - energy;
        /// <summary>À appliquer par la locomotion de la glue (autre tâche).</summary>
        public float SpeedMultiplier => Mathf.Lerp(minSpeedMultiplier, 1f, Mathf.SmoothStep(0f, 1f, energy));
        public bool IsReturning => returning;
        public Vector3 LastSafePosition => lastSafePosition;
        public BioRefugeSample LastSample { get; private set; }

        public event Action<bool> RefugeChanged;
        public event Action ReturnedToRefuge;

        void Awake()
        {
            lastSafePosition = transform.position;
        }

        void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Avance la simulation d'un pas (appelé par Update ; public pour les tests).</summary>
        public void Tick(float dt)
        {
            var sample = BioRefugeField.Sample(transform.position);
            LastSample = sample;

            if (sample.inside != InRefuge)
            {
                InRefuge = sample.inside;
                RefugeChanged?.Invoke(InRefuge);
            }

            if (returning)
            {
                StepReturn(dt);
                return;
            }

            if (InRefuge)
            {
                energy = Mathf.Min(1f, energy + recoveryPerSecond * dt);
                lastSafePosition = transform.position;
                hasSafePosition = true;
            }
            else
            {
                float drain = dt / Mathf.Max(0.01f, secondsOutsideToEmpty);
                energy = Mathf.Max(0f, energy - drain);
                if (energy <= 0f && returnWhenEmpty)
                    BeginReturn();
            }
        }

        void BeginReturn()
        {
            if (!hasSafePosition && LastSample.nearest != null)
                lastSafePosition = LastSample.nearestCenter;
            returning = true;
            returnT = 0f;
            returnFrom = transform.position;
        }

        void StepReturn(float dt)
        {
            returnT += dt / Mathf.Max(0.01f, returnDuration);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(returnT));
            transform.position = Vector3.Lerp(returnFrom, lastSafePosition, k);
            energy = Mathf.Min(1f, energy + recoveryPerSecond * dt);
            if (returnT >= 1f)
            {
                returning = false;
                ReturnedToRefuge?.Invoke();
            }
        }

        /// <summary>Remet l'énergie à plein (tests, réapparition).</summary>
        public void ResetVitality()
        {
            energy = 1f;
            returning = false;
        }
    }
}
