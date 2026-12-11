namespace Ashvale;

/// <summary>
/// The best result on one level
/// </summary>
public class LevelRecord
{
    /// <summary>
    /// The most stars earned on the level
    /// </summary>
    public int Stars { get; set; }

    /// <summary>
    /// The fastest clear, in seconds, or null if it hasn't been cleared
    /// </summary>
    public double? BestTime { get; set; }
}
