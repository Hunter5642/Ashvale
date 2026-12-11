using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Ashvale.Collisions;

namespace Ashvale;

/// <summary>
/// The seal stone the knight carries over his head up the volcano. Every rock that hits it
/// chips it, and it breaks when its health runs out
/// </summary>
public class SealStone
{
    /// <summary>
    /// How many chips the stone can take before it breaks
    /// </summary>
    public const int MAX_HEALTH = 6;

    /// <summary>
    /// The size of one frame of the artwork, and how many frames there are, from whole to badly cracked
    /// </summary>
    private const int FRAME_WIDTH = 100;
    private const int FRAME_HEIGHT = 84;
    private const int FRAME_COUNT = 4;

    /// <summary>
    /// How big the stone is drawn over his head
    /// </summary>
    private const float SCALE = 0.75f;

    private Texture2D _texture;

    /// <summary>
    /// How many more chips the stone can take
    /// </summary>
    public int Health { get; private set; } = MAX_HEALTH;

    /// <summary>
    /// Whether the stone has broken
    /// </summary>
    public bool Broken => Health <= 0;

    /// <summary>
    /// Where the bottom middle of the stone is
    /// </summary>
    public Vector2 Position { get; set; }

    /// <summary>
    /// The stone's bounding box, where it catches rocks
    /// </summary>
    public BoundingRectangle Bounds => new BoundingRectangle(
        Position.X - FRAME_WIDTH * SCALE / 2, Position.Y - FRAME_HEIGHT * SCALE, FRAME_WIDTH * SCALE, FRAME_HEIGHT * SCALE);

    /// <summary>
    /// The middle of the stone
    /// </summary>
    public Vector2 Center => Bounds.Center;

    /// <summary>
    /// Which frame of the artwork to draw: more cracked the less health it has left
    /// </summary>
    public int DamageFrame => Math.Min(FRAME_COUNT - 1, (MAX_HEALTH - Health + 1) / 2);

    /// <summary>
    /// Loads the stone's artwork
    /// </summary>
    /// <param name="content">The ContentManager</param>
    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("stone");
    }

    /// <summary>
    /// Takes a chip out of the stone
    /// </summary>
    public void Chip()
    {
        if (Broken) return;

        Health--;
    }

    /// <summary>
    /// Makes the stone whole again
    /// </summary>
    public void Repair()
    {
        Health = MAX_HEALTH;
    }

    /// <summary>
    /// Draws the stone over the knight's head, cracked as much as it is damaged
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    /// <param name="color">Its color, faded while the knight flashes after a hit</param>
    public void Draw(SpriteBatch spriteBatch, Color color)
    {
        DrawAt(spriteBatch, Position, new Vector2(SCALE), color);
    }

    /// <summary>
    /// Draws the stone somewhere else, like flying into the crater as it is sealed
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    /// <param name="bottom">Where its bottom middle goes</param>
    /// <param name="scale">How wide and how tall to draw it</param>
    /// <param name="color">Its color</param>
    public void DrawAt(SpriteBatch spriteBatch, Vector2 bottom, Vector2 scale, Color color)
    {
        var source = new Rectangle(DamageFrame * FRAME_WIDTH, 0, FRAME_WIDTH, FRAME_HEIGHT);
        var origin = new Vector2(FRAME_WIDTH / 2f, FRAME_HEIGHT);
        spriteBatch.Draw(_texture, bottom, source, color, 0f, origin, scale, SpriteEffects.None, 0f);
    }
}
