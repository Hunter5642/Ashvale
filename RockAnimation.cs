using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale;

/// <summary>
/// A lava rock that spins as it flies, shared by the falling and erupting rocks
/// </summary>
public class RockAnimation
{
    /// <summary>
    /// The width and height of the rock artwork
    /// </summary>
    public const int ART_SIZE = 128;

    /// <summary>
    /// Seconds for one full spin
    /// </summary>
    private readonly double _spinTime;

    private Texture2D _texture;

    /// <summary>
    /// How far the rock has turned, in radians
    /// </summary>
    private float _rotation;

    /// <summary>
    /// Constructs a spinning rock
    /// </summary>
    /// <param name="spinTime">Seconds for one full spin</param>
    public RockAnimation(double spinTime)
    {
        _spinTime = spinTime;
    }

    /// <summary>
    /// Loads the rock artwork
    /// </summary>
    /// <param name="content">The ContentManager</param>
    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("rock");
    }

    /// <summary>
    /// Turns the rock
    /// </summary>
    /// <param name="gameTime">The game time</param>
    public void Update(GameTime gameTime)
    {
        _rotation += (float)(gameTime.ElapsedGameTime.TotalSeconds / _spinTime * MathHelper.TwoPi);
        _rotation %= MathHelper.TwoPi;
    }

    /// <summary>
    /// Draws the rock around its middle
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    /// <param name="position">Where the middle of the rock goes</param>
    /// <param name="scale">How big to draw the artwork</param>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, float scale)
    {
        spriteBatch.Draw(_texture, position, null, Color.White, _rotation,
                         new Vector2(ART_SIZE / 2f, ART_SIZE / 2f), scale, SpriteEffects.None, 0f);
    }
}
