using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Something the charged glue can discharge into: a door lock, an access panel, or a device to short-circuit.
    /// The glue discharges automatically when it touches the receiver while holding a charge.
    /// </summary>
    public class ChargeReceiver : MonoBehaviour
    {
        [Tooltip("Contact point. Defaults to this transform.")]
        public Transform contact;
        [Tooltip("Distance (m) at which the glue discharges into this receiver.")]
        public float receiveDistance = 0.06f;
        [Tooltip("Minimum charge (0..1) needed to trigger the effect.")]
        public float requiredCharge = 0.6f;

        public Vector3 ContactPoint { get { return contact != null ? contact.position : transform.position; } }
        public float LastReceivedCharge { get; private set; }
        public int TriggerCount { get; private set; }
        public bool WasTriggered { get { return TriggerCount > 0; } }

        /// <summary>Raised with the discharged amount when the charge was enough.</summary>
        public event System.Action<float> Triggered;
        /// <summary>Raised with the discharged amount when the charge was too small.</summary>
        public event System.Action<float> Insufficient;

        public bool IsInReach(Vector3 gluePoint)
        {
            return Vector3.Distance(gluePoint, ContactPoint) <= receiveDistance;
        }

        public virtual void ReceiveDischarge(float charge, GlueChemistry glue)
        {
            LastReceivedCharge = charge;
            if (charge >= requiredCharge)
            {
                TriggerCount++;
                OnTriggered(charge, glue);
                if (Triggered != null) Triggered(charge);
            }
            else
            {
                OnInsufficient(charge, glue);
                if (Insufficient != null) Insufficient(charge);
            }
        }

        protected virtual void OnTriggered(float charge, GlueChemistry glue) { }
        protected virtual void OnInsufficient(float charge, GlueChemistry glue) { }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(ContactPoint, receiveDistance);
        }
    }
}
