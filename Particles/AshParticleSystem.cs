using System;
using Microsoft.Xna.Framework;

namespace Ashvale.Particles;

/// <summary>
/// Falling ash that drifts over the screen
/// </summary>
public class AshParticleSystem : ParticleSystem
{
    /// <summary>
    /// How far past the left side of the screen ash can start
    /// </summary>
    private const int SPAWN_MARGIN = 250;

    /// <summary>
    /// Whether new ash is falling. Ash already in the air keeps drifting down
    /// </summary>
    public bool Falling { get; set; } = true;

    /// <summary>
    /// Creates the ash
    /// </summary>
    /// <param name="game">The game</param>
    public AshParticleSystem(Game game) : base(game, 700) { }

    /// <summary>
    /// Ash uses the shard texture, a flake at a time
    /// </summary>
    protected override void InitializeConstants()
    {
        TextureFilename = "shard";
        MinNumParticles = 0;
        MaxNumParticles = 1;
    }

    /// <summary>
    /// Starts a grey flake drifting down and to the right, turning as it goes
    /// </summary>
    /// <param name="p">The particle to start</param>
    /// <param name="where">Where it starts</param>
    protected override void InitializeParticle(ref Particle p, Vector2 where)
    {
        var velocity = new Vector2(RandomHelper.NextFloat(15, 45), RandomHelper.NextFloat(45, 85));
        var rotation = RandomHelper.NextFloat(0, MathHelper.TwoPi);
        var angularVelocity = RandomHelper.NextFloat(-3, 3);
        var scale = RandomHelper.NextFloat(0.25f, 0.6f);

        // a grey shade, partly see-through
        float shade = RandomHelper.NextFloat(0.25f, 0.8f);
        var color = new Color(shade, shade, shade) * RandomHelper.NextFloat(0.45f, 0.8f);

        p.Initialize(where, velocity, Vector2.Zero, color, lifetime: 15, scale: scale,
                     rotation: rotation, angularVelocity: angularVelocity);
    }

    /// <summary>
    /// Sways a flake side to side, and ends it at the road
    /// </summary>
    /// <param name="particle">The particle</param>
    /// <param name="dt">Seconds since the last update</param>
    protected override void UpdateParticle(ref Particle particle, float dt)
    {
        base.UpdateParticle(ref particle, dt);

        particle.Position.X += MathF.Sin(particle.TimeSinceStart * 2 + particle.Rotation) * 20 * dt;

        // done at the road, or that far down the screen on taller levels
        if (particle.Position.Y > Camera.ViewTop + AshvaleGame.GROUND_Y) particle.TimeSinceStart = particle.Lifetime;
    }

    /// <summary>
    /// Updates the flakes, and drops new ones just above the screen while ash is falling
    /// </summary>
    /// <param name="gameTime">The game time</param>
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (!Falling) return;

        var aboveScreen = new Rectangle((int)Camera.ViewLeft - SPAWN_MARGIN, (int)Camera.ViewTop - 20,
                                        AshvaleGame.WINDOW_WIDTH + SPAWN_MARGIN, 10);
        AddParticles(aboveScreen);
    }
}
