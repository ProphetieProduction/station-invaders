using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Simple keyboard driver for the chemistry test scene only (the locomotion is handled elsewhere).
    /// Arrows or WASD move the glue on the floor; E discharges into a nearby receiver.
    /// Does nothing while the automatic check drives the glue.
    /// </summary>
    public class ChemistryTestGlueDriver : MonoBehaviour
    {
        public float speed = 0.15f;
        public bool autoMove = false;
        public Vector3 autoDirection = Vector3.right;
        [HideInInspector] public bool paused;

        GlueChemistry chemistry;

        void Awake() { chemistry = GetComponent<GlueChemistry>(); }

        void Update()
        {
            if (paused) return;
            Vector3 dir = Vector3.zero;
            if (autoMove) dir = autoDirection;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) dir.x -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) dir.x += 1f;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) dir.z += 1f;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) dir.z -= 1f;
                if (kb.eKey.wasPressedThisFrame && chemistry != null) chemistry.TryDischarge();
            }
#endif
            if (dir.sqrMagnitude > 0.0001f)
            {
                float s = speed * (chemistry != null ? chemistry.SpeedMultiplier : 1f);
                transform.position += dir.normalized * s * Time.deltaTime;
            }
        }

        /// <summary>Used by the automatic check: move toward a point at the given speed. Returns true when reached.</summary>
        public bool MoveToward(Vector3 target, float metresPerSecond)
        {
            Vector3 p = transform.position;
            Vector3 next = Vector3.MoveTowards(p, target, metresPerSecond * Time.deltaTime);
            transform.position = next;
            return (next - target).sqrMagnitude < 0.000001f;
        }
    }
}
