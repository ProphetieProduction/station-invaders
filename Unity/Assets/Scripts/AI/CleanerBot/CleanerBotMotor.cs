using UnityEngine;

namespace StationInvaders.CleanerBot
{
    /// <summary>
    /// Magnetic surface motor of the cleaner robot (T-000821).
    /// The robot stays glued to the surface under it (floor, wall, catwalk, vault) and keeps its up
    /// along the surface normal. It drives toward a goal on the same surface, or toward the edge where
    /// the goal surface meets the current one, then turns onto the new surface (floor to wall, wall to floor).
    /// Kinematic: no Rigidbody, a few raycasts per frame (PICO budget: 1 or 2 robots).
    /// </summary>
    public class CleanerBotMotor : MonoBehaviour
    {
        [Tooltip("Layers considered as magnetic surfaces.")]
        public LayerMask surfaceMask = ~0;
        [Tooltip("Distance kept between the robot pivot (underside) and the surface (m).")]
        public float rideHeight = 0.002f;
        [Tooltip("Turn speed while driving (degrees per second).")]
        public float turnSpeed = 200f;
        [Tooltip("Distance in front of the robot at which a wall or edge is probed (m).")]
        public float frontProbe = 0.24f;
        [Tooltip("Speed of the turn onto another surface (degrees per second).")]
        public float transitionTurnSpeed = 160f;

        public Vector3 SurfaceNormal { get; private set; }
        public Vector3 Heading { get; private set; }
        public bool IsTransitioning { get; private set; }
        public int SurfaceChanges { get; private set; }
        public float DistanceTravelled { get; private set; }

        bool initialised;
        bool transitioning;
        Vector3 transFromNormal, transToNormal, transPivot, transAxis, transHeadingTarget;
        float transAngle, transDone;
        float transRide;

        void Awake() { EnsureInit(); }

        void EnsureInit()
        {
            if (initialised) return;
            initialised = true;
            SurfaceNormal = transform.up;
            Heading = Vector3.ProjectOnPlane(transform.forward, SurfaceNormal);
            if (Heading.sqrMagnitude < 1e-6f) Heading = Vector3.ProjectOnPlane(Vector3.forward, SurfaceNormal);
            if (Heading.sqrMagnitude < 1e-6f) Heading = Vector3.Cross(SurfaceNormal, Vector3.right);
            Heading.Normalize();
        }

        /// <summary>Places the robot on a surface point with a heading.</summary>
        public void ResetTo(Vector3 surfacePoint, Vector3 normal, Vector3 heading)
        {
            EnsureInit();
            transitioning = false;
            IsTransitioning = false;
            SurfaceNormal = normal.normalized;
            Heading = Vector3.ProjectOnPlane(heading, SurfaceNormal).normalized;
            if (Heading.sqrMagnitude < 1e-6f) Heading = Vector3.Cross(SurfaceNormal, Vector3.right).normalized;
            transform.position = surfacePoint + SurfaceNormal * rideHeight;
            ApplyRotation();
        }

