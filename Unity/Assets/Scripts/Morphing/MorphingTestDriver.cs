using UnityEngine;
using UnityEngine.InputSystem;

namespace StationInvaders.Morphing
{
    /// <summary>
    /// Pilotage de test au clavier et déplacement lent de test (pas la locomotion de base).
    /// G : gonfler / dégonfler · F : s'aplatir · A/E : torsion · Z/X : plus petite / plus grosse
    /// C : camouflage · R : repos · flèches ou ZQSD/WASD : avancer dans la scène de test.
    /// </summary>
    public class MorphingTestDriver : MonoBehaviour
    {
        public GlueMorphController morph;
        public Rigidbody body;
        public float testSpeed = 0.08f;
        public bool keyboardMove = true;

        /// <summary>Déplacement imposé par la vérification (m/s, monde).</summary>
        [HideInInspector] public Vector3 autoVelocity;
        [HideInInspector] public bool autoDrive;

        void Awake()
        {
            if (morph == null) morph = GetComponent<GlueMorphController>();
            if (body == null) body = GetComponent<Rigidbody>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || morph == null) return;
            if (kb.gKey.wasPressedThisFrame) { if (morph.inflateTarget > 0.5f) morph.Deflate(); else morph.Inflate(); }
            if (kb.fKey.wasPressedThisFrame) morph.SetFlatten(morph.flattenTarget > 0.5f ? 0f : 1f);
            if (kb.cKey.wasPressedThisFrame) morph.SetCamouflage(!morph.camouflageTarget);
            if (kb.rKey.wasPressedThisFrame) morph.ResetShape();
            if (kb.aKey.isPressed) morph.SetTwist(morph.twistTarget - Time.deltaTime);
            if (kb.eKey.isPressed) morph.SetTwist(morph.twistTarget + Time.deltaTime);
            if (kb.xKey.wasPressedThisFrame) morph.SetSize(morph.sizeTarget + 0.1f);
            if (kb.zKey.wasPressedThisFrame && !kb.wKey.isPressed) morph.SetSize(morph.sizeTarget - 0.1f);
        }

        void FixedUpdate()
        {
            if (body == null) return;
            Vector3 move = Vector3.zero;
            if (autoDrive) move = autoVelocity;
            else if (keyboardMove && Keyboard.current != null)
            {
                var kb = Keyboard.current;
                float x = 0f, z = 0f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) x += 1f;
                if (kb.leftArrowKey.isPressed || kb.qKey.isPressed) x -= 1f;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) z += 1f;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) z -= 1f;
                move = new Vector3(x, 0f, z) * testSpeed;
            }
            if (autoDrive || move.sqrMagnitude > 0f)
            {
                // MovePosition : dans ce projet, écrire linearVelocity en x/z ne déplaçait pas le Rigidbody
                // dynamique en mode batch ; MovePosition déplace et respecte les collisions.
                body.MovePosition(body.position + new Vector3(move.x, 0f, move.z) * Time.fixedDeltaTime);
            }
        }
    }
}
