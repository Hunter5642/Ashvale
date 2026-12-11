using Microsoft.Xna.Framework;

namespace Ashvale.Particles;

/// <summary>
/// Dust kicked up when a rock or the knight lands
/// </summary>
public class DustParticleSystem : ParticleSystem
{
    /// <summary>
    /// The dust's color
    /// </summary>
    private static readonly Color DUST_COLOR = new Color(150, 125, 100);

    /// <summary>
    /// Creates the dust
    /// </summary>
    /// <param name="game">The game</param>
    /// <param name="maxBursts">The most clouds of dust at once</param>
    public DustParticleSystem(Game game, int maxBursts) : base(game, maxBursts * 10) { }

    /// <summary>
    /// Dust uses the smoke texture, 6 to 10 puffs at a time
    /// </summary>
    protected override void InitializeConstants()
    {
        TextureFilename = "smoke";
        MinNumParticles = 6;
        MaxNumParticles = 10;
    }

    /// <summary>
    /// Starts a puff rolling out along the ground, slowing to a stop as it fades
    /// </summary>
    /// <param name="p">The particle to start</param>
    /// <param name="where">Where it starts</param>
    protected override void InitializeParticle(ref Particle p, Vector2 where)
    {
        // spread both ways along the ground
        float side = RandomHelper.Next(2) == 0 ? -1 : 1;
        var velocity = new Vector2(side * RandomHelper.NextFloat(40, 160), RandomHelper.NextFloat(-50, -10));
        var lifetime = RandomHelper.NextFloat(0.6f, 1.1f);
        var rotation = RandomHelper.NextFloat(0, MathHelper.TwoPi);
        var angularVelocity = RandomHelper.NextFloat(-1.5f, 1.5f);

        p.Initialize(where, velocity, -velocity / lifetime, DUST_COLOR, lifetime: lifetime,
                     rotation: rotation, angularVelocity: angularVelocity);
    }

    /// <summary>
    /// Grows a puff and fades it out
    /// </summary>
    /// <param name="particle">The particle</param>
    /// <param name="dt">Seconds since the last update</param>
    protected override void UpdateParticle(ref Particle particle, float dt)
    {
        base.UpdateParticle(ref particle, dt);

        float normalizedLifetime = particle.TimeSinceStart / particle.Lifetime;
        particle.Scale = 0.4f + 0.9f * normalizedLifetime;
        particle.Color = DUST_COLOR * (0.6f * (1 - normalizedLifetime));
    }

    /// <summary>
    /// Kicks up a cloud of dust
    /// </summary>
    /// <param name="where">Where on the ground</param>
    public void Burst(Vector2 where) => AddParticles(where);
}
