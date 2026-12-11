using Microsoft.Xna.Framework;

namespace Ashvale;

/// <summary>
/// What is shown over a level in play: the status line, the minimap, the shield or stone bar,
/// the timer, the arrow to the goal and the prompts
/// </summary>
public partial class AshvaleGame
{
    /// <summary>
    /// The minimap across the top of the screen
    /// </summary>
    private static readonly Rectangle MINIMAP = new Rectangle(WINDOW_WIDTH / 2 - 200, 72, 400, 10);

    /// <summary>
    /// The shield's energy bar, or the stone's health, under the minimap
    /// </summary>
    private static readonly Rectangle ENERGY_BAR = new Rectangle(WINDOW_WIDTH / 2 - 100, 96, 200, 10);

    /// <summary>
    /// The castle gate's and the crater's colors on the minimap and their arrows
    /// </summary>
    private static readonly Color GATE_COLOR = Color.MediumSeaGreen;
    private static readonly Color CRATER_COLOR = Color.OrangeRed;

    /// <summary>
    /// How many villagers are safe, or how far up the volcano he is, and the lives left
    /// </summary>
    private string StatusText => IsClimbLevel
        ? $"Height: {(int)(ClimbProgress * 100)}%   Lives: {_lives}"
        : $"Villagers Safe: {_villagers.SafeCount} / {_villagers.Count}   Lives: {_lives}";

    /// <summary>
    /// The level's goal, shown until the knight first moves
    /// </summary>
    private string GoalText => IsClimbLevel
        ? "Carry the seal stone to the top of the volcano"
        : "Carry every villager back to the castle gate";

    /// <summary>
    /// The middle of the gate, or the crater on the volcano
    /// </summary>
    private Vector2 GoalCenter => IsClimbLevel ? _crater.Rim : _gate.Center;

    /// <summary>
    /// The gate's or the crater's color on the minimap and its arrow
    /// </summary>
    private Color GoalColor => IsClimbLevel ? CRATER_COLOR : GATE_COLOR;

    /// <summary>
    /// Draws everything shown over a level in play
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void DrawHud(GameTime gameTime)
    {
        if (_hasMoved) DrawCenteredText(_font, $"Level {_level + 1}   {StatusText}", 20, Color.Gold);
        else DrawCenteredText(_font, GoalText, 20, Color.White);

        DrawMinimap();
        if (_knight.HoldingStone) DrawStoneHealth();
        else DrawEnergyBar();
        DrawLevelTimer();
        DrawPointer(gameTime);
        DrawPickUpPrompt();

        if (_announcement.Showing)
            DrawCenteredText(_font, _announcement.Text, 125, _announcement.Color * _announcement.Opacity);
    }

    /// <summary>
    /// Draws the minimap, with marks for the gate or the crater, the waiting villagers, the shield
    /// power-up and the knight
    /// </summary>
    private void DrawMinimap()
    {
        float toMap = (float)MINIMAP.Width / WORLD_WIDTH;

        _spriteBatch.Draw(_whitePixel, MINIMAP, Color.Black * 0.5f);

        var view = new Rectangle(MINIMAP.X + (int)(_camera.ViewLeft * toMap), MINIMAP.Y,
                                 (int)(WINDOW_WIDTH * toMap), MINIMAP.Height);
        _spriteBatch.Draw(_whitePixel, view, Color.White * 0.25f);

        DrawMinimapMark(GoalCenter.X, toMap, GoalColor);
        if (_shield.Waiting) DrawMinimapMark(_shield.Position.X, toMap, Color.LightSkyBlue);
        foreach (VillagerSprite villager in _villagers.Waiting) DrawMinimapMark(villager.Position.X, toMap, Color.Gold);

        int knightX = MINIMAP.X + (int)(_knight.Position.X * toMap);
        _spriteBatch.Draw(_whitePixel, new Rectangle(knightX - 2, MINIMAP.Y - 5, 4, MINIMAP.Height + 10), Color.White);
    }

    /// <summary>
    /// Draws one mark on the minimap
    /// </summary>
    /// <param name="worldX">Where the thing is in the world</param>
    /// <param name="toMap">How much smaller the minimap is than the world</param>
    /// <param name="color">The mark's color</param>
    private void DrawMinimapMark(float worldX, float toMap, Color color)
    {
        int x = MINIMAP.X + (int)(worldX * toMap);
        _spriteBatch.Draw(_whitePixel, new Rectangle(x - 3, MINIMAP.Y - 3, 6, MINIMAP.Height + 6), color);
    }

