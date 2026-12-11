using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ashvale;

/// <summary>
/// Drawing the world and every screen, and the text helpers they share
/// </summary>
public partial class AshvaleGame
{
    /// <summary>
    /// What each of a level's three stars is for
    /// </summary>
    private static readonly string[] STAR_LABELS = { "Cleared", "No Lives Lost", "Beat the Goal Time" };

    /// <summary>
    /// The star artwork
    /// </summary>
    private Texture2D _starTexture;

    /// <summary>
    /// Whether this screen is drawn over the world, rather than on black
    /// </summary>
    private bool WorldShowing => _gameState is State.Title or State.Playing or State.Paused or State.Sealed
                                 or State.LevelComplete or State.GameOver or State.Won || CreditsOverWin;

    /// <summary>
    /// The reminder at the bottom of the screen of what Esc does here
    /// </summary>
    private string HintText => _gameState switch
    {
        State.Title => "Press Esc to exit, M to mute",
        State.Playing => "Press Esc to pause, M to mute",
        State.Paused => "Press Esc to resume, M to mute",
        State.Sealed => "Press Space to skip",
        State.Won when EndingPanning => "Press Space to skip",
        State.Won when CreditsRolling => "",
        _ => "Press Esc to go back, M to mute"
    };

    /// <summary>
    /// Draws the world, then the screen showing on top of it
    /// </summary>
    /// <param name="gameTime">The game time</param>
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);

        if (WorldShowing) DrawScene(gameTime);

        _spriteBatch.Begin();
        DrawScreen(gameTime);
        DrawCenteredText(_smallFont, HintText, WINDOW_HEIGHT - _smallFont.LineSpacing - 12, Color.White);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>
    /// Draws the world back to front through the camera
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void DrawScene(GameTime gameTime)
    {
        // the title screen shows only the background, the road and the knight
        bool inPlay = _gameState != State.Title;

        DrawBackgroundLayer(inPlay);
        _embers.Draw(gameTime);
        DrawTileLayer(gameTime, inPlay);
        if (inPlay) DrawShieldEffects(gameTime);
        DrawWorldLayer(inPlay);

        _dust.Draw(gameTime);
        _debris.Draw(gameTime);
        _explosions.Draw(gameTime);
        _sparkles.Draw(gameTime);
        _ash.Draw(gameTime);
    }

    /// <summary>
    /// Draws the castle painting, or the view from the volcano, and the opening eruption's rocks
    /// </summary>
    /// <param name="inPlay">Whether a level is being played</param>
    private void DrawBackgroundLayer(bool inPlay)
    {
        _spriteBatch.Begin(transformMatrix: _camera.GetTransform(ParallaxBackground.PARALLAX));

        if (IsClimbLevel) _sky.Draw(_spriteBatch);
        else _background.Draw(_spriteBatch);

        if (inPlay)
            foreach (var eruption in _eruptions) eruption.Draw(_spriteBatch);

        _spriteBatch.End();
    }

    /// <summary>
    /// Draws the tiles and rock, the gate or the crater, and the villagers
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="inPlay">Whether a level is being played</param>
    private void DrawTileLayer(GameTime gameTime, bool inPlay)
    {
        _spriteBatch.Begin(transformMatrix: _camera.GetTransform(), samplerState: SamplerState.LinearClamp);
        if (IsClimbLevel) _crater.DrawInside(_spriteBatch, _volcanoHeat, _lidClosed);
        _tilemap.Draw(_spriteBatch);
        if (IsClimbLevel) _crater.DrawFire(gameTime, _spriteBatch, FireStrength);
        else _gate.Draw(_spriteBatch);
        if (inPlay) _villagers.Draw(_spriteBatch);
        _spriteBatch.End();

        if (!IsClimbLevel) return;

        // the crater's lava glow, dying out as the volcano cools
        _spriteBatch.Begin(transformMatrix: _camera.GetTransform(), blendState: BlendState.Additive);
        _crater.DrawGlow(gameTime, _spriteBatch, FireStrength);
        _spriteBatch.End();
    }

    /// <summary>
    /// Draws the 3D shield power-up and the glow behind the raised shield, both behind the knight
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void DrawShieldEffects(GameTime gameTime)
    {
        if (_shield.Waiting)
        {
            Graphics3D.Begin(GraphicsDevice);
            _shield.Draw(_camera.GetTransform(), Graphics3D.Projection(GraphicsDevice.Viewport));
        }

        if (_knight.Shield.Raised)
        {
            _spriteBatch.Begin(transformMatrix: _camera.GetTransform(), blendState: BlendState.Additive);
            _knight.DrawShieldHalo(gameTime, _spriteBatch);
            _spriteBatch.End();
        }
    }

    /// <summary>
    /// Draws the falling rocks, the knight and the seal stone
    /// </summary>
    /// <param name="inPlay">Whether a level is being played</param>
    private void DrawWorldLayer(bool inPlay)
    {
        _spriteBatch.Begin(transformMatrix: _camera.GetTransform());

        if (inPlay)
            foreach (var boulder in _boulders) boulder.Draw(_spriteBatch);

        _knight.Draw(_spriteBatch);
        if (_knight.HoldingStone) _stone.Draw(_spriteBatch, Color.White);
        if (_gameState == State.Sealed) DrawSealStoneFlight();

        _spriteBatch.End();
    }

    /// <summary>
    /// Draws the text and buttons of whichever screen is showing
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void DrawScreen(GameTime gameTime)
    {
        switch (_gameState)
        {
            case State.Title:
                DrawCenteredText(_font, "Ashvale", 30, Color.Gold);
                DrawButtons(_continueButton, _newGameButton, _settingsButton, _quitButton);
                break;

            case State.Settings:
                DrawCenteredText(_font, "Settings", 60, Color.Gold);
                DrawButtons(_controlsButton, _howToPlayButton, _creditsButton, _backButton);
                break;

            case State.Controls:
                DrawCenteredText(_font, "Controls", 30, Color.Gold);
                DrawControls();
                DrawButton(_backButton);
                break;

            case State.HowToPlay:
                DrawCenteredText(_font, "How to Play", 30, Color.Gold);
                DrawSections(MenuText.HowToPlay);
                DrawButton(_backButton);
                break;

            case State.Credits:
                if (CreditsOverWin) DrawOverlay(Color.Black * 0.7f);
                DrawCenteredText(_font, "Thanks for Playing!", 30, Color.Gold);
                DrawSections(MenuText.Credits);
                DrawButton(_backButton);
                break;

            case State.Story:
                DrawStoryScreen();
                break;

            case State.Playing:
                DrawHud(gameTime);
                break;

            case State.Paused:
                DrawPausedScreen();
                break;

            case State.LevelComplete:
                DrawLevelCompleteScreen();
                break;

            case State.GameOver:
                DrawOverlay(Color.Black * 0.6f);
                DrawCenteredText(_font, "Game Over", 170, Color.OrangeRed);
                DrawCenteredText(_smallFont, $"You made it to level {_level + 1}: {CurrentLevel.Name}", 240, Color.White);
                DrawButtons(_playAgainButton, _mainMenuButton);
                break;

            case State.Sealed:
                DrawFlash();
                float fadeIn = MathHelper.Clamp((float)_sealedTimer - 0.5f, 0, 1);
                DrawCenteredText(_font, "The volcano is sealed!", 130, Color.Gold * fadeIn);
                break;

            case State.Won:
                DrawEnding();
                break;
        }
    }

    /// <summary>
    /// Draws the story shown before a level, with the lives left and, once the level has been
    /// cleared, its goal time and best result
    /// </summary>
    private void DrawStoryScreen()
    {
        DrawCenteredText(_smallFont, $"Level {_level + 1} of {Levels.All.Length}", 70, Color.Gold);
        DrawCenteredText(_font, CurrentLevel.Name, 110, Color.Gold);
        DrawCenteredText(_smallFont, CurrentLevel.Story, 205, Color.White);

        int alreadySafe = _resume?.SafeVillagers.Count ?? 0;
        string resuming = alreadySafe > 0 ? $"   Villagers already safe: {alreadySafe}" : "";
        DrawCenteredText(_smallFont, $"Lives: {_lives}{resuming}", 335, Color.White);

        DrawGoalTimeAndBest(372);
        DrawButton(_beginButton);
    }

    /// <summary>
    /// Draws the pause screen over the frozen level
    /// </summary>
    private void DrawPausedScreen()
    {
        DrawOverlay(Color.Black * 0.6f);
        DrawCenteredText(_font, "Paused", 130, Color.Gold);
        DrawCenteredText(_smallFont, $"Level {_level + 1}: {CurrentLevel.Name}", 205, Color.White);
        DrawCenteredText(_smallFont, StatusText, 240, Color.White);
        DrawCenteredText(_smallFont, $"Time: {FormatTime(_levelTime)}{GoalTimeIfCleared}", 275, Color.White);
        DrawButtons(_resumeButton, _mainMenuButton);
    }

    /// <summary>
    /// Draws the level complete screen, with the level's stars
    /// </summary>
    private void DrawLevelCompleteScreen()
    {
        DrawOverlay(Color.White * 0.5f);
        DrawCenteredText(_font, "Level Complete!", 100, Color.Gold);
        DrawResult(205, "");
        if (_gainedLife) DrawCenteredText(_smallFont, "You earned an extra life!", 315, Color.White);
        DrawButtons(_nextLevelButton, _mainMenuButton);
    }

    /// <summary>
    /// Draws the last level's stars with what each is for, then its time and goal time
    /// </summary>
    /// <param name="y">The height of the stars' middles</param>
    /// <param name="extra">More text for the end of the time line</param>
    private void DrawResult(float y, string extra)
    {
        if (_lastResult == null) return;

        float spacing = 260;
        bool[] earned = _lastResult.EarnedStars;
        for (int i = 0; i < earned.Length; i++)
        {
            float x = WINDOW_WIDTH / 2f + (i - (earned.Length - 1) / 2f) * spacing;
            bool lit = earned[i] && i < StarsShown;
            DrawStar(new Vector2(x, y), 56, lit, lit ? StarPop(i) : 1);

            Vector2 labelSize = _smallFont.MeasureString(STAR_LABELS[i]);
            DrawShadowedText(_smallFont, STAR_LABELS[i], new Vector2(x - labelSize.X / 2, y + 30),
                             lit ? Color.White : Color.Gray);
        }

        string best = _newBest ? "   New best!" : "";
        string times = $"Time: {FormatTime(_lastResult.Time)}   Goal time: {FormatTime(_lastResult.GoalTime)}{best}{extra}";
        DrawCenteredText(_smallFont, times, y + 68, Color.White);
    }

    /// <summary>
    /// How big a star is drawn just after it lights up, shrinking back to normal
    /// </summary>
    /// <param name="index">Which star</param>
    /// <returns>Its size, 1 being normal</returns>
    private float StarPop(int index)
    {
        double popTime = 0.25;
        double sinceLit = _resultTimer - (index + 1) * STAR_REVEAL_INTERVAL;
        return sinceLit < popTime ? 1 + 0.6f * (float)(1 - sinceLit / popTime) : 1;
    }

    /// <summary>
    /// The level's goal time for the pause screen, once the level has been cleared. Until then it
    /// stays a surprise
    /// </summary>
    private string GoalTimeIfCleared => _records.For(_level) != null
        ? $"   Goal time: {FormatTime(CurrentLevel.GoalTime)}"
        : "";

    /// <summary>
    /// Draws the level's goal time, best time and stars, once it has been cleared. The goal time
    /// stays a surprise until then
    /// </summary>
    /// <param name="y">The height to draw at</param>
    private void DrawGoalTimeAndBest(float y)
    {
        LevelRecord best = _records.For(_level);
        if (best == null) return;

        string text = $"Goal time: {FormatTime(CurrentLevel.GoalTime)}   Best: {FormatTime(best.BestTime.Value)}  ";
        float starSize = 28;
        float starsWidth = LevelResult.MAX_STARS * starSize;
        Vector2 size = _smallFont.MeasureString(text);
        float left = (WINDOW_WIDTH - size.X - starsWidth) / 2;
        DrawShadowedText(_smallFont, text, new Vector2(left, y), Color.White);

        for (int i = 0; i < LevelResult.MAX_STARS; i++)
        {
            var center = new Vector2(left + size.X + (i + 0.5f) * starSize, y + size.Y / 2);
            DrawStar(center, starSize, i < best.Stars, 1);
        }
    }

    /// <summary>
    /// Draws one star with a drop shadow, lit if earned and grey if not
    /// </summary>
    /// <param name="center">Where its middle goes</param>
    /// <param name="size">How wide it is drawn</param>
    /// <param name="earned">Whether it is earned</param>
    /// <param name="pop">How much bigger than normal to draw it</param>
    private void DrawStar(Vector2 center, float size, bool earned, float pop)
    {
        var origin = new Vector2(_starTexture.Width / 2f, _starTexture.Height / 2f);
        float scale = size / _starTexture.Width * pop;

        _spriteBatch.Draw(_starTexture, center + new Vector2(3, 3), null, Color.Black * 0.5f, 0f, origin, scale,
                          SpriteEffects.None, 0f);
        _spriteBatch.Draw(_starTexture, center, null, earned ? Color.White : Color.DimGray, 0f, origin, scale,
                          SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Draws the controls table
    /// </summary>
    private void DrawControls()
    {
        float actionX = 260;
        float keyX = 700;
        float y = 100;
        float rowHeight = _smallFont.LineSpacing + 6;

        _spriteBatch.DrawString(_smallFont, "Action", new Vector2(actionX, y), Color.Gold);
        _spriteBatch.DrawString(_smallFont, "Key", new Vector2(keyX, y), Color.Gold);
        y += rowHeight;

        for (int i = 0; i < MenuText.Controls.GetLength(0); i++)
        {
            _spriteBatch.DrawString(_smallFont, MenuText.Controls[i, 0], new Vector2(actionX, y), Color.White);
            _spriteBatch.DrawString(_smallFont, MenuText.Controls[i, 1], new Vector2(keyX, y), Color.White);
            y += rowHeight;
        }
    }

    /// <summary>
    /// Draws a list of gold headings, each with its text under it, like the how to play screen
    /// </summary>
    /// <param name="sections">Each heading and its text</param>
    /// <param name="top">How far down the screen the first heading goes</param>
    private void DrawSections(string[,] sections, float top = 90)
    {
        float y = top;

        for (int i = 0; i < sections.GetLength(0); i++)
        {
            DrawCenteredText(_smallFont, sections[i, 0], y, Color.Gold);
            y += _smallFont.LineSpacing;

            DrawCenteredText(_smallFont, sections[i, 1], y, Color.White);
            y += sections[i, 1].Split('\n').Length * _smallFont.LineSpacing + 6;
        }
    }

    /// <summary>
    /// How tall a list of headings and their text is, drawn by DrawSections
    /// </summary>
    /// <param name="sections">Each heading and its text</param>
    /// <returns>The height in pixels</returns>
    private float SectionsHeight(string[,] sections)
    {
        float height = 0;
        for (int i = 0; i < sections.GetLength(0); i++)
            height += (1 + sections[i, 1].Split('\n').Length) * _smallFont.LineSpacing + 6;
        return height;
    }

    /// <summary>
    /// Writes a time as minutes and seconds, like 1:05
    /// </summary>
    /// <param name="seconds">The time in seconds</param>
    /// <returns>The time as text</returns>
    private static string FormatTime(double seconds)
    {
        return System.TimeSpan.FromSeconds(seconds).ToString(@"m\:ss");
    }

    /// <summary>
    /// Draws buttons
    /// </summary>
    /// <param name="buttons">The buttons to draw</param>
    private void DrawButtons(params Button[] buttons)
    {
        foreach (Button button in buttons) DrawButton(button);
    }

    /// <summary>
    /// Draws a button, highlighted when the mouse is over it
    /// </summary>
    /// <param name="button">The button to draw</param>
    private void DrawButton(Button button)
    {
        button.Draw(_spriteBatch, _font, _whitePixel, _currentMouseState.Position);
    }

    /// <summary>
    /// Tints the whole screen
    /// </summary>
    /// <param name="color">The tint color</param>
    private void DrawOverlay(Color color)
    {
        _spriteBatch.Draw(_whitePixel, new Rectangle(0, 0, WINDOW_WIDTH, WINDOW_HEIGHT), color);
    }

    /// <summary>
    /// Draws the white flash, fading as its time runs out
    /// </summary>
    private void DrawFlash()
    {
        DrawOverlay(Color.White * (float)(_flashTimer / FLASH_TIME));
    }

    /// <summary>
    /// Draws text centered across the window, with a drop shadow
    /// </summary>
    /// <param name="font">The font to draw the text in</param>
    /// <param name="text">The text, which may be several lines</param>
    /// <param name="y">The height to start drawing at</param>
    /// <param name="color">The color to draw the text in</param>
    private void DrawCenteredText(SpriteFont font, string text, float y, Color color)
    {
        foreach (string line in text.Split('\n'))
        {
            Vector2 size = font.MeasureString(line);
            DrawShadowedText(font, line, new Vector2((WINDOW_WIDTH - size.X) / 2, y), color);
            y += font.LineSpacing;
        }
    }

    /// <summary>
    /// Draws text with a drop shadow
    /// </summary>
    /// <param name="font">The font to draw the text in</param>
    /// <param name="text">The text</param>
    /// <param name="position">Where its top-left corner goes</param>
    /// <param name="color">The color to draw the text in</param>
    private void DrawShadowedText(SpriteFont font, string text, Vector2 position, Color color)
    {
        // the shadow fades along with the text
        _spriteBatch.DrawString(font, text, position + new Vector2(3, 3), Color.Black * (0.75f * color.A / 255f));
        _spriteBatch.DrawString(font, text, position, color);
    }
}
