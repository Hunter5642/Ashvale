using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Ashvale.Particles;

namespace Ashvale;

/// <summary>
/// The game. This file sets everything up and runs the menus; the rest is split by what it does:
/// AshvaleGame.Levels.cs (starting, saving and clearing levels), AshvaleGame.Play.cs (a level in
/// play), AshvaleGame.Volcano.cs (the climb and sealing the crater), AshvaleGame.Ending.cs (the
/// ending and credits), AshvaleGame.Draw.cs (the world and the screens) and AshvaleGame.Hud.cs
/// (what is shown over a level in play)
/// </summary>
public partial class AshvaleGame : Game
{
    /// <summary>
    /// Which screen is showing
    /// </summary>
    public enum State
    {
        Title,
        Settings,
        Controls,
        HowToPlay,
        Credits,
        Story,
        Playing,
        Paused,
        LevelComplete,
        GameOver,
        Sealed,
        Won
    }

    /// <summary>
    /// The window size, twice the size of the background art
    /// </summary>
    public const int WINDOW_WIDTH = 1200;
    public const int WINDOW_HEIGHT = 600;

    /// <summary>
    /// How wide the world is: three screens
    /// </summary>
    public const int WORLD_WIDTH = WINDOW_WIDTH * 3;

    /// <summary>
    /// The top of the road
    /// </summary>
    public const int GROUND_Y = 560;

    /// <summary>
    /// Lives at the start, and the most the knight can have
    /// </summary>
    public const int STARTING_LIVES = 3;
    private const int MAX_LIVES = 5;

    /// <summary>
    /// Where the knight and the buttons are on the title screen
    /// </summary>
    private const float TITLE_KNIGHT_X = 380;
    private const float TITLE_KNIGHT_Y = WINDOW_HEIGHT / 2 + 40;
    private const int TITLE_BUTTONS_X = 860;

    /// <summary>
    /// Music volume, normally and while paused or a level's result is showing
    /// </summary>
    private const float MUSIC_VOLUME = 0.5f;
    private const float MUSIC_DUCKED_VOLUME = 0.2f;

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    /// <summary>
    /// The game's font, and a smaller copy of it for longer text
    /// </summary>
    private SpriteFont _font;
    private SpriteFont _smallFont;

    /// <summary>
    /// A single white pixel, stretched for boxes and overlays
    /// </summary>
    private Texture2D _whitePixel;

    /// <summary>
    /// The game's random number generator, shared by everything that needs one
    /// </summary>
    private readonly MathHelper.Random _random = new();

    private KnightSprite _knight;
    private Camera _camera;
    private ParallaxBackground _background;

    /// <summary>
    /// The level being played
    /// </summary>
    private Tilemap _tilemap;

    /// <summary>
    /// The particle effects, drawn by the game between its layers
    /// </summary>
    private EmberParticleSystem _embers;
    private AshParticleSystem _ash;
    private DustParticleSystem _dust;
    private DebrisParticleSystem _debris;
    private ExplosionParticleSystem _explosions;
    private SparkleParticleSystem _sparkles;

    /// <summary>
    /// Every particle system, so they can all be stopped while paused
    /// </summary>
    private ParticleSystem[] _particleSystems;

    private SoundEffect _rescueSound;
    private SoundEffect _jumpSound;
    private SoundEffect _hitSound;
    private SoundEffect _eruptionSound;
    private SoundEffect _winSound;
    private SoundEffect _clickSound;

    /// <summary>
    /// The title screen buttons
    /// </summary>
    private Button _continueButton;
    private Button _newGameButton;
    private Button _settingsButton;
    private Button _quitButton;

    /// <summary>
    /// The buttons on the settings screen. Credits is also on the win screen
    /// </summary>
    private Button _controlsButton;
    private Button _howToPlayButton;
    private Button _creditsButton;

    /// <summary>
    /// The back button on the settings, controls, how to play and credits screens
    /// </summary>
    private Button _backButton;

    /// <summary>
    /// Starts the level from its story screen
    /// </summary>
    private Button _beginButton;

    /// <summary>
    /// The buttons shown when a level ends or the game is paused
    /// </summary>
    private Button _nextLevelButton;
    private Button _playAgainButton;
    private Button _resumeButton;
    private Button _mainMenuButton;

    private State _gameState = State.Title;

