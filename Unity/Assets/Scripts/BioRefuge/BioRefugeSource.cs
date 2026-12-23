using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.BioRefuge
{
    /// <summary>Type de matière biologique qui abrite la glue.</summary>
    public enum BioRefugeKind
    {
        /// <summary>Astronaute : aura vitale mobile d'environ 3 m.</summary>
        Human,
        /// <summary>Plante en bocal (Prop_BioPlant) : petit îlot-refuge d'environ 1 m.</summary>
        BioPlant,
        /// <summary>Mini-serre ou serre verticale (Zone_Greenhouse) : îlot-refuge d'environ 2,5 m.</summary>
        Greenhouse
    }

    /// <summary>
    /// Source de refuge biologique. À poser sur un astronaute (l'aura suit alors son transform),
    /// sur une plante Prop_BioPlant ou sur une serre Zone_Greenhouse.
    /// Les routines des astronautes ne sont pas ici : il suffit d'attacher ce composant
    /// (<see cref="AttachToHuman"/>) à l'humain piloté ailleurs.
    /// </summary>
    [DisallowMultipleComponent]
    public class BioRefugeSource : MonoBehaviour
    {
        public const float HumanRadius = 3f;
        public const float BioPlantRadius = 1f;
        public const float GreenhouseRadius = 2.5f;

        [SerializeField] BioRefugeKind kind = BioRefugeKind.Human;
        [Tooltip("Rayon de la zone de refuge, en mètres.")]
        [SerializeField] float radius = HumanRadius;
        [Tooltip("Centre de la zone, relatif au transform (ex. hauteur de la poitrine d'un humain).")]
        [SerializeField] Vector3 centerOffset = Vector3.zero;
        [Tooltip("Si décoché, la source n'abrite plus (humain absent, plante fanée…).")]
        [SerializeField] bool refugeActive = true;

        static readonly List<BioRefugeSource> active = new List<BioRefugeSource>();

        /// <summary>Toutes les sources actives et activées dans la scène.</summary>
        public static IReadOnlyList<BioRefugeSource> ActiveSources => active;

        public BioRefugeKind Kind => kind;
        public float Radius { get => radius; set => radius = Mathf.Max(0f, value); }
        public Vector3 Center => transform.TransformPoint(centerOffset);
        public bool RefugeActive { get => refugeActive; set => refugeActive = value; }

        public static float DefaultRadius(BioRefugeKind k)
        {
            switch (k)
            {
                case BioRefugeKind.BioPlant: return BioPlantRadius;
                case BioRefugeKind.Greenhouse: return GreenhouseRadius;
                default: return HumanRadius;
            }
        }

        /// <summary>Configure le type et applique son rayon par défaut (level design v3, §7.1).</summary>
        public void Configure(BioRefugeKind k, float? customRadius = null)
        {
            kind = k;
            radius = customRadius ?? DefaultRadius(k);
        }

        /// <summary>
        /// Point d'accroche pour la tâche des routines des astronautes : attache (ou retrouve)
        /// une aura vitale humaine sur l'humain donné. L'aura suit ensuite cet objet.
        /// </summary>
        public static BioRefugeSource AttachToHuman(GameObject human, float radius = HumanRadius)
        {
            if (human == null) return null;
            var src = human.GetComponent<BioRefugeSource>();
            if (src == null) src = human.AddComponent<BioRefugeSource>();
            src.Configure(BioRefugeKind.Human, radius);
            return src;
        }

        /// <summary>Distance signée à la limite de la zone (négative = à l'intérieur).</summary>
        public float SignedDistance(Vector3 point) => Vector3.Distance(point, Center) - radius;

        public bool Contains(Vector3 point) => refugeActive && isActiveAndEnabled && SignedDistance(point) <= 0f;

        void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        void OnDisable() { active.Remove(this); }

        void OnDrawGizmos()
        {
            if (!refugeActive) return;
            switch (kind)
            {
                case BioRefugeKind.Human: Gizmos.color = new Color(0.55f, 0.95f, 0.85f, 0.6f); break;
                case BioRefugeKind.BioPlant: Gizmos.color = new Color(0.45f, 0.8f, 0.4f, 0.6f); break;
                default: Gizmos.color = new Color(0.6f, 0.9f, 0.5f, 0.6f); break;
            }
            Gizmos.DrawWireSphere(Center, radius);
        }
    }
}
