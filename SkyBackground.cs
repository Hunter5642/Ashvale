using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale;

/// <summary>
/// The view from the volcano, with the valley and castle far below. It scrolls at half speed
/// like the castle painting, and fades from an ash-filled sky to a clear one as the volcano cools
/// </summary>
public class SkyBackground
{
    private Texture2D _hot;
    private Texture2D _cool;

    /// <summary>
    /// How hot the volcano is, from 1 with the sky full of ash down to 0 once it is sealed
    /// </summary>
    public float Heat { get; set; } = 1;

    /// <summary>
    /// Loads the two skies
    /// </summary>
    /// <param name="content">The ContentManager</param>
    public void LoadContent(ContentManager content)
    {
        _hot = content.Load<Texture2D>("sky_hot");
        _cool = content.Load<Texture2D>("sky_cool");
    }

    /// <summary>
    /// Draws the clear sky with the ash-filled one over it, as solid as the volcano is hot
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Draw(_cool, Vector2.Zero, Color.White);
        if (Heat > 0) spriteBatch.Draw(_hot, Vector2.Zero, Color.White * Heat);
    }
}
