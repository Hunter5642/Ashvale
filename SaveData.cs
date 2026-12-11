using System.Collections.Generic;

namespace Ashvale;

/// <summary>
/// The saved game: the level, the lives, the villagers already safe, and the time so far
/// </summary>
public class SaveData
{
    /// <summary>
    /// The save file's name, in the player's app data folder
    /// </summary>
    private const string FILE_NAME = "ashvale_save.json";

    /// <summary>
    /// Which level the knight is on, counting from 0
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// How many lives the knight has left
    /// </summary>
    public int Lives { get; set; }

    /// <summary>
    /// Which of the level's villagers are already through the gate, by their order in the map file
    /// </summary>
    public List<int> SafeVillagers { get; set; } = new();

    /// <summary>
    /// Seconds spent on the level so far, for its time star
    /// </summary>
    public double LevelTime { get; set; }

    /// <summary>
    /// Whether the knight has lost a life on the level, or broken the seal stone, for its no-hit star
    /// </summary>
    public bool LostLife { get; set; }

    /// <summary>
    /// Whether there is a save file to continue from
    /// </summary>
    public static bool Exists => SaveFiles.Exists(FILE_NAME);

    /// <summary>
    /// Writes the save file. If it can't be written, the game carries on without it
    /// </summary>
    public void Save() => SaveFiles.Write(FILE_NAME, this);

    /// <summary>
    /// Reads the save file
    /// </summary>
    /// <returns>The save, or null if there isn't one or it can't be read</returns>
    public static SaveData Load() => SaveFiles.Read<SaveData>(FILE_NAME);

    /// <summary>
    /// Deletes the save file
    /// </summary>
    public static void Delete() => SaveFiles.Delete(FILE_NAME);
}
