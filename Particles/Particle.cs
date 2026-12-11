using Microsoft.Xna.Framework;

namespace Ashvale.Particles;

/// <summary>
/// A single particle in a particle system
/// </summary>
public struct Particle
{
    /// <summary>
    /// The particle's position
    /// </summary>
    public Vector2 Position;

    /// <summary>
    /// The particle's velocity
    /// </summary>
    public Vector2 Velocity;

    /// <summary>
    /// The particle's acceleration
    /// </summary>
    public Vector2 Acceleration;

    /// <summary>
    /// The particle's rotation, in radians
    /// </summary>
    public float Rotation;

    /// <summary>
    /// How fast the particle turns
    /// </summary>
    public float AngularVelocity;

    /// <summary>
    /// How fast the particle's turning speeds up
    /// </summary>
    public float AngularAcceleration;

    /// <summary>
    /// The particle's scale
    /// </summary>
    public float Scale;

    /// <summary>
    /// How long the particle lives, in seconds
    /// </summary>
    public float Lifetime;

    /// <summary>
    /// How long the particle has been alive, in seconds
    /// </summary>
    public float TimeSinceStart;

    /// <summary>
    /// The particle's color
    /// </summary>
    public Color Color;

    /// <summary>
    /// The color the particle started with, for fading
    /// </summary>
    public Color StartColor;

    /// <summary>
    /// Whether the particle is still alive
    /// </summary>
    public bool Active => TimeSinceStart < Lifetime;

    /// <summary>
    /// Starts the particle
    /// </summary>
    /// <param name="position">Where it starts</param>
    /// <param name="velocity">Its starting velocity</param>
    /// <param name="acceleration">Its acceleration</param>
    /// <param name="color">Its starting color</param>
    /// <param name="lifetime">How long it lives, in seconds</param>
    /// <param name="scale">Its scale</param>
    /// <param name="rotation">Its starting rotation, in radians</param>
    /// <param name="angularVelocity">How fast it turns</param>
    /// <param name="angularAcceleration">How fast its turning speeds up</param>
    public void Initialize(Vector2 position, Vector2 velocity, Vector2 acceleration, Color color,
                           float lifetime = 1, float scale = 1, float rotation = 0,
                           float angularVelocity = 0, float angularAcceleration = 0)
    {
        Position = position;
        Velocity = velocity;
        Acceleration = acceleration;
        Color = color;
        StartColor = color;
        Lifetime = lifetime;
        TimeSinceStart = 0;
        Scale = scale;
        Rotation = rotation;
        AngularVelocity = angularVelocity;
        AngularAcceleration = angularAcceleration;
    }
}
