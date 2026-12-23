using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Electrical node (Prop_ElecNode): a panel, a bare cable or a rack contact where the glue
    /// absorbs a small charge like a capacitor (level design v3, section 9.6).
    /// </summary>
    public class ElecNode : MonoBehaviour
    {
        [Tooltip("Contact point. Defaults to this transform.")]
        public Transform contact;
        [Tooltip("Distance (m) at which the glue charges.")]
        public float chargeDistance = 0.05f;
        [Tooltip("Node is live.")]
        public bool live = true;

        public Vector3 ContactPoint { get { return contact != null ? contact.position : transform.position; } }

        public bool IsInReach(Vector3 gluePoint)
        {
            return live && Vector3.Distance(gluePoint, ContactPoint) <= chargeDistance;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(ContactPoint, chargeDistance);
        }
    }
}
