using System;
using Microsoft.Xna.Framework;

namespace Ashvale;

/// <summary>
/// The camera that scrolls, zooms and shakes the world
/// </summary>
public class Camera
{
    /// <summary>
    /// How quickly the camera catches up to the knight
    /// </summary>
    private const float FOLLOW_SHARPNESS = 6;

    /// <summary>
    /// How quickly the zoom settles
    /// </summary>
    private const float ZOOM_SHARPNESS = 4;

    /// <summary>
    /// How far down the screen the camera keeps what it follows, so there is more to see above
    /// </summary>
    private const float FOLLOW_HEIGHT = 0.55f;

    /// <summary>
    /// The game's random number generator
    /// </summary>
    private readonly MathHelper.Random _random;

    /// <summary>
    /// How far the shake moves the screen at its start, how long it lasts, its time left, and how
    /// far the screen is moved this frame
    /// </summary>
    private float _shakeMagnitude;
    private float _shakeDuration;
    private float _shakeTimer;
    private Vector2 _shakeOffset;

    /// <summary>
    /// The world position of the top-left corner of the screen
    /// </summary>
    public Vector2 Position { get; set; }

    /// <summary>
    /// The current zoom. 1 shows one window of the world
    /// </summary>
    private float _zoom = 1;

    /// <summary>
    /// The zoom the camera is easing toward
    /// </summary>
    public float TargetZoom { get; set; } = 1;

    /// <summary>
    /// The point on the screen the zoom centers on
    /// </summary>
    public Vector2 ZoomFocus { get; set; } = new Vector2(AshvaleGame.WINDOW_WIDTH / 2f, AshvaleGame.WINDOW_HEIGHT / 2f);

    /// <summary>
    /// How tall the level is. The camera only scrolls up and down on levels taller than the screen
    /// </summary>
    public float WorldHeight { get; set; } = AshvaleGame.WINDOW_HEIGHT;

    /// <summary>
    /// The left edge of the world in view
    /// </summary>
    public float ViewLeft => Position.X;

    /// <summary>
    /// The right edge of the world in view
    /// </summary>
    public float ViewRight => Position.X + AshvaleGame.WINDOW_WIDTH;

    /// <summary>
    /// The top edge of the world in view
    /// </summary>
    public float ViewTop => Position.Y;

    /// <summary>
    /// Constructs a camera
    /// </summary>
    /// <param name="random">The game's random number generator</param>
    public Camera(MathHelper.Random random)
    {
        _random = random;
    }

    /// <summary>
    /// Resets the camera to the start of the world, unzoomed and still
    /// </summary>
    public void Reset()
    {
        Position = Vector2.Zero;
        _zoom = TargetZoom = 1;
        _shakeTimer = _shakeDuration = 0;
        _shakeOffset = Vector2.Zero;
    }

    /// <summary>
    /// Jumps straight to a zoom level
    /// </summary>
    /// <param name="zoom">The zoom level</param>
    /// <param name="focus">The point on screen to zoom toward</param>
    public void SnapZoom(float zoom, Vector2 focus)
    {
        _zoom = TargetZoom = zoom;
        ZoomFocus = focus;
    }

    /// <summary>
    /// Starts the screen shaking. A weaker shake won't cut a stronger one short
    /// </summary>
    /// <param name="magnitude">How far the screen can move, in pixels</param>
    /// <param name="duration">How long the shake lasts, in seconds</param>
    public void Shake(float magnitude, float duration)
    {
        float remaining = _shakeDuration > 0 ? _shakeMagnitude * (_shakeTimer / _shakeDuration) : 0;
        if (magnitude < remaining) return;

        _shakeMagnitude = magnitude;
        _shakeDuration = duration;
        _shakeTimer = duration;
    }

    /// <summary>
    /// Slides the camera to keep a point near the middle of the screen
    /// </summary>
    /// <param name="focus">The world point to follow</param>
    /// <param name="gameTime">The game time</param>
    /// <param name="sharpness">How quickly it catches up</param>
    public void Follow(Vector2 focus, GameTime gameTime, float sharpness = FOLLOW_SHARPNESS)
    {
        float t = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Position = Vector2.Lerp(Position, PositionFor(focus), 1 - MathF.Exp(-sharpness * t));
    }

    /// <summary>
    /// Jumps the camera straight to a point
    /// </summary>
    /// <param name="focus">The world point to look at</param>
    public void SnapTo(Vector2 focus)
    {
        Position = PositionFor(focus);
    }

    /// <summary>
    /// Where the camera goes to look at a point, kept inside the world
    /// </summary>
    /// <param name="focus">The world point</param>
    /// <returns>The camera's position</returns>
    private Vector2 PositionFor(Vector2 focus)
    {
        float x = MathHelper.Clamp(focus.X - AshvaleGame.WINDOW_WIDTH / 2f,
                                   0, AshvaleGame.WORLD_WIDTH - AshvaleGame.WINDOW_WIDTH);
        float y = MathHelper.Clamp(focus.Y - AshvaleGame.WINDOW_HEIGHT * FOLLOW_HEIGHT,
                                   0, WorldHeight - AshvaleGame.WINDOW_HEIGHT);
        return new Vector2(x, y);
    }

    /// <summary>
    /// Eases the zoom and updates the shake
    /// </summary>
    /// <param name="gameTime">The game time</param>
    public void Update(GameTime gameTime)
    {
        float t = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _zoom = MathHelper.Lerp(_zoom, TargetZoom, 1 - MathF.Exp(-ZOOM_SHARPNESS * t));

        if (_shakeTimer > 0)
        {
            _shakeTimer = Math.Max(0, _shakeTimer - t);

            // fading shake in a random direction
            float strength = _shakeMagnitude * (_shakeTimer / _shakeDuration);
            float angle = _random.NextFloat(0, MathHelper.TwoPi);
            _shakeOffset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * strength;
        }
        else
        {
            _shakeOffset = Vector2.Zero;
        }
    }

    /// <summary>
    /// Builds the transform for a SpriteBatch drawing a layer
    /// </summary>
    /// <param name="parallax">How fast the layer scrolls compared to the world</param>
    /// <returns>The transform</returns>
    public Matrix GetTransform(float parallax = 1)
    {
        // zoom in a little so the shake doesn't show the edges
        float shakeCover = 1 + 2 * _shakeOffset.Length() / AshvaleGame.WINDOW_HEIGHT;

        return Matrix.CreateTranslation(-Position.X * parallax, -Position.Y * parallax, 0)
             * Matrix.CreateTranslation(-ZoomFocus.X, -ZoomFocus.Y, 0)
             * Matrix.CreateScale(_zoom * shakeCover)
             * Matrix.CreateTranslation(ZoomFocus.X + _shakeOffset.X, ZoomFocus.Y + _shakeOffset.Y, 0);
    }
}
