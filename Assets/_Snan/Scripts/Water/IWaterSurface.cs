using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Contract for querying water surface height, containment, and flow velocity at a world position.
    /// </summary>
    public interface IWaterSurface
    {
        /// <summary>
        /// Returns the world-space Y height of the water surface at <paramref name="worldPos"/>.
        /// </summary>
        /// <param name="worldPos">Query world position (uses XZ).</param>
        /// <returns>World Y coordinate of the water surface.</returns>
        float GetHeight(Vector3 worldPos);

        /// <summary>
        /// Returns <c>true</c> if <paramref name="worldPos"/> lies horizontally/vertically inside this water volume.
        /// </summary>
        /// <param name="worldPos">Query world position.</param>
        /// <returns><c>true</c> when contained; otherwise <c>false</c>.</returns>
        bool Contains(Vector3 worldPos);

        /// <summary>
        /// Returns the downstream flow vector (direction * speed in m/s) in world XZ at <paramref name="worldPos"/>.
        /// </summary>
        /// <param name="worldPos">Query world position.</param>
        /// <returns>2D XZ flow velocity.</returns>
        Vector2 GetFlow(Vector3 worldPos);
    }
}
