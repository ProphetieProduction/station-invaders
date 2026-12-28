using System;
using System.Collections.Generic;
using UnityEngine;
using StationInvaders.Chemistry;

namespace StationInvaders.CleanerBot
{
    public enum CleanerBotState
    {
        Patrouille,
        VersFlaque,
        AspireFlaque,
        VersGlue,
        PrepareAspiration,
        AspireGlue,
        GlueRecrachee,
        RepriseRonde,
        CourtCircuite
    }

    /// <summary>
    /// Behaviour of the magnetic cleaner robot, the comic nemesis of the glue (T-000821).
    /// Patrols on surfaces, goes to a detected coffee puddle (read through CoffeePuddleRegistry, T-000820),
    /// notices the glue in the open, warns before sucking (telegraph), sucks, and spits a caught glue
    /// further away. The glue can escape by crawling out of the suction cone, flattening, camouflaging
    /// or hiding. A charged glue that touches the robot short-circuits it for a few seconds.
    /// Never lethal: a catch only raises GlueCaught, the return to the last refuge belongs to the game flow.
    /// </summary>
    [RequireComponent(typeof(CleanerBotMotor))]
    public class CleanerBot : MonoBehaviour
    {
        [Header("Ronde")]
        [Tooltip("Waypoints of the patrol, in order. The robot loops through them. Empty = idle on the spot.")]
        public List<Transform> patrolPoints = new List<Transform>();
        public float patrolSpeed = 0.22f;
        public float arriveDistance = 0.06f;

        [Header("Flaques de cafe")]
        public float puddleDetectRange = 2.2f;
        public float puddleChaseSpeed = 0.34f;
        public float puddleSuckSeconds = 1.4f;

        [Header("Glue")]
        [Tooltip("Glue watched by this robot. If empty, the first CleanerBotGlueTarget in the scene is used.")]
        public CleanerBotGlueTarget glue;
        public float glueDetectRange = 1.1f;
        [Tooltip("Half field of view (degrees) around the heading. 180 = sees all around.")]
        public float glueFieldOfView = 150f;
        public float glueChaseSpeed = 0.36f;
        [Tooltip("Distance (m) from the robot centre at which it stops and warns before sucking.")]
        public float suctionStartDistance = 0.36f;
        [Tooltip("Telegraph before suction (s): the robot stops, blinks and aims. The glue can flee during this time.")]
        public float telegraphSeconds = 1.0f;
        public float suctionSeconds = 3.2f;
        [Tooltip("Half angle (degrees) of the suction cone in front of the robot.")]
        public float suctionConeHalfAngle = 55f;
        [Tooltip("Reach (m) of the suction cone from the robot centre.")]
        public float suctionReach = 0.55f;
        [Tooltip("Speed (m/s) at which the suction drags the glue toward the robot. Slower than the glue crawl, so the glue can escape.")]
        public float suctionPullSpeed = 0.10f;
        [Tooltip("Distance (m) from the robot centre under which the glue is caught.")]
        public float catchDistance = 0.21f;
        public float spitDistance = 0.6f;
        public float spitSeconds = 0.7f;
        [Tooltip("After losing the glue, the robot ignores it for this time (s), a comic breather.")]
        public float glueCooldownSeconds = 3f;

        [Header("Divers")]
        public float resumeSeconds = 0.6f;
        [Tooltip("Short-circuit duration (s) when a charged glue discharges into the robot.")]
        public float stunSeconds = 4f;
        [Tooltip("Watch shift 1..3. Shift 3 (veille) makes the robot more active.")]
        [Range(1, 3)] public int watchShift = 1;
        public float nightActivityMultiplier = 1.3f;

        public CleanerBotState State { get; private set; }
        public float StateTime { get; private set; }
        public int PatrolIndex { get; private set; }
        public int WaypointsReached { get; private set; }
        public int PuddlesCleaned { get; private set; }
        public int GlueDetections { get; private set; }
        public int GlueCaughtCount { get; private set; }
        public int GlueEscapes { get; private set; }
        public int TelegraphCount { get; private set; }
        public string LastEscapeReason { get; private set; }
        public ICoffeePuddle TargetPuddle { get; private set; }
        public Vector3 LastKnownGluePosition { get; private set; }
        public CleanerBotMotor Motor { get; private set; }

        /// <summary>0..1, suction strength for the visual (brush, cone).</summary>
        public float Suction01 { get; private set; }
        /// <summary>0..1 blink phase for the telegraph light.</summary>
        public float Telegraph01 { get { return State == CleanerBotState.PrepareAspiration ? (Mathf.Sin(StateTime * 18f) > 0f ? 1f : 0.15f) : 0f; } }

