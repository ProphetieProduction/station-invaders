using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StationInvaders.BioRefuge
{
    /// <summary>
    /// Pilotage clavier de la glue dans la scène de test seulement (ZQSD/WASD + A/E pour monter/descendre).
    /// La vitesse suit <see cref="GlueVitality.SpeedMultiplier"/> : hors refuge, la glue ralentit.
    /// </summary>
    [RequireComponent(typeof(GlueVitality))]
    public class BioRefugeTestGlueDriver : MonoBehaviour
    {
        [SerializeField] float cruiseSpeed = 0.6f;
        GlueVitality vitality;

        void Awake() { vitality = GetComponent<GlueVitality>(); }

        void Update()
        {
            if (vitality.IsReturning) return;
            Vector3 v = Vector3.zero;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return;
            if (k.wKey.isPressed || k.zKey.isPressed) v.z += 1f;
            if (k.sKey.isPressed) v.z -= 1f;
            if (k.aKey.isPressed || k.qKey.isPressed) v.x -= 1f;
            if (k.dKey.isPressed) v.x += 1f;
            if (k.eKey.isPressed) v.y += 1f;
#endif
            if (v.sqrMagnitude > 1f) v.Normalize();
            transform.position += v * cruiseSpeed * vitality.SpeedMultiplier * Time.deltaTime;
        }
    }
}
