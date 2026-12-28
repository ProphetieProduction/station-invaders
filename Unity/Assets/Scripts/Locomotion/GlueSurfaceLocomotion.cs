using System;
using UnityEngine;
using Unity.XR.CoreUtils;
using StationInvaders.Morphing;

namespace StationInvaders.Locomotion
{
    public enum GlueLocomotionState { Attached, Flying, Reattaching }

    /// <summary>
    /// Locomotion of the 6 cm glue.
    /// Attached: slow, smooth crawl stuck to floors, walls and ceilings (360° adhesion). Concave edges
    /// (floor to wall) are climbed when the glue pushes into them; convex edges (over a rim) are wrapped.
    /// Flying: dynamic throw across the nave. Hold to charge (hop 0.6 m/s up to great 4.5 m/s), release to launch
    /// along the aim; the glue flies and re-sticks to the first surface it touches.
    /// This transform is the glue body frame: +Y = surface normal (away from the surface), +Z = heading.
    /// The XR Origin is a child placed so the eyes sit about 5 cm above the surface.
    /// </summary>
    public class GlueSurfaceLocomotion : MonoBehaviour
    {
        [Header("Glue size")]
        [Tooltip("Collision radius of the glue body (m). The glue is about 6 cm wide.")]
        public float bodyRadius = 0.025f;
        [Tooltip("Distance from the body centre to the surface when attached (m).")]
        public float rideHeight = 0.024f;

        [Header("Crawl (level design section 11: about 0.15 m/s cruise)")]
        public float crawlSpeed = 0.15f;
        [Tooltip("Acceleration and deceleration of the crawl (m/s squared). Low means soft starts and stops.")]
        public float crawlAcceleration = 0.35f;
        [Tooltip("Speed multiplier while crawling. The coffee boost belongs to another task; left at 1.")]
        public float speedMultiplier = 1f;

        [Header("Throws (level design section 11)")]
        public float hopSpeed = 0.6f;
        public float greatThrowSpeed = 4.5f;
        [Tooltip("Gravity (m/s squared). Tuned so a great throw at 45 degrees covers about 8.5 m (design: 7 to 10 m).")]
        public float gravity = 2.4f;
        [Tooltip("Minimum seconds in flight before the glue can stick again.")]
        public float minFlightSeconds = 0.15f;
        [Tooltip("Minimum part of the surface normal kept in a launch, so a throw always leaves the surface.")]
        public float minLaunchNormal = 0.3f;
        public float maxFlightSeconds = 20f;

        [Header("Turning and comfort")]
        public bool snapTurn = true;
        public float snapAngle = 30f;
        [Tooltip("Duration (s) of a snap turn. The step is spread over a few frames with a comfort vignette, never one abrupt frame.")]
        public float snapDuration = 0.12f;
        [Tooltip("Smooth turn speed (deg/s) when snap turn is disabled.")]
        public float smoothTurnSpeed = 45f;
        [Tooltip("Maximum speed (deg/s) at which the body realigns to a new surface normal. Keeps the view from rotating abruptly.")]
        public float maxRealignSpeed = 75f;
        [Tooltip("Duration (s) of the soft blend when the glue sticks again after a flight.")]
        public float reattachBlendSeconds = 0.7f;

        [Header("Surfaces")]
        public LayerMask surfaceMask = ~0;
        [Tooltip("How far ahead of the body (m) the glue looks for a wall to climb.")]
        public float wallProbeDistance = 0.02f;

        [Header("References")]
        public Transform xrOrigin;
        public Camera viewCamera;
        [Tooltip("Eye height above the surface (m); design: 4 to 6 cm.")]
        public float eyeHeight = 0.05f;

