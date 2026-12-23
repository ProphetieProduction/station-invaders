using UnityEngine;

namespace StationInvaders.Morphing
{
    /// <summary>
    /// Vessie de flottaison (v3 §9.4) : quand la glue est gonflée, elle monte doucement puis flotte ;
    /// dégonflée, elle redescend en douceur. Montée et descente limitées à 0,3 m/s (confort VR, v3 §11).
    /// Agit sur le Rigidbody de la glue, sans toucher à la locomotion horizontale de base.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class GlueBuoyancy : MonoBehaviour
    {
        public GlueMorphController morph;
        [Tooltip("Gonflement (0–1) à partir duquel la glue décolle.")]
        [Range(0f, 1f)] public float liftThreshold = 0.6f;
        [Tooltip("Vitesse de montée, m/s (≤ 0,3).")]
        public float riseSpeed = 0.18f;
        [Tooltip("Vitesse de descente après dégonflement, m/s (≤ 0,3).")]
        public float sinkSpeed = 0.16f;
        [Tooltip("Amplitude de la dérive verticale en flottaison, m.")]
        public float bobAmplitude = 0.006f;
        public float bobFrequency = 0.6f;
        [Tooltip("Freine la dérive horizontale pendant la flottaison (dérive plus lente).")]
        public float floatDrag = 1.2f;

        public bool IsFloating { get; private set; }
        public bool IsRising { get; private set; }
        public bool IsSinking { get; private set; }
        public float VerticalSpeed { get { return body != null ? body.linearVelocity.y : 0f; } }

        Rigidbody body;
        bool wasLifted;
        float bobPhase;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (morph == null) morph = GetComponent<GlueMorphController>();
        }

        void FixedUpdate()
        {
            if (body == null || morph == null) return;
            float inflate = morph.Inflate01;
            bool lifted = inflate >= liftThreshold && morph.Flatten01 < 0.5f;
            Vector3 v = body.linearVelocity;
            bool controlsVertical = true;

            if (lifted)
            {
                body.useGravity = false;
                float k = Mathf.InverseLerp(liftThreshold, 1f, inflate);
                bobPhase += Time.fixedDeltaTime * bobFrequency * Mathf.PI * 2f;
                // Gonflée : monte doucement, avec une légère oscillation une fois en flottaison.
                float bob = Mathf.Cos(bobPhase) * bobAmplitude * bobFrequency * Mathf.PI * 2f * k;
                float target = Mathf.Clamp(riseSpeed * Mathf.Lerp(0.5f, 1f, k) + bob, -0.3f, 0.3f);
                v.y = Mathf.MoveTowards(v.y, target, 0.6f * Time.fixedDeltaTime);
                float damp = Mathf.Clamp01(1f - floatDrag * Time.fixedDeltaTime);
                v.x *= damp;
                v.z *= damp;
                IsFloating = k > 0.95f;
                IsRising = v.y > 0.01f;
                IsSinking = false;
                wasLifted = true;
            }
            else if (wasLifted)
            {
                // Relâcher : dégonfle, descend doucement.
                body.useGravity = false;
                float release = 1f - Mathf.Clamp01(inflate / Mathf.Max(liftThreshold, 0.01f));
                v.y = Mathf.MoveTowards(v.y, -sinkSpeed * Mathf.Max(release, 0.25f), 0.5f * Time.fixedDeltaTime);
                IsFloating = false;
                IsRising = false;
                IsSinking = true;
                if (IsGrounded())
                {
                    wasLifted = false;
                    IsSinking = false;
                    body.useGravity = true;
                    v.y = Mathf.Min(v.y, 0f);
                }
            }
            else
            {
                body.useGravity = true;
                IsFloating = false;
                IsRising = false;
                IsSinking = false;
                controlsVertical = false;
            }
            // Hors flottaison, ne pas toucher à la vitesse : la locomotion de base reste maîtresse.
            if (controlsVertical) body.linearVelocity = v;
        }

        bool IsGrounded()
        {
            float h = morph != null ? morph.CurrentHeight : 0.06f;
            Vector3 origin = transform.position + Vector3.up * h * 0.5f;
            RaycastHit hit;
            if (Physics.Raycast(origin, Vector3.down, out hit, h * 0.5f + 0.006f, ~0, QueryTriggerInteraction.Ignore))
                return !hit.collider.transform.IsChildOf(transform);
            return false;
        }
    }
}
