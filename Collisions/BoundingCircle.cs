using Microsoft.Xna.Framework;

namespace Ashvale.Collisions;

/// <summary>
/// A circle used for collisions, like a falling rock
/// </summary>
public readonly struct BoundingCircle
{
    /// <summary>
    /// The middle of the circle
    /// </summary>
    public Vector2 Center { get; }

    /// <summary>
    /// The circle's radius
    /// </summary>
    public float Radius { get; }

    /// <summary>
    /// Creates a circle
    /// </summary>
    /// <param name="center">The middle of the circle</param>
    /// <param name="radius">The circle's radius</param>
    public BoundingCircle(Vector2 center, float radius)
    {
        Center = center;
        Radius = radius;
    }
}