    /// <summary>
    /// The screen the credits were opened from, to go back to
    /// </summary>
    private State _stateBeforeCredits = State.Settings;

    /// <summary>
    /// The keyboard and mouse this frame and last frame
    /// </summary>
    private KeyboardState _currentKeyboardState;
    private KeyboardState _priorKeyboardState;
    private MouseState _currentMouseState;
    private MouseState _priorMouseState;

    /// <summary>
    /// Creates the game
    /// </summary>
    public AshvaleGame()
    {
        _graphics = new GraphicsDeviceManager(this);

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    /// <summary>
    /// Sizes the window and creates everything in the game
    /// </summary>
    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = WINDOW_WIDTH;
        _graphics.PreferredBackBufferHeight = WINDOW_HEIGHT;

        // depth buffer for the 3D shield power-up
        _graphics.PreferredDepthStencilFormat = DepthFormat.Depth24;
        _graphics.ApplyChanges();

        _camera = new Camera(_random);
        Services.AddService(_camera);
        _background = new ParallaxBackground();

        CreateParticleSystems();
        CreateButtons();

        _knight = new KnightSprite();
        _knight.ReturnToTitle(new Vector2(TITLE_KNIGHT_X, TITLE_KNIGHT_Y));

        CreateLevelPieces();

        base.Initialize();
    }

    /// <summary>
    /// Creates the particle effects and adds them to the game
    /// </summary>
    private void CreateParticleSystems()
    {
        _embers = new EmberParticleSystem(this, ParallaxBackground.VolcanoMouths);
        _ash = new AshParticleSystem(this);
        _dust = new DustParticleSystem(this, 20);
        _debris = new DebrisParticleSystem(this, 20);
        _explosions = new ExplosionParticleSystem(this, 4);
        _sparkles = new SparkleParticleSystem(this, 20);

        _particleSystems = new ParticleSystem[] { _embers, _ash, _dust, _debris, _explosions, _sparkles };
        foreach (ParticleSystem system in _particleSystems)
        {
            // the game draws them itself, between its layers
            system.Visible = false;
            Components.Add(system);
        }
    }

    /// <summary>
    /// Creates every menu button
    /// </summary>
    private void CreateButtons()
    {
        _continueButton = new Button("Continue", TITLE_BUTTONS_X, 200);
        _newGameButton = new Button("New Game", TITLE_BUTTONS_X, 285);
        _settingsButton = new Button("Settings", TITLE_BUTTONS_X, 370);
        _quitButton = new Button("Quit", TITLE_BUTTONS_X, 455);
        _continueButton.Enabled = SaveData.Exists;

        _controlsButton = new Button("Controls", WINDOW_WIDTH / 2, 210);
        _howToPlayButton = new Button("How to Play", WINDOW_WIDTH / 2, 300);
        _creditsButton = new Button("Credits", WINDOW_WIDTH / 2, 390);
        _backButton = new Button("Back", WINDOW_WIDTH / 2, 515);

        _beginButton = new Button("Begin", WINDOW_WIDTH / 2, 450);

        // each screen's main button sits above Main Menu
        _nextLevelButton = new Button("Next Level", WINDOW_WIDTH / 2, 390);
        _playAgainButton = new Button("Play Again", WINDOW_WIDTH / 2, 390);
        _resumeButton = new Button("Resume", WINDOW_WIDTH / 2, 390);
        _mainMenuButton = new Button("Main Menu", WINDOW_WIDTH / 2, 475);
    }

    /// <summary>
    /// Loads the art, fonts, sounds and music, and starts the music
    /// </summary>
    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        _whitePixel = new Texture2D(GraphicsDevice, 1, 1);
        _whitePixel.SetData(new[] { Color.White });

        _font = Content.Load<SpriteFont>("medievalsharp");
        _smallFont = Content.Load<SpriteFont>("medievalsharp_small");
        _starTexture = Content.Load<Texture2D>("star");

        _background.LoadContent(Content);
        _knight.LoadContent(Content);
        LoadLevelPieces();

        // the first level's road behind the title screen
        LoadLevel(0);

