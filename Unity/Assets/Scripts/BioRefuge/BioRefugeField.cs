using UnityEngine;

namespace StationInvaders.BioRefuge
{
    /// <summary>Résultat d'une requête du champ biologique en un point.</summary>
    public struct BioRefugeSample
    {
        /// <summary>Vrai si le point est dans au moins une zone de refuge.</summary>
        public bool inside;
        /// <summary>Source la plus « proche » (plus petite distance signée), ou null.</summary>
        public BioRefugeSource nearest;
        /// <summary>Distance signée à la limite la plus proche (négative = dedans, positive = dehors).</summary>
        public float signedDistance;
        /// <summary>Centre de la source la plus proche (dernier refuge possible).</summary>
        public Vector3 nearestCenter;
    }

    /// <summary>
    /// Champ biologique : simple calcul de distance à chaque source active
    /// (budget PICO : « bulles biologiques : calcul de distance simple »).
    /// </summary>
    public static class BioRefugeField
    {
        public static BioRefugeSample Sample(Vector3 point)
        {
            var result = new BioRefugeSample
            {
                inside = false,
                nearest = null,
                signedDistance = float.PositiveInfinity,
                nearestCenter = point
            };
            var sources = BioRefugeSource.ActiveSources;
            for (int i = 0; i < sources.Count; i++)
            {
                var s = sources[i];
                if (s == null || !s.RefugeActive) continue;
                float d = s.SignedDistance(point);
                if (d <= 0f) result.inside = true;
                if (d < result.signedDistance)
                {
                    result.signedDistance = d;
                    result.nearest = s;
                    result.nearestCenter = s.Center;
                }
            }
            return result;
        }

        public static bool IsInsideRefuge(Vector3 point) => Sample(point).inside;
    }
}
