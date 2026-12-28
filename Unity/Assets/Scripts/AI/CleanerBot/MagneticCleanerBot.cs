using System;
using System.Collections.Generic;
using UnityEngine;
using StationInvaders.BioRefuge;
using StationInvaders.Morphing;
using StationInvaders.Tableau01;

namespace StationInvaders.CleanerBot
{
    public enum MagneticCleanerState
    {
        Patrol,
        Pause,
        ComicAlert,
        Pursuit,
        SuctionTelegraph,
        SuctionPull,
        CaptureReset,
        InvestigateLure,
        CleanLure
    }

    /// <summary>
    /// Comic AI for the magnetic cleaner robot ("robot nettoyeur magnétique") in Tableau 1.
    /// - Patrols blueprint floor waypoints with readable pauses at each turn.
    /// - Projects a telegraphed magnetic suction cone (visual + audio).
    /// - Strictly respects biological refuges (plant-in-a-jar) AND low-clearance IVA handrail shelter
    ///   (cannot detect or pull a flattened ~2 cm glue tucked under a 3.8 cm handrail).
    /// - Never lethal: on capture, plays a comic alert/bump and gently resets the glue to the airlock cradle.
    /// </summary>
    [DisallowMultipleComponent]
    public class MagneticCleanerBot : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Blueprint patrol waypoints (Y-up Unity world space).")]
        public List<Transform> patrolWaypoints = new List<Transform>();
        [Tooltip("Player glue target. Auto-resolved at Start if left unassigned.")]
        public Transform glueTarget;
        [Tooltip("Optional CleanerBotGlueTarget for flatten/hide/camouflage queries.")]
        public CleanerBotGlueTarget glueTargetState;
        [Tooltip("Optional GlueMorphController for live height measurement (6 cm rest / 2 cm flat).")]
        public GlueMorphController glueMorph;
        [Tooltip("Airlock sample cradle reset point used on gentle capture.")]
        public Transform cradleResetPoint;

        [Header("Patrol (Blueprint patrouille_seuil)")]
        public float patrolSpeed = 0.25f;
        public float turnSpeedDeg = 190f;
        public float waypointArriveDistance = 0.06f;
        public float waypointPauseSeconds = 1.5f;

        [Header("Detection & Comic Pursuit")]
        [Tooltip("Detection radius from blueprint sense_radius (0.8 m).")]
        public float senseRadius = 0.80f;
        [Tooltip("Forward field-of-view half-angle in degrees.")]
        public float fovHalfAngleDeg = 75f;
        public float pursuitSpeed = 0.36f;
        public float alertDurationSeconds = 0.45f;
        public float maxPursuitDistanceFromPatrol = 1.65f;

        [Header("Magnetic Suction Cone")]
        public float suctionStartDistance = 0.42f;
        public float suctionReach = 0.60f;
        public float suctionConeHalfAngleDeg = 48f;
        public float suctionTelegraphSeconds = 0.85f;
        public float suctionDurationSeconds = 2.6f;
        public float suctionPullSpeed = 0.14f;
        public float captureDistance = 0.18f;
        public float captureResetSeconds = 0.85f;
        public float captureCooldownSeconds = 3.0f;

        [Header("Cleanable Lure Diversion (e.g. Coffee Puddle)")]
        [Tooltip("Movement speed when diverted toward a high-priority cleanable spill.")]
        public float lureInvestigationSpeed = 0.34f;
        [Tooltip("Arrival distance on floor to start cleaning the lure puddle.")]
        public float lureArriveDistance = 0.14f;
        [Tooltip("Maximum diversion distance from patrol center to accept a lure.")]
        public float maxLureAttractDistance = 6.0f;

        [Header("Visual & Audio Telegraphing")]
        public Renderer statusLampRenderer;
        public Renderer suctionConeRenderer;
        public Transform visualRoot;
        public AudioSource humAudioSource;
        public AudioSource suctionAudioSource;
        public AudioSource sfxAudioSource;

        static readonly Color ColorPatrol = new Color(0.28f, 0.78f, 0.72f);
        static readonly Color ColorAlert = new Color(1.00f, 0.68f, 0.12f);
        static readonly Color ColorSuction = new Color(0.95f, 0.26f, 0.12f);
        static readonly Color ColorSafeIgnore = new Color(0.45f, 0.62f, 0.60f);
        static readonly Color ColorLureClean = new Color(0.96f, 0.72f, 0.24f);

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public MagneticCleanerState State { get; private set; } = MagneticCleanerState.Patrol;
        public float StateElapsed { get; private set; }
        public int CurrentWaypointIndex { get; private set; }
        public string LastBlockReason { get; private set; } = string.Empty;
        public int CaptureCount { get; private set; }

