using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale;

/// <summary>
/// Solid ground shaped by a line across the level, like the slopes and cliffs of the volcano.
/// Everything below the line is rock: it can be walked up, but not walked or jumped through
/// </summary>
public class Terrain
{
    /// <summary>
    /// How much higher the ground ahead can be before it counts as a wall
    /// </summary>
    private const float WALL_HEIGHT = 40;

    /// <summary>
    /// How far the ground can drop away under something walking before it falls instead of
    /// following the slope down
    /// </summary>
    private const float STICK_DISTANCE = 14;

    /// <summary>
    /// The top of the rock, left to right. Two points with the same X make a cliff
    /// </summary>
    private readonly List<Vector2> _ground;

    private readonly string _textureName;

    private Texture2D _rock;
    private Texture2D _lava;

    /// <summary>
    /// How hot the volcano is, from 1 with its cracks glowing down to 0 once it is sealed
    /// </summary>
    public float Heat { get; set; } = 1;

    /// <summary>
    /// Constructs the ground from its line
    /// </summary>
    /// <param name="ground">The top of the rock, left to right</param>
    /// <param name="textureName">The painting of the rock, with "_lava" added for its glowing cracks</param>
    public Terrain(IEnumerable<Vector2> ground, string textureName)
    {
        if (ground == null) throw new ArgumentNullException(nameof(ground));

        _ground = ground.ToList();
        if (_ground.Count < 2) throw new ArgumentException("The ground needs at least two points.", nameof(ground));

        _textureName = textureName;
    }

    /// <summary>
    /// Reads the ground line from a map file's line, like "0,1360 260,1360 760,1240"
    /// </summary>
    /// <param name="points">The points, separated by spaces</param>
    /// <returns>The points</returns>
    public static List<Vector2> ParsePoints(string points)
    {
        return points.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                     .Select(point => point.Split(','))
                     .Select(xy => new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture),
                                               float.Parse(xy[1], CultureInfo.InvariantCulture)))
                     .ToList();
    }

    /// <summary>
    /// Loads the painting of the rock and its glowing cracks
    /// </summary>
    /// <param name="content">The ContentManager</param>
    public void LoadContent(ContentManager content)
    {
        _rock = content.Load<Texture2D>(_textureName);
        _lava = content.Load<Texture2D>(_textureName + "_lava");
    }

    /// <summary>
    /// Finds the top of the rock at a point across the level
    /// </summary>
    /// <param name="x">The world X</param>
    /// <returns>The world Y of the top of the rock</returns>
    public float HeightAt(float x)
    {
        if (x <= _ground[0].X) return _ground[0].Y;

        for (int i = 0; i < _ground.Count - 1; i++)
        {
            Vector2 start = _ground[i];
            Vector2 end = _ground[i + 1];

            // a cliff has no width, so it is skipped
            if (end.X <= start.X) continue;

            if (x < end.X) return MathHelper.Lerp(start.Y, end.Y, (x - start.X) / (end.X - start.X));
        }

        return _ground[^1].Y;
    }

    /// <summary>
    /// Whether the ground at a point is too high to walk into from a height
    /// </summary>
    /// <param name="x">Where the leading edge is</param>
    /// <param name="feet">How high the feet are</param>
    /// <returns>Whether it is a wall</returns>
    public bool IsWall(float x, float feet)
    {
        return HeightAt(x) < feet - WALL_HEIGHT;
    }

    /// <summary>
    /// Checks whether something falling hit the rock this frame: landing on top of it, or running
    /// into the side of a cliff
    /// </summary>
    /// <param name="x">The middle of its bottom</param>
    /// <param name="oldBottom">Its bottom last frame</param>
    /// <param name="newBottom">Its bottom now</param>
    /// <param name="top">Where it stops: the top of the rock, or where it hit the cliff</param>
    /// <returns>Whether it hit</returns>
    public bool TryLand(float x, float oldBottom, float newBottom, out float top)
    {
        top = 0;
        if (newBottom < oldBottom) return false;

        float ground = HeightAt(x);
        if (newBottom < ground) return false;

        // from above it lands on top, from the side it stops where it is
        top = oldBottom <= ground + Tilemap.LANDING_TOLERANCE ? ground : newBottom;
        return true;
    }

    /// <summary>
    /// Keeps something walking on the ground as it goes up or down a slope
    /// </summary>
    /// <param name="x">The middle of its feet</param>
    /// <param name="feet">How high its feet are</param>
    /// <param name="top">The top of the rock under it</param>
    /// <returns>Whether it is still on the rock, rather than walking off a drop</returns>
    public bool TryFollow(float x, float feet, out float top)
    {
        top = HeightAt(x);
        return feet >= top - STICK_DISTANCE;
    }

    /// <summary>
    /// Draws the rock, with its cracks glowing as hot as the volcano is
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Draw(_rock, Vector2.Zero, Color.White);
        if (Heat > 0) spriteBatch.Draw(_lava, Vector2.Zero, Color.White * Heat);
    }
}
