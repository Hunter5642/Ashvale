using System;
using Microsoft.Xna.Framework;

namespace Ashvale;

/// <summary>
/// A short message shown on screen for a few seconds, fading out at the end
/// </summary>
public class Announcement
{
    /// <summary>
    /// How long a message stays up, and how much of that is spent fading out, in seconds
    /// </summary>
    private const double SHOW_TIME = 3;
    private const double FADE_TIME = 0.5;

    private double _timeLeft;

    /// <summary>
    /// The message
    /// </summary>
    public string Text { get; private set; } = "";

    /// <summary>
    /// The message's color, before fading
    /// </summary>
    public Color Color { get; private set; } = Color.White;

    /// <summary>
    /// Whether a message is up
    /// </summary>
    public bool Showing => _timeLeft > 0;

    /// <summary>
    /// How solid the message is, from 1 down to 0 as it fades out
    /// </summary>
    public float Opacity => (float)Math.Min(_timeLeft / FADE_TIME, 1);

    /// <summary>
    /// Puts up a message, replacing any that is showing
    /// </summary>
    /// <param name="text">The message</param>
    /// <param name="color">Its color</param>
    public void Show(string text, Color color)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("A message needs text.", nameof(text));

        Text = text;
        Color = color;
        _timeLeft = SHOW_TIME;
    }

    /// <summary>
    /// Counts down the time the message has left
    /// </summary>
    /// <param name="seconds">Seconds since the last update</param>
    public void Update(double seconds)
    {
        if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));

        _timeLeft = Math.Max(_timeLeft - seconds, 0);
    }

    /// <summary>
    /// Takes the message down right away
    /// </summary>
    public void Clear()
    {
        _timeLeft = 0;
    }
}
