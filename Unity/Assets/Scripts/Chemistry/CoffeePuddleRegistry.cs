using System;
using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Public list of the coffee puddles currently in the scene (T-000820).
    /// Read-only for other systems: enumerate <see cref="ActivePuddles"/>, or subscribe to
    /// <see cref="PuddleAdded"/> and <see cref="PuddleRemoved"/>. At most 6 puddles exist at once
    /// (PICO budget, level design section 15).
    /// </summary>
    public static class CoffeePuddleRegistry
    {
        static readonly List<ICoffeePuddle> active = new List<ICoffeePuddle>();
        static readonly List<ICoffeePuddle> snapshot = new List<ICoffeePuddle>();

        /// <summary>Puddles that are active right now, oldest first. The list is a copy-safe snapshot.</summary>
        public static IReadOnlyList<ICoffeePuddle> ActivePuddles
        {
            get
            {
                snapshot.Clear();
                for (int i = 0; i < active.Count; i++)
                    if (active[i] != null && active[i].IsActive) snapshot.Add(active[i]);
                return snapshot;
            }
        }

        public static int Count { get { return ActivePuddles.Count; } }

        public static event Action<ICoffeePuddle> PuddleAdded;
        public static event Action<ICoffeePuddle> PuddleRemoved;

        internal static void Register(ICoffeePuddle puddle)
        {
            if (puddle == null || active.Contains(puddle)) return;
            active.Add(puddle);
            if (PuddleAdded != null) PuddleAdded(puddle);
        }

        internal static void Unregister(ICoffeePuddle puddle)
        {
            if (puddle == null || !active.Remove(puddle)) return;
            if (PuddleRemoved != null) PuddleRemoved(puddle);
        }

        /// <summary>Nearest active puddle to a point, or null. maxDistance &lt;= 0 means no limit.</summary>
        public static ICoffeePuddle FindNearest(Vector3 point, float maxDistance = 0f)
        {
            ICoffeePuddle best = null;
            float bestDist = maxDistance > 0f ? maxDistance : float.MaxValue;
            for (int i = 0; i < active.Count; i++)
            {
                var p = active[i];
                if (p == null || !p.IsActive) continue;
                float d = Vector3.Distance(point, p.Position);
                if (d < bestDist) { bestDist = d; best = p; }
            }
            return best;
        }

        /// <summary>True when the point lies inside any active puddle.</summary>
        public static bool IsInsideAnyPuddle(Vector3 point)
        {
            for (int i = 0; i < active.Count; i++)
            {
                var p = active[i];
                if (p != null && p.IsActive && p.Contains(point)) return true;
            }
            return false;
        }
    }
}
