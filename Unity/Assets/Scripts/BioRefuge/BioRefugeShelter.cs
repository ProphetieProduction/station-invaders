using System;
using UnityEngine;

namespace StationInvaders.BioRefuge
{
    /// <summary>Explicit biological refuge shelter state for stealth and threat calming.</summary>
    public enum BioRefugeState
    {
        Exposed = 0,
        Sheltered = 1
    }

    /// <summary>
    /// Pure-logic state machine for entering/exiting a biological refuge (such as the plant-in-a-jar
    /// in Tableau 1) which hides the glue from the magnetic cleaner robot and calms threat state.
    /// Separated from MonoBehaviour for deterministic EditMode unit testing.
    /// </summary>
    [Serializable]
    public struct BioRefugeShelterModel
    {
        [Tooltip("Extra exit margin in meters to avoid rapid flicker right on the refuge boundary.")]
        public float exitHysteresisMeters;

        [Tooltip("Rate at which threat calms down toward 0 while sheltered (units/s).")]
        public float calmDownRate;

        [Tooltip("Rate at which calm warmth builds up inside a biological refuge (units/s).")]
        public float calmWarmupRate;

        public BioRefugeState State { get; private set; }
        public float ThreatLevel { get; private set; }
        public float RefugeCalm01 { get; private set; }
        public bool IsHiddenFromCleaner => State == BioRefugeState.Sheltered;

        public static BioRefugeShelterModel CreateDefault() => new BioRefugeShelterModel
        {
            exitHysteresisMeters = 0.06f,
            calmDownRate = 1.6f,
            calmWarmupRate = 2.0f,
            State = BioRefugeState.Exposed,
            ThreatLevel = 0f,
            RefugeCalm01 = 0f
        };

        /// <summary>Raises threat (e.g. when spotted or approached by the magnetic cleaner robot).</summary>
        public void RaiseThreat(float amount01)
        {
            if (State == BioRefugeState.Sheltered) return;
            ThreatLevel = Mathf.Clamp01(Mathf.Max(ThreatLevel, amount01));
        }

        /// <summary>
        /// Updates shelter state from signed distance to the nearest active biological refuge
        /// (negative or zero = inside the refuge). Returns true when State transitioned.
        /// </summary>
        public bool Step(float signedDistanceToRefuge, float dt)
        {
            BioRefugeState prev = State;
            if (State == BioRefugeState.Exposed)
            {
                if (signedDistanceToRefuge <= 0f)
                {
                    State = BioRefugeState.Sheltered;
                }
            }
            else
            {
                if (signedDistanceToRefuge > Mathf.Max(0f, exitHysteresisMeters))
                {
                    State = BioRefugeState.Exposed;
                }
            }

            if (dt > 0f)
            {
                if (State == BioRefugeState.Sheltered)
                {
                    ThreatLevel = Mathf.MoveTowards(ThreatLevel, 0f, calmDownRate * dt);
                    RefugeCalm01 = Mathf.MoveTowards(RefugeCalm01, 1f, calmWarmupRate * dt);
                }
                else
                {
                    RefugeCalm01 = Mathf.MoveTowards(RefugeCalm01, 0f, calmWarmupRate * 0.75f * dt);
                }
            }

            return State != prev;
        }
    }

    /// <summary>
    /// Tracks when the glue enters or exits a biological refuge (e.g. plant-in-a-jar T1_bioplant,
    /// greenhouse, or human bio-bubble). While sheltered in a static plant/greenhouse refuge
    /// (or any active refuge when allowHumanShelter is enabled), the glue is hidden from the
    /// magnetic cleaner robot and its threat state calms down smoothly.
    /// </summary>
    [DisallowMultipleComponent]
    public class BioRefugeShelter : MonoBehaviour
    {
        [Header("Shelter rules")]
        [Tooltip("Hide from the magnetic cleaner robot when sheltered inside a plant-in-a-jar or greenhouse.")]
        public bool shelterInPlantsAndGreenhouses = true;
        [Tooltip("Also count an astronaut's biological bubble as shelter from the cleaner robot.")]
        public bool allowHumanBubbleShelter = false;

        [Header("State machine parameters")]
        public float exitHysteresisMeters = 0.06f;
        public float calmDownRate = 1.6f;
        public float calmWarmupRate = 2.0f;

        public BioRefugeState State => model.State;
        public bool IsSheltered => model.State == BioRefugeState.Sheltered;
        public bool IsHiddenFromCleaner => model.IsHiddenFromCleaner;
        public float ThreatLevel => model.ThreatLevel;
        public float RefugeCalm01 => model.RefugeCalm01;
        public BioRefugeSource CurrentRefuge { get; private set; }

        public event Action<BioRefugeSource> EnteredRefuge;
        public event Action<BioRefugeSource> ExitedRefuge;
        public event Action<BioRefugeState> StateChanged;

        BioRefugeShelterModel model = BioRefugeShelterModel.CreateDefault();

        void Awake()
        {
            model.exitHysteresisMeters = exitHysteresisMeters;
            model.calmDownRate = calmDownRate;
            model.calmWarmupRate = calmWarmupRate;
        }

        public void NotifyThreat(float threat01)
        {
            model.RaiseThreat(threat01);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float bestSignedDist = float.PositiveInfinity;
            BioRefugeSource bestSource = null;

            var sources = BioRefugeSource.ActiveSources;
            Vector3 p = transform.position;
            for (int i = 0; i < sources.Count; i++)
            {
                var s = sources[i];
                if (s == null || !s.RefugeActive) continue;
                bool validKind = (shelterInPlantsAndGreenhouses && (s.Kind == BioRefugeKind.BioPlant || s.Kind == BioRefugeKind.Greenhouse))
                                 || (allowHumanBubbleShelter && s.Kind == BioRefugeKind.Human);
                if (!validKind) continue;

                float d = s.SignedDistance(p);
                if (d < bestSignedDist)
                {
                    bestSignedDist = d;
                    bestSource = s;
                }
            }

            BioRefugeSource prevSource = CurrentRefuge;
            bool changed = model.Step(bestSignedDist, dt);

            if (model.State == BioRefugeState.Sheltered)
            {
                CurrentRefuge = bestSource;
            }
            else
            {
                CurrentRefuge = null;
            }

            if (changed)
            {
                StateChanged?.Invoke(model.State);
                if (model.State == BioRefugeState.Sheltered)
                    EnteredRefuge?.Invoke(CurrentRefuge);
                else
                    ExitedRefuge?.Invoke(prevSource);
            }
        }
    }
}
