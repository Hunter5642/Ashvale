using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale.Particles;

/// <summary>
/// A fiery blast when a rock hits the knight or the seal stone breaks
/// </summary>
public class ExplosionParticleSystem : ParticleSystem
{
    /// <summary>
    /// Creates the explosions
    /// </summary>
    /// <param name="game">The game</param>
    /// <param name="maxExplosions">The most explosions at once</param>
    public ExplosionParticleSystem(Game game, int maxExplosions) : base(game, maxExplosions * 25) { }

    /// <summary>
    /// Explosions use the explosion texture, added on top so they glow
    /// </summary>
    protected override void InitializeConstants()
    {
        TextureFilename = "explosion";
        MinNumParticles = 20;
        MaxNumParticles = 25;

        BlendState = BlendState.Additive;
    }

    /// <summary>
    /// Throws a flame outward, slowing to a stop by the end of its life
    /// </summary>
    /// <param name="p">The particle to start</param>
    /// <param name="where">Where it starts</param>
    protected override void InitializeParticle(ref Particle p, Vector2 where)
    {
        var velocity = RandomHelper.NextDirection() * RandomHelper.NextFloat(40, 200);
        var lifetime = RandomHelper.NextFloat(0.5f, 1.0f);
        var acceleration = -velocity / lifetime;
        var rotation = RandomHelper.NextFloat(0, MathHelper.TwoPi);
        var angularVelocity = RandomHelper.NextFloat(-MathHelper.PiOver4, MathHelper.PiOver4);

        p.Initialize(where, velocity, acceleration, Color.White, lifetime: lifetime,
                     rotation: rotation, angularVelocity: angularVelocity);
    }

    /// <summary>
    /// Grows a flame and turns it from white to orange, fading in and back out
    /// </summary>
    /// <param name="particle">The particle</param>
    /// <param name="dt">Seconds since the last update</param>
    protected override void UpdateParticle(ref Particle particle, float dt)
    {
        base.UpdateParticle(ref particle, dt);

        float normalizedLifetime = particle.TimeSinceStart / particle.Lifetime;
        float alpha = 4 * normalizedLifetime * (1 - normalizedLifetime);
        particle.Color = Color.Lerp(Color.White, Color.Orange, normalizedLifetime) * alpha;
        particle.Scale = 0.1f + 0.25f * normalizedLifetime;
    }

    /// <summary>
    /// Sets off an explosion
    /// </summary>
    /// <param name="where">Where to center it</param>
    public void PlaceExplosion(Vector2 where) => AddParticles(where);
}