        public GlueLocomotionState State { get; private set; }
        public Vector3 SurfaceNormal { get { return normal; } }
        public Vector3 Heading { get { return heading; } }
        public Vector3 Velocity { get; private set; }
        public float Charge01 { get; private set; }
        public bool IsCharging { get; private set; }
        public int AttachCount { get; private set; }
        public int ThrowCount { get; private set; }
        public float LastThrowSpeed { get; private set; }
        public Vector3 LastAttachNormal { get; private set; }
        /// <summary>Largest body rotation speed (deg/s) outside snap turns, measured since start.</summary>
        public float MaxRealignSpeedSeen { get; private set; }
        public bool SnapInProgress { get { return snapRemaining != 0f; } }
        public string LastEvent { get; private set; }
        public float LastLandingImpactSpeed { get; private set; }
        /// <summary>Raised on zero-bounce landing: (surfacePoint, surfaceNormal, normalImpactSpeed).</summary>
        public event Action<Vector3, Vector3, float> Landed;
        /// <summary>Raised on throw or Lone Echo grab push-off: (launchDirection, launchSpeed).</summary>
        public event Action<Vector3, float> Launched;

        GlueLocomotionInput input;
        GlueMorphController morph;
        Vector3 normal = Vector3.up;
        Vector3 heading = Vector3.forward;
        Vector3 crawlVelocity;
        Quaternion bodyRotation = Quaternion.identity;
        Quaternion reattachFrom = Quaternion.identity;
        float reattachTimer;
        float flightTimer;
        float ignoreStickTimer;
        float snapRemaining;
        float snapRate;
        readonly RaycastHit[] hits = new RaycastHit[24];
        Collider[] ownColliders;

        float CastRadius { get { return bodyRadius * 0.8f; } }

