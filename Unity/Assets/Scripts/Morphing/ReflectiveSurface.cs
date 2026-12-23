using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Morphing
{
    public enum ReflectiveSurfaceId { RF1, RF2, RF3, RF4, RF5 }

    /// <summary>
    /// Surface réfléchissante marquée RF (v3 §9.3) :
    /// RF1 écran éteint, RF2 gobelet inox, RF3 vitre de caisson Halden, RF4 miroir de cabine,
    /// RF5 vitre de la baie. La face réfléchissante est le +Z local (forward) de l'objet,
    /// ou les deux faces si <see cref="doubleSided"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class ReflectiveSurface : MonoBehaviour
    {
        public ReflectiveSurfaceId id = ReflectiveSurfaceId.RF2;
        [Tooltip("Distance maximale à laquelle la glue remarque son reflet, en mètres.")]
        public float noticeDistance = 0.40f;
        [Tooltip("Reflète des deux côtés (vitre).")]
        public bool doubleSided;
        public bool reflective = true;

        static readonly List<ReflectiveSurface> active = new List<ReflectiveSurface>();
        public static IReadOnlyList<ReflectiveSurface> Active { get { return active; } }

        void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        void OnDisable() { active.Remove(this); }

        /// <summary>Point du reflet : projection de la glue sur le plan de la surface, bornée à l'objet.</summary>
        public Vector3 ClosestPoint(Vector3 from)
        {
            var col = GetComponent<Collider>();
            if (col != null) return col.ClosestPoint(from);
            var r = GetComponent<Renderer>();
            if (r != null) return r.bounds.ClosestPoint(from);
            return transform.position;
        }

        /// <summary>Vrai si le point est du côté réfléchissant.</summary>
        public bool IsOnReflectiveSide(Vector3 point)
        {
            if (doubleSided) return true;
            Vector3 planePoint = transform.position;
            return Vector3.Dot(point - planePoint, transform.forward) > 0f;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.6f, 0.9f, 1f, 0.8f);
            Gizmos.DrawRay(transform.position, transform.forward * 0.05f);
        }
    }
}
