using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale.Particles;

/// <summary>
/// Glowing embers from the volcanoes
/// </summary>
public class EmberParticleSystem : ParticleSystem
{
    /// <summary>
    /// Where the embers rise from
    /// </summary>
    private Vector2[] _mouths;

    /// <summary>
    /// Whether the volcanoes give off a steady stream of embers. Bursts still work when they don't
    /// </summary>
    public bool Glowing { get; set; } = true;

    /// <summary>
    /// Creates the embers
    /// </summary>
    /// <param name="game">The game</param>
    /// <param name="mouths">Each volcano's mouth, in background coordinates</param>
    public EmberParticleSystem(Game game, Vector2[] mouths) : base(game, 600)
    {
        _mouths = mouths;
    }

    /// <summary>
    /// Embers use the glowing particle texture, added on top so they light up what's behind
    /// </summary>
    protected override void InitializeConstants()
    {
        TextureFilename = "particle";
        MinNumParticles = 0;
        MaxNumParticles = 1;

        BlendState = BlendState.Additive;
        Parallax = ParallaxBackground.PARALLAX;
    }

    /// <summary>
    /// Throws an ember upward, falling back as it goes
    /// </summary>
    /// <param name="p">The particle to start</param>
    /// <param name="where">Where it starts</param>
    protected override void InitializeParticle(ref Particle p, Vector2 where)
    {
        var velocity = RandomHelper.RandomDirection(-MathHelper.Pi * 0.85f, -MathHelper.Pi * 0.15f)
                     * RandomHelper.NextFloat(60, 180);
        var acceleration = new Vector2(0, 120);
        var lifetime = RandomHelper.NextFloat(1, 2.2f);
        var scale = RandomHelper.NextFloat(0.3f, 0.7f);

        p.Initialize(where, velocity, acceleration, Color.Yellow, lifetime: lifetime, scale: scale);
    }

    /// <summary>
    /// Cools an ember from yellow to orange to red as it fades
    /// </summary>
    /// <param name="particle">The particle</param>
    /// <param name="dt">Seconds since the last update</param>
    protected override void UpdateParticle(ref Particle particle, float dt)
    {
        base.UpdateParticle(ref particle, dt);

        float normalizedLifetime = particle.TimeSinceStart / particle.Lifetime;
        Color color = normalizedLifetime < 0.5f
            ? Color.Lerp(Color.Yellow, Color.OrangeRed, normalizedLifetime * 2)
            : Color.Lerp(Color.OrangeRed, Color.DarkRed, (normalizedLifetime - 0.5f) * 2);
        particle.Color = color * (1 - normalizedLifetime);
    }

    /// <summary>
    /// Moves where the embers come from: the volcanoes in the background painting, or the crater
    /// in the world on the volcano level
    /// </summary>
    /// <param name="mouths">Where they rise from</param>
    /// <param name="inBackground">Whether those are in background coordinates, scrolling at half speed</param>
    public void SetSource(Vector2[] mouths, bool inBackground)
    {
        _mouths = mouths;
        Parallax = inBackground ? ParallaxBackground.PARALLAX : 1;
    }

    /// <summary>
    /// Updates the embers, and adds new ones from every mouth while the volcanoes glow
    /// </summary>
    /// <param name="gameTime">The game time</param>
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (!Glowing) return;

        foreach (var mouth in _mouths) AddParticles(mouth);
    }

    /// <summary>
    /// Throws a big burst of embers, for an eruption
    /// </summary>
    /// <param name="where">Where, in background coordinates</param>
    public void Burst(Vector2 where)
    {
        for (int i = 0; i < 12; i++) AddParticles(where);
    }
}
