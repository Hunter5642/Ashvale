namespace Ashvale;

/// <summary>
/// One level: its map file, its name and story, and the goal time for its time star
/// </summary>
/// <param name="MapFile">The map file in Content, like "level1.txt"</param>
/// <param name="Name">The level's name, shown on its story screen</param>
/// <param name="Story">The story shown before the level starts</param>
/// <param name="GoalTime">Seconds to beat for the time star</param>
public record LevelInfo(string MapFile, string Name, string Story, double GoalTime);
