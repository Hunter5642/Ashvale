using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale;

/// <summary>
/// A cracked ledge that holds for a moment after the knight lands on it, then falls away and
/// comes back a few seconds later
/// </summary>
public class CrumblingLedge
{
    /// <summary>
    /// How long it holds once he lands on it, and how long it is gone before it comes back
    /// </summary>
    public const double CRUMBLE_TIME = 0.6;
    public const double GONE_TIME = 4;

    /// <summary>
    /// How long its pieces take to drop out of sight, and how long it takes to fade back in at the
    /// end of the time it is gone
    /// </summary>
    private const double FALL_TIME = 0.6;
    private const double FADE_IN_TIME = 0.6;

    private readonly int _length;
    private readonly float _tileWidth;

    /// <summary>
    /// Time left before it falls once it starts cracking, and time left before it comes back
    /// </summary>
    private double _crumbleTimer;
    private double _goneTimer;

    /// <summary>
    /// Its left edge in the world
    /// </summary>
    public float Left { get; }

    /// <summary>
    /// Its right edge in the world
    /// </summary>
    public float Right => Left + _length * _tileWidth;

    /// <summary>
    /// Its top in the world
    /// </summary>
    public float Top { get; }

    /// <summary>
    /// The middle of its top
    /// </summary>
    public Vector2 Center => new Vector2((Left + Right) / 2, Top);

    /// <summary>
    /// Whether it is there to stand on, cracking or not
    /// </summary>
    public bool IsSolid => _goneTimer <= 0;

    /// <summary>
    /// Whether it is cracking and about to fall
    /// </summary>
    public bool IsCracking => _crumbleTimer > 0;

    /// <summary>
    /// Creates a crumbling ledge a number of tiles long
    /// </summary>
    /// <param name="left">Its left edge in the world</param>
    /// <param name="top">Its top in the world</param>
    /// <param name="length">How many tiles long it is</param>
    /// <param name="tileWidth">A tile's width in the world</param>
    public CrumblingLedge(float left, float top, int length, float tileWidth)
    {
        if (length < 1) throw new ArgumentOutOfRangeException(nameof(length));
        if (tileWidth <= 0) throw new ArgumentOutOfRangeException(nameof(tileWidth));

        Left = left;
        Top = top;
        _length = length;
        _tileWidth = tileWidth;
    }

    /// <summary>
    /// Starts it cracking, if it is whole
    /// </summary>
    /// <returns>Whether it started cracking just now</returns>
    public bool Trigger()
    {
        if (!IsSolid || IsCracking) return false;

        _crumbleTimer = CRUMBLE_TIME;
        return true;
    }

    /// <summary>
    /// Counts down to it falling, or to it coming back
    /// </summary>
    /// <param name="seconds">Seconds since the last update</param>
    /// <returns>Whether it fell just now</returns>
    public bool Update(double seconds)
    {
        if (!IsSolid)
        {
            _goneTimer = Math.Max(_goneTimer - seconds, 0);
            return false;
        }

        if (!IsCracking) return false;

        _crumbleTimer -= seconds;
        if (_crumbleTimer > 0) return false;

        _crumbleTimer = 0;
        _goneTimer = GONE_TIME;
        return true;
    }

    /// <summary>
    /// Makes it whole again, like at the start of a level
    /// </summary>
    public void Reset()
    {
        _crumbleTimer = 0;
        _goneTimer = 0;
    }

    /// <summary>
    /// Whether something standing at a height is on top of it
    /// </summary>
    /// <param name="left">Its left edge</param>
    /// <param name="right">Its right edge</param>
    /// <param name="feet">How high its feet are</param>
    /// <returns>Whether it is standing on the ledge</returns>
    public bool IsUnder(float left, float right, float feet)
    {
        return IsSolid && Overlaps(left, right) && MathF.Abs(feet - Top) <= Tilemap.LANDING_TOLERANCE;
    }

    /// <summary>
    /// Checks whether something falling landed on it this frame
    /// </summary>
    /// <param name="left">Its left edge</param>
    /// <param name="right">Its right edge</param>
    /// <param name="oldBottom">Its bottom edge last frame</param>
    /// <param name="newBottom">Its bottom edge now</param>
    /// <param name="top">The ledge's top</param>
    /// <returns>Whether it landed</returns>
    public bool TryLand(float left, float right, float oldBottom, float newBottom, out float top)
    {
        top = Top;
        return IsSolid
            && newBottom >= oldBottom
            && Top >= oldBottom - Tilemap.LANDING_TOLERANCE
            && Top <= newBottom
            && Overlaps(left, right);
    }

    /// <summary>
    /// Whether a span across the world is over the ledge
    /// </summary>
    /// <param name="left">The span's left edge</param>
    /// <param name="right">The span's right edge</param>
    /// <returns>Whether they overlap</returns>
    private bool Overlaps(float left, float right)
    {
        return right >= Left && left < Right;
    }

    /// <summary>
    /// Draws the ledge: shaking while it cracks, its pieces tumbling away as it falls, and a ghost
    /// of it fading in just before it comes back
    /// </summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with</param>
    /// <param name="tiles">The cracked ledge tiles</param>
    /// <param name="ends">The left end, middle and right end tiles in the texture</param>
    /// <param name="scale">How much the tiles are scaled</param>
    public void Draw(SpriteBatch spriteBatch, Texture2D tiles, Rectangle[] ends, float scale)
    {
        float fall = 0;
        float opacity = 1;
        float shake = 0;

        if (IsCracking)
        {
            shake = 2 * MathF.Sin((float)(CRUMBLE_TIME - _crumbleTimer) * 70);
        }
        else if (!IsSolid)
        {
            double fallenFor = GONE_TIME - _goneTimer;
            if (fallenFor < FALL_TIME)
            {
                fall = (float)fallenFor;
                opacity = 1 - (float)(fallenFor / FALL_TIME);
            }
            else if (_goneTimer < FADE_IN_TIME)
            {
                opacity = 0.5f * (1 - (float)(_goneTimer / FADE_IN_TIME));
            }
            else
            {
                return;
            }
        }

        var origin = new Vector2(ends[1].Width / 2f, ends[1].Height / 2f);
        for (int i = 0; i < _length; i++)
        {
            Rectangle source = _length == 1 ? ends[1] : i == 0 ? ends[0] : i == _length - 1 ? ends[2] : ends[1];

            // each piece drops a little differently, tipping away from the middle
            float side = i - (_length - 1) / 2f;
            var drop = new Vector2(side * 30 * fall, 1400 * fall * fall * (1 + 0.15f * (i % 2)));
            float spin = side * 2.5f * fall;

            var center = new Vector2(Left + (i + 0.5f) * _tileWidth + shake, Top + origin.Y * scale) + drop;
            spriteBatch.Draw(tiles, center, source, Color.White * opacity, spin, origin, scale, SpriteEffects.None, 0f);
        }
    }
}
