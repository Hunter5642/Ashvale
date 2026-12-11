using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Ashvale.Collisions;

namespace Ashvale;

/// <summary>
/// The crater's huge mouth at the top of the volcano. It runs off the right edge of the world, so
/// only its left side is ever on screen: a lava lake with fire pouring out of it, until the seal
/// stone closes it
/// </summary>
public class Crater
{
    /// <summary>
    /// How far above the rim the inside pictures start
    /// </summary>
    private const float INSIDE_ABOVE_RIM = 70;

    /// <summary>
    /// How close to the rim the knight has to be to set the stone in
    /// </summary>
    private const float REACH = 30;

    /// <summary>
    /// Where each fire pours out of the lake, from the left rim, and how big it is
    /// </summary>
    private static readonly (Vector2 Offset, float Scale)[] FIRES =
    {
        (new Vector2(240, 14), 0.6f),
        (new Vector2(460, 20), 0.75f)
    };

    /// <summary>
    /// Where the bottom of the fire starts, in pixels of its artwork
    /// </summary>
    private static readonly Vector2 FIRE_BASE = new Vector2(180, 236);

    private Texture2D _lake;
    private Texture2D _lakeCool;
    private Texture2D _lid;
    private Texture2D _fire;
    private Texture2D _glow;

    /// <summary>
    /// The left rim of the mouth, where the climb ends
    /// </summary>
    public Vector2 Rim { get; private set; }

    /// <summary>
    /// The middle of the part of the lake on screen
    /// </summary>
    public Vector2 LakeMiddle => Rim + new Vector2(300, 10);

    /// <summary>
    /// Where the fires pour out of the lake, for the embers
    /// </summary>
    public Vector2[] FireSpots => FIRES.Select(fire => Rim + fire.Offset).ToArray();

    /// <summary>
    /// Loads the lake, hot and cooled, the slab that seals it, the fire and the glow
    /// </summary>
    /// <param name="content">The ContentManager to load with</param>
    public void LoadContent(ContentManager content)
    {
        _lake = content.Load<Texture2D>("crater_lake");
        _lakeCool = content.Load<Texture2D>("crater_lake_cool");
        _lid = content.Load<Texture2D>("crater_lid");
        _fire = content.Load<Texture2D>("crater_fire");
        _glow = content.Load<Texture2D>("particle");
    }

    /// <summary>
    /// Puts the mouth's left rim on a spot
    /// </summary>
    /// <param name="rim">Where the climb ends, at the edge of the hole</param>
    public void Place(Vector2 rim)
    {
        Rim = rim;
    }

    /// <summary>
    /// Whether the knight is close enough to the rim to set the stone in
    /// </summary>
    /// <param name="knight">The knight's bounding box</param>
    /// <returns>Whether he can reach</returns>
    public bool InReach(BoundingRectangle knight)
    {
        return knight.Right >= Rim.X - REACH && knight.Bottom <= Rim.Y + REACH;
    }

    /// <summary>
    /// Draws the inside of the mouth: the lake, cooling as the volcano does, and the slab sealing
    /// it. Draw it before the mountain, which has a hole cut where the mouth is
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    /// <param name="heat">How hot the volcano is, from 1 down to 0</param>
    /// <param name="closed">How far the slab has closed over the lake, from 0 to 1</param>
    public void DrawInside(SpriteBatch spriteBatch, float heat, float closed)
    {
        var topLeft = Rim - new Vector2(0, INSIDE_ABOVE_RIM);
        spriteBatch.Draw(_lakeCool, topLeft, Color.White);
        if (heat > 0) spriteBatch.Draw(_lake, topLeft, Color.White * heat);
        if (closed > 0) spriteBatch.Draw(_lid, topLeft, Color.White * closed);
    }

    /// <summary>
    /// Draws the fire pouring out of the lake, flickering and dying down as it goes out
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    /// <param name="strength">How strong the fire is, from 1 down to 0</param>
    public void DrawFire(GameTime gameTime, SpriteBatch spriteBatch, float strength)
    {
        if (strength <= 0) return;

        float time = (float)gameTime.TotalGameTime.TotalSeconds;
        for (int i = 0; i < FIRES.Length; i++)
        {
            var flicker = new Vector2(1 + 0.04f * MathF.Sin(time * 7 + i * 2),
                                      1 + 0.06f * MathF.Sin(time * 9 + i * 3) + 0.03f * MathF.Sin(time * 23 + i));

            // the fire sinks back into the lake as it goes out
            Vector2 scale = FIRES[i].Scale * flicker * new Vector2(1, strength);
            spriteBatch.Draw(_fire, Rim + FIRES[i].Offset, null, Color.White * strength, 0f, FIRE_BASE, scale,
                             SpriteEffects.None, 0f);
        }
    }

    /// <summary>
    /// Draws the glow over the lake. Draw it with additive blending
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    /// <param name="strength">How strong the glow is, from 1 down to 0</param>
    public void DrawGlow(GameTime gameTime, SpriteBatch spriteBatch, float strength)
    {
        if (strength <= 0) return;

        float pulse = 0.75f + 0.25f * MathF.Sin((float)gameTime.TotalGameTime.TotalSeconds * 5);
        var origin = new Vector2(_glow.Width / 2f, _glow.Height / 2f);
        var scale = new Vector2(700f / _glow.Width, 160f / _glow.Height);
        spriteBatch.Draw(_glow, LakeMiddle, null, Color.OrangeRed * (strength * pulse), 0f, origin, scale,
                         SpriteEffects.None, 0f);
    }
}
