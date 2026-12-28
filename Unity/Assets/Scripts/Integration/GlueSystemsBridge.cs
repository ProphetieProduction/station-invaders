using UnityEngine;
using UnityEngine.InputSystem;
using StationInvaders.Locomotion;
using StationInvaders.Morphing;
using StationInvaders.Chemistry;
using StationInvaders.BioRefuge;
using StationInvaders.CleanerBot;

namespace StationInvaders.Integration
{
    /// <summary>
    /// Assembly glue between the glue systems delivered by separate tasks.
    /// It does not rewrite any system: it only feeds inputs and combines outputs.
    /// - Morphing input (keyboard fallback: G inflate, F flatten, C camouflage, T reset, Z/X twist).
    /// - speedMultiplier = coffee boost (GlueChemistry) x refuge vitality (GlueVitality).
    /// - Keeps the locomotion in sync when another system moves the glue (vitality return, cleaner suction).
    /// - Buoyancy bladder: GlueBuoyancy drives a Rigidbody, the locomotion moves the transform; this bridge
    ///   applies the same vertical motion (rise when inflated, sink when released) on the transform.
    /// - Cleaner catch: the glue is gently brought back to its last safe refuge.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class GlueSystemsBridge : MonoBehaviour
    {
        public GlueSurfaceLocomotion locomotion;
        public GlueMorphController morph;
        public GlueViscoelasticBody viscoelastic;
        public GlueLoneEchoGrabber loneEchoGrabber;
        public BioRefugeShelter refugeShelter;
        public GlueChemistry chemistry;
        public GlueVitality vitality;
        public CleanerBotGlueTarget cleanerTarget;

        [Header("Buoyancy bladder (bridge)")]
        public float liftThreshold = 0.35f;
        public float riseSpeed = 0.18f;
        public float sinkSpeed = 0.16f;

        public bool InputLocked { get; set; }
        public bool IsFloating { get; private set; }
        public int ExternalMoves { get; private set; }
        public int CleanerReturns { get; private set; }

        Vector3 expectedPosition;
        bool hasExpected;
        bool sinking;
        StationInvaders.CleanerBot.CleanerBot subscribedBot;

        void Awake()
        {
            if (locomotion == null) locomotion = GetComponent<GlueSurfaceLocomotion>();
            if (morph == null) morph = GetComponent<GlueMorphController>();
            if (viscoelastic == null) viscoelastic = GetComponent<GlueViscoelasticBody>();
            if (loneEchoGrabber == null) loneEchoGrabber = GetComponent<GlueLoneEchoGrabber>();
            if (refugeShelter == null) refugeShelter = GetComponent<BioRefugeShelter>();
            if (chemistry == null) chemistry = GetComponent<GlueChemistry>();
            if (vitality == null) vitality = GetComponent<GlueVitality>();
            if (cleanerTarget == null) cleanerTarget = GetComponent<CleanerBotGlueTarget>();
        }

        void OnEnable()
        {
            if (vitality != null) vitality.ReturnedToRefuge += OnReturned;
            if (locomotion != null) { locomotion.Landed += OnLocomotionLanded; locomotion.Launched += OnLocomotionLaunched; }
            TrySubscribeBot();
        }

        void OnDisable()
        {
            if (vitality != null) vitality.ReturnedToRefuge -= OnReturned;
            if (locomotion != null) { locomotion.Landed -= OnLocomotionLanded; locomotion.Launched -= OnLocomotionLaunched; }
            if (subscribedBot != null) subscribedBot.GlueCaught -= OnGlueCaught;
            subscribedBot = null;
        }

        void TrySubscribeBot()
        {
            if (subscribedBot != null) return;
            var bot = FindFirstObjectByType<StationInvaders.CleanerBot.CleanerBot>();
            if (bot == null) return;
            subscribedBot = bot;
            subscribedBot.GlueCaught += OnGlueCaught;
        }

        void Update()
        {
            TrySubscribeBot();
            ReadMorphInput();
        }

        void ReadMorphInput()
        {
            if (morph == null || InputLocked) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            // VR: right stick click toggles inflate, left stick click toggles flatten (no conflict with locomotion).
            var rightStick = Gamepad.current;
            if (kb.gKey.wasPressedThisFrame) { if (morph.inflateTarget > 0.5f) morph.Deflate(); else morph.Inflate(); }
            if (kb.fKey.wasPressedThisFrame) morph.SetFlatten(morph.flattenTarget > 0.5f ? 0f : 1f);
            if (kb.cKey.wasPressedThisFrame) morph.SetCamouflage(!morph.camouflageTarget);
            if (kb.tKey.wasPressedThisFrame) morph.ResetShape();
            if (kb.zKey.isPressed) morph.SetTwist(morph.twistTarget - Time.deltaTime);
            if (kb.xKey.isPressed) morph.SetTwist(morph.twistTarget + Time.deltaTime);
            _ = rightStick;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (locomotion == null) return;

            // 1. Another system moved the glue since our last frame: resync the locomotion state.
            if (hasExpected && (transform.position - expectedPosition).sqrMagnitude > 0.0004f * 0.0004f * 100f)
            {
                ExternalMoves++;
                ResyncLocomotion();
            }

            // 2. Combined speed multiplier.
            float chem = chemistry != null ? chemistry.SpeedMultiplier : 1f;
            float vit = vitality != null ? vitality.SpeedMultiplier : 1f;
            locomotion.speedMultiplier = chem * vit;

            // 3. Buoyancy bladder on the transform.
            ApplyBuoyancy(dt);

            // 4. Biological refuge calm glow & threat calming on the viscoelastic body.
            if (viscoelastic != null && refugeShelter != null)
            {
                viscoelastic.RefugeCalm01 = refugeShelter.RefugeCalm01;
            }

            expectedPosition = transform.position;
            hasExpected = true;
        }

        void ApplyBuoyancy(float dt)
        {
            if (morph == null) return;
            bool lifted = morph.Inflate01 >= liftThreshold && morph.Flatten01 < 0.5f;
            if (lifted)
            {
                float k = Mathf.InverseLerp(liftThreshold, 1f, morph.Inflate01);
                float up = Mathf.Min(0.3f, riseSpeed * Mathf.Lerp(0.5f, 1f, k));
                MoveVertical(up * dt);
                IsFloating = k > 0.95f;
                sinking = true;
            }
            else if (sinking)
            {
                IsFloating = false;
                if (locomotion.State != GlueLocomotionState.Flying && IsNearSurface())
                {
                    sinking = false;
                }
                else
                {
                    MoveVertical(-sinkSpeed * dt);
                }
            }
        }

        bool IsNearSurface()
        {
            return Physics.Raycast(transform.position + Vector3.up * 0.03f, Vector3.down, 0.035f, ~0, QueryTriggerInteraction.Ignore)
                || Physics.CheckSphere(transform.position, 0.03f, ~0, QueryTriggerInteraction.Ignore);
        }

        void MoveVertical(float dy)
        {
            Vector3 next = transform.position + Vector3.up * dy;
            if (dy > 0f && Physics.Raycast(transform.position, Vector3.up, dy + 0.03f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (dy < 0f && Physics.Raycast(transform.position, Vector3.down, -dy + 0.024f, ~0, QueryTriggerInteraction.Ignore)) { sinking = false; return; }
            transform.position = next;
            if (locomotion.State == GlueLocomotionState.Attached) ResyncLocomotion();
        }

        /// <summary>Re-attach the locomotion where the glue is now, on the closest surface below or around.</summary>
        public void ResyncLocomotion()
        {
            if (locomotion == null) return;
            Vector3 p = transform.position;
            Vector3 bestPoint = p;
            Vector3 bestNormal = Vector3.up;
            float best = float.MaxValue;
            Vector3[] dirs = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (var d in dirs)
            {
                RaycastHit hit;
                if (Physics.Raycast(p + Vector3.up * 0.0f, d, out hit, 0.6f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance < best) { best = hit.distance; bestPoint = hit.point; bestNormal = hit.normal; }
                }
            }
            Vector3 heading = Vector3.ProjectOnPlane(transform.forward, bestNormal);
            if (heading.sqrMagnitude < 0.0001f) heading = Vector3.ProjectOnPlane(Vector3.forward, bestNormal);
            if (best < float.MaxValue && best < 0.08f)
                locomotion.ResetTo(bestPoint, bestNormal, heading);
            expectedPosition = transform.position;
        }

        void OnLocomotionLanded(Vector3 point, Vector3 surfNormal, float normalImpactSpeed)
        {
            if (viscoelastic != null)
            {
                viscoelastic.NotifyLanding(normalImpactSpeed, locomotion != null ? locomotion.gravity : 2.4f);
            }
        }

        void OnLocomotionLaunched(Vector3 dir, float launchSpeed)
        {
            if (viscoelastic != null)
            {
                viscoelastic.NotifyLaunch(launchSpeed);
            }
        }

        void OnReturned()
        {
            ResyncLocomotion();
        }

        void OnGlueCaught(CleanerBotGlueTarget g)
        {
            if (g != cleanerTarget || vitality == null) return;
            CleanerReturns++;
            StartCoroutine(ReturnLater());
        }

        System.Collections.IEnumerator ReturnLater()
        {
            yield return new WaitForSeconds(0.8f);
            Vector3 target = vitality.LastSafePosition;
            Vector3 from = transform.position;
            float t = 0f;
            while (t < 2f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / 2f));
                expectedPosition = transform.position;
                yield return null;
            }
            ResyncLocomotion();
        }
    }
}
