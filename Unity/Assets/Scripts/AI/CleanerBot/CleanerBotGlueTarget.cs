using UnityEngine;
using StationInvaders.BioRefuge;
using StationInvaders.Crew;
using StationInvaders.Morphing;

namespace StationInvaders.CleanerBot
{
    /// <summary>
    /// View of the glue for the magnetic cleaner robot. Put it on the glue root.
    /// Reads the existing glue components when they are present, without changing them:
    /// GluePresence (crew) tells whether the glue is in the open,
    /// GlueMorphController tells whether it is flattened or camouflaged.
    /// </summary>
    public class CleanerBotGlueTarget : MonoBehaviour
    {
        [Tooltip("Point used as the glue position. Defaults to this transform.")]
        public Transform bodyPoint;
        [Tooltip("Approximate radius of the glue body (m). Design: about 6 cm glue, radius 0.03 m.")]
        public float bodyRadius = 0.03f;

        [Header("Manual overrides (used when the glue components are absent)")]
        [Tooltip("Glue hidden behind a prop or out of sight.")]
        public bool hidden;
        [Tooltip("Glue flattened against the surface (s'aplatir).")]
        public bool flattened;
        [Tooltip("Glue camouflaged (se mouler contre la surface).")]
        public bool camouflaged;

        [Header("Thresholds")]
        [Range(0f, 1f)] public float flattenThreshold = 0.5f;
        [Range(0f, 1f)] public float camouflageThreshold = 0.5f;

        [Header("Optional automatic escape")]
        [Tooltip("Test helper: when true, the glue crawls away from the robot while it is being sucked.")]
        public bool autoEscape;
        [Tooltip("Crawl speed used by the automatic escape (m/s). Glue cruise speed is about 0.15 m/s.")]
        public float escapeSpeed = 0.16f;

        GluePresence presence;
        GlueMorphController morph;
        BioRefugeShelter refugeShelter;
        bool searched;

        public Vector3 Position { get { return bodyPoint != null ? bodyPoint.position : transform.position; } }

        void FindComponents()
        {
            if (searched) return;
            searched = true;
            presence = GetComponent<GluePresence>();
            if (presence == null) presence = GetComponentInParent<GluePresence>();
            morph = GetComponent<GlueMorphController>();
            if (morph == null) morph = GetComponentInParent<GlueMorphController>();
            refugeShelter = GetComponent<BioRefugeShelter>();
            if (refugeShelter == null) refugeShelter = GetComponentInParent<BioRefugeShelter>();
        }

        /// <summary>True when the glue is flattened (parade: s'aplatir), so the brush passes over it.</summary>
        public bool IsFlattened
        {
            get
            {
                FindComponents();
                if (flattened) return true;
                return morph != null && morph.Flatten01 >= flattenThreshold;
            }
        }

        /// <summary>True when the glue is camouflaged against the surface.</summary>
        public bool IsCamouflaged
        {
            get
            {
                FindComponents();
                if (camouflaged) return true;
                return morph != null && morph.Camouflage01 >= camouflageThreshold;
            }
        }

        /// <summary>True when the glue is hidden (not in the open).</summary>
        public bool IsHidden
        {
            get
            {
                FindComponents();
                if (hidden) return true;
                if (presence != null && !presence.IsInTheOpen) return true;
                if (refugeShelter != null && refugeShelter.IsHiddenFromCleaner) return true;
                return false;
            }
        }

        /// <summary>The robot can notice the glue only when it is in the open, not flattened and not camouflaged.</summary>
        public bool IsDetectable { get { return isActiveAndEnabled && !IsHidden && !IsFlattened && !IsCamouflaged; } }

        /// <summary>The glue slips out of the suction when it flattens, camouflages or hides.</summary>
        public bool SlipsOutOfSuction { get { return IsFlattened || IsCamouflaged || IsHidden; } }

        /// <summary>Moves the glue root by a world offset (pull of the suction, spit, escape).</summary>
        public void MoveBy(Vector3 worldOffset)
        {
            transform.position += worldOffset;
        }
    }
}