        public event Action<CleanerBotState, CleanerBotState> StateChanged;
        public event Action<ICoffeePuddle> PuddleCleaned;
        public event Action<CleanerBotGlueTarget> GlueCaught;
        public event Action<CleanerBotGlueTarget, string> GlueEscaped;
        public event Action Beep;

        readonly HashSet<CleanerBotState> visited = new HashSet<CleanerBotState>();
        public bool HasVisited(CleanerBotState s) { return visited.Contains(s); }

        float glueCooldown;
        float stunRemaining;
        Vector3 spitFrom, spitTo, spitNormal;
        bool spitActive;
        float activity = 1f;

        void Awake()
        {
            Motor = GetComponent<CleanerBotMotor>();
            visited.Add(State);
        }

        void Start()
        {
            if (glue == null) glue = FindFirstObjectByType<CleanerBotGlueTarget>();
            if (patrolPoints.Count > 0) PatrolIndex = NearestPatrolIndex();
        }

        public void SetWatchShift(int shift)
        {
            watchShift = Mathf.Clamp(shift, 1, 3);
        }

        void SetState(CleanerBotState s)
        {
            if (s == State) return;
            var prev = State;
            State = s;
            StateTime = 0f;
            visited.Add(s);
            if (StateChanged != null) StateChanged(prev, s);
        }

        /// <summary>Short-circuits the robot for stunSeconds (parade: charge electrique).</summary>
        public void ShortCircuit(float seconds = -1f)
        {
            stunRemaining = seconds > 0f ? seconds : stunSeconds;
            TargetPuddle = null;
            spitActive = false;
            SetState(CleanerBotState.CourtCircuite);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            StateTime += dt;
            activity = watchShift >= 3 ? nightActivityMultiplier : 1f;
            if (glueCooldown > 0f) glueCooldown -= dt;
            Suction01 = 0f;

            if (State == CleanerBotState.CourtCircuite)
            {
                stunRemaining -= dt;
                if (stunRemaining <= 0f) SetState(CleanerBotState.RepriseRonde);
                return;
            }

            // Glue seen while patrolling or going to a puddle: the glue has priority.
            if ((State == CleanerBotState.Patrouille || State == CleanerBotState.VersFlaque) && glueCooldown <= 0f && SeesGlue())
            {
                GlueDetections++;
                LastKnownGluePosition = glue.Position;
                TargetPuddle = null;
                if (Beep != null) Beep();
                SetState(CleanerBotState.VersGlue);
            }

            switch (State)
            {
                case CleanerBotState.Patrouille: TickPatrol(dt); break;
                case CleanerBotState.VersFlaque: TickGoToPuddle(dt); break;
                case CleanerBotState.AspireFlaque: TickSuckPuddle(dt); break;
                case CleanerBotState.VersGlue: TickGoToGlue(dt); break;
                case CleanerBotState.PrepareAspiration: TickTelegraph(dt); break;
                case CleanerBotState.AspireGlue: TickSuckGlue(dt); break;
                case CleanerBotState.GlueRecrachee: TickSpit(dt); break;
                case CleanerBotState.RepriseRonde: TickResume(dt); break;
            }
        }

        // ---------- perception ----------

        float PlanarDistance(Vector3 a, Vector3 b, Vector3 normal)
        {
            return Vector3.ProjectOnPlane(a - b, normal).magnitude;
        }

        public bool SeesGlue()
        {
            if (glue == null || !glue.IsDetectable) return false;
            Vector3 to = glue.Position - transform.position;
            float range = glueDetectRange * activity;
            if (to.magnitude > range) return false;
            Vector3 flat = Vector3.ProjectOnPlane(to, Motor.SurfaceNormal);
            if (flat.sqrMagnitude > 1e-6f && Vector3.Angle(Motor.Heading, flat) > glueFieldOfView) return false;
            return true;
        }

        ICoffeePuddle FindPuddle()
        {
            return CoffeePuddleRegistry.FindNearest(transform.position, puddleDetectRange * activity);
        }

        bool GlueInCone()
        {
            if (glue == null) return false;
            Vector3 to = glue.Position - transform.position;
            if (to.magnitude > suctionReach) return false;
            Vector3 flat = Vector3.ProjectOnPlane(to, Motor.SurfaceNormal);
            if (flat.sqrMagnitude < 0.0004f) return true;
            return Vector3.Angle(Motor.Heading, flat) <= suctionConeHalfAngle;
        }

        float GlueDistance()
        {
            return glue == null ? float.MaxValue : Vector3.Distance(glue.Position, transform.position);
        }

