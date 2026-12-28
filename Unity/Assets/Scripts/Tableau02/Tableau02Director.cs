using System;
using System.Collections.Generic;
using UnityEngine;
using StationInvaders.BioRefuge;
using StationInvaders.CleanerBot;
using StationInvaders.Integration;
using StationInvaders.Tableau01;
using StationInvaders.VenusSkybox;

namespace StationInvaders.Tableau02
{
    /// <summary>
    /// Orchestrates Tableau 2 ("Traverser le coin vie par la station à café"):
    /// - Tracks all 7 blueprint beats from entry bioplant to H22 coffee station + RF2 reflection gag,
    ///   lure puddle diversion, luminous mini-greenhouse H23 refuge (2.5 m), and Halden lab exit (+X).
    /// - Coordinates Pip (Guardian CP-04, hasBioBubble = false) non-verbal guidance cues.
    /// - Drives Quart 2 ("Pause café / cartes / sport") crew-shift ambience (golden-amber Venus sky,
    ///   no solar day-night cycle) and muffled off-stage human gibberish hooks.
    /// </summary>
    [DisallowMultipleComponent]
    public class Tableau02Director : MonoBehaviour
    {
        [Header("Scene Actors")]
        public Transform playerGlue;
        public Transform entrySpawnPoint;
        public PipCompanion pipCompanion;
        public MagneticCleanerBot magneticCleanerBot;
        public BioRefugeSource entryBioPlantRefuge;
        public BioRefugeSource greenhouseBioRefuge;
        public CoffeeBoostController coffeeBoostController;
        public CoffeePuddleLure coffeePuddleLure;
        public StainlessCupReflectionGag stainlessCupGag;
        public VenusSkyEnvironment venusSkyEnvironment;
        public TableauFlowManager tableauFlowManager;

        [Header("Crew Shift Ambience (Quart 2 · Pause café / cartes / sport)")]
        public VenusWatch activeCrewShift = VenusWatch.Pause;
        public AudioSource stationAmbienceSource;
        public AudioSource labR12ResonanceSource;

        [Header("Human Gibberish Audio Hooks (Quart 2 — Coffee / Cards / Sport, Non-intelligible)")]
        public AudioSource humanGibberishSource;
        public AudioClip[] humanGibberishClips;
        public float minGibberishIntervalSeconds = 9f;
        public float maxGibberishIntervalSeconds = 19f;

        [Header("Blueprint Beats (7)")]
        public List<TableauBeatDefinition> beats = new List<TableauBeatDefinition>();

        public int HighestBeatReached { get; private set; }
        public bool TableauCompleted { get; private set; }
        public bool CoffeeAbsorbed { get; private set; }
        public bool ReflectionGagSeen { get; private set; }
        public bool LureDeployed { get; private set; }

        public event Action<TableauBeatDefinition> OnBeatReached;
        public event Action OnTableauCompleted;

        float nextGibberishTime;
        int gibberishCursor;

        void Start()
        {
            if (playerGlue == null)
            {
                var glueTarget = FindFirstObjectByType<CleanerBotGlueTarget>();
                if (glueTarget != null) playerGlue = glueTarget.transform;
            }

            if (pipCompanion != null)
            {
                pipCompanion.hasBioBubble = false; // Enforce canon invariant.
            }

            if (venusSkyEnvironment != null)
            {
                venusSkyEnvironment.ApplySkybox();
                venusSkyEnvironment.ApplyWatch(activeCrewShift);
            }

            if (stationAmbienceSource != null && stationAmbienceSource.clip != null && !stationAmbienceSource.isPlaying)
                stationAmbienceSource.Play();

            if (labR12ResonanceSource != null && labR12ResonanceSource.clip != null && !labR12ResonanceSource.isPlaying)
                labR12ResonanceSource.Play();

            if (magneticCleanerBot != null)
            {
                magneticCleanerBot.OnStateChanged += HandleCleanerStateChanged;
                magneticCleanerBot.OnGlueResetToCradle += HandleGlueResetToEntry;
            }

            if (coffeeBoostController != null)
                coffeeBoostController.OnBoostStarted += HandleCoffeeBoostStarted;

            if (coffeePuddleLure != null)
                coffeePuddleLure.OnLureActivated += HandleLureActivated;

            if (stainlessCupGag != null)
                stainlessCupGag.OnReflectionGagTriggered += HandleReflectionGagTriggered;

            ScheduleNextGibberish();

            // Mark Beat 1 ("Départ") reached on spawn.
            if (beats.Count > 0) TriggerBeat(beats[0]);
        }

        void OnDestroy()
        {
            if (magneticCleanerBot != null)
            {
                magneticCleanerBot.OnStateChanged -= HandleCleanerStateChanged;
                magneticCleanerBot.OnGlueResetToCradle -= HandleGlueResetToEntry;
            }

            if (coffeeBoostController != null)
                coffeeBoostController.OnBoostStarted -= HandleCoffeeBoostStarted;

            if (coffeePuddleLure != null)
                coffeePuddleLure.OnLureActivated -= HandleLureActivated;

            if (stainlessCupGag != null)
                stainlessCupGag.OnReflectionGagTriggered -= HandleReflectionGagTriggered;
        }

