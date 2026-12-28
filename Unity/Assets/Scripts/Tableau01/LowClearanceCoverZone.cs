using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Tableau01
{
    /// <summary>
    /// Marks a low-clearance physical shelter (such as the 3.8 cm tunnel under an IVA floor handrail).
    /// When the Venusian glue flattens to ~2 cm and tucks inside this volume, the magnetic cleaner robot
    /// cannot detect or pull it out.
    /// </summary>
    [DisallowMultipleComponent]
    public class LowClearanceCoverZone : MonoBehaviour
    {
        static readonly List<LowClearanceCoverZone> ActiveZones = new List<LowClearanceCoverZone>();

        [Tooltip("Identifier matching the blueprint passage (e.g. sous_poignee_iva_S).")]
        public string zoneId = "sous_poignee_iva";

        [Tooltip("Physical vertical clearance under the obstacle, in meters (0.038 m for IVA handrails).")]
        public float clearanceMeters = 0.038f;

        [Tooltip("Maximum glue height (meters) that qualifies as safely tucked under this handrail.")]
        public float maxProtectedGlueHeight = 0.028f;

        [Tooltip("Local-space box center of the sheltered tunnel.")]
        public Vector3 localCenter = new Vector3(0f, 0.019f, 0f);

        [Tooltip("Local-space box size of the sheltered tunnel.")]
        public Vector3 localSize = new Vector3(0.44f, 0.038f, 0.08f);

        public static IReadOnlyList<LowClearanceCoverZone> All => ActiveZones;

        void OnEnable()
        {
            if (!ActiveZones.Contains(this)) ActiveZones.Add(this);
        }

        void OnDisable()
        {
            ActiveZones.Remove(this);
        }

        /// <summary>
        /// Returns true if worldPoint lies inside this shelter volume and the glue is flat enough
        /// (<= maxProtectedGlueHeight, or explicitly marked flattened).
        /// </summary>
        public bool Protects(Vector3 worldPoint, float glueHeightMeters, bool isFlattened)
        {
            if (!isActiveAndEnabled) return false;
            if (!isFlattened && glueHeightMeters > maxProtectedGlueHeight) return false;

            Vector3 local = transform.InverseTransformPoint(worldPoint) - localCenter;
            Vector3 half = localSize * 0.5f;
            return Mathf.Abs(local.x) <= half.x
                && Mathf.Abs(local.y) <= half.y + 0.015f
                && Mathf.Abs(local.z) <= half.z;
        }

        /// <summary>
        /// Checks all active low-clearance cover zones in the scene.
        /// </summary>
        public static bool IsProtected(Vector3 worldPoint, float glueHeightMeters, bool isFlattened)
        {
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                var zone = ActiveZones[i];
                if (zone != null && zone.Protects(worldPoint, glueHeightMeters, isFlattened))
                    return true;
            }
            return false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.18f, 0.85f, 0.55f, 0.35f);
            Gizmos.DrawCube(localCenter, localSize);
            Gizmos.color = new Color(0.18f, 0.95f, 0.65f, 0.9f);
            Gizmos.DrawWireCube(localCenter, localSize);
        }
    }
}
