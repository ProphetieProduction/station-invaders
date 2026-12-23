using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// One coffee puddle (prefab name Prop_CoffeePuddle), about 0.08 to 0.15 m across.
    /// Flat disc laid on the surface; it dries out slowly and disappears.
    /// </summary>
    public class CoffeePuddle : MonoBehaviour, ICoffeePuddle
    {
        [Tooltip("Radius (m). Design: 0.08 to 0.15 m across, so 0.04 to 0.075 m radius.")]
        public float radius = 0.05f;
        [Tooltip("Seconds before a fresh puddle dries out. 0 = never.")]
        public float lifetimeSeconds = 90f;

        float age;
        bool cleaned;
        Vector3 normal = Vector3.up;
        Transform visual;

        public Vector3 Position { get { return transform.position; } }
        public Vector3 SurfaceNormal { get { return normal; } }
        public float Radius { get { return radius * Mathf.Lerp(0.6f, 1f, Amount01); } }
        public float Amount01 { get { return lifetimeSeconds <= 0f ? 1f : Mathf.Clamp01(1f - age / lifetimeSeconds); } }
        public bool IsActive { get { return !cleaned && Amount01 > 0f && isActiveAndEnabled; } }
        public Transform Transform { get { return transform; } }

        /// <summary>Glue that left this puddle, or null.</summary>
        public GlueChemistry Owner { get; private set; }

        public void Init(Vector3 surfaceNormal, float puddleRadius, float lifetime, GlueChemistry owner, Transform visualChild)
        {
            normal = surfaceNormal.sqrMagnitude > 0.0001f ? surfaceNormal.normalized : Vector3.up;
            radius = puddleRadius;
            lifetimeSeconds = lifetime;
            Owner = owner;
            visual = visualChild;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
            age = 0f;
            cleaned = false;
        }

        void OnEnable() { CoffeePuddleRegistry.Register(this); }
        void OnDisable() { CoffeePuddleRegistry.Unregister(this); }

        void Update()
        {
            age += Time.deltaTime;
            if (visual != null)
            {
                float d = Radius * 2f;
                visual.localScale = new Vector3(d, 0.0015f, d);
            }
            if (!cleaned && lifetimeSeconds > 0f && age >= lifetimeSeconds) Clean();
        }

        public bool Contains(Vector3 point)
        {
            if (!IsActive) return false;
            Vector3 d = point - transform.position;
            Vector3 planar = Vector3.ProjectOnPlane(d, normal);
            float height = Mathf.Abs(Vector3.Dot(d, normal));
            return planar.magnitude <= Radius && height <= 0.06f;
        }

        public void Clean()
        {
            if (cleaned) return;
            cleaned = true;
            CoffeePuddleRegistry.Unregister(this);
            Destroy(gameObject);
        }
    }
}
