using System;
using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Crew
{
    /// <summary>Activities of the crew across the watch shifts (level design v3, section 8).</summary>
    public enum CrewActivity
    {
        Travail,
        Cafe,
        Sport,
        Cartes,
        Sommeil,
        Ronde
    }

    public enum CrewMemberId
    {
        Mara,
        Idris,
        SooJin
    }

    /// <summary>One watch shift: a name, a board-time length and the interior-light ambience that signals it.</summary>
    [Serializable]
    public class CrewShift
    {
        public string id = "Q1";
        public string label = "Quart 1";
        [Min(1f)] public float durationSeconds = 240f;
        [Tooltip("Interior light level of the shift (1 = full work light). Not a solar cycle: only interior lighting changes.")]
        [Range(0f, 2f)] public float interiorLightLevel = 1f;
        public Color interiorLightTint = Color.white;
    }

    /// <summary>One scheduled block: from startSeconds (board time inside its shift) the member goes to poiId and does the activity.</summary>
    [Serializable]
    public class CrewScheduleEntry
    {
        public CrewMemberId member;
        [Min(0)] public int shiftIndex;
        [Min(0f)] public float startSeconds;
        public string poiId;
        public CrewActivity activity;
        [Tooltip("Readable tell before leaving for this block: the member packs up, turns toward the exit and glances at the board clock.")]
        [Min(0f)] public float departureTellSeconds = 8f;
        [Tooltip("For Ronde: other POIs visited in order after poiId, looping until the block ends.")]
        public string[] patrolPoiIds = new string[0];
        [Min(1f)] public float patrolDwellSeconds = 12f;
    }

    /// <summary>When the casual greeting of the glue becomes possible (twist "Ah, t'étais là ?").</summary>
    [Serializable]
    public class GreetingPlan
    {
        [Tooltip("Before this board time the stealth beginning is on: nobody greets the glue, even in the open.")]
        [Min(0f)] public float stealthUntilSeconds = 300f;
        [Tooltip("Crew member who greets first (level design: Idris, the playful one).")]
        public CrewMemberId firstGreeter = CrewMemberId.Idris;
        [Tooltip("The glue must be in the open within this distance of the greeter.")]
        [Min(0.1f)] public float noticeRadius = 4f;
        [Tooltip("Seconds the glue must stay in the open and noticed before the greeting starts.")]
        [Min(0f)] public float noticeSeconds = 1.5f;
        [Min(0.5f)] public float greetingSeconds = 3f;
        [Tooltip("After the first greeting, any crew member greets the glue again when it is in the open nearby, at most once per cooldown.")]
        [Min(0f)] public float repeatCooldownSeconds = 25f;
    }

    /// <summary>
    /// Crew schedule as data. Board time starts at 0 at the beginning of shift 0 and runs through the shifts in order.
    /// There is no solar cycle: shifts are shipboard watches, signalled by interior light and crew behaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "Station Invaders/Crew Schedule", fileName = "CrewSchedule")]
    public class CrewSchedule : ScriptableObject
    {
        public List<CrewShift> shifts = new List<CrewShift>();
        public List<CrewScheduleEntry> entries = new List<CrewScheduleEntry>();
        public GreetingPlan greeting = new GreetingPlan();
        [Tooltip("Walking speed of the placeholders, m/s.")]
        [Min(0.1f)] public float walkSpeed = 1.1f;

        public float TotalDuration
        {
            get
            {
                float t = 0f;
                foreach (var s in shifts) t += Mathf.Max(0f, s.durationSeconds);
                return t;
            }
        }

        /// <summary>Board time at which the given shift starts.</summary>
        public float ShiftStart(int shiftIndex)
        {
            float t = 0f;
            for (int i = 0; i < shiftIndex && i < shifts.Count; i++) t += shifts[i].durationSeconds;
            return t;
        }

        /// <summary>Shift containing the given board time (clamped to the last shift).</summary>
        public int ShiftAt(float boardTime)
        {
            float t = 0f;
            for (int i = 0; i < shifts.Count; i++)
            {
                t += shifts[i].durationSeconds;
                if (boardTime < t) return i;
            }
            return Mathf.Max(0, shifts.Count - 1);
        }

        /// <summary>Absolute board time at which an entry starts.</summary>
        public float EntryStart(CrewScheduleEntry e) => ShiftStart(e.shiftIndex) + e.startSeconds;

        /// <summary>Entries of one member, sorted by absolute start time.</summary>
        public List<CrewScheduleEntry> EntriesFor(CrewMemberId member)
        {
            var list = entries.FindAll(e => e.member == member);
            list.Sort((a, b) => EntryStart(a).CompareTo(EntryStart(b)));
            return list;
        }

        /// <summary>Index in the member's sorted list of the entry active at boardTime (-1 before the first).</summary>
        public int ActiveEntryIndex(List<CrewScheduleEntry> sorted, float boardTime)
        {
            int idx = -1;
            for (int i = 0; i < sorted.Count; i++)
            {
                if (EntryStart(sorted[i]) <= boardTime) idx = i; else break;
            }
            return idx;
        }

        /// <summary>Returns human-readable problems; empty when the schedule is consistent.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            if (shifts.Count < 3) problems.Add("The schedule must cover at least 3 shifts.");
            foreach (CrewMemberId m in Enum.GetValues(typeof(CrewMemberId)))
            {
                var list = EntriesFor(m);
                if (list.Count == 0) { problems.Add(m + " has no entry."); continue; }
                var seenShifts = new HashSet<int>();
                for (int i = 0; i < list.Count; i++)
                {
                    var e = list[i];
                    if (e.shiftIndex < 0 || e.shiftIndex >= shifts.Count) problems.Add(m + " entry " + i + ": shift index out of range.");
                    else
                    {
                        seenShifts.Add(e.shiftIndex);
                        if (e.startSeconds >= shifts[e.shiftIndex].durationSeconds) problems.Add(m + " entry " + i + ": starts after the end of its shift.");
                    }
                    if (string.IsNullOrEmpty(e.poiId)) problems.Add(m + " entry " + i + ": no POI.");
                    if (i > 0 && Mathf.Approximately(EntryStart(list[i - 1]), EntryStart(e))) problems.Add(m + " entry " + i + ": same start time as the previous one.");
                }
                for (int s = 0; s < shifts.Count; s++)
                    if (!seenShifts.Contains(s)) problems.Add(m + " has no entry in shift " + shifts[s].id + ".");
            }
            return problems;
        }
    }
}
