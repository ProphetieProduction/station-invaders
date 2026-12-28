using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using StationInvaders.Morphing;

namespace StationInvaders.Locomotion
{
    /// <summary>
    /// Lone Echo-style surface and handrail grab-and-push launcher for VR and desktop fallback.
    /// Lets the 6 cm glue grab nearby IVA handrails (such as H21 in Tableau 1) or station walls,
    /// anchor comfortably, and push off into a gentle arc that lands with a zero-bounce viscoelastic splat.
    /// </summary>
    [DisallowMultipleComponent]
    public class GlueLoneEchoGrabber : MonoBehaviour
    {
        [Header("Grab detection")]
        [Tooltip("Maximum reach from the glue body to grab a handrail or surface (m).")]
        public float grabReach = 0.16f;
        [Tooltip("Layers that can be grabbed for Lone Echo push-off.")]
        public LayerMask grabMask = ~0;

        [Header("Launch tuning (VR comfort + Tableau 1 H21 small launch)")]
        [Tooltip("Multiplier converting hand push-off speed to glue launch speed.")]
        public float pushVelocityGain = 1.35f;
        [Tooltip("Minimum push-off speed to detach and launch (m/s).")]
        public float minLaunchSpeed = 0.45f;
        [Tooltip("Comfort speed cap for Lone Echo push-offs (m/s).")]
        public float maxLaunchSpeed = 3.20f;
        [Tooltip("Default gentle launch speed for the Tableau 1 handrail H21 drop/push into a zero-bounce landing (m/s).")]
        public float h21SmallLaunchSpeed = 1.15f;
        [Tooltip("Upward loft component added to gentle handrail pushes so the arc reads clearly in VR.")]
        [Range(0f, 0.5f)] public float gentleArcLoft = 0.22f;

        [Header("References (auto-discovered if empty)")]
        public GlueSurfaceLocomotion locomotion;
        public GlueViscoelasticBody viscoelastic;
        public Camera viewCamera;

        public bool IsGrabbing { get; private set; }
        public Vector3 GrabAnchorWorld { get; private set; }
        public Vector3 GrabSurfaceNormal { get; private set; } = Vector3.up;
        public Collider GrabbedCollider { get; private set; }
        public float LastGrabLaunchSpeed { get; private set; }
        public int GrabLaunchCount { get; private set; }

        public event Action<Vector3, Collider> GrabStarted;
        public event Action<Vector3, float> GrabLaunched;

        InputAction leftGrip, rightGrip, leftHandPos, rightHandPos;
        bool activeHandIsRight = true;
        Vector3 prevHandLocalPos;
        Vector3 smoothedHandVelocity;
        bool hasPrevHandPos;
        bool desktopGrabHeld;

        void Awake()
        {
            if (locomotion == null) locomotion = GetComponent<GlueSurfaceLocomotion>();
            if (viscoelastic == null) viscoelastic = GetComponent<GlueViscoelasticBody>();
            if (viewCamera == null) viewCamera = Camera.main;

            leftGrip = new InputAction("LoneEchoLeftGrip", InputActionType.Button, "<XRController>{LeftHand}/gripPressed");
            rightGrip = new InputAction("LoneEchoRightGrip", InputActionType.Button, "<XRController>{RightHand}/gripPressed");
            leftHandPos = new InputAction("LoneEchoLeftPos", InputActionType.Value, "<XRController>{LeftHand}/devicePosition");
            rightHandPos = new InputAction("LoneEchoRightPos", InputActionType.Value, "<XRController>{RightHand}/devicePosition");
        }

        void OnEnable()
        {
            leftGrip.Enable(); rightGrip.Enable();
            leftHandPos.Enable(); rightHandPos.Enable();
        }

        void OnDisable()
        {
            leftGrip.Disable(); rightGrip.Disable();
            leftHandPos.Disable(); rightHandPos.Disable();
            IsGrabbing = false;
            GrabbedCollider = null;
        }

        void OnDestroy()
        {
            leftGrip.Dispose(); rightGrip.Dispose();
            leftHandPos.Dispose(); rightHandPos.Dispose();
        }

        void Update()
        {
            if (locomotion == null) return;
            if (viewCamera == null) viewCamera = Camera.main;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            bool xrActive = XRSettings.isDeviceActive && (leftGrip.activeControl != null || rightGrip.activeControl != null);
            if (xrActive)
            {
                TickXrGrab(dt);
            }
            else
            {
                TickDesktopFallback();
            }
        }