        // ---------- states ----------

        int NearestPatrolIndex()
        {
            int best = 0;
            float bd = float.MaxValue;
            for (int i = 0; i < patrolPoints.Count; i++)
            {
                if (patrolPoints[i] == null) continue;
                float d = Vector3.Distance(transform.position, patrolPoints[i].position);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        static Vector3 NormalOf(Transform t)
        {
            return t != null ? t.up : Vector3.up;
        }

        void TickPatrol(float dt)
        {
            var puddle = FindPuddle();
            if (puddle != null)
            {
                TargetPuddle = puddle;
                SetState(CleanerBotState.VersFlaque);
                return;
            }
            if (patrolPoints.Count == 0) return;
            var wp = patrolPoints[PatrolIndex];
            if (wp == null) { PatrolIndex = (PatrolIndex + 1) % patrolPoints.Count; return; }
            float d = Motor.DriveToward(wp.position, NormalOf(wp), patrolSpeed * activity, dt);
            bool sameSurface = Vector3.Angle(Motor.SurfaceNormal, NormalOf(wp)) < 30f;
            if (sameSurface && !Motor.IsTransitioning && PlanarDistance(transform.position, wp.position, Motor.SurfaceNormal) <= arriveDistance || (sameSurface && d <= arriveDistance))
            {
                WaypointsReached++;
                PatrolIndex = (PatrolIndex + 1) % patrolPoints.Count;
            }
        }

        void TickGoToPuddle(float dt)
        {
            if (TargetPuddle == null || !TargetPuddle.IsActive)
            {
                TargetPuddle = FindPuddle();
                if (TargetPuddle == null) { SetState(CleanerBotState.RepriseRonde); return; }
            }
            Vector3 p = TargetPuddle.Position;
            Vector3 n = TargetPuddle.SurfaceNormal;
            Motor.DriveToward(p, n, puddleChaseSpeed * activity, dt);
            bool sameSurface = Vector3.Angle(Motor.SurfaceNormal, n) < 30f;
            if (sameSurface && !Motor.IsTransitioning && PlanarDistance(transform.position, p, n) <= 0.12f)
            {
                if (Beep != null) Beep();
                SetState(CleanerBotState.AspireFlaque);
            }
        }

        void TickSuckPuddle(float dt)
        {
            Suction01 = 1f;
            if (TargetPuddle == null || !TargetPuddle.IsActive)
            {
                TargetPuddle = null;
                SetState(CleanerBotState.RepriseRonde);
                return;
            }
            Motor.Face(TargetPuddle.Position - transform.position, dt);
            if (StateTime >= puddleSuckSeconds)
            {
                var cleaned = TargetPuddle;
                cleaned.Clean();
                PuddlesCleaned++;
                TargetPuddle = null;
                if (PuddleCleaned != null) PuddleCleaned(cleaned);
                SetState(CleanerBotState.RepriseRonde);
            }
        }

        void TickGoToGlue(float dt)
        {
            if (glue == null || !glue.IsDetectable)
            {
                LoseGlue(glue != null && glue.SlipsOutOfSuction ? "glue cachee ou aplatie" : "glue perdue de vue");
                return;
            }
            float dist = GlueDistance();
            if (dist > glueDetectRange * activity * 1.6f)
            {
                LoseGlue("glue hors de portee");
                return;
            }
            LastKnownGluePosition = glue.Position;
            Vector3 n = Motor.SurfaceNormal;
            // Glue surface normal: assume glue sits on the same kind of surface; use robot normal if close, else guess from height.
            Motor.DriveToward(glue.Position, GuessGlueNormal(), glueChaseSpeed * activity, dt);
            if (dist <= suctionStartDistance && !Motor.IsTransitioning)
            {
                TelegraphCount++;
                SetState(CleanerBotState.PrepareAspiration);
            }
        }

        Vector3 GuessGlueNormal()
        {
            // If the glue is roughly on the robot's surface plane, keep that surface; otherwise look for the surface under the glue.
            if (Mathf.Abs(Vector3.Dot(glue.Position - transform.position, Motor.SurfaceNormal)) < 0.15f) return Motor.SurfaceNormal;
            RaycastHit hit;
            if (Physics.Raycast(glue.Position + Vector3.up * 0.02f, Vector3.down, out hit, 0.1f, Motor.surfaceMask, QueryTriggerInteraction.Ignore))
                return hit.normal;
            return Motor.SurfaceNormal;
        }

        void TickTelegraph(float dt)
        {
            if (glue == null) { LoseGlue("glue absente"); return; }
            if (glue.SlipsOutOfSuction) { LoseGlue("glue aplatie, camouflee ou cachee"); return; }
            Motor.Face(glue.Position - transform.position, dt);
            float dist = GlueDistance();
            if (dist > suctionStartDistance * 1.5f) { LoseGlue("glue partie pendant l'avertissement"); return; }
            if (StateTime >= telegraphSeconds)
            {
                SetState(CleanerBotState.AspireGlue);
            }
        }

        void TickSuckGlue(float dt)
        {
            Suction01 = 1f;
            if (glue == null) { LoseGlue("glue absente"); return; }
            if (glue.SlipsOutOfSuction) { LoseGlue("glue aplatie, camouflee ou cachee"); return; }
            if (!GlueInCone()) { LoseGlue("glue sortie du cone d'aspiration"); return; }

            Vector3 toRobot = transform.position - glue.Position;
            Vector3 pull = Vector3.ProjectOnPlane(toRobot, Motor.SurfaceNormal);
            if (pull.sqrMagnitude > 1e-8f)
                glue.MoveBy(pull.normalized * Mathf.Min(suctionPullSpeed * dt, pull.magnitude));

            if (glue.autoEscape)
            {
                Vector3 away = Vector3.ProjectOnPlane(glue.Position - transform.position, Motor.SurfaceNormal);
                if (away.sqrMagnitude < 1e-8f) away = Motor.Heading;
                // Flee sideways and forward, out of the cone.
                Vector3 side = Vector3.Cross(Motor.SurfaceNormal, away.normalized);
                Vector3 flee = (away.normalized * 0.6f + side * 0.8f).normalized;
                glue.MoveBy(flee * glue.escapeSpeed * dt);
            }

            if (GlueDistance() <= catchDistance)
            {
                CatchGlue();
                return;
            }
            if (StateTime >= suctionSeconds)
            {
                LoseGlue("aspiration terminee sans prise");
            }
        }

        void CatchGlue()
        {
            GlueCaughtCount++;
            if (GlueCaught != null) GlueCaught(glue);
            spitNormal = Motor.SurfaceNormal;
            spitFrom = glue.Position;
            Vector3 side = Vector3.Cross(spitNormal, Motor.Heading).normalized;
            if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
            spitTo = transform.position + side * spitDistance + Motor.Heading * 0.15f;
            // Keep the spit point on a surface: probe down from above the candidate.
            RaycastHit hit;
            if (Physics.Raycast(spitTo + spitNormal * 0.1f, -spitNormal, out hit, 0.3f, Motor.surfaceMask, QueryTriggerInteraction.Ignore))
                spitTo = hit.point + spitNormal * Vector3.Dot(spitFrom - (transform.position - spitNormal * Motor.rideHeight), spitNormal);
            else
                spitTo = transform.position + Motor.Heading * spitDistance;
            spitActive = true;
            SetState(CleanerBotState.GlueRecrachee);
        }

        void TickSpit(float dt)
        {
            Suction01 = 0.3f;
            if (spitActive && glue != null)
            {
                float t = Mathf.Clamp01(StateTime / Mathf.Max(0.05f, spitSeconds));
                Vector3 p = Vector3.Lerp(spitFrom, spitTo, Mathf.SmoothStep(0f, 1f, t));
                p += spitNormal * Mathf.Sin(t * Mathf.PI) * 0.08f;
                glue.MoveBy(p - glue.Position);
            }
            if (StateTime >= spitSeconds + 0.3f)
            {
                spitActive = false;
                glueCooldown = glueCooldownSeconds;
                SetState(CleanerBotState.RepriseRonde);
            }
        }

        void LoseGlue(string reason)
        {
            GlueEscapes++;
            LastEscapeReason = reason;
            glueCooldown = glueCooldownSeconds;
            if (GlueEscaped != null && glue != null) GlueEscaped(glue, reason);
            SetState(CleanerBotState.RepriseRonde);
        }

        void TickResume(float dt)
        {
            if (StateTime < resumeSeconds) return;
            if (patrolPoints.Count > 0) PatrolIndex = NextPatrolIndexAhead();
            SetState(CleanerBotState.Patrouille);
        }

        int NextPatrolIndexAhead()
        {
            // Choose the closest waypoint that lies roughly in front, otherwise the closest.
            int best = NearestPatrolIndex();
            float bd = float.MaxValue;
            for (int i = 0; i < patrolPoints.Count; i++)
            {
                var wp = patrolPoints[i];
                if (wp == null) continue;
                Vector3 to = wp.position - transform.position;
                float d = to.magnitude;
                if (d < arriveDistance * 1.5f) continue;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }
    }
}
