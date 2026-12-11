using Microsoft.Xna.Framework;

namespace Ashvale.Collisions;

/// <summary>
/// Checks whether two bounding shapes overlap
/// </summary>
public static class CollisionHelper
{
    /// <summary>
    /// Checks for a collision between two rectangles
    /// </summary>
    /// <param name="a">The first rectangle</param>
    /// <param name="b">The second rectangle</param>
    /// <returns>Whether they overlap</returns>
    public static bool Collides(BoundingRectangle a, BoundingRectangle b)
    {
        return !(a.Right < b.Left || a.Left > b.Right || a.Top > b.Bottom || a.Bottom < b.Top);
    }

    /// <summary>
    /// Checks for a collision between a circle and a rectangle
    /// </summary>
    /// <param name="circle">The circle</param>
    /// <param name="rectangle">The rectangle</param>
    /// <returns>Whether they overlap</returns>
    public static bool Collides(BoundingCircle circle, BoundingRectangle rectangle)
    {
        // the point on the rectangle closest to the circle's middle
        float nearestX = MathHelper.Clamp(circle.Center.X, rectangle.Left, rectangle.Right);
        float nearestY = MathHelper.Clamp(circle.Center.Y, rectangle.Top, rectangle.Bottom);

        return Vector2.DistanceSquared(circle.Center, new Vector2(nearestX, nearestY)) <= circle.Radius * circle.Radius;
    }
}
