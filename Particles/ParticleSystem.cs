using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale.Particles;

/// <summary>
/// A pool of particles that move, fade and get reused. Each kind of effect is a class built on
/// this one, setting its texture and how its particles start and change
/// </summary>
public abstract class ParticleSystem : DrawableGameComponent
{
    /// <summary>
    /// A SpriteBatch and a ContentManager shared by every particle system
    /// </summary>
    private static SpriteBatch _spriteBatch;
    private static ContentManager _contentManager;

    /// <summary>
    /// Every particle, alive or not, and the ones free to reuse
    /// </summary>
    private readonly Particle[] _particles;
    private readonly Queue<int> _freeParticles;

    /// <summary>
    /// The particle texture, and its middle, which particles turn and scale around
    /// </summary>
    private Texture2D _texture;
    private Vector2 _origin;

    /// <summary>
    /// How the particles blend with what is behind them
    /// </summary>
    protected BlendState BlendState { get; set; } = BlendState.AlphaBlend;

    /// <summary>
    /// The particle texture's name in Content
    /// </summary>
    protected string TextureFilename { get; set; }

    /// <summary>
    /// The fewest particles one call to AddParticles adds
    /// </summary>
    protected int MinNumParticles { get; set; }

    /// <summary>
    /// The most particles one call to AddParticles adds
    /// </summary>
    protected int MaxNumParticles { get; set; }

    /// <summary>
    /// How fast this system scrolls compared to the world
    /// </summary>
    protected float Parallax { get; set; } = 1;

    /// <summary>
    /// The game's camera
    /// </summary>
    protected Camera Camera { get; private set; }

    /// <summary>
    /// Creates a particle system
    /// </summary>
    /// <param name="game">The game</param>
    /// <param name="maxParticles">The most particles alive at once</param>
    protected ParticleSystem(Game game, int maxParticles) : base(game)
    {
        _particles = new Particle[maxParticles];
        _freeParticles = new Queue<int>(maxParticles);
        for (int i = 0; i < _particles.Length; i++) _freeParticles.Enqueue(i);

        InitializeConstants();
    }

    /// <summary>
    /// Sets the texture, how many particles to add at a time, and the blend state
    /// </summary>
    protected abstract void InitializeConstants();

    /// <summary>
    /// Starts one new particle
    /// </summary>
    /// <param name="p">The particle to start</param>
    /// <param name="where">Where it starts</param>
    protected abstract void InitializeParticle(ref Particle p, Vector2 where);

    /// <summary>
    /// Moves, turns and ages a particle
    /// </summary>
    /// <param name="particle">The particle</param>
    /// <param name="dt">Seconds since the last update</param>
    protected virtual void UpdateParticle(ref Particle particle, float dt)
    {
        particle.Velocity += particle.Acceleration * dt;
        particle.Position += particle.Velocity * dt;

        particle.AngularVelocity += particle.AngularAcceleration * dt;
        particle.Rotation += particle.AngularVelocity * dt;

        particle.TimeSinceStart += dt;
    }

    /// <summary>
    /// Loads the particle texture
    /// </summary>
    protected override void LoadContent()
    {
        _contentManager ??= new ContentManager(Game.Services, "Content");
        _spriteBatch ??= new SpriteBatch(Game.GraphicsDevice);
        Camera = Game.Services.GetService<Camera>();

        if (string.IsNullOrEmpty(TextureFilename))
            throw new InvalidOperationException($"{GetType().Name} has to set TextureFilename in InitializeConstants.");

        _texture = _contentManager.Load<Texture2D>(TextureFilename);
        _origin = new Vector2(_texture.Width / 2, _texture.Height / 2);

        base.LoadContent();
    }

    /// <summary>
    /// Updates every living particle, and frees the ones that just finished
    /// </summary>
    /// <param name="gameTime">The game time</param>
    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        for (int i = 0; i < _particles.Length; i++)
        {
            if (!_particles[i].Active) continue;

            UpdateParticle(ref _particles[i], dt);
            if (!_particles[i].Active) _freeParticles.Enqueue(i);
        }

        base.Update(gameTime);
    }

    /// <summary>
    /// Draws every living particle through the camera
    /// </summary>
    /// <param name="gameTime">The game time</param>
    public override void Draw(GameTime gameTime)
    {
        _spriteBatch.Begin(blendState: BlendState, transformMatrix: Camera.GetTransform(Parallax));

        foreach (Particle p in _particles)
        {
            if (!p.Active) continue;

            _spriteBatch.Draw(_texture, p.Position, null, p.Color, p.Rotation, _origin, p.Scale, SpriteEffects.None, 0f);
        }

        _spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>
    /// Adds a burst of particles at a point
    /// </summary>
    /// <param name="where">Where they start</param>
    protected void AddParticles(Vector2 where)
    {
        int count = RandomHelper.Next(MinNumParticles, MaxNumParticles + 1);
        for (int i = 0; i < count && _freeParticles.Count > 0; i++)
            InitializeParticle(ref _particles[_freeParticles.Dequeue()], where);
    }

    /// <summary>
    /// Adds a burst of particles, each at a random point in an area
    /// </summary>
    /// <param name="where">The area they start in</param>
    protected void AddParticles(Rectangle where)
    {
        int count = RandomHelper.Next(MinNumParticles, MaxNumParticles + 1);
        for (int i = 0; i < count && _freeParticles.Count > 0; i++)
            InitializeParticle(ref _particles[_freeParticles.Dequeue()], RandomHelper.RandomPosition(where));
    }
}
