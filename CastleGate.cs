using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Ashvale.Collisions;

namespace Ashvale;

/// <summary>
/// The castle gate at the left end of the road, where the knight brings the villagers
/// </summary>
public class CastleGate
{
    /// <summary>
    /// How much the artwork is scaled. It is twice the size it's drawn at so it stays sharp
    /// when the camera zooms in
    /// </summary>
    private const float SCALE = 0.5f;

    private Texture2D _texture;

    /// <summary>
    /// The gatehouse, standing on the road at the left end. Walking into it with villagers lets
    /// them in
    /// </summary>
    public BoundingRectangle Bounds => new BoundingRectangle(
        0, AshvaleGame.GROUND_Y - _texture.Height * SCALE, _texture.Width * SCALE, _texture.Height * SCALE);

    /// <summary>
    /// The middle of the gate
    /// </summary>
    public Vector2 Center => Bounds.Center;

    /// <summary>
    /// Loads the gate's artwork
    /// </summary>
    /// <param name="content">The ContentManager to load with</param>
    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("gate");
    }

    /// <summary>
    /// Draws the gate standing on the road
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        var topLeft = new Vector2(Bounds.Left, Bounds.Top);
        spriteBatch.Draw(_texture, topLeft, null, Color.White, 0f, Vector2.Zero, SCALE, SpriteEffects.None, 0f);
    }
}
