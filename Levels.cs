namespace Ashvale;

/// <summary>
/// Every level in order, with its map file, story and goal time
/// </summary>
public static class Levels
{
    /// <summary>
    /// The levels, first to last. Each goal time is about how long a clean run takes, with a
    /// little room to dodge
    /// </summary>
    public static readonly LevelInfo[] All =
    {
        new("level1.txt", "The Road to the Castle",
            "The volcano above Ashvale has woken, and rocks are raining down on the valley.\n" +
            "The villagers were caught out on the road, far from the safety of the castle.\n" +
            "Climb up to them on the ledges and carry them back to the castle gate.",
            75),
        new("level2.txt", "The Foothills",
            "The road climbs into the foothills, closer to the volcano.\n" +
            "More villagers are stranded up on the rocks, and the volcano is getting angrier.\n" +
            "Cracked ledges crumble a moment after you land on them, so keep moving.",
            80),
        new("level3.txt", "The Foot of the Volcano",
            "The last villagers are trapped right under the volcano.\n" +
            "The ledges here are small, so cover is hard to find.\n" +
            "Bring everyone home.",
            90),
        new("level4.txt", "The Top of the Volcano",
            "Everyone is home, but the volcano won't stop until its crater is sealed.\n" +
            "Carry the seal stone over your head to the very top. Rocks will chip it,\n" +
            "and if it breaks, the masons will cut you another at the bottom.",
            45)
    };
}
