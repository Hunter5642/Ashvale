using System;
using System.Linq;

namespace Ashvale;

/// <summary>
/// How a cleared level went, and the stars it earned: one for clearing it, one for losing no
/// lives, and one for beating the goal time
/// </summary>
public class LevelResult
{
    /// <summary>
    /// The most stars a level can earn
    /// </summary>
    public const int MAX_STARS = 3;

    /// <summary>
    /// Seconds the level took
    /// </summary>
    public double Time { get; }

    /// <summary>
    /// Seconds to beat for the time star
    /// </summary>
    public double GoalTime { get; }

    /// <summary>
    /// Whether the knight lost a life on the level
    /// </summary>
    public bool LostLife { get; }

    /// <summary>
    /// Whether the level was cleared in the goal time or faster
    /// </summary>
    public bool BeatGoalTime => Time <= GoalTime;

    /// <summary>
    /// Which stars were earned, in order: cleared, no lives lost, beat the goal time
    /// </summary>
    public bool[] EarnedStars => new[] { true, !LostLife, BeatGoalTime };

    /// <summary>
    /// How many stars were earned, from 1 to 3
    /// </summary>
    public int Stars => EarnedStars.Count(earned => earned);

    /// <summary>
    /// Records how a level went
    /// </summary>
    /// <param name="time">Seconds the level took</param>
    /// <param name="goalTime">Seconds to beat for the time star</param>
    /// <param name="lostLife">Whether the knight lost a life on the level</param>
    public LevelResult(double time, double goalTime, bool lostLife)
    {
        if (time < 0) throw new ArgumentOutOfRangeException(nameof(time));
        if (goalTime <= 0) throw new ArgumentOutOfRangeException(nameof(goalTime));

        Time = time;
        GoalTime = goalTime;
        LostLife = lostLife;
    }
}