        public event Action<MagneticCleanerState, MagneticCleanerState> OnStateChanged;
        public event Action<Transform, Vector3> OnGlueResetToCradle;
        public event Action<Vector3> OnLureDiverted;
        public event Action<Vector3> OnLureCleaned;

        public bool HasActiveLure { get; private set; }
        public Vector3 ActiveLurePosition { get; private set; }
        public float ActiveLureRemaining { get; private set; }

        float cooldownTimer;
        Vector3 homePatrolCenter;
        Vector3 visualBaseLocalPos;
        AudioClip proceduralAlertBeep;
        AudioClip proceduralCaptureBoing;
        Material lampMatInstance;
        Material coneMatInstance;

        void Awake()
        {
            if (visualRoot == null) visualRoot = transform;
            visualBaseLocalPos = visualRoot.localPosition;
            ComputePatrolCenter();
            EnsureAudioSources();
            SetupDynamicMaterials();
        }

        void Start()
        {
            ResolveGlueReferences();
            SetState(MagneticCleanerState.Patrol);
            UpdateVisuals(0f);
        }

        void ResolveGlueReferences()
        {
            if (glueTargetState == null)
                glueTargetState = FindFirstObjectByType<CleanerBotGlueTarget>();
            if (glueMorph == null)
                glueMorph = FindFirstObjectByType<GlueMorphController>();
            if (glueTarget == null)
            {
                if (glueTargetState != null) glueTarget = glueTargetState.transform;
                else if (glueMorph != null) glueTarget = glueMorph.transform;
            }
        }

