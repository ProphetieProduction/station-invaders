using UnityEngine;

namespace StationInvaders.Crew
{
    /// <summary>
    /// Minimal view of the glue for the crew: where it is and whether it is in the open.
    /// The glue controller (another task) sets IsInTheOpen; hidden, camouflaged or squeezed glue is not in the open.
    /// </summary>
    public class GluePresence : MonoBehaviour
    {
        [Tooltip("True when the glue is visible in the open (not hidden, not camouflaged).")]
        public bool isInTheOpen = true;

        public Vector3 Position => transform.position;
        public bool IsInTheOpen => isInTheOpen && isActiveAndEnabled;
    }
}