        void Update()
        {
            if (playerGlue != null)
            {
                EvaluateBeats(playerGlue.position);
            }

            TickHumanGibberish();
        }

        void EvaluateBeats(Vector3 gluePos)
        {
            for (int i = 0; i < beats.Count; i++)
            {
                var beat = beats[i];
                if (beat == null || beat.reached) continue;

                // Beat 6 ("Refuge mini-serre") completes cleanly via the 2.5 m Greenhouse BioRefugeSource.
                if (beat.number == 6 && greenhouseBioRefuge != null && greenhouseBioRefuge.RefugeActive)
                {
                    if (greenhouseBioRefuge.SignedDistance(gluePos) <= 0f)
                    {
                        TriggerBeat(beat);
                        continue;
                    }
                }

                float dist = Vector3.Distance(gluePos, beat.unityPosition);
                if (dist <= beat.triggerRadius)
                {
                    TriggerBeat(beat);
                }
            }
        }

        void TriggerBeat(TableauBeatDefinition beat)
        {
            if (beat == null || beat.reached) return;
            beat.reached = true;
            if (beat.number > HighestBeatReached) HighestBeatReached = beat.number;

            OnBeatReached?.Invoke(beat);

            if (pipCompanion != null)
            {
                switch (beat.number)
                {
                    case 2: // Approche basse sous T2_rail_floor_W
                        pipCompanion.NudgeTowardHandrailRoute();
                        break;
                    case 3: // Café et reflet RF2 -> Pip pulse doré vers la mini-serre H23
                        pipCompanion.GuideTowardPlantRefuge();
                        break;
                    case 4: // Danger lisible (patrouille du robot)
                        pipCompanion.TriggerCleanerWarning();
                        break;
                    case 5: // Leurre ou traversée
                        pipCompanion.NudgeTowardHandrailRoute();
                        break;
                    case 6: // Refuge mini-serre H23 (2,5 m) — Tableau 2 réussi !
                        TableauCompleted = true;
                        pipCompanion.PointTowardLabR12();
                        OnTableauCompleted?.Invoke();
                        break;
                    case 7: // Sortie vers le labo Halden / Tableau 3
                        TableauCompleted = true;
                        pipCompanion.PointTowardLabR12();
                        break;
                }
            }
            else if (beat.number >= 6 && !TableauCompleted)
            {
                TableauCompleted = true;
                OnTableauCompleted?.Invoke();
            }
        }

        void HandleCoffeeBoostStarted()
        {
            CoffeeAbsorbed = true;
            TriggerBeatByNumber(3);
        }

        void HandleReflectionGagTriggered()
        {
            ReflectionGagSeen = true;
            TriggerBeatByNumber(3);
        }

        void HandleLureActivated(CoffeePuddleLure lure)
        {
            LureDeployed = true;
            TriggerBeatByNumber(5);
        }

        void TriggerBeatByNumber(int beatNumber)
        {
            for (int i = 0; i < beats.Count; i++)
            {
                if (beats[i] != null && beats[i].number == beatNumber)
                {
                    TriggerBeat(beats[i]);
                    return;
                }
            }
        }

        void HandleCleanerStateChanged(MagneticCleanerState prev, MagneticCleanerState next)
        {
            if (pipCompanion == null) return;
            if (next == MagneticCleanerState.ComicAlert || next == MagneticCleanerState.SuctionTelegraph)
            {
                pipCompanion.TriggerCleanerWarning();
            }
        }

        void HandleGlueResetToEntry(Transform glue, Vector3 resetPos)
        {
            if (pipCompanion != null)
            {
                pipCompanion.GuideTowardPlantRefuge();
            }
        }

        void TickHumanGibberish()
        {
            if (humanGibberishSource == null || humanGibberishClips == null || humanGibberishClips.Length == 0)
                return;
            if (Time.time < nextGibberishTime || humanGibberishSource.isPlaying) return;

            AudioClip clip = humanGibberishClips[gibberishCursor % humanGibberishClips.Length];
            gibberishCursor++;
            if (clip != null)
            {
                humanGibberishSource.pitch = UnityEngine.Random.Range(0.94f, 1.07f);
                humanGibberishSource.PlayOneShot(clip, 0.34f);
            }
            ScheduleNextGibberish();
        }

        void ScheduleNextGibberish()
        {
            nextGibberishTime = Time.time + UnityEngine.Random.Range(
                Mathf.Max(3f, minGibberishIntervalSeconds),
                Mathf.Max(minGibberishIntervalSeconds + 1f, maxGibberishIntervalSeconds));
        }
    }
}
