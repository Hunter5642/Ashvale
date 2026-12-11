using Microsoft.Xna.Framework;

namespace Ashvale.Collisions;

/// <summary>
/// A rectangle used for collisions, like the knight's body
/// </summary>
public readonly struct BoundingRectangle
{
    /// <summary>
    /// The left edge
    /// </summary>
    public float Left { get; }

    /// <summary>
    /// The top edge
    /// </summary>
    public float Top { get; }

    /// <summary>
    /// How wide the rectangle is
    /// </summary>
    public float Width { get; }

    /// <summary>
    /// How tall the rectangle is
    /// </summary>
    public float Height { get; }

    /// <summary>
    /// The right edge
    /// </summary>
    public float Right => Left + Width;

    /// <summary>
    /// The bottom edge
    /// </summary>
    public float Bottom => Top + Height;

    /// <summary>
    /// The middle of the rectangle
    /// </summary>
    public Vector2 Center => new Vector2(Left + Width / 2, Top + Height / 2);

    /// <summary>
    /// Creates a rectangle from its left and top edges and its size
    /// </summary>
    /// <param name="left">The left edge</param>
    /// <param name="top">The top edge</param>
    /// <param name="width">How wide it is</param>
    /// <param name="height">How tall it is</param>
    public BoundingRectangle(float left, float top, float width, float height)
    {
        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Creates a rectangle from its top-left corner and its size
    /// </summary>
    /// <param name="topLeft">The top-left corner</param>
    /// <param name="width">How wide it is</param>
    /// <param name="height">How tall it is</param>
    public BoundingRectangle(Vector2 topLeft, float width, float height)
        : this(topLeft.X, topLeft.Y, width, height)
    {
    }

    /// <summary>
    /// Checks whether this rectangle overlaps another
    /// </summary>
    /// <param name="other">The other rectangle</param>
    /// <returns>Whether they overlap</returns>
    public bool CollidesWith(BoundingRectangle other)
    {
        return CollisionHelper.Collides(this, other);
    }

    /// <summary>
    /// Checks whether this rectangle overlaps a circle
    /// </summary>
    /// <param name="other">The circle</param>
    /// <returns>Whether they overlap</returns>
    public bool CollidesWith(BoundingCircle other)
    {
        return CollisionHelper.Collides(other, this);
    }
}
