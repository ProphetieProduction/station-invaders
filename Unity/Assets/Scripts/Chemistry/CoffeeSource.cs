using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Coffee the glue can absorb: a cup (about 12 cm), a floating drop, or the coffee station reservoir
    /// (Prop_CoffeeStation). The glue absorbs it when it touches the coffee surface.
    /// </summary>
    public class CoffeeSource : MonoBehaviour
    {
        [Tooltip("Point the glue must touch (the coffee surface). Defaults to this transform.")]
        public Transform coffeeSurface;
        [Tooltip("Distance (m) from the coffee surface at which the glue absorbs it.")]
        public float absorbDistance = 0.035f;
        [Tooltip("Absorptions left. Negative = unlimited.")]
        public int servings = -1;
        [Tooltip("Seconds before the same glue can absorb again from this source.")]
        public float cooldownSeconds = 3f;

        float lastAbsorbTime = -999f;
        public int AbsorbCount { get; private set; }

        public Vector3 SurfacePoint { get { return coffeeSurface != null ? coffeeSurface.position : transform.position; } }
        public bool HasCoffee { get { return servings != 0; } }

        /// <summary>True when the glue is close enough to absorb.</summary>
        public bool IsInReach(Vector3 gluePoint)
        {
            return HasCoffee && Vector3.Distance(gluePoint, SurfacePoint) <= absorbDistance;
        }

        /// <summary>Called by the glue. Returns true if coffee was absorbed.</summary>
        public bool TryServe(GlueChemistry glue)
        {
            if (glue == null || !HasCoffee) return false;
            if (Time.time - lastAbsorbTime < cooldownSeconds) return false;
            if (!IsInReach(glue.BodyPoint)) return false;
            if (servings > 0) servings--;
            lastAbsorbTime = Time.time;
            AbsorbCount++;
            glue.AbsorbCoffee();
            return true;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.36f, 0.22f, 0.12f);
            Gizmos.DrawWireSphere(SurfacePoint, absorbDistance);
        }
    }
}
