using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale;

/// <summary>
/// The castle and volcano painting, repeated and mirrored, scrolling at half speed
/// </summary>
public class ParallaxBackground
{
    /// <summary>
    /// How fast the background scrolls compared to the world
    /// </summary>
    public const float PARALLAX = 0.5f;

    /// <summary>
    /// The volcano's mouth in one copy of the painting
    /// </summary>
    private static readonly Vector2 MOUTH_IN_TILE = new Vector2(910, 90);

    /// <summary>
    /// How many copies of the painting are needed
    /// </summary>
    private static readonly int TILE_COUNT =
        (int)MathF.Ceiling(((AshvaleGame.WORLD_WIDTH - AshvaleGame.WINDOW_WIDTH) * PARALLAX
                            + AshvaleGame.WINDOW_WIDTH) / AshvaleGame.WINDOW_WIDTH);

    /// <summary>
    /// Where each volcano's mouth is, in background coordinates
    /// </summary>
    public static readonly Vector2[] VolcanoMouths = FindMouths();

    /// <summary>
    /// The painting with the volcano erupting, and with it asleep under a clear sky
    /// </summary>
    private Texture2D _texture;
    private Texture2D _calmTexture;

    /// <summary>
    /// Whether to show the volcano asleep under a clear sky, once it has been sealed
    /// </summary>
    public bool Calm { get; set; }

    /// <summary>
    /// Finds the volcano's mouth in each copy of the painting, mirrored in every other copy
    /// </summary>
    /// <returns>Each mouth, in background coordinates</returns>
    private static Vector2[] FindMouths()
    {
        var mouths = new Vector2[TILE_COUNT];
        for (int i = 0; i < TILE_COUNT; i++)
        {
            float x = i % 2 == 0 ? MOUTH_IN_TILE.X : AshvaleGame.WINDOW_WIDTH - MOUTH_IN_TILE.X;
            mouths[i] = new Vector2(i * AshvaleGame.WINDOW_WIDTH + x, MOUTH_IN_TILE.Y);
        }
        return mouths;
    }

    /// <summary>
    /// Loads the background painting, erupting and calm
    /// </summary>
    /// <param name="content">The ContentManager</param>
    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("background");
        _calmTexture = content.Load<Texture2D>("background_calm");
    }

    /// <summary>
    /// Draws every copy of the painting
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        Texture2D painting = Calm ? _calmTexture : _texture;

        // one extra copy for screen shake
        for (int i = 0; i <= TILE_COUNT; i++)
        {
            var destination = new Rectangle(i * AshvaleGame.WINDOW_WIDTH, 0,
                                            AshvaleGame.WINDOW_WIDTH, AshvaleGame.WINDOW_HEIGHT);
            var effects = i % 2 == 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            spriteBatch.Draw(painting, destination, null, Color.White, 0f, Vector2.Zero, effects, 0f);
        }
    }
}
