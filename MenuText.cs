namespace Ashvale;

/// <summary>
/// The text on the Controls, How to Play and Credits screens
/// </summary>
public static class MenuText
{
    /// <summary>
    /// Each action and the key that does it
    /// </summary>
    public static readonly string[,] Controls =
    {
        { "Run left and right", "Arrow Keys or A and D" },
        { "Jump", "Space" },
        { "Drop through a ledge", "Down Arrow or S" },
        { "Pick up, or seal the crater", "E" },
        { "Raise the shield", "Up Arrow or W" },
        { "Press a button", "Left Mouse Button" },
        { "Mute the sound", "M" },
        { "Pause, or go back a screen", "Esc" }
    };

    /// <summary>
    /// Each How to Play heading and its text
    /// </summary>
    public static readonly string[,] HowToPlay =
    {
        { "Objective",
          "Bring the stranded villagers home to the castle, then seal the volcano for good." },
        { "What Happens",
          "Rocks rain from the sky. Climb the ledges and press E to pick up a villager.\n" +
          "Cracked ledges crumble a moment after you land on them, then come back.\n" +
          $"Carry up to {KnightSprite.MaxCarried} at once, but each one slows you down and lowers your jump.\n" +
          "Hold W to raise your shield. The spinning shield power-up refills its energy." },
        { "Winning and Losing",
          "Bring everyone through the gate to clear a level, then seal the volcano up top.\n" +
          "Rocks cost a life. On the volcano they chip the stone, and breaking it costs a life.\n" +
          $"Start with {AshvaleGame.STARTING_LIVES} lives, earn 1 more per level. " +
          "Stars: clear it, lose no lives, beat the goal time." }
    };

    /// <summary>
    /// Each credits heading and its text, shown on the Credits screen and rolled at the end
    /// </summary>
    public static readonly string[,] Credits =
    {
        { "Made by",
          "Hunter Rush, for CIS 580 at Kansas State University, Fall 2026" },
        { "Art",
          "Knight and Castle Painting: ChiliGames on OpenGameArt (CC0)\n" +
          "Made with Google Gemini: The Castle Gate, Villagers,\n" +
          "Boulders, Seal Stone, and Platforms" },
        { "Fonts, Effects and Sound",
          "MedievalSharp font by wmk69 (SIL Open Font License)\n" +
          "Particles: A tutorial from the CIS 580 class\n" +
          "Music and sound effects: made with AI" }
    };
}