    /// <summary>
    /// Draws the shield's energy bar, red while it is locked after running out
    /// </summary>
    private void DrawEnergyBar()
    {
        ShieldEnergy energy = _knight.Shield;

        _spriteBatch.Draw(_whitePixel, ENERGY_BAR, Color.Black * 0.5f);
        var fill = new Rectangle(ENERGY_BAR.X, ENERGY_BAR.Y, (int)(ENERGY_BAR.Width * energy.Fraction), ENERGY_BAR.Height);
        _spriteBatch.Draw(_whitePixel, fill, energy.LockedOut ? Color.OrangeRed : Color.LightSkyBlue);

        DrawBarLabel("Shield");
    }

    /// <summary>
    /// Draws the seal stone's health as a row of blocks where the energy bar goes, red once it is
    /// close to breaking
    /// </summary>
    private void DrawStoneHealth()
    {
        int gap = 4;
        int width = (ENERGY_BAR.Width - gap * (SealStone.MAX_HEALTH - 1)) / SealStone.MAX_HEALTH;
        Color color = _stone.Health <= 2 ? Color.OrangeRed : Color.Gainsboro;

        for (int i = 0; i < SealStone.MAX_HEALTH; i++)
        {
            var block = new Rectangle(ENERGY_BAR.X + i * (width + gap), ENERGY_BAR.Y, width, ENERGY_BAR.Height);
            _spriteBatch.Draw(_whitePixel, block, i < _stone.Health ? color : Color.Black * 0.5f);
        }

        DrawBarLabel("Stone");
    }

    /// <summary>
    /// Draws a label to the left of the energy bar
    /// </summary>
    /// <param name="label">The label</param>
    private void DrawBarLabel(string label)
    {
        Vector2 size = _smallFont.MeasureString(label);
        var position = new Vector2(ENERGY_BAR.X - size.X - 12, ENERGY_BAR.Center.Y - size.Y / 2);
        DrawShadowedText(_smallFont, label, position, Color.White);
    }

    /// <summary>
    /// Draws the time spent on the level beside the energy bar
    /// </summary>
    private void DrawLevelTimer()
    {
        string text = FormatTime(_levelTime);
        Vector2 size = _smallFont.MeasureString(text);
        var position = new Vector2(ENERGY_BAR.Right + 12, ENERGY_BAR.Center.Y - size.Y / 2);
        DrawShadowedText(_smallFont, text, position, Color.White);
    }

    /// <summary>
    /// Draws an arrow at the edge of the screen pointing off screen: to the gate when the knight's
    /// hands are full or nobody is left waiting, otherwise to the nearest waiting villager. On the
    /// volcano it always points to the crater
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void DrawPointer(GameTime gameTime)
    {
        VillagerSprite nearest = _villagers.NearestWaiting(_knight.Position.X);
        bool toGoal = IsClimbLevel || _villagers.CarriedCount > 0 && (_villagers.HandsFull || nearest == null);
        if (!toGoal && nearest == null) return;

        Vector2 target = toGoal ? GoalCenter : nearest.Center;
        bool left = target.X < _camera.ViewLeft;
        bool right = target.X > _camera.ViewRight;
        if (!left && !right) return;

        string arrow = left ? "<" : ">";
        Vector2 size = _font.MeasureString(arrow);
        float nudge = 6 * (float)System.Math.Sin(gameTime.TotalGameTime.TotalSeconds * 6);
        float x = left ? 20 + nudge : WINDOW_WIDTH - 20 - size.X - nudge;

        // level with the target on screen, kept below the minimap and above the bottom
        float y = MathHelper.Clamp(Vector2.Transform(target, _camera.GetTransform()).Y, 140, WINDOW_HEIGHT - 80);
        var position = new Vector2(x, y - size.Y / 2);

        DrawShadowedText(_font, arrow, position, toGoal ? GoalColor : Color.Gold);
    }

    /// <summary>
    /// Shows "Press E" over a villager the knight is touching, or "Hands full" if he can't carry
    /// more. On the volcano, shows how to seal the crater once he reaches it
    /// </summary>
    private void DrawPickUpPrompt()
    {
        if (IsClimbLevel)
        {
            if (_crater.InReach(_knight.Bounds))
                DrawPromptOver(_knight.OverheadPoint - new Vector2(0, 70), "Press E to seal the crater");
            return;
        }

        VillagerSprite villager = _villagers.FindInReach(_knight.Bounds);
        if (villager == null) return;

        DrawPromptOver(villager.Position - new Vector2(0, 70), _villagers.HandsFull ? "Hands full" : "Press E");
    }

    /// <summary>
    /// Draws a short prompt just above a point in the world
    /// </summary>
    /// <param name="worldPoint">The point the prompt sits on</param>
    /// <param name="prompt">The prompt</param>
    private void DrawPromptOver(Vector2 worldPoint, string prompt)
    {
        Vector2 above = Vector2.Transform(worldPoint, _camera.GetTransform());
        Vector2 size = _smallFont.MeasureString(prompt);
        DrawShadowedText(_smallFont, prompt, above - new Vector2(size.X / 2, size.Y), Color.White);
    }
}
