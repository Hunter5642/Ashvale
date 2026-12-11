using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale.Particles;

/// <summary>
/// Sparks for rescues and victory fireworks
/// </summary>
public class SparkleParticleSystem : ParticleSystem
{
    /// <summary>
    /// The firework colors
    /// </summary>
    public static readonly Color[] FireworkColors =
    {
        Color.Gold,
        Color.OrangeRed,
        Color.Crimson,
        Color.Aqua,
        Color.HotPink,
        Color.LimeGreen
    };

    /// <summary>
    /// The color of the current burst
    /// </summary>
    private Color _color;

    /// <summary>
    /// Creates the sparks
    /// </summary>
    /// <param name="game">The game</param>
    /// <param name="maxBursts">The most bursts of sparks at once</param>
    public SparkleParticleSystem(Game game, int maxBursts) : base(game, maxBursts * 30) { }

    /// <summary>
    /// Sparks use the glowing particle texture, added on top so they light up what's behind
    /// </summary>
    protected override void InitializeConstants()
    {
        TextureFilename = "particle";
        MinNumParticles = 22;
        MaxNumParticles = 30;

        BlendState = BlendState.Additive;
    }

    /// <summary>
    /// Throws a spark outward in the burst's color, slowing to a stop and drooping
    /// </summary>
    /// <param name="p">The particle to start</param>
    /// <param name="where">Where it starts</param>
    protected override void InitializeParticle(ref Particle p, Vector2 where)
    {
        var velocity = RandomHelper.NextDirection() * RandomHelper.NextFloat(60, 260);
        var lifetime = RandomHelper.NextFloat(0.5f, 1.0f);
        var acceleration = -velocity / lifetime + new Vector2(0, 150);
        var scale = RandomHelper.NextFloat(0.6f, 1.2f);

        p.Initialize(where, velocity, acceleration, _color, lifetime: lifetime, scale: scale);
    }

    /// <summary>
    /// Fades a spark in and back out, keeping its color
    /// </summary>
    /// <param name="particle">The particle</param>
    /// <param name="dt">Seconds since the last update</param>
    protected override void UpdateParticle(ref Particle particle, float dt)
    {
        base.UpdateParticle(ref particle, dt);

        float normalizedLifetime = particle.TimeSinceStart / particle.Lifetime;
        float alpha = 4 * normalizedLifetime * (1 - normalizedLifetime);
        particle.Color = new Color(particle.Color, alpha);
    }

    /// <summary>
    /// Sets off a burst of sparks
    /// </summary>
    /// <param name="where">Where to center the burst</param>
    /// <param name="burstColor">Its color</param>
    public void Burst(Vector2 where, Color burstColor)
    {
        _color = burstColor;
        AddParticles(where);
    }
}
