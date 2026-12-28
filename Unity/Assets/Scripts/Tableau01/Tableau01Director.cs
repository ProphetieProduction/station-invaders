using System;
using System.Collections.Generic;
using UnityEngine;
using StationInvaders.BioRefuge;
using StationInvaders.CleanerBot;
using StationInvaders.VenusSkybox;

namespace StationInvaders.Tableau01
{
    [Serializable]
    public class TableauBeatDefinition
    {
        public int number;
        public string name;
        public Vector3 unityPosition;
        public float triggerRadius = 0.65f;
        [TextArea] public string description;
        [NonSerialized] public bool reached;
    }

    /// <summary>
    /// Orchestrates Tableau 1 ("Sortir du sas de collecte"):
    /// - Tracks the 7 blueprint beats from spawn in the sample cradle to the plant-in-a-jar biological refuge and Tableau 2 exit.
    /// - Coordinates Pip (CP-04) non-verbal guidance cues and the magnetic cleaner robot capture-reset loop.
    /// - Controls Quart 1 ("Travail / labo") crew-shift ambience (golden-amber Venus sky, no solar day-night cycle)
    ///   and muffled off-stage human gibberish audio hooks (never intelligible human dialogue).
    /// </summary>
    [DisallowMultipleComponent]
    public class Tableau01Director : MonoBehaviour
    {
        [Header("Scene Actors")]
        public Transform playerGlue;
        public Transform cradleSpawnPoint;
        public PipCompanion pipCompanion;
        public MagneticCleanerBot magneticCleanerBot;
        public BioRefugeSource plantBioRefuge;
        public VenusSkyEnvironment venusSkyEnvironment;

        [Header("Crew Shift Ambience (Quart 1 · Travail / labo)")]
        public VenusWatch activeCrewShift = VenusWatch.Travail;
        public AudioSource stationAmbienceSource;
        public AudioSource labR12ResonanceSource;

        [Header("Human Gibberish Audio Hooks (Non-intelligible)")]
        public AudioSource humanGibberishSource;
        public AudioClip[] humanGibberishClips;
        public float minGibberishIntervalSeconds = 11f;
        public float maxGibberishIntervalSeconds = 22f;

        [Header("Blueprint Beats (7)")]
        public List<TableauBeatDefinition> beats = new List<TableauBeatDefinition>();

        public int HighestBeatReached { get; private set; }
        public bool TableauCompleted { get; private set; }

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
                magneticCleanerBot.OnGlueResetToCradle += HandleGlueResetToCradle;
            }

            ScheduleNextGibberish();

            // Mark Beat 1 ("Départ") reached on spawn.
            if (beats.Count > 0) TriggerBeat(beats[0]);
        }

        void OnDestroy()
        {
            if (magneticCleanerBot != null)
            {
                magneticCleanerBot.OnStateChanged -= HandleCleanerStateChanged;
                magneticCleanerBot.OnGlueResetToCradle -= HandleGlueResetToCradle;
            }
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

                // Beat 6 ("Refuge") can also complete via the plant BioRefugeSource directly.
                if (beat.number == 6 && plantBioRefuge != null && plantBioRefuge.Contains(gluePos))
                {
                    TriggerBeat(beat);
                    continue;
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
            if (beat.reached) return;
            beat.reached = true;
            if (beat.number > HighestBeatReached) HighestBeatReached = beat.number;

            Debug.Log($"[Tableau01Director] Beat {beat.number} atteint : {beat.name}");

            // Trigger Pip (CP-04) non-verbal guidance cues for key beats.
            if (pipCompanion != null)
            {
                switch (beat.number)
                {
                    case 2: // Appel (rebord H21)
                        pipCompanion.GuideTowardPlantRefuge();
                        break;
                    case 5: // Choix de voie (handrail vs central dash)
                        pipCompanion.NudgeTowardHandrailRoute();
                        break;
                    case 6: // Refuge (plant-in-a-jar)
                        TableauCompleted = true;
                        pipCompanion.PointTowardLabR12();
                        OnTableauCompleted?.Invoke();
                        break;
                    case 7: // Sortie toward Halden lab (Tableau 2)
                        pipCompanion.PointTowardLabR12();
                        break;
                }
            }
            else if (beat.number == 6 && !TableauCompleted)
            {
                TableauCompleted = true;
                OnTableauCompleted?.Invoke();
            }

            OnBeatReached?.Invoke(beat);
        }

        void HandleCleanerStateChanged(MagneticCleanerState prev, MagneticCleanerState next)
        {
            if (next == MagneticCleanerState.ComicAlert && pipCompanion != null)
            {
                pipCompanion.TriggerCleanerWarning();
            }
        }

        void HandleGlueResetToCradle(Transform glue, Vector3 resetPos)
        {
            Debug.Log("[Tableau01Director] Robot nettoyeur magnétique : glue ramenée au berceau du sas.");
            if (pipCompanion != null)
            {
                pipCompanion.GuideTowardPlantRefuge();
            }
        }

        void TickHumanGibberish()
        {
            if (humanGibberishSource == null || humanGibberishClips == null || humanGibberishClips.Length == 0) return;
            if (Time.time < nextGibberishTime || humanGibberishSource.isPlaying) return;

            AudioClip clip = humanGibberishClips[gibberishCursor % humanGibberishClips.Length];
            gibberishCursor++;
            if (clip != null)
            {
                humanGibberishSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                humanGibberishSource.PlayOneShot(clip, 0.28f);
            }
            ScheduleNextGibberish();
        }

        void ScheduleNextGibberish()
        {
            nextGibberishTime = Time.time + UnityEngine.Random.Range(
                Mathf.Max(3f, minGibberishIntervalSeconds),
                Mathf.Max(minGibberishIntervalSeconds + 1f, maxGibberishIntervalSeconds));
        }

        /// <summary>
        /// Switches interior crew shift ambience without ever changing the Venus sky into a solar day-night cycle.
        /// </summary>
        public void SetCrewShift(VenusWatch shift)
        {
            activeCrewShift = shift;
            if (venusSkyEnvironment != null) venusSkyEnvironment.ApplyWatch(shift);
        }
    }
}
