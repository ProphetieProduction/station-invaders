using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Public view of one coffee puddle left by the glue (T-000820).
    /// Other systems (for example the magnetic cleaner robot, T-000821) read puddles only through this
    /// interface and through <see cref="CoffeePuddleRegistry"/>; they never need the concrete component.
    /// </summary>
    public interface ICoffeePuddle
    {
        /// <summary>Centre of the puddle, on the surface it lies on.</summary>
        Vector3 Position { get; }

        /// <summary>Normal of the surface the puddle lies on (floor, wall or ceiling).</summary>
        Vector3 SurfaceNormal { get; }

        /// <summary>Radius of the puddle in metres.</summary>
        float Radius { get; }

        /// <summary>Remaining coffee, 1 when fresh, 0 when dried out.</summary>
        float Amount01 { get; }

        /// <summary>False once the puddle has dried out or been cleaned.</summary>
        bool IsActive { get; }

        /// <summary>The puddle object, for systems that need to follow or remove it.</summary>
        Transform Transform { get; }

        /// <summary>True when the point is within the puddle (distance measured on the puddle surface).</summary>
        bool Contains(Vector3 point);

        /// <summary>Removes the puddle, for example when the cleaner robot has sucked it up.</summary>
        void Clean();
    }
}
