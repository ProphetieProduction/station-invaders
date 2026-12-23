using UnityEngine;

namespace StationInvaders.Crew
{
    /// <summary>
    /// Dummy point of interest in the test scene (a station, a coffee seat, a bunk...).
    /// Position is where the astronaut stands; Facing is where the astronaut looks while there.
    /// </summary>
    public class CrewPointOfInterest : MonoBehaviour
    {
        public string id;
        public string label;
        [Tooltip("Optional point the astronaut faces while at this POI (console, table, bay...).")]
        public Transform lookTarget;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public Vector3 Position => transform.position;

        public Quaternion Facing
        {
            get
            {
                if (lookTarget == null) return transform.rotation;
                Vector3 d = lookTarget.position - transform.position;
                d.y = 0f;
                return d.sqrMagnitude < 1e-4f ? transform.rotation : Quaternion.LookRotation(d.normalized, Vector3.up);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.55f, 0.85f, 0.75f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.05f, 0.35f);
        }
    }
}