        LoadSounds();
    }

    /// <summary>
    /// Loads the sound effects, and starts the music looping for the whole game
    /// </summary>
    private void LoadSounds()
    {
        _rescueSound = Content.Load<SoundEffect>("rescue");
        _jumpSound = Content.Load<SoundEffect>("jump");
        _hitSound = Content.Load<SoundEffect>("hit");
        _eruptionSound = Content.Load<SoundEffect>("eruption");
        _winSound = Content.Load<SoundEffect>("win");
        _clickSound = Content.Load<SoundEffect>("click");

        MediaPlayer.IsRepeating = true;
        MediaPlayer.Volume = MUSIC_VOLUME;
        MediaPlayer.Play(Content.Load<Song>("music"));
    }

    /// <summary>
    /// Reads the keyboard and mouse, then updates whichever screen is showing
    /// </summary>
    /// <param name="gameTime">The game time</param>
    protected override void Update(GameTime gameTime)
    {
        _currentKeyboardState = Keyboard.GetState();
        _currentMouseState = Mouse.GetState();

        if (Pressed(Keys.Escape)) GoBack();
        if (_gameState == State.Playing && !IsActive) Pause();
        if (Pressed(Keys.M)) ToggleMute();

        _camera.Update(gameTime);

        // each screen only checks its own buttons
        switch (_gameState)
        {
            case State.Title:
                UpdateTitle(gameTime);
                break;

            case State.Settings:
                UpdateSettings();
                break;

            case State.Controls:
            case State.HowToPlay:
                if (Clicked(_backButton)) _gameState = State.Settings;
                break;

            case State.Credits:
                UpdateCredits(gameTime);
                break;

            case State.Story:
                if (Clicked(_beginButton)) StartLevel();
                break;

            case State.Playing:
                UpdatePlaying(gameTime);
                break;

            case State.Paused:
                if (Clicked(_resumeButton)) Resume();
                else if (Clicked(_mainMenuButton)) QuitLevel();
                break;

            case State.LevelComplete:
                UpdateLevelComplete(gameTime);
                break;

            case State.GameOver:
                UpdateGameOver(gameTime);
                break;

            case State.Sealed:
                UpdateSealed(gameTime);
                break;

            case State.Won:
                UpdateEnding(gameTime);
                break;
        }

        _priorKeyboardState = _currentKeyboardState;
        _priorMouseState = _currentMouseState;

        base.Update(gameTime);
    }

    /// <summary>
    /// The title screen: the knight bobbing, and its buttons
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateTitle(GameTime gameTime)
    {
        _knight.Update(gameTime, _tilemap);

        if (Clicked(_continueButton)) ContinueGame();
        else if (Clicked(_newGameButton)) NewGame();
        else if (Clicked(_settingsButton)) _gameState = State.Settings;
        else if (Clicked(_quitButton)) Exit();
    }

    /// <summary>
    /// The settings screen's buttons
    /// </summary>
    private void UpdateSettings()
    {
        if (Clicked(_controlsButton)) _gameState = State.Controls;
        else if (Clicked(_howToPlayButton)) _gameState = State.HowToPlay;
        else if (Clicked(_creditsButton)) ShowCredits();
        else if (Clicked(_backButton)) _gameState = State.Title;
    }

    /// <summary>
    /// The credits screen. Opened from the win screen, the party keeps going behind it
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateCredits(GameTime gameTime)
    {
        if (CreditsOverWin)
        {
            UpdateFireworks(gameTime);
            _villagers.Update(gameTime, _knight.CarryPoint);
        }

        if (Clicked(_backButton)) _gameState = _stateBeforeCredits;
    }

    /// <summary>
    /// The game over screen: the knight finishing his fall, and its buttons
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateGameOver(GameTime gameTime)
    {
        _knight.Update(gameTime, _tilemap);

        if (Clicked(_playAgainButton)) NewGame();
        else if (Clicked(_mainMenuButton)) ReturnToTitle();
    }

    /// <summary>
    /// Whether a key went down this frame
    /// </summary>
    /// <param name="key">The key to check</param>
    /// <returns>Whether it was just pressed</returns>
    private bool Pressed(Keys key)
    {
        return _currentKeyboardState.IsKeyDown(key) && _priorKeyboardState.IsKeyUp(key);
    }

    /// <summary>
    /// Whether either of two keys is held down
    /// </summary>
    /// <param name="keyboard">The keyboard to check</param>
    /// <param name="key">One key, like an arrow</param>
    /// <param name="otherKey">The other key, like a letter</param>
    /// <returns>Whether either is down</returns>
    private static bool EitherDown(KeyboardState keyboard, Keys key, Keys otherKey)
    {
        return keyboard.IsKeyDown(key) || keyboard.IsKeyDown(otherKey);
    }

    /// <summary>
    /// Whether the left mouse button was clicked anywhere this frame
    /// </summary>
    /// <returns>Whether it was just clicked</returns>
    private bool MouseClicked()
    {
        return _currentMouseState.LeftButton == ButtonState.Pressed
            && _priorMouseState.LeftButton == ButtonState.Released;
    }

    /// <summary>
    /// Whether Space, Enter or a click asked to skip a scene this frame
    /// </summary>
    /// <returns>Whether to skip</returns>
    private bool SkipPressed()
    {
        return Pressed(Keys.Space) || Pressed(Keys.Enter) || MouseClicked();
    }

    /// <summary>
    /// Whether a button was clicked this frame, playing the click sound if so
    /// </summary>
    /// <param name="button">The button to check</param>
    /// <returns>Whether it was clicked</returns>
    private bool Clicked(Button button)
    {
        if (!button.IsClicked(_currentMouseState, _priorMouseState)) return false;

        _clickSound.Play();
        return true;
    }

    /// <summary>
    /// Mutes or unmutes the music and sound effects
    /// </summary>
    private static void ToggleMute()
    {
        MediaPlayer.IsMuted = !MediaPlayer.IsMuted;
        SoundEffect.MasterVolume = MediaPlayer.IsMuted ? 0 : 1;
    }

    /// <summary>
    /// Handles Esc: quits from the title, pauses or resumes play, skips the sealing, and goes
    /// back a screen everywhere else
    /// </summary>
    private void GoBack()
    {
        switch (_gameState)
        {
            case State.Title:
                Exit();
                break;

            case State.Playing:
                Pause();
                break;

            case State.Paused:
                Resume();
                break;

            case State.Sealed:
                FinishSealing();
                break;

            case State.Settings:
                _gameState = State.Title;
                break;

            case State.Controls:
            case State.HowToPlay:
                _gameState = State.Settings;
                break;

            case State.Credits:
                _gameState = _stateBeforeCredits;
                break;

            default:
                ReturnToTitle();
                break;
        }
    }

    /// <summary>
    /// Freezes the level, its particles and its clock, and quiets the music
    /// </summary>
    private void Pause()
    {
        _gameState = State.Paused;
        MediaPlayer.Volume = MUSIC_DUCKED_VOLUME;
        SetParticlesRunning(false);
    }

    /// <summary>
    /// Picks the paused level back up
    /// </summary>
    private void Resume()
    {
        _gameState = State.Playing;
        MediaPlayer.Volume = MUSIC_VOLUME;
        SetParticlesRunning(true);
    }

    /// <summary>
    /// Leaves the paused level for the title screen, saving what has been delivered and the time
    /// so far. Anything being carried goes back to its spot
    /// </summary>
    private void QuitLevel()
    {
        SaveProgress();
        ReturnToTitle();
    }

    /// <summary>
    /// Starts or stops every particle system
    /// </summary>
    /// <param name="running">Whether the particles should move</param>
    private void SetParticlesRunning(bool running)
    {
        foreach (ParticleSystem system in _particleSystems) system.Enabled = running;
    }

    /// <summary>
    /// Opens the credits, remembering the screen to go back to
    /// </summary>
    private void ShowCredits()
    {
        _stateBeforeCredits = _gameState;
        _gameState = State.Credits;
    }

    /// <summary>
    /// Whether the credits were opened from the win screen, so the town stays behind them
    /// </summary>
    private bool CreditsOverWin => _gameState == State.Credits && _stateBeforeCredits == State.Won;

    /// <summary>
    /// Goes back to the title screen, with the volcano awake again behind it
    /// </summary>
    private void ReturnToTitle()
    {
        _gameState = State.Title;
        _knight.ReturnToTitle(new Vector2(TITLE_KNIGHT_X, TITLE_KNIGHT_Y));
        MediaPlayer.Volume = MUSIC_VOLUME;
        _camera.Reset();
        LoadLevel(0);

        SetParticlesRunning(true);
        WakeVolcano();

        _continueButton.Enabled = SaveData.Exists;
    }
}
