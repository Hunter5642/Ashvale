using System.Linq;
using Microsoft.Xna.Framework;
using Ashvale.Particles;

namespace Ashvale;

/// <summary>
/// The ending: the camera panning over the saved town, the credits rolling, then the win screen
/// </summary>
public partial class AshvaleGame
{
    /// <summary>
    /// The road by the castle the ending is shown on, where the camera starts (with the volcano
    /// in the middle of the screen), how long it takes to pan from there to the castle, and how
    /// fast the credits roll up after it
    /// </summary>
    private const string ENDING_MAP = "level_ending.txt";
    private const float ENDING_PAN_START = 620;
    private const double ENDING_PAN_TIME = 6;
    private const float CREDITS_ROLL_SPEED = 90;

    /// <summary>
    /// Every villager rescued, five from each rescue level, cheering on the road by the gate, and
    /// where the knight stands among them
    /// </summary>
    private const int CROWD_SIZE = 15;
    private const float CROWD_LEFT = 340;
    private const float CROWD_SPACING = 42;
    private const float ENDING_KNIGHT_X = 640;

    /// <summary>
    /// Time between victory fireworks
    /// </summary>
    private const double FIREWORK_INTERVAL = 0.35;

    /// <summary>
    /// Shown under the win message
    /// </summary>
    private const string ENDING_TEXT = "The crater is sealed, and the ash is finally settling.\n" +
                                       "Every villager is safe behind the castle walls.";

    /// <summary>
    /// Time since the ending started, through the pan over the town and the credits rolling
    /// </summary>
    private double _endingTimer;

    /// <summary>
    /// Countdown to the next firework
    /// </summary>
    private double _fireworkTimer;

    /// <summary>
    /// Whether the ending is still panning over the town
    /// </summary>
    private bool EndingPanning => _endingTimer < ENDING_PAN_TIME;

    /// <summary>
    /// Whether the credits are rolling, after the pan and before the win screen
    /// </summary>
    private bool CreditsRolling => !EndingPanning && _endingTimer < ENDING_PAN_TIME + CreditsRollTime;

    /// <summary>
    /// How long the credits take to roll all the way up the screen
    /// </summary>
    private double CreditsRollTime => (WINDOW_HEIGHT + CreditsRollHeight) / CREDITS_ROLL_SPEED;

    /// <summary>
    /// How tall the rolling credits are: the title, every section, and the thank you at the end
    /// </summary>
    private float CreditsRollHeight => 2 * _font.LineSpacing + SectionsHeight(MenuText.Credits) + 40;

    /// <summary>
    /// Flashes over to the town by the castle, saved: the volcano asleep under a clear sky and
    /// everyone the knight rescued cheering on the road, as the camera starts panning from the
    /// volcano to the castle
    /// </summary>
    private void StartEnding()
    {
        _gameState = State.Won;
        _endingTimer = 0;
        _resultTimer = 0;
        _fireworkTimer = 0;
        _flashTimer = FLASH_TIME;

        LoadMap(ENDING_MAP);
        _background.Calm = true;
        _ash.Falling = false;
        _knight.FacingRight = true;
        _knight.PlaceOnGround(ENDING_KNIGHT_X, GROUND_Y);
        _villagers.Place(Enumerable.Range(0, CROWD_SIZE).Select(CrowdSpot));

        _camera.Reset();
        _camera.Position = new Vector2(ENDING_PAN_START, 0);
    }

    /// <summary>
    /// Where one villager in the cheering crowd stands, a little uneven so they don't look lined up
    /// </summary>
    /// <param name="index">Which villager, from the left</param>
    /// <returns>Where their feet go</returns>
    private static Vector2 CrowdSpot(int index)
    {
        float nudge = (index * 7 % 5 - 2) * 6;
        return new Vector2(CROWD_LEFT + index * CROWD_SPACING + nudge, GROUND_Y);
    }

    /// <summary>
    /// Pans the camera from the volcano to the castle (Space, Enter or a click skips it), rolls
    /// the credits, then shows the win screen and its stars
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateEnding(GameTime gameTime)
    {
        double seconds = gameTime.ElapsedGameTime.TotalSeconds;
        _flashTimer = System.Math.Max(_flashTimer - seconds, 0);
        _knight.Update(gameTime, _tilemap);
        _villagers.Update(gameTime, _knight.CarryPoint);
        UpdateFireworks(gameTime);

        if (EndingPanning)
        {
            _endingTimer += seconds;
            if (SkipPressed()) _endingTimer = ENDING_PAN_TIME;

            float pan = MathHelper.SmoothStep(0, 1, (float)System.Math.Min(_endingTimer / ENDING_PAN_TIME, 1));
            _camera.Position = new Vector2((1 - pan) * ENDING_PAN_START, 0);
            return;
        }

        // the credits can't be skipped
        if (CreditsRolling)
        {
            _endingTimer += seconds;
            return;
        }

        UpdateStarReveal(gameTime);
        if (Clicked(_creditsButton)) ShowCredits();
        else if (Clicked(_mainMenuButton)) ReturnToTitle();
    }

    /// <summary>
    /// Sets off fireworks over the town
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateFireworks(GameTime gameTime)
    {
        _fireworkTimer -= gameTime.ElapsedGameTime.TotalSeconds;
        if (_fireworkTimer > 0) return;

        _fireworkTimer += FIREWORK_INTERVAL;
        var where = new Vector2(_random.NextFloat(_camera.ViewLeft + 150, _camera.ViewRight - 150),
                                _random.NextFloat(80, 300));
        var colors = SparkleParticleSystem.FireworkColors;
        _sparkles.Burst(where, colors[_random.Next(colors.Length)]);
    }

    /// <summary>
    /// Draws the ending over the town: the flash during the pan, the rolling credits, then the
    /// win screen with the last level's stars and the stars from every level
    /// </summary>
    private void DrawEnding()
    {
        if (EndingPanning)
        {
            DrawFlash();
            return;
        }

        if (CreditsRolling)
        {
            DrawOverlay(Color.Black * 0.55f);
            DrawCreditsRoll();
            return;
        }

        DrawOverlay(Color.White * 0.5f);
        DrawCenteredText(_font, "You Win!", 60, Color.Gold);
        DrawCenteredText(_smallFont, ENDING_TEXT, 122, Color.White);
        DrawResult(232, $"   Total stars: {_records.TotalStars} of {Levels.All.Length * LevelResult.MAX_STARS}");
        DrawButton(_creditsButton);
        DrawButton(_mainMenuButton);
    }

    /// <summary>
    /// Draws the credits rolling up the screen over the town: the game's name, every section, and
    /// a thank you at the end
    /// </summary>
    private void DrawCreditsRoll()
    {
        float rolled = (float)((_endingTimer - ENDING_PAN_TIME) * CREDITS_ROLL_SPEED);
        float top = WINDOW_HEIGHT - rolled;

        DrawCenteredText(_font, "Ashvale", top, Color.Gold);
        float sectionsTop = top + 2 * _font.LineSpacing;
        DrawSections(MenuText.Credits, sectionsTop);
        DrawCenteredText(_font, "Thanks for Playing!", sectionsTop + SectionsHeight(MenuText.Credits) + 40, Color.Gold);
    }
}