        void TickXrGrab(float dt)
        {
            bool rHeld = rightGrip.IsPressed();
            bool lHeld = leftGrip.IsPressed();

            if (!IsGrabbing)
            {
                if (rHeld || lHeld)
                {
                    activeHandIsRight = rHeld;
                    if (TryBeginGrab())
                    {
                        prevHandLocalPos = ReadActiveHandPosition();
                        smoothedHandVelocity = Vector3.zero;
                        hasPrevHandPos = true;
                    }
                }
                return;
            }

            Vector3 handPos = ReadActiveHandPosition();
            if (hasPrevHandPos)
            {
                Vector3 rawVel = (handPos - prevHandLocalPos) / dt;
                smoothedHandVelocity = Vector3.Lerp(smoothedHandVelocity, rawVel, 1f - Mathf.Exp(-dt * 18f));
            }
            prevHandLocalPos = handPos;
            hasPrevHandPos = true;

            bool stillHeld = activeHandIsRight ? rHeld : lHeld;
            if (!stillHeld)
            {
                // Lone Echo push-off: pulling/pushing hand backward relative to anchor propels the glue opposite to hand velocity.
                Transform frame = locomotion.xrOrigin != null ? locomotion.xrOrigin : transform;
                Vector3 worldHandVel = frame.TransformDirection(smoothedHandVelocity);
                Vector3 launchVel = ComputeLaunchVelocity(-worldHandVel * pushVelocityGain);
                ReleaseAndLaunch(launchVel);
            }
        }

        void TickDesktopFallback()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // E key: hold to grab nearby handrail/surface, release for a tuned H21 gentle Lone Echo push-off.
            bool held = kb.eKey.isPressed;
            if (!desktopGrabHeld && held)
            {
                if (TryBeginGrab()) desktopGrabHeld = true;
            }
            else if (desktopGrabHeld && !held)
            {
                desktopGrabHeld = false;
                Vector3 aim = viewCamera != null ? viewCamera.transform.forward : locomotion.Heading;
                Vector3 launchDir = (aim.normalized + GrabSurfaceNormal * gentleArcLoft).normalized;
                ReleaseAndLaunch(launchDir * h21SmallLaunchSpeed);
            }
        }

        Vector3 ReadActiveHandPosition()
        {
            return activeHandIsRight ? rightHandPos.ReadValue<Vector3>() : leftHandPos.ReadValue<Vector3>();
        }

        /// <summary>Attempts to grab the nearest surface or IVA handrail within grabReach.</summary>
        public bool TryBeginGrab()
        {
            Vector3 origin = transform.position;
            Vector3[] probeDirs =
            {
                viewCamera != null ? viewCamera.transform.forward : transform.forward,
                -locomotion.SurfaceNormal,
                transform.forward,
                transform.right,
                -transform.right,
                Vector3.down
            };

            RaycastHit bestHit = default;
            float bestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < probeDirs.Length; i++)
            {
                Vector3 d = probeDirs[i];
                if (d.sqrMagnitude < 1e-4f) continue;
                d.Normalize();
                if (Physics.SphereCast(origin, 0.025f, d, out RaycastHit hit, grabReach, grabMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
                    if (hit.distance < bestDist)
                    {
                        bestDist = hit.distance;
                        bestHit = hit;
                        found = true;
                    }
                }
            }

            if (!found) return false;

            IsGrabbing = true;
            GrabAnchorWorld = bestHit.point;
            GrabSurfaceNormal = bestHit.normal.normalized;
            GrabbedCollider = bestHit.collider;
            GrabStarted?.Invoke(GrabAnchorWorld, GrabbedCollider);
            return true;
        }

        /// <summary>Programmatic Lone Echo push-off helper (used by Tableau 1 H21 verification and tests).</summary>
        public void ExecuteH21SmallLaunch(Vector3 worldAimDirection)
        {
            Vector3 dir = worldAimDirection.sqrMagnitude > 1e-4f ? worldAimDirection.normalized : transform.forward;
            Vector3 launchDir = (dir + Vector3.up * gentleArcLoft).normalized;
            ReleaseAndLaunch(launchDir * h21SmallLaunchSpeed);
        }

        public Vector3 ComputeLaunchVelocity(Vector3 rawPushVelocity)
        {
            float speed = rawPushVelocity.magnitude;
            if (speed < minLaunchSpeed)
            {
                return Vector3.zero;
            }
            Vector3 dir = rawPushVelocity / speed;
            float clampedSpeed = Mathf.Clamp(speed, minLaunchSpeed, maxLaunchSpeed);
            return dir * clampedSpeed;
        }

        void ReleaseAndLaunch(Vector3 worldLaunchVelocity)
        {
            IsGrabbing = false;
            GrabbedCollider = null;
            hasPrevHandPos = false;

            float speed = worldLaunchVelocity.magnitude;
            if (speed < minLaunchSpeed || locomotion == null) return;

            LastGrabLaunchSpeed = speed;
            GrabLaunchCount++;
            locomotion.LaunchFromGrab(worldLaunchVelocity, GrabSurfaceNormal);
            if (viscoelastic != null) viscoelastic.NotifyLaunch(speed);
            GrabLaunched?.Invoke(worldLaunchVelocity, speed);
        }
    }
}
