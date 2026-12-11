using System;
using Microsoft.Xna.Framework;

namespace Ashvale.Particles;

/// <summary>
/// Random numbers, directions and positions for the particle systems
/// </summary>
public static class RandomHelper
{
    private static readonly Random _random = new Random();

    /// <summary>
    /// A random whole number from 0 up to, but not including, a maximum
    /// </summary>
    /// <param name="maxValue">The number to stay under</param>
    /// <returns>The random number</returns>
    public static int Next(int maxValue) => _random.Next(maxValue);

    /// <summary>
    /// A random whole number in a range, not including the maximum
    /// </summary>
    /// <param name="minValue">The smallest number it can be</param>
    /// <param name="maxValue">The number to stay under</param>
    /// <returns>The random number</returns>
    public static int Next(int minValue, int maxValue) => _random.Next(minValue, maxValue);

    /// <summary>
    /// A random number in a range
    /// </summary>
    /// <param name="minValue">The low end of the range</param>
    /// <param name="maxValue">The high end of the range</param>
    /// <returns>The random number</returns>
    public static float NextFloat(float minValue, float maxValue)
    {
        return minValue + (float)_random.NextDouble() * (maxValue - minValue);
    }

    /// <summary>
    /// A random direction, as a vector one unit long
    /// </summary>
    /// <returns>The direction</returns>
    public static Vector2 NextDirection()
    {
        return RandomDirection(0, MathHelper.TwoPi);
    }

    /// <summary>
    /// A random direction between two angles, as a vector one unit long
    /// </summary>
    /// <param name="minAngle">The smallest angle, in radians</param>
    /// <param name="maxAngle">The largest angle, in radians</param>
    /// <returns>The direction</returns>
    public static Vector2 RandomDirection(float minAngle, float maxAngle)
    {
        float angle = NextFloat(minAngle, maxAngle);
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }

    /// <summary>
    /// A random point inside a rectangle
    /// </summary>
    /// <param name="bounds">The rectangle</param>
    /// <returns>The point</returns>
    public static Vector2 RandomPosition(Rectangle bounds)
    {
        return new Vector2(NextFloat(bounds.Left, bounds.Right), NextFloat(bounds.Top, bounds.Bottom));
    }
}