        void Awake()
        {
            input = GetComponent<GlueLocomotionInput>();
            morph = GetComponent<GlueMorphController>();
            ownColliders = GetComponentsInChildren<Collider>(true);
            if (viewCamera == null) viewCamera = Camera.main;
            normal = transform.up;
            heading = Vector3.ProjectOnPlane(transform.forward, normal);
            if (heading.sqrMagnitude < 1e-4f) heading = Vector3.ProjectOnPlane(Vector3.forward, normal);
            if (heading.sqrMagnitude < 1e-4f) heading = Vector3.right;
            heading.Normalize();
            bodyRotation = Quaternion.LookRotation(heading, normal);
            transform.rotation = bodyRotation;
            State = GlueLocomotionState.Attached;
            LastEvent = "start";
            // First-person view at the eyes of the glue: its own body and eyes are not drawn (they would fill the view), but still cast shadows.
            foreach (var rend in GetComponentsInChildren<MeshRenderer>(true))
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        void Start()
        {
            if (viewCamera != null) viewCamera.nearClipPlane = 0.005f;
            if (xrOrigin != null)
            {
                var origin = xrOrigin.GetComponent<XROrigin>();
                if (origin != null) origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            }
            StickToSurface(true);
            PlaceRig();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var it = input.Current;

            HandleTurning(it, dt);

            switch (State)
            {
                case GlueLocomotionState.Attached:
                    UpdateAttached(it, dt);
                    break;
                case GlueLocomotionState.Flying:
                    UpdateFlying(dt);
                    break;
                case GlueLocomotionState.Reattaching:
                    UpdateReattaching(it, dt);
                    break;
            }

            ApplyBodyRotation(dt);
            PlaceRig();
        }

        // ------------------------------------------------------------------ turning

        void HandleTurning(GlueLocomotionInput.Intent it, float dt)
        {
            if (!it.fromXR)
            {
                float mouseYaw = input.ConsumeDesktopYaw();
                if (Mathf.Abs(mouseYaw) > 0.0001f && State != GlueLocomotionState.Flying) RotateHeading(mouseYaw);
            }
            if (State == GlueLocomotionState.Flying) return; // no artificial rotation while flying

            if (snapTurn)
            {
                if (it.snapLeft) StartSnap(-snapAngle);
                if (it.snapRight) StartSnap(snapAngle);
            }
            else
            {
                float axis = it.fromXR ? it.turn : 0f;
                if (!it.fromXR)
                {
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    if (kb != null)
                    {
                        if (kb.qKey.isPressed) axis -= 1f;
                        if (kb.eKey.isPressed) axis += 1f;
                    }
                }
                if (Mathf.Abs(axis) > 0.01f) RotateHeading(axis * smoothTurnSpeed * dt);
            }

            if (it.recenter && viewCamera != null)
            {
                Vector3 f = Vector3.ProjectOnPlane(viewCamera.transform.forward, normal);
                if (f.sqrMagnitude > 1e-4f) heading = f.normalized;
            }
        }

        void StartSnap(float degrees)
        {
            snapRemaining += degrees;
            snapRate = Mathf.Abs(snapAngle) / Mathf.Max(0.02f, snapDuration);
            LastEvent = "snap";
        }

        void RotateHeading(float degrees)
        {
            heading = Quaternion.AngleAxis(degrees, normal) * heading;
            Vector3 h = Vector3.ProjectOnPlane(heading, normal);
            if (h.sqrMagnitude > 1e-6f) heading = h.normalized;
        }

        // ------------------------------------------------------------------ attached

        void UpdateAttached(GlueLocomotionInput.Intent it, float dt)
        {
            if (it.throwHeld)
            {
                IsCharging = true;
                Charge01 = it.throwCharge01;
            }
            if (it.throwReleased)
            {
                IsCharging = false;
                float speed = Mathf.Lerp(hopSpeed, greatThrowSpeed, it.throwCharge01);
                Charge01 = 0f;
                Launch(it.aimDirection, speed);
                return;
            }
            if (!it.throwHeld) { IsCharging = false; Charge01 = 0f; }

            Crawl(it.move, dt);
        }

        void Crawl(Vector2 move, float dt)
        {
            Vector3 viewF = viewCamera != null ? viewCamera.transform.forward : heading;
            Vector3 fwd = Vector3.ProjectOnPlane(viewF, normal);
            if (fwd.sqrMagnitude < 0.04f) fwd = Vector3.ProjectOnPlane(heading, normal);
            if (fwd.sqrMagnitude < 1e-6f) fwd = heading;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(normal, fwd).normalized;

            if (IsCharging) move *= 0.35f;
            Vector3 desired = fwd * move.y + right * move.x;
            if (desired.sqrMagnitude > 1f) desired.Normalize();
            desired *= crawlSpeed * speedMultiplier;

            crawlVelocity = Vector3.MoveTowards(crawlVelocity, desired, crawlAcceleration * dt);
            crawlVelocity = Vector3.ProjectOnPlane(crawlVelocity, normal);
            Velocity = crawlVelocity;

            Vector3 step = crawlVelocity * dt;
            if (step.sqrMagnitude > 1e-12f) MoveOnSurface(step);
            else StickToSurface(false);
        }

        void MoveOnSurface(Vector3 step)
        {
            Vector3 dir = step.normalized;
            float dist = step.magnitude;
            Vector3 centre = transform.position;

            // Concave edge: something in front that faces us like a wall.
            RaycastHit wall;
            if (Cast(centre + normal * 0.002f, dir, dist + wallProbeDistance, out wall))
            {
                float slope = Vector3.Angle(wall.normal, normal);
                if (slope > 50f && Vector3.Dot(wall.normal, -dir) > 0.3f)
                {
                    transform.position = centre + dir * Mathf.Max(0f, wall.distance - 0.001f);
                    Vector3 oldNormal = normal;
                    normal = wall.normal.normalized;
                    // Climbing: continue in the direction of the old normal (up the wall when coming from the floor).
                    Vector3 h = Vector3.ProjectOnPlane(oldNormal, normal);
                    if (h.sqrMagnitude < 1e-4f) h = Vector3.ProjectOnPlane(heading, normal);
                    heading = h.normalized;
                    crawlVelocity = heading * crawlVelocity.magnitude;
                    StickToSurface(false);
                    LastEvent = "climb";
                    return;
                }
            }

            // Low-overhead clearance check (e.g. 3.8 cm IVA floor handrail: blocks 6 cm rest glue, allows 2 cm flattened glue).
            float bodyHeight = morph != null ? morph.CurrentHeight : (bodyRadius * 2f);
            float crownOffset = Mathf.Max(0.005f, bodyHeight - rideHeight);
            RaycastHit lowOverhead;
            if (Physics.Raycast(centre + normal * crownOffset, dir, out lowOverhead, dist + bodyRadius * 0.65f, surfaceMask, QueryTriggerInteraction.Ignore)
                && lowOverhead.collider != null && !IsOwn(lowOverhead.collider))
            {
                crawlVelocity = Vector3.zero;
                LastEvent = "blocked-low-clearance";
                return;
            }

            transform.position = centre + step;

            if (!StickToSurface(false))
            {
                if (!TryWrapConvexEdge(dir))
                {
                    BeginFlight(crawlVelocity);
                    LastEvent = "left-surface";
                }
            }
        }

        /// <summary>Finds the surface below the body along -normal and snaps the centre to ride height.</summary>
        bool StickToSurface(bool initial)
        {
            RaycastHit hit;
            float lift = CastRadius + 0.01f;
            Vector3 origin = transform.position + normal * lift;
            float maxDist = lift + (initial ? 3f : 0.035f);
            if (!Cast(origin, -normal, maxDist, out hit)) return false;
            if (hit.distance <= 0f) return false;
            float gap = hit.distance - lift; // distance from centre to surface
            if (!initial && Mathf.Abs(gap - rideHeight) > 0.04f) return false;

            float slope = Vector3.Angle(hit.normal, normal);
            if (initial)
            {
                normal = hit.normal.normalized;
            }
            else if (slope > 1f && slope < 50f)
            {
                // Gentle slope or curved surface: follow it.
                normal = hit.normal.normalized;
            }
            else if (slope >= 50f)
            {
                return false;
            }
            Vector3 h = Vector3.ProjectOnPlane(heading, normal);
            if (h.sqrMagnitude > 1e-6f) heading = h.normalized;
            transform.position = hit.point + normal * rideHeight;
            return true;
        }

        bool TryWrapConvexEdge(Vector3 dir)
        {
            // Past the edge: from beyond and below it, look back toward the side face.
            Vector3 oldNormal = normal;
            float reach = rideHeight + bodyRadius + 0.03f;
            Vector3 probe = transform.position + dir * (bodyRadius * 0.6f) - oldNormal * reach + dir * 0.03f;
            RaycastHit hit;
            if (Cast(probe, -dir, bodyRadius + 0.08f, out hit) && hit.distance > 0f)
            {
                Vector3 n = hit.normal.normalized;
                if (Vector3.Dot(n, dir) < 0.3f) return false;
                normal = n;
                Vector3 h = Vector3.ProjectOnPlane(-oldNormal, n);
                if (h.sqrMagnitude < 1e-4f) h = Vector3.ProjectOnPlane(dir, n);
                heading = h.normalized;
                transform.position = hit.point + n * rideHeight;
                crawlVelocity = heading * crawlVelocity.magnitude;
                LastEvent = "wrap";
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ flight

        void Launch(Vector3 aim, float speed)
        {
            Vector3 dir = aim.sqrMagnitude > 1e-4f ? aim.normalized : (viewCamera != null ? viewCamera.transform.forward : heading);
            float along = Vector3.Dot(dir, normal);
            if (along < minLaunchNormal) dir = (dir + normal * (minLaunchNormal - along)).normalized;
            transform.position += normal * 0.012f;
            BeginFlight(dir * speed);
            ThrowCount++;
            LastThrowSpeed = speed;
            LastEvent = "throw";
            Launched?.Invoke(dir, speed);
        }

        /// <summary>
        /// Lone Echo grab-and-push launch from a handrail (e.g. H21) or station surface.
        /// Respects VR comfort speed limits and feeds into the zero-bounce viscoelastic landing.
        /// </summary>
        public void LaunchFromGrab(Vector3 worldVelocity, Vector3 surfaceNormalOverride)
        {
            float speed = worldVelocity.magnitude;
            if (speed < 0.05f) return;
            Vector3 dir = worldVelocity / speed;
            Vector3 pushNormal = surfaceNormalOverride.sqrMagnitude > 1e-4f ? surfaceNormalOverride.normalized : normal;
            transform.position += pushNormal * 0.012f;
            BeginFlight(dir * speed);
            ThrowCount++;
            LastThrowSpeed = speed;
            LastEvent = "grab-launch";
            Launched?.Invoke(dir, speed);
        }

        void BeginFlight(Vector3 v)
        {
            State = GlueLocomotionState.Flying;
            Velocity = v;
            crawlVelocity = Vector3.zero;
            flightTimer = 0f;
            ignoreStickTimer = minFlightSeconds;
            IsCharging = false;
        }

        void UpdateFlying(float dt)
        {
            flightTimer += dt;
            ignoreStickTimer -= dt;
            Velocity += Vector3.down * gravity * dt;
            Vector3 step = Velocity * dt;
            float dist = step.magnitude;
            if (dist > 1e-7f)
            {
                Vector3 dir = step / dist;
                RaycastHit hit;
                // Sweep the body; the cast starts slightly behind to avoid missing contacts.
                if (ignoreStickTimer <= 0f && Cast(transform.position - dir * 0.001f, dir, dist + 0.001f + (rideHeight - CastRadius), out hit) && hit.distance > 0f)
                {
                    float gap = rideHeight - CastRadius;
                    transform.position += dir * Mathf.Max(0f, hit.distance - 0.001f - gap);
                    AttachTo(hit.normal, hit.point, Velocity);
                    return;
                }
                transform.position += step;
            }
            if (flightTimer > maxFlightSeconds)
            {
                RaycastHit hit;
                if (Physics.Raycast(transform.position, Vector3.down, out hit, 100f, surfaceMask, QueryTriggerInteraction.Ignore))
                {
                    AttachTo(hit.normal, hit.point, Vector3.zero);
                }
            }
        }

        void AttachTo(Vector3 newNormal, Vector3 surfacePoint, Vector3 incoming)
        {
            newNormal.Normalize();
            Vector3 h = Vector3.ProjectOnPlane(incoming, newNormal);
            if (h.sqrMagnitude < 1e-4f && viewCamera != null) h = Vector3.ProjectOnPlane(viewCamera.transform.forward, newNormal);
            if (h.sqrMagnitude < 1e-4f) h = Vector3.ProjectOnPlane(heading, newNormal);
            if (h.sqrMagnitude < 1e-4f) h = Vector3.Cross(newNormal, Vector3.right);
            normal = newNormal;
            heading = h.normalized;
            transform.position = surfacePoint + normal * rideHeight;
            Velocity = Vector3.zero;
            crawlVelocity = Vector3.zero;
            State = GlueLocomotionState.Reattaching;
            reattachTimer = 0f;
            reattachFrom = bodyRotation;
            float normalImpact = Mathf.Abs(Vector3.Dot(incoming, normal));
            LastLandingImpactSpeed = normalImpact;
            AttachCount++;
            LastAttachNormal = normal;
            LastEvent = "attach";
            Landed?.Invoke(surfacePoint, normal, normalImpact);
        }

        void UpdateReattaching(GlueLocomotionInput.Intent it, float dt)
        {
            reattachTimer += dt;
            // Throws are ignored during the soft landing blend; crawling is allowed.
            Crawl(it.move, dt);
            if (State == GlueLocomotionState.Flying) return;
            State = reattachTimer >= reattachBlendSeconds ? GlueLocomotionState.Attached : GlueLocomotionState.Reattaching;
        }

        // ------------------------------------------------------------------ orientation and rig

        void ApplyBodyRotation(float dt)
        {
            Quaternion before = bodyRotation;

            // Snap turn: rotate the heading around the glue's own up (the surface normal), spread over snapDuration.
            bool snapping = false;
            if (snapRemaining != 0f)
            {
                float d = Mathf.Sign(snapRemaining) * Mathf.Min(Mathf.Abs(snapRemaining), snapRate * dt);
                snapRemaining -= d;
                if (Mathf.Abs(snapRemaining) < 0.01f) snapRemaining = 0f;
                RotateHeading(d);
                snapping = true;
            }

            Vector3 h = Vector3.ProjectOnPlane(heading, normal);
            if (h.sqrMagnitude < 1e-6f) h = Vector3.ProjectOnPlane(bodyRotation * Vector3.forward, normal);
            if (h.sqrMagnitude < 1e-6f) h = Vector3.Cross(normal, Vector3.right);
            heading = h.normalized;
            Quaternion target = Quaternion.LookRotation(heading, normal);

            if (State == GlueLocomotionState.Flying)
            {
                // Keep the orientation from take-off; the camera is not rotated by the locomotion in flight.
                target = bodyRotation;
            }
            else if (State == GlueLocomotionState.Reattaching)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(reattachTimer / Mathf.Max(0.01f, reattachBlendSeconds)));
                // Blend the up axis progressively from the flight orientation to the new surface frame.
                Quaternion blended = Quaternion.Slerp(reattachFrom, target, t);
                target = blended;
            }

            // Everything except snap turns (player initiated, spread over snapDuration) is capped,
            // including heading changes, so the view never rotates abruptly.
            float maxStep = snapping ? snapRate * dt + 0.01f : maxRealignSpeed * dt;
            bodyRotation = Quaternion.RotateTowards(bodyRotation, target, maxStep);

            // Quaternion.RotateTowards can overshoot its limit by a small fraction of a degree; enforce the cap exactly.
            if (!snapping)
            {
                float allowed = maxRealignSpeed * dt;
                float movedNow = Quaternion.Angle(before, bodyRotation);
                if (movedNow > allowed && movedNow > 1e-5f)
                    bodyRotation = Quaternion.Slerp(before, bodyRotation, allowed / movedNow);
            }

            float ang = dt > 0f ? Quaternion.Angle(before, bodyRotation) / dt : 0f;
            if (!snapping && ang > MaxRealignSpeedSeen) MaxRealignSpeedSeen = ang;
            transform.rotation = bodyRotation;
        }

        void PlaceRig()
        {
            if (xrOrigin == null) return;
            xrOrigin.localPosition = new Vector3(0f, eyeHeight - rideHeight, 0f);
            xrOrigin.localRotation = Quaternion.identity;
        }

        // ------------------------------------------------------------------ queries

        bool IsOwn(Collider c)
        {
            if (c.transform == transform || c.transform.IsChildOf(transform)) return true;
            return false;
        }

        bool Cast(Vector3 origin, Vector3 dir, float dist, out RaycastHit best)
        {
            best = default(RaycastHit);
            int n = Physics.SphereCastNonAlloc(origin, CastRadius, dir, hits, dist, surfaceMask, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || IsOwn(hit.collider)) continue;
                if (hit.distance <= 0f) continue;
                if (hit.distance < bestDist) { bestDist = hit.distance; best = hit; found = true; }
            }
            return found;
        }

        /// <summary>Test helper: put the glue on a surface.</summary>
        public void ResetTo(Vector3 surfacePoint, Vector3 surfaceNormal, Vector3 newHeading)
        {
            normal = surfaceNormal.normalized;
            heading = Vector3.ProjectOnPlane(newHeading, normal).normalized;
            transform.position = surfacePoint + normal * rideHeight;
            bodyRotation = Quaternion.LookRotation(heading, normal);
            transform.rotation = bodyRotation;
            State = GlueLocomotionState.Attached;
            Velocity = crawlVelocity = Vector3.zero;
            snapRemaining = 0f;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, bodyRadius);
        }
    }
}