        void ComputePatrolCenter()
        {
            if (patrolWaypoints == null || patrolWaypoints.Count == 0)
            {
                homePatrolCenter = transform.position;
                return;
            }
            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int i = 0; i < patrolWaypoints.Count; i++)
            {
                if (patrolWaypoints[i] == null) continue;
                sum += patrolWaypoints[i].position;
                count++;
            }
            homePatrolCenter = count > 0 ? sum / count : transform.position;
        }

        void EnsureAudioSources()
        {
            if (sfxAudioSource == null)
            {
                sfxAudioSource = gameObject.AddComponent<AudioSource>();
                sfxAudioSource.spatialBlend = 1f;
                sfxAudioSource.playOnAwake = false;
                sfxAudioSource.volume = 0.45f;
                sfxAudioSource.minDistance = 0.6f;
                sfxAudioSource.maxDistance = 8f;
            }
            proceduralAlertBeep = BuildToneClip("CleanerAlertBeep", 780f, 1040f, 0.14f);
            proceduralCaptureBoing = BuildToneClip("CleanerCaptureBoing", 520f, 240f, 0.28f);
        }

        void SetupDynamicMaterials()
        {
            if (statusLampRenderer != null && statusLampRenderer.sharedMaterial != null)
            {
                lampMatInstance = new Material(statusLampRenderer.sharedMaterial);
                statusLampRenderer.material = lampMatInstance;
            }
            if (suctionConeRenderer != null && suctionConeRenderer.sharedMaterial != null)
            {
                coneMatInstance = new Material(suctionConeRenderer.sharedMaterial);
                suctionConeRenderer.material = coneMatInstance;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (glueTarget == null) ResolveGlueReferences();
            if (cooldownTimer > 0f) cooldownTimer = Mathf.Max(0f, cooldownTimer - dt);
            StateElapsed += dt;

            switch (State)
            {
                case MagneticCleanerState.Patrol:
                    TickPatrol(dt);
                    break;
                case MagneticCleanerState.Pause:
                    TickPause(dt);
                    break;
                case MagneticCleanerState.ComicAlert:
                    TickComicAlert(dt);
                    break;
                case MagneticCleanerState.Pursuit:
                    TickPursuit(dt);
                    break;
                case MagneticCleanerState.SuctionTelegraph:
                    TickSuctionTelegraph(dt);
                    break;
                case MagneticCleanerState.SuctionPull:
                    TickSuctionPull(dt);
                    break;
                case MagneticCleanerState.CaptureReset:
                    TickCaptureReset(dt);
                    break;
                case MagneticCleanerState.InvestigateLure:
                    TickInvestigateLure(dt);
                    break;
                case MagneticCleanerState.CleanLure:
                    TickCleanLure(dt);
                    break;
            }

            UpdateVisuals(dt);
            UpdateAudio();
        }

        void SetState(MagneticCleanerState next)
        {
            if (State == next && StateElapsed > 0f) return;
            var prev = State;
            State = next;
            StateElapsed = 0f;

            if (next == MagneticCleanerState.ComicAlert && sfxAudioSource != null && proceduralAlertBeep != null)
                sfxAudioSource.PlayOneShot(proceduralAlertBeep, 0.7f);
            else if (next == MagneticCleanerState.SuctionTelegraph && sfxAudioSource != null && proceduralAlertBeep != null)
                sfxAudioSource.PlayOneShot(proceduralAlertBeep, 0.9f);
            else if (next == MagneticCleanerState.CaptureReset && sfxAudioSource != null && proceduralCaptureBoing != null)
                sfxAudioSource.PlayOneShot(proceduralCaptureBoing, 0.85f);
            else if (next == MagneticCleanerState.InvestigateLure && sfxAudioSource != null && proceduralAlertBeep != null)
                sfxAudioSource.PlayOneShot(proceduralAlertBeep, 0.75f);

            OnStateChanged?.Invoke(prev, next);
        }

        // ---------- Protection & Perception ----------

        public float GetGlueHeightMeters()
        {
            if (glueMorph != null) return glueMorph.CurrentHeight;
            if (glueTargetState != null && glueTargetState.IsFlattened) return 0.02f;
            return 0.06f;
        }

        public bool IsGlueFlattened()
        {
            if (glueTargetState != null && glueTargetState.IsFlattened) return true;
            if (glueMorph != null && (glueMorph.Flatten01 >= 0.55f || glueMorph.CurrentHeight <= 0.028f)) return true;
            return false;
        }

        /// <summary>
        /// Evaluates whether the glue is currently shielded from the magnetic cleaner robot
        /// (biological refuge, flattened under a 3.8 cm IVA handrail, or hidden/camouflaged).
        /// </summary>
        public bool IsGlueProtected(out string reason)
        {
            if (glueTarget == null)
            {
                reason = "glue absente";
                return true;
            }

            Vector3 gluePos = glueTarget.position;

            // 1. Biological refuge (plant-in-a-jar or crew bubble) always protects the glue.
            if (BioRefugeField.IsInsideRefuge(gluePos))
            {
                reason = "refuge biologique";
                return true;
            }

            // 2. Low-clearance shelter under an IVA handrail (3.8 cm clearance vs ~2 cm flattened glue).
            float h = GetGlueHeightMeters();
            bool flat = IsGlueFlattened();
            if (LowClearanceCoverZone.IsProtected(gluePos, h, flat))
            {
                reason = "abri poignée IVA (3,8 cm)";
                return true;
            }

            // 3. Explicit state flags on CleanerBotGlueTarget (flattened / camouflaged / hidden).
            if (glueTargetState != null && !glueTargetState.IsDetectable)
            {
                reason = flat ? "glue aplatie" : "glue camouflée ou cachée";
                return true;
            }

            // 4. Vertical elevation check: glue still high on the airlock cradle (y > 0.35 m) is out of floor reach.
            if (gluePos.y - transform.position.y > 0.35f)
            {
                reason = "glue en hauteur";
                return true;
            }

            reason = string.Empty;
            return false;
        }

        public bool CanDetectGlue()
        {
            if (cooldownTimer > 0f) return false;
            if (IsGlueProtected(out string blockReason))
            {
                LastBlockReason = blockReason;
                return false;
            }

            Vector3 delta = glueTarget.position - transform.position;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            float dist = flat.magnitude;
            if (dist > senseRadius) return false;
            if (dist > 0.01f && Vector3.Angle(transform.forward, flat) > fovHalfAngleDeg) return false;

            LastBlockReason = string.Empty;
            return true;
        }

        public bool IsGlueInSuctionCone()
        {
            if (IsGlueProtected(out string blockReason))
            {
                LastBlockReason = blockReason;
                return false;
            }

            Vector3 delta = glueTarget.position - transform.position;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            float dist = flat.magnitude;
            if (dist > suctionReach) return false;
            if (dist > 0.01f && Vector3.Angle(transform.forward, flat) > suctionConeHalfAngleDeg) return false;
            return true;
        }

        // ---------- State Machine ----------

        void TickPatrol(float dt)
        {
            if (CanDetectGlue())
            {
                SetState(MagneticCleanerState.ComicAlert);
                return;
            }

            if (patrolWaypoints == null || patrolWaypoints.Count == 0) return;
            Transform wp = patrolWaypoints[CurrentWaypointIndex % patrolWaypoints.Count];
            if (wp == null)
            {
                CurrentWaypointIndex = (CurrentWaypointIndex + 1) % patrolWaypoints.Count;
                return;
            }

            float dist = MoveOnFloorToward(wp.position, patrolSpeed, dt);
            if (dist <= waypointArriveDistance)
            {
                CurrentWaypointIndex = (CurrentWaypointIndex + 1) % patrolWaypoints.Count;
                SetState(MagneticCleanerState.Pause);
            }
        }

        void TickPause(float dt)
        {
            if (CanDetectGlue())
            {
                SetState(MagneticCleanerState.ComicAlert);
                return;
            }

            if (StateElapsed >= waypointPauseSeconds)
            {
                SetState(MagneticCleanerState.Patrol);
            }
        }

        void TickComicAlert(float dt)
        {
            if (IsGlueProtected(out string reason))
            {
                LastBlockReason = reason;
                SetState(MagneticCleanerState.Patrol);
                return;
            }

            FaceFlat(glueTarget.position, dt * 1.8f);
            if (StateElapsed >= alertDurationSeconds)
            {
                SetState(MagneticCleanerState.Pursuit);
            }
        }

        void TickPursuit(float dt)
        {
            if (IsGlueProtected(out string reason))
            {
                LastBlockReason = reason;
                SetState(MagneticCleanerState.Patrol);
                return;
            }

            float leashDist = FlatDistance(transform.position, homePatrolCenter);
            float glueDist = FlatDistance(transform.position, glueTarget.position);
            if (leashDist > maxPursuitDistanceFromPatrol || glueDist > senseRadius * 1.75f)
            {
                SetState(MagneticCleanerState.Patrol);
                return;
            }

            MoveOnFloorToward(glueTarget.position, pursuitSpeed, dt);
            if (glueDist <= suctionStartDistance)
            {
                SetState(MagneticCleanerState.SuctionTelegraph);
            }
        }

        void TickSuctionTelegraph(float dt)
        {
            if (IsGlueProtected(out string reason))
            {
                LastBlockReason = reason;
                SetState(MagneticCleanerState.Patrol);
                return;
            }

            FaceFlat(glueTarget.position, dt * 1.6f);
            if (FlatDistance(transform.position, glueTarget.position) > suctionReach * 1.25f)
            {
                SetState(MagneticCleanerState.Pursuit);
                return;
            }

            if (StateElapsed >= suctionTelegraphSeconds)
            {
                SetState(MagneticCleanerState.SuctionPull);
            }
        }

        void TickSuctionPull(float dt)
        {
            if (!IsGlueInSuctionCone())
            {
                cooldownTimer = 1.0f;
                SetState(MagneticCleanerState.Patrol);
                return;
            }

            FaceFlat(glueTarget.position, dt * 1.5f);

            // Gentle magnetic pull toward the front intake.
            Vector3 toBot = transform.position - glueTarget.position;
            toBot.y = 0f;
            float dist = toBot.magnitude;
            if (dist > 0.001f)
            {
                Vector3 step = toBot.normalized * Mathf.Min(suctionPullSpeed * dt, dist);
                if (glueTargetState != null) glueTargetState.MoveBy(step);
                else glueTarget.position += step;
            }

            if (FlatDistance(transform.position, glueTarget.position) <= captureDistance)
            {
                CaptureAndResetGlue();
                return;
            }

            if (StateElapsed >= suctionDurationSeconds)
            {
                cooldownTimer = 1.5f;
                SetState(MagneticCleanerState.Patrol);
            }
        }

        void CaptureAndResetGlue()
        {
            CaptureCount++;
            cooldownTimer = captureCooldownSeconds;
            SetState(MagneticCleanerState.CaptureReset);

            if (glueTarget != null)
            {
                Vector3 resetPos = cradleResetPoint != null
                    ? cradleResetPoint.position
                    : new Vector3(-12.3f, 1.24f, 0f);

                Rigidbody rb = glueTarget.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.position = resetPos;
                }
                glueTarget.position = resetPos;
                OnGlueResetToCradle?.Invoke(glueTarget, resetPos);
            }
        }

        void TickCaptureReset(float dt)
        {
            if (StateElapsed >= captureResetSeconds)
            {
                SetState(MagneticCleanerState.Patrol);
            }
        }

        // ---------- Cleanable Lure API (Coffee Puddle Diversion) ----------

        /// <summary>
        /// Notifies the magnetic cleaner robot of a high-priority cleanable spill (e.g. coffee lure puddle).
        /// Diverts the robot off its main patrol lane to investigate and clean for the given duration (seconds),
        /// opening the safe corridor for the glue. Does not break Tableau 1 when unused.
        /// </summary>
        public bool NotifyCleanableLure(Vector3 worldPos, float duration = 9.0f)
        {
            if (State == MagneticCleanerState.CaptureReset) return false;
            float dist = FlatDistance(transform.position, worldPos);
            if (maxLureAttractDistance > 0f && dist > maxLureAttractDistance) return false;

            ActiveLurePosition = new Vector3(worldPos.x, transform.position.y, worldPos.z);
            ActiveLureRemaining = Mathf.Clamp(duration, 1.0f, 30.0f);
            HasActiveLure = true;
            LastBlockReason = "flaque-leurre prioritaire";
            SetState(MagneticCleanerState.InvestigateLure);
            OnLureDiverted?.Invoke(ActiveLurePosition);
            return true;
        }

        /// <summary>
        /// Clears any active lure diversion and returns the robot to normal patrol.
        /// </summary>
        public void ClearLure()
        {
            HasActiveLure = false;
            ActiveLureRemaining = 0f;
            if (State == MagneticCleanerState.InvestigateLure || State == MagneticCleanerState.CleanLure)
            {
                LastBlockReason = string.Empty;
                SetState(MagneticCleanerState.Patrol);
            }
        }

        void TickInvestigateLure(float dt)
        {
            if (!HasActiveLure)
            {
                SetState(MagneticCleanerState.Patrol);
                return;
            }

            float dist = MoveOnFloorToward(ActiveLurePosition, lureInvestigationSpeed, dt);
            if (dist <= lureArriveDistance)
            {
                SetState(MagneticCleanerState.CleanLure);
            }
        }

        void TickCleanLure(float dt)
        {
            if (!HasActiveLure)
            {
                SetState(MagneticCleanerState.Patrol);
                return;
            }

            // Happy scrubbing spin/bob over the coffee puddle.
            transform.Rotate(0f, 55f * dt, 0f, Space.World);
            ActiveLureRemaining = Mathf.Max(0f, ActiveLureRemaining - dt);
            if (ActiveLureRemaining <= 0f)
            {
                Vector3 cleanedPos = ActiveLurePosition;
                HasActiveLure = false;
                LastBlockReason = string.Empty;
                OnLureCleaned?.Invoke(cleanedPos);
                SetState(MagneticCleanerState.Patrol);
            }
        }

        // ---------- Movement Helpers ----------

        float MoveOnFloorToward(Vector3 worldGoal, float speed, float dt)
        {
            Vector3 delta = worldGoal - transform.position;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist > 0.001f)
            {
                FaceFlat(worldGoal, dt);
                float step = Mathf.Min(speed * dt, dist);
                transform.position += delta.normalized * step;
            }
            return FlatDistance(transform.position, worldGoal);
        }

        void FaceFlat(Vector3 worldGoal, float dt)
        {
            Vector3 dir = worldGoal - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return;
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeedDeg * dt);
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // ---------- Visuals & Audio ----------

        void UpdateVisuals(float dt)
        {
            // Comic hop during alert / capture.
            if (visualRoot != null && visualRoot != transform)
            {
                float hop = 0f;
                if (State == MagneticCleanerState.ComicAlert)
                    hop = Mathf.Sin(Mathf.Clamp01(StateElapsed / Mathf.Max(0.05f, alertDurationSeconds)) * Mathf.PI) * 0.035f;
                else if (State == MagneticCleanerState.CaptureReset)
                    hop = Mathf.Sin(StateElapsed * 18f) * 0.012f;
                else if (State == MagneticCleanerState.CleanLure)
                    hop = Mathf.Abs(Mathf.Sin(StateElapsed * 10f)) * 0.010f;
                visualRoot.localPosition = visualBaseLocalPos + new Vector3(0f, hop, 0f);
            }

            // Status lamp color & blink.
            Color lampColor = ColorPatrol;
            float emissionMul = 1.2f;
            switch (State)
            {
                case MagneticCleanerState.ComicAlert:
                case MagneticCleanerState.Pursuit:
                    lampColor = ColorAlert;
                    emissionMul = Mathf.Sin(StateElapsed * 20f) > 0f ? 2.4f : 0.6f;
                    break;
                case MagneticCleanerState.SuctionTelegraph:
                    lampColor = ColorSuction;
                    emissionMul = Mathf.Sin(StateElapsed * 28f) > 0f ? 3.2f : 0.3f;
                    break;
                case MagneticCleanerState.SuctionPull:
                    lampColor = ColorSuction;
                    emissionMul = 3.5f;
                    break;
                case MagneticCleanerState.CaptureReset:
                    lampColor = ColorAlert;
                    emissionMul = 2.0f;
                    break;
                case MagneticCleanerState.InvestigateLure:
                case MagneticCleanerState.CleanLure:
                    lampColor = ColorLureClean;
                    emissionMul = 1.6f + 0.6f * Mathf.Abs(Mathf.Sin(StateElapsed * 8f));
                    break;
                default:
                    lampColor = string.IsNullOrEmpty(LastBlockReason) ? ColorPatrol : ColorSafeIgnore;
                    break;
            }
            ApplyColor(lampMatInstance, lampColor, emissionMul);

            // Magnetic suction cone telegraphing.
            if (suctionConeRenderer != null)
            {
                bool showCone = State == MagneticCleanerState.SuctionTelegraph
                             || State == MagneticCleanerState.SuctionPull
                             || State == MagneticCleanerState.Pursuit;
                suctionConeRenderer.enabled = showCone;
                if (showCone && coneMatInstance != null)
                {
                    float alpha = State == MagneticCleanerState.SuctionPull
                        ? 0.42f + 0.12f * Mathf.Sin(StateElapsed * 24f)
                        : (State == MagneticCleanerState.SuctionTelegraph
                            ? 0.18f + 0.18f * Mathf.Abs(Mathf.Sin(StateElapsed * 16f))
                            : 0.10f);
                    Color coneColor = State == MagneticCleanerState.SuctionPull
                        ? new Color(0.98f, 0.34f, 0.14f, alpha)
                        : new Color(1.00f, 0.72f, 0.18f, alpha);
                    ApplyColor(coneMatInstance, coneColor, State == MagneticCleanerState.SuctionPull ? 1.8f : 0.9f);
                }
            }
        }

        void UpdateAudio()
        {
            if (humAudioSource != null)
            {
                humAudioSource.pitch = State == MagneticCleanerState.Pursuit ? 1.25f : 1.0f;
                if (!humAudioSource.isPlaying && humAudioSource.clip != null) humAudioSource.Play();
            }

            if (suctionAudioSource != null && suctionAudioSource.clip != null)
            {
                bool activeSuction = State == MagneticCleanerState.SuctionTelegraph
                                  || State == MagneticCleanerState.SuctionPull
                                  || State == MagneticCleanerState.CleanLure;
                if (activeSuction)
                {
                    suctionAudioSource.pitch = State == MagneticCleanerState.SuctionPull ? 1.2f : 0.85f;
                    suctionAudioSource.volume = State == MagneticCleanerState.SuctionPull ? 0.55f : 0.25f;
                    if (!suctionAudioSource.isPlaying) suctionAudioSource.Play();
                }
                else if (suctionAudioSource.isPlaying)
                {
                    suctionAudioSource.Stop();
                }
            }
        }

        static void ApplyColor(Material mat, Color color, float emissionMul)
        {
            if (mat == null) return;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, color);
            if (mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, color * emissionMul);
            }
        }

        static AudioClip BuildToneClip(string clipName, float startHz, float endHz, float seconds)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * seconds));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float hz = Mathf.Lerp(startHz, endHz, t);
                float env = Mathf.Sin(t * Mathf.PI);
                phase += 2f * Mathf.PI * hz / sampleRate;
                data[i] = Mathf.Sin(phase) * env * 0.35f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.72f, 0.18f, 0.45f);
            Gizmos.DrawWireSphere(transform.position, senseRadius);

            Gizmos.color = new Color(0.95f, 0.28f, 0.12f, 0.8f);
            Vector3 left = Quaternion.Euler(0f, -suctionConeHalfAngleDeg, 0f) * transform.forward * suctionReach;
            Vector3 right = Quaternion.Euler(0f, suctionConeHalfAngleDeg, 0f) * transform.forward * suctionReach;
            Gizmos.DrawLine(transform.position, transform.position + left);
            Gizmos.DrawLine(transform.position, transform.position + right);
            Gizmos.DrawLine(transform.position + left, transform.position + right);
        }
    }
}
