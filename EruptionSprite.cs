using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale;

/// <summary>
/// A rock thrown out of the volcano at the start of a run, for show
/// </summary>
public class EruptionSprite
{
    /// <summary>
    /// Seconds for one full spin
    /// </summary>
    private const double SPIN_TIME = 0.6;

    /// <summary>
    /// How much the rock artwork is scaled, so it is drawn 48 pixels wide
    /// </summary>
    private const float SCALE = 0.375f;

    /// <summary>
    /// Half the drawn size
    /// </summary>
    private const float HALF_SIZE = RockAnimation.ART_SIZE / 2f * SCALE;

    /// <summary>
    /// The game's random number generator
    /// </summary>
    private readonly MathHelper.Random _random;

    private readonly RockAnimation _animation = new RockAnimation(SPIN_TIME);

    private Vector2 _position;

    private Vector2 _velocity;

    /// <summary>
    /// Whether the rock is still on screen
    /// </summary>
    public bool Active { get; private set; }

    /// <summary>
    /// Constructs a new eruption rock
    /// </summary>
    /// <param name="random">The game's random number generator</param>
    public EruptionSprite(MathHelper.Random random)
    {
        _random = random;
    }

    /// <summary>
    /// Loads the rock artwork
    /// </summary>
    /// <param name="content">The ContentManager</param>
    public void LoadContent(ContentManager content)
    {
        _animation.LoadContent(content);
    }

    /// <summary>
    /// Throws this rock up out of the volcano
    /// </summary>
    public void Erupt()
    {
        // the volcano on screen at the start
        _position = ParallaxBackground.VolcanoMouths[0];
        _velocity = new Vector2(0, -_random.NextFloat(140, 260));
        Active = true;
    }

    /// <summary>
    /// Takes this rock out of play
    /// </summary>
    public void Reset()
    {
        Active = false;
    }

    /// <summary>
    /// Flies the rock in a straight line until it leaves the screen
    /// </summary>
    /// <param name="gameTime">The game time</param>
    public void Update(GameTime gameTime)
    {
        if (!Active) return;

        _position += _velocity * (float)gameTime.ElapsedGameTime.TotalSeconds;

        _animation.Update(gameTime);

        // done once off the screen
        if (_position.Y + HALF_SIZE < 0
            || _position.X + HALF_SIZE < 0
            || _position.X - HALF_SIZE > AshvaleGame.WINDOW_WIDTH
            || _position.Y - HALF_SIZE > AshvaleGame.WINDOW_HEIGHT)
        {
            Active = false;
        }
    }

    /// <summary>
    /// Draws the rock
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!Active) return;

        _animation.Draw(spriteBatch, _position, SCALE);
    }
}
