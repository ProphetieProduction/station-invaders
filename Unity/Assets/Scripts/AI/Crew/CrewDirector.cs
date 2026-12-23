using System;
using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Crew
{
    /// <summary>
    /// Board clock and shift progression for the crew. No solar cycle: the clock is the shipboard watch time,
    /// and a shift change is signalled by interior lights (level) and crew behaviour, never by a sunrise or sunset.
    /// </summary>
    public class CrewDirector : MonoBehaviour
    {
        public CrewSchedule schedule;
        public CrewMember[] crew = new CrewMember[0];
        public GluePresence glue;

        [Header("Clock")]
        [Tooltip("Board seconds per real second. 1 = real time.")]
        [Min(0f)] public float timeScale = 1f;
        [Tooltip("Loop back to shift 1 after the last shift (full bible). The slice plays the shifts as a progression.")]
        public bool loopShifts = false;
        public float startBoardTime = 0f;

        [Header("Interior lighting (optional)")]
        public Light[] interiorLights = new Light[0];

        public event Action<int, CrewShift> ShiftChanged;

        readonly Dictionary<string, CrewPointOfInterest> pois = new Dictionary<string, CrewPointOfInterest>();
        float[] baseIntensities = new float[0];
        Color[] baseColors = new Color[0];
        int currentShift = -1;
        CrewGreeting greeting;

        public float BoardTime { get; private set; }
        public int CurrentShiftIndex => Mathf.Max(0, currentShift);
        public CrewShift CurrentShift => schedule != null && schedule.shifts.Count > 0 ? schedule.shifts[CurrentShiftIndex] : null;
        public CrewGreeting Greeting => greeting;
        public IReadOnlyDictionary<string, CrewPointOfInterest> PointsOfInterest => pois;

        void Awake()
        {
            BoardTime = startBoardTime;
            RefreshPointsOfInterest();
            baseIntensities = new float[interiorLights.Length];
            baseColors = new Color[interiorLights.Length];
            for (int i = 0; i < interiorLights.Length; i++)
            {
                if (interiorLights[i] == null) continue;
                baseIntensities[i] = interiorLights[i].intensity;
                baseColors[i] = interiorLights[i].color;
            }
            if (schedule == null)
            {
                Debug.LogError("[Crew] CrewDirector has no schedule.");
                enabled = false;
                return;
            }
            foreach (var p in schedule.Validate()) Debug.LogWarning("[Crew] Schedule: " + p);
            foreach (var m in crew) if (m != null) m.Initialize(schedule, pois);
            greeting = new CrewGreeting(schedule.greeting, crew, glue);
        }

        public void RefreshPointsOfInterest()
        {
            pois.Clear();
            foreach (var p in FindObjectsByType<CrewPointOfInterest>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!pois.ContainsKey(p.Id)) pois.Add(p.Id, p);
                else Debug.LogWarning("[Crew] Duplicate POI id '" + p.Id + "' on " + p.name);
            }
        }

        /// <summary>Jump to a board time (tests, debugging).</summary>
        public void SetBoardTime(float t) => BoardTime = Mathf.Max(0f, t);

        void Update()
        {
            Step(Time.deltaTime);
        }

        /// <summary>Advance the simulation by dt real seconds.</summary>
        public void Step(float dt)
        {
            if (schedule == null) return;
            BoardTime += dt * timeScale;
            float total = schedule.TotalDuration;
            if (loopShifts && total > 0f && BoardTime >= total) BoardTime -= total;

            int shift = schedule.ShiftAt(BoardTime);
            if (shift != currentShift)
            {
                currentShift = shift;
                ShiftChanged?.Invoke(shift, schedule.shifts[shift]);
            }
            ApplyInteriorLight(shift, dt);

            float simDt = dt * timeScale;
            foreach (var m in crew) if (m != null) m.Tick(BoardTime, simDt);
            greeting?.Tick(BoardTime, simDt);
        }

        void ApplyInteriorLight(int shift, float dt)
        {
            if (interiorLights.Length == 0 || shift < 0 || shift >= schedule.shifts.Count) return;
            var s = schedule.shifts[shift];
            for (int i = 0; i < interiorLights.Length; i++)
            {
                var l = interiorLights[i];
                if (l == null) continue;
                l.intensity = Mathf.Lerp(l.intensity, baseIntensities[i] * s.interiorLightLevel, dt * 0.8f);
                l.color = Color.Lerp(l.color, baseColors[i] * s.interiorLightTint, dt * 0.8f);
            }
        }
    }
}
