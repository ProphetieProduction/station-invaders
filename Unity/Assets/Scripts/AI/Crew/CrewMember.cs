using System;
using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Crew
{
    public enum CrewPhase
    {
        Activite,
        PrepareDepart,
        Deplacement,
        Salut
    }

    /// <summary>
    /// One astronaut placeholder following the crew schedule.
    /// Exposes its position (and readable state) for the biological-bubble system, which lives elsewhere.
    /// Placeholder body: a capsule, a head, an arm for the wave and a small activity prop; no astronaut model.
    /// </summary>
    public class CrewMember : MonoBehaviour
    {
        public CrewMemberId memberId;
        public string displayName;

        [Header("Placeholder parts (optional)")]
        public Transform body;
        public Transform head;
        public Transform arm;
        public Transform activityProp;
        public Renderer statusRing;

        [Header("Tell")]
        [Tooltip("Turn rate while looking around / turning toward the exit, degrees per second.")]
        public float turnSpeed = 120f;

        public event Action<CrewMember, CrewActivity, string> ActivityChanged;
        public event Action<CrewMember, string> DepartureAnnounced;
        public event Action<CrewMember> Greeted;

        CrewSchedule schedule;
        List<CrewScheduleEntry> entries = new List<CrewScheduleEntry>();
        Dictionary<string, CrewPointOfInterest> pois = new Dictionary<string, CrewPointOfInterest>();
        float walkSpeed = 1.1f;

        int activeIndex = -1;
        bool placed;
        CrewScheduleEntry active;
        CrewPointOfInterest currentPoi;
        CrewPointOfInterest targetPoi;
        CrewPointOfInterest nextPoi;
        int patrolIndex;
        float patrolTimer;
        bool patrolWalking;

        CrewPhase phase = CrewPhase.Activite;
        float greetTimer;
        float greetDuration = 3f;
        Transform greetTarget;
        float phaseTime;
        Vector3 bodyBaseScale = Vector3.one;
        Vector3 bodyBasePos = Vector3.zero;
        Quaternion bodyBaseRot = Quaternion.identity;

        // ---------- Public, readable state ----------
        /// <summary>World position of the astronaut. This is what the refuge / bubble system reads.</summary>
        public Vector3 Position => transform.position;
        public CrewActivity CurrentActivity { get; private set; } = CrewActivity.Travail;
        public CrewPhase Phase => phase;
        public string CurrentPoiId => currentPoi != null ? currentPoi.Id : null;
        public string TargetPoiId => targetPoi != null ? targetPoi.Id : null;
        /// <summary>POI of the next scheduled block (where the astronaut will go next).</summary>
        public string NextPoiId => nextPoi != null ? nextPoi.Id : null;
        public CrewActivity NextActivity { get; private set; }
        /// <summary>True while the departure tell plays: the astronaut is about to leave, and its bubble with it.</summary>
        public bool IsPreparingToLeave => phase == CrewPhase.PrepareDepart;
        /// <summary>Board seconds until the astronaut leaves for the next block (0 while moving).</summary>
        public float SecondsUntilDeparture { get; private set; }
        public bool IsMoving => phase == CrewPhase.Deplacement;
        public bool IsGreeting => phase == CrewPhase.Salut;
        public int GreetCount { get; private set; }

        public void Initialize(CrewSchedule s, Dictionary<string, CrewPointOfInterest> poiLookup)
        {
            schedule = s;
            pois = poiLookup;
            walkSpeed = s.walkSpeed;
            entries = s.EntriesFor(memberId);
            if (body != null)
            {
                bodyBaseScale = body.localScale;
                bodyBasePos = body.localPosition;
                bodyBaseRot = body.localRotation;
            }
            activeIndex = -1;
        }

        CrewPointOfInterest Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return pois.TryGetValue(id, out var p) ? p : null;
        }

        /// <summary>Called by the director every frame with the board time.</summary>
        public void Tick(float boardTime, float dt)
        {
            if (schedule == null || entries.Count == 0) return;

            int idx = schedule.ActiveEntryIndex(entries, boardTime);
            if (idx < 0) idx = 0;
            if (idx != activeIndex) EnterEntry(idx, boardTime);

            var next = activeIndex + 1 < entries.Count ? entries[activeIndex + 1] : null;
            nextPoi = next != null ? Find(next.poiId) : null;
            NextActivity = next != null ? next.activity : CurrentActivity;
            float nextStart = next != null ? schedule.EntryStart(next) : float.PositiveInfinity;
            SecondsUntilDeparture = next != null ? Mathf.Max(0f, nextStart - boardTime) : float.PositiveInfinity;

            // Readable departure tell before the next block, only if the place changes.
            if (phase == CrewPhase.Activite && next != null && nextPoi != null && nextPoi != currentPoi
                && next.departureTellSeconds > 0f && SecondsUntilDeparture <= next.departureTellSeconds)
            {
                SetPhase(CrewPhase.PrepareDepart);
                DepartureAnnounced?.Invoke(this, nextPoi.Id);
            }

            phaseTime += dt;
            switch (phase)
            {
                case CrewPhase.Activite: UpdateActivity(dt); break;
                case CrewPhase.PrepareDepart: UpdateTell(dt); break;
                case CrewPhase.Deplacement: UpdateMove(dt); break;
                case CrewPhase.Salut: UpdateGreeting(dt); break;
            }
        }

        void EnterEntry(int idx, float boardTime)
        {
            activeIndex = idx;
            active = entries[idx];
            var poi = Find(active.poiId);
            if (poi == null)
            {
                Debug.LogWarning("[Crew] " + displayName + ": POI '" + active.poiId + "' not found.");
                return;
            }
            patrolIndex = 0;
            patrolTimer = 0f;
            patrolWalking = false;

            // Very first tick: the astronaut starts already at its scheduled place and activity.
            bool first = !placed;
            placed = true;
            CurrentActivity = active.activity;
            if (first || (poi == (currentPoi ?? null) && phase != CrewPhase.Deplacement && Vector3.Distance(Flat(transform.position), Flat(poi.Position)) < 0.05f))
            {
                // Start of the game, or same place: snap / stay and take the activity pose.
                if (first)
                {
                    transform.position = poi.Position;
                    transform.rotation = poi.Facing;
                }
                currentPoi = poi;
                targetPoi = null;
                SetPhase(CrewPhase.Activite);
            }
            else
            {
                targetPoi = poi;
                SetPhase(CrewPhase.Deplacement);
            }
            ActivityChanged?.Invoke(this, CurrentActivity, poi.Id);
        }

        void SetPhase(CrewPhase p)
        {
            phase = p;
            phaseTime = 0f;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void UpdateActivity(float dt)
        {
            if (currentPoi == null) return;

            if (CurrentActivity == CrewActivity.Ronde && active != null && active.patrolPoiIds != null && active.patrolPoiIds.Length > 0)
            {
                UpdatePatrol(dt);
                return;
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, currentPoi.Facing, turnSpeed * dt);
            PoseForActivity(CurrentActivity, phaseTime);
        }

        void UpdatePatrol(float dt)
        {
            var route = new List<string> { active.poiId };
            route.AddRange(active.patrolPoiIds);
            if (patrolWalking)
            {
                var dest = Find(route[patrolIndex % route.Count]);
                if (dest == null) { patrolWalking = false; return; }
                if (WalkTowards(dest.Position, dt))
                {
                    patrolWalking = false;
                    patrolTimer = 0f;
                    currentPoi = dest;
                }
                WalkPose(Time.time);
            }
            else
            {
                patrolTimer += dt;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, currentPoi != null ? currentPoi.Facing : transform.rotation, turnSpeed * 0.5f * dt);
                PoseForActivity(CrewActivity.Ronde, phaseTime);
                if (patrolTimer >= active.patrolDwellSeconds)
                {
                    patrolIndex = (patrolIndex + 1) % route.Count;
                    patrolWalking = true;
                }
            }
        }

        void UpdateTell(float dt)
        {
            // Pack up: stop the activity motion, glance at the wrist (board clock), then turn toward the exit.
            ResetBodyPose(dt);
            if (activityProp != null && phaseTime > 1.5f) activityProp.gameObject.SetActive(false);
            if (nextPoi == null) return;
            Vector3 d = Flat(nextPoi.Position - transform.position);
            if (d.sqrMagnitude < 1e-4f) return;
            Quaternion toExit = Quaternion.LookRotation(d.normalized, Vector3.up);
            if (phaseTime < 1.5f)
            {
                // Small look down at the wrist.
                if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(35f, 0f, 0f), dt * 4f);
            }
            else
            {
                if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.identity, dt * 4f);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, toExit, turnSpeed * 0.8f * dt);
            }
        }

        void UpdateMove(float dt)
        {
            if (targetPoi == null) { SetPhase(CrewPhase.Activite); return; }
            ResetBodyPose(dt);
            if (WalkTowards(targetPoi.Position, dt))
            {
                currentPoi = targetPoi;
                targetPoi = null;
                SetPhase(CrewPhase.Activite);
            }
            else WalkPose(Time.time);
        }

        bool WalkTowards(Vector3 dest, float dt)
        {
            Vector3 p = transform.position;
            Vector3 flatDest = new Vector3(dest.x, dest.y, dest.z);
            Vector3 d = flatDest - p;
            Vector3 flat = Flat(d);
            if (flat.sqrMagnitude > 1e-4f)
            {
                Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * 2f * dt);
            }
            transform.position = Vector3.MoveTowards(p, flatDest, walkSpeed * dt);
            return Vector3.Distance(transform.position, flatDest) < 0.02f;
        }

        // ---------- Greeting ----------
        public bool CanGreet => phase != CrewPhase.Salut;

        public void StartGreeting(Transform glue, float seconds)
        {
            greetTarget = glue;
            greetDuration = Mathf.Max(0.5f, seconds);
            greetTimer = 0f;
            GreetCount++;
            SetPhase(CrewPhase.Salut);
            Greeted?.Invoke(this);
        }

        void UpdateGreeting(float dt)
        {
            greetTimer += dt;
            ResetBodyPose(dt);
            if (greetTarget != null)
            {
                Vector3 d = Flat(greetTarget.position - transform.position);
                if (d.sqrMagnitude > 1e-4f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d.normalized, Vector3.up), turnSpeed * 1.5f * dt);
            }
            if (arm != null)
            {
                // Casual wave: arm up, small side-to-side swing.
                float swing = Mathf.Sin(greetTimer * 9f) * 18f;
                arm.localRotation = Quaternion.Slerp(arm.localRotation, Quaternion.Euler(0f, 0f, -150f + swing), dt * 8f);
            }
            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(18f, 0f, 0f), dt * 4f);
            if (greetTimer >= greetDuration)
            {
                if (arm != null) arm.localRotation = Quaternion.identity;
                if (head != null) head.localRotation = Quaternion.identity;
                SetPhase(targetPoi != null ? CrewPhase.Deplacement : CrewPhase.Activite);
            }
        }

        // ---------- Placeholder poses ----------
        void ResetBodyPose(float dt)
        {
            if (body == null) return;
            body.localScale = Vector3.Lerp(body.localScale, bodyBaseScale, dt * 5f);
            body.localPosition = Vector3.Lerp(body.localPosition, bodyBasePos, dt * 5f);
            body.localRotation = Quaternion.Slerp(body.localRotation, bodyBaseRot, dt * 5f);
        }

        void WalkPose(float t)
        {
            if (body == null) return;
            body.localPosition = bodyBasePos + Vector3.up * Mathf.Abs(Mathf.Sin(t * 6f)) * 0.04f;
        }

        void PoseForActivity(CrewActivity a, float t)
        {
            if (body == null) return;
            switch (a)
            {
                case CrewActivity.Travail:
                    ResetBodyPose(Time.deltaTime);
                    body.localRotation = Quaternion.Slerp(body.localRotation, bodyBaseRot * Quaternion.Euler(8f, 0f, 0f), Time.deltaTime * 4f);
                    break;
                case CrewActivity.Cafe:
                    ResetBodyPose(Time.deltaTime);
                    break;
                case CrewActivity.Sport:
                    body.localPosition = bodyBasePos + Vector3.up * Mathf.Abs(Mathf.Sin(t * 4f)) * 0.18f;
                    break;
                case CrewActivity.Cartes:
                    body.localScale = Vector3.Lerp(body.localScale, new Vector3(bodyBaseScale.x, bodyBaseScale.y * 0.8f, bodyBaseScale.z), Time.deltaTime * 4f);
                    body.localPosition = Vector3.Lerp(body.localPosition, bodyBasePos + Vector3.down * 0.15f, Time.deltaTime * 4f);
                    break;
                case CrewActivity.Sommeil:
                    // Strapped to the bunk: placeholder lies down.
                    body.localRotation = Quaternion.Slerp(body.localRotation, bodyBaseRot * Quaternion.Euler(-80f, 0f, 0f), Time.deltaTime * 2f);
                    body.localPosition = Vector3.Lerp(body.localPosition, bodyBasePos + Vector3.up * 0.2f + transform.forward * -0.4f, Time.deltaTime * 2f);
                    break;
                case CrewActivity.Ronde:
                    ResetBodyPose(Time.deltaTime);
                    transform.Rotate(0f, Mathf.Sin(t * 0.8f) * 10f * Time.deltaTime, 0f);
                    break;
            }
        }

        /// <summary>Which prop is shown for the current activity (called by the placeholder builder through the director).</summary>
        public bool ShowProp => phase == CrewPhase.Activite;
    }
}
