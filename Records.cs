using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Ashvale;

/// <summary>
/// The best stars and times on every level. They are kept in their own file, so they last
/// after a game is won or lost and its save is deleted
/// </summary>
public class Records
{
    /// <summary>
    /// The records file's name, in the player's app data folder
    /// </summary>
    private const string FILE_NAME = "ashvale_records.json";

    /// <summary>
    /// Each level's best result, counting from level 0
    /// </summary>
    public List<LevelRecord> Levels { get; set; } = new();

    /// <summary>
    /// The best stars from every level added up
    /// </summary>
    [JsonIgnore]
    public int TotalStars => Levels.Sum(record => record.Stars);

    /// <summary>
    /// Finds a level's best result
    /// </summary>
    /// <param name="level">The level, counting from 0</param>
    /// <returns>Its record, or null if it hasn't been cleared</returns>
    public LevelRecord For(int level)
    {
        if (level < 0 || level >= Levels.Count) return null;

        return Levels[level].BestTime.HasValue ? Levels[level] : null;
    }

    /// <summary>
    /// Keeps a level's result if it beats the best stars or the best time
    /// </summary>
    /// <param name="level">The level, counting from 0</param>
    /// <param name="result">How the level went</param>
    /// <returns>Whether it beat an earlier record. A first clear has nothing to beat</returns>
    public bool Submit(int level, LevelResult result)
    {
        if (level < 0) throw new ArgumentOutOfRangeException(nameof(level));
        if (result == null) throw new ArgumentNullException(nameof(result));

        while (Levels.Count <= level) Levels.Add(new LevelRecord());
        LevelRecord record = Levels[level];

        if (!record.BestTime.HasValue)
        {
            record.Stars = result.Stars;
            record.BestTime = result.Time;
            return false;
        }

        bool moreStars = result.Stars > record.Stars;
        bool faster = result.Time < record.BestTime.Value;
        if (moreStars) record.Stars = result.Stars;
        if (faster) record.BestTime = result.Time;

        return moreStars || faster;
    }

    /// <summary>
    /// Writes the records file. If it can't be written, the game carries on without it
    /// </summary>
    public void Save() => SaveFiles.Write(FILE_NAME, this);

    /// <summary>
    /// Reads the records file
    /// </summary>
    /// <returns>The records, or empty records if there is no file or it can't be read</returns>
    public static Records Load()
    {
        Records records = SaveFiles.Read<Records>(FILE_NAME) ?? new Records();

        // a damaged file can leave gaps in the list
        records.Levels = (records.Levels ?? new List<LevelRecord>())
            .Select(level => level ?? new LevelRecord())
            .ToList();
        return records;
    }
}