        bool Cast(Vector3 origin, Vector3 dir, float dist, out RaycastHit best)
        {
            best = default(RaycastHit);
            var hits = Physics.RaycastAll(origin, dir, dist, surfaceMask, QueryTriggerInteraction.Ignore);
            float bd = float.MaxValue;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < bd) { bd = h.distance; best = h; found = true; }
            }
            return found;
        }

        /// <summary>Turns the heading toward a direction on the current surface.</summary>
        public void Face(Vector3 worldDirection, float dt)
        {
            EnsureInit();
            if (transitioning) return;
            Vector3 d = Vector3.ProjectOnPlane(worldDirection, SurfaceNormal);
            if (d.sqrMagnitude < 1e-6f) return;
            Heading = Vector3.RotateTowards(Heading, d.normalized, turnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
            ApplyRotation();
        }

        /// <summary>
        /// Drives toward goal (a point on goalNormal's surface). Returns the remaining distance to the goal.
        /// </summary>
        public float DriveToward(Vector3 goal, Vector3 goalNormal, float speed, float dt)
        {
            EnsureInit();
            if (transitioning)
            {
                StepTransition(dt);
                return Vector3.Distance(transform.position, goal);
            }

            bool sameSurface = Vector3.Angle(SurfaceNormal, goalNormal) < 30f
                && Mathf.Abs(Vector3.Dot(goal - transform.position, SurfaceNormal)) < 0.15f;

            Vector3 aim;
            if (sameSurface) aim = goal;
            else
            {
                // Go to the edge: the goal projected onto the current surface plane.
                float h = Vector3.Dot(goal - transform.position, SurfaceNormal);
                aim = goal - SurfaceNormal * h;
                Vector3 toEdge = Vector3.ProjectOnPlane(aim - transform.position, SurfaceNormal);
                if (toEdge.magnitude < 0.03f)
                {
                    // At the edge line but the new surface was not met: push toward the goal side.
                    Vector3 side = Vector3.ProjectOnPlane(goal - transform.position, SurfaceNormal);
                    if (side.sqrMagnitude < 1e-6f) side = Heading;
                    aim = transform.position + side.normalized * 0.1f;
                }
            }

            Vector3 dir = Vector3.ProjectOnPlane(aim - transform.position, SurfaceNormal);
            if (dir.sqrMagnitude > 1e-6f)
                Heading = Vector3.RotateTowards(Heading, dir.normalized, turnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
            Heading = Vector3.ProjectOnPlane(Heading, SurfaceNormal).normalized;

            float step = speed * dt;
            if (sameSurface)
            {
                float d = dir.magnitude;
                if (d < step) step = d;
            }

            // Probe ahead for another surface (a wall, or the floor at the bottom of a wall).
            RaycastHit front;
            Vector3 frontOrigin = transform.position + SurfaceNormal * 0.03f + Heading * 0.02f;
            if (step > 0f && Cast(frontOrigin, Heading, frontProbe - 0.02f + step, out front))
            {
                float angle = Vector3.Angle(front.normal, SurfaceNormal);
                if (angle > 35f && angle < 150f)
                {
                    float gap = front.distance - 0.0f;
                    if (gap <= 0.21f + step)
                    {
                        bool goalOnHit = Vector3.Angle(front.normal, goalNormal) < 30f;
                        bool goalBeyond = Vector3.Dot(goal - front.point, SurfaceNormal) > 0.05f || Vector3.Dot(goal - front.point, SurfaceNormal) < -0.05f;
                        if (!sameSurface && (goalOnHit || goalBeyond))
                        {
                            BeginTransition(front.normal, front.point);
                            StepTransition(dt);
                            return Vector3.Distance(transform.position, goal);
                        }
                        // Obstacle that is not on the way to the goal surface: stop before it.
                        step = Mathf.Max(0f, front.distance - 0.21f);
                    }
                }
            }

            Vector3 before = transform.position;
            transform.position += Heading * step;
            Stick();
            DistanceTravelled += Vector3.Distance(before, transform.position);
            ApplyRotation();
            return Vector3.Distance(transform.position, goal);
        }

        void Stick()
        {
            RaycastHit hit;
            Vector3 origin = transform.position + SurfaceNormal * 0.08f;
            if (Cast(origin, -SurfaceNormal, 0.2f, out hit))
            {
                if (Vector3.Angle(hit.normal, SurfaceNormal) < 40f)
                    SurfaceNormal = hit.normal.normalized;
                transform.position = hit.point + SurfaceNormal * rideHeight;
                return;
            }
            // Lost the surface: look around for any surface close by.
            Vector3[] dirs = { -SurfaceNormal, Heading, -Heading, Vector3.Cross(SurfaceNormal, Heading), -Vector3.Cross(SurfaceNormal, Heading) };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (Cast(transform.position + SurfaceNormal * 0.02f, dirs[i], 0.3f, out hit))
                {
                    SurfaceNormal = hit.normal.normalized;
                    Heading = Vector3.ProjectOnPlane(Heading, SurfaceNormal).normalized;
                    transform.position = hit.point + SurfaceNormal * rideHeight;
                    return;
                }
            }
        }

        void BeginTransition(Vector3 newNormal, Vector3 contactPoint)
        {
            transFromNormal = SurfaceNormal;
            transToNormal = newNormal.normalized;
            transRide = rideHeight;
            // Pivot: the edge line, at the contact point, offset so the robot underside clears both surfaces.
            transPivot = contactPoint + transFromNormal * transRide;
            // Keep the position continuous: pivot is the current position projected.
            transPivot = transform.position;
            transAngle = Vector3.Angle(transFromNormal, transToNormal);
            transAxis = Vector3.Cross(transFromNormal, transToNormal).normalized;
            if (transAxis.sqrMagnitude < 1e-6f) transAxis = Vector3.Cross(transFromNormal, Heading).normalized;
            Vector3 h = Vector3.ProjectOnPlane(Heading, transToNormal);
            // Climbing: the old heading points into the new surface, so continue along the old normal.
            if (Vector3.Dot(Heading, transToNormal) < -0.3f) h = Vector3.ProjectOnPlane(transFromNormal, transToNormal);
            // Descending: the old heading points into the floor, continue away along the old normal reversed.
            else if (Vector3.Dot(Heading, transToNormal) > 0.3f && h.magnitude < 0.5f) h = Vector3.ProjectOnPlane(-transFromNormal, transToNormal);
            if (h.sqrMagnitude < 1e-6f) h = Vector3.ProjectOnPlane(Heading, transToNormal);
            transHeadingTarget = h.normalized;
            transDone = 0f;
            transitioning = true;
            IsTransitioning = true;
        }

        void StepTransition(float dt)
        {
            float rate = transAngle > 0.01f ? transitionTurnSpeed / transAngle : 1f;
            transDone = Mathf.Min(1f, transDone + rate * dt);
            float a = transAngle * transDone;
            Quaternion q = Quaternion.AngleAxis(a, transAxis);
            SurfaceNormal = (q * transFromNormal).normalized;
            Vector3 h = Vector3.Slerp(Heading, transHeadingTarget, transDone);
            h = Vector3.ProjectOnPlane(h, SurfaceNormal);
            if (h.sqrMagnitude > 1e-6f) Heading = h.normalized;
            transform.position = transPivot;
            ApplyRotation();
            if (transDone >= 1f)
            {
                transitioning = false;
                IsTransitioning = false;
                SurfaceNormal = transToNormal;
                Heading = Vector3.ProjectOnPlane(transHeadingTarget, SurfaceNormal).normalized;
                SurfaceChanges++;
                // Move a little onto the new surface, then stick.
                transform.position = transPivot + Heading * 0.06f;
                Stick();
                ApplyRotation();
            }
        }

        void ApplyRotation()
        {
            Vector3 h = Vector3.ProjectOnPlane(Heading, SurfaceNormal);
            if (h.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.LookRotation(h.normalized, SurfaceNormal);
        }
    }
}
