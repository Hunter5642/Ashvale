using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Media;

namespace Ashvale;

/// <summary>
/// Starting, saving and clearing levels
/// </summary>
public partial class AshvaleGame
{
    /// <summary>
    /// Camera zoom on the knight when a level is cleared or lost
    /// </summary>
    private const float RESULT_ZOOM = 1.2f;

    /// <summary>
    /// Time between the stars lighting up when a level ends
    /// </summary>
    private const double STAR_REVEAL_INTERVAL = 0.4;

    /// <summary>
    /// The current level, counting from 0, and lives left
    /// </summary>
    private int _level;
    private int _lives;

    /// <summary>
    /// The saved game being continued, waiting for its level to start, or null for a fresh start
    /// </summary>
    private SaveData _resume;

    /// <summary>
    /// Seconds spent on this level, and whether a life has been lost on it, for its stars
    /// </summary>
    private double _levelTime;
    private bool _lostLifeThisLevel;

    /// <summary>
    /// How the last cleared level went, whether it beat a record, and the time since it ended
    /// </summary>
    private LevelResult _lastResult;
    private bool _newBest;
    private double _resultTimer;

    /// <summary>
    /// Whether clearing the level earned an extra life
    /// </summary>
    private bool _gainedLife;

    /// <summary>
    /// The best stars and times on every level
    /// </summary>
    private Records _records;

    /// <summary>
    /// The level's villagers, and the gate they are carried to
    /// </summary>
    private VillagerGroup _villagers;
    private CastleGate _gate;

    /// <summary>
    /// The level being played, with its name, story and goal time
    /// </summary>
    private LevelInfo CurrentLevel => Levels.All[_level];

    /// <summary>
    /// Whether this level is the climb up the volcano, rather than a rescue
    /// </summary>
    private bool IsClimbLevel => _tilemap.Terrain != null;

    /// <summary>
    /// How many of the last level's stars have lit up so far
    /// </summary>
    private int StarsShown => System.Math.Min((int)(_resultTimer / STAR_REVEAL_INTERVAL), LevelResult.MAX_STARS);

    /// <summary>
    /// Creates everything a level is made of, and reads in the records
    /// </summary>
    private void CreateLevelPieces()
    {
        _villagers = new VillagerGroup(KnightSprite.MaxCarried);
        _gate = new CastleGate();
        _stone = new SealStone();
        _crater = new Crater();
        _sky = new SkyBackground();
        _records = Records.Load();

        // every rock a level could need
        _boulders = new BoulderSprite[MAX_ROCKS];
        for (int i = 0; i < _boulders.Length; i++) _boulders[i] = new BoulderSprite(_random);

        _eruptions = new EruptionSprite[ERUPTION_COUNT];
        for (int i = 0; i < _eruptions.Length; i++) _eruptions[i] = new EruptionSprite(_random);

        _shield = new ShieldPickup(_random);
    }

    /// <summary>
    /// Loads the art for everything a level is made of
    /// </summary>
    private void LoadLevelPieces()
    {
        _villagers.LoadContent(Content);
        _gate.LoadContent(Content);
        _stone.LoadContent(Content);
        _crater.LoadContent(Content);
        _sky.LoadContent(Content);
        foreach (var boulder in _boulders) boulder.LoadContent(Content);
        foreach (var eruption in _eruptions) eruption.LoadContent(Content);
        _shield.SetModel(new ShieldModel(GraphicsDevice));
    }

    /// <summary>
    /// Reads in the map for a level
    /// </summary>
    /// <param name="index">Which level, counting from 0</param>
    private void LoadLevel(int index)
    {
        LoadMap(Levels.All[index].MapFile);

        // the volcano's embers rise from its crater in the world, and the valley's from the painting
        if (IsClimbLevel)
        {
            _crater.Place(_tilemap.CraterSpot.Value);
            _embers.SetSource(_crater.FireSpots, false);
        }
        else
        {
            _embers.SetSource(ParallaxBackground.VolcanoMouths, true);
        }
    }

    /// <summary>
    /// Reads in a map, and sets the camera to its height
    /// </summary>
    /// <param name="mapFile">The map file, like "level1.txt"</param>
    private void LoadMap(string mapFile)
    {
        _tilemap = new Tilemap(mapFile);
        _tilemap.LoadContent(Content);
        _debris.Tilemap = _tilemap;
        _camera.WorldHeight = _tilemap.Height;
    }

    /// <summary>
    /// Starts a new game from the first level
    /// </summary>
    private void NewGame()
    {
        _level = 0;
        _lives = STARTING_LIVES;
        _resume = null;
        SaveGame(new List<int>(), 0, false);

        LoadLevel(_level);
        _gameState = State.Story;
    }

    /// <summary>
    /// Continues the saved game on its level, with the villagers it had already saved and its
    /// time so far
    /// </summary>
    private void ContinueGame()
    {
        SaveData save = SaveData.Load();
        if (save == null)
        {
            // the save couldn't be read
            _continueButton.Enabled = false;
            return;
        }

        // keep the saved numbers in range
        _level = MathHelper.Clamp(save.Level, 0, Levels.All.Length - 1);
        _lives = MathHelper.Clamp(save.Lives, 1, MAX_LIVES);
        save.SafeVillagers ??= new List<int>();
        save.LevelTime = System.Math.Max(save.LevelTime, 0);
        _resume = save;

        LoadLevel(_level);
        _gameState = State.Story;
    }

    /// <summary>
    /// Writes the level, the lives, the safe villagers and the time so far out to the save file
    /// </summary>
    /// <param name="safeVillagers">Which of the level's villagers are safe</param>
    /// <param name="levelTime">Seconds spent on the level so far</param>
    /// <param name="lostLife">Whether a life has been lost on the level</param>
    private void SaveGame(IEnumerable<int> safeVillagers, double levelTime, bool lostLife)
    {
        var save = new SaveData
        {
            Level = _level,
            Lives = _lives,
            SafeVillagers = safeVillagers.ToList(),
            LevelTime = levelTime,
            LostLife = lostLife
        };
        save.Save();
    }

    /// <summary>
    /// Saves the level in progress
    /// </summary>
    private void SaveProgress()
    {
        SaveGame(_villagers.SafeIndices, _levelTime, _lostLifeThisLevel);
    }

    /// <summary>
    /// Starts the current level, with anything a continued game had already delivered
    /// </summary>
    private void StartLevel()
    {
        _gameState = State.Playing;
        MediaPlayer.Volume = MUSIC_VOLUME;

        // the knight at playing size, on the ground at the start
        _knight.Bobbing = false;
        _knight.Scale = PLAY_SCALE;
        _knight.FacingRight = true;
        _knight.PlaceOnGround(KNIGHT_START_X, _tilemap.GroundAt(KNIGHT_START_X));
        _knight.ClearStatus();

        foreach (var boulder in _boulders) boulder.Reset();
        foreach (var eruption in _eruptions) eruption.Reset();
        _tilemap.ResetCrumblingLedges();

        _villagers.Place(_tilemap.VillagerSpots);
        _villagers.MarkSafe(_resume?.SafeVillagers);
        _levelTime = _resume?.LevelTime ?? 0;
        _lostLifeThisLevel = _resume?.LostLife ?? false;
        _resume = null;

        _shield.Reset();
        if (_villagers.SafeCount >= SHIELD_AFTER_RESCUES) ShowShieldPickup();

        _announcement.Clear();
        WakeVolcano();

        _hasMoved = false;
        _eruptedRocks = 0;
        _eruptionTimer = 0;
        _playTimer = 0;
        _dropTimer = 0;

        _camera.Reset();
        if (IsClimbLevel) StartClimb();
        else _camera.SnapZoom(INTRO_ZOOM, ParallaxBackground.VolcanoMouths[0]);
    }

    /// <summary>
    /// Ends the level and scores its stars, or seals the volcano after the last one
    /// </summary>
    private void CompleteLevel()
    {
        ZoomInOnKnight();
        MediaPlayer.Volume = MUSIC_DUCKED_VOLUME;
        _winSound.Play();

        _lastResult = new LevelResult(_levelTime, CurrentLevel.GoalTime, _lostLifeThisLevel);
        _newBest = _records.Submit(_level, _lastResult);
        _records.Save();
        _resultTimer = 0;

        if (_level == Levels.All.Length - 1)
        {
            SealVolcano();
            return;
        }

        _gameState = State.LevelComplete;
        _level++;
        _gainedLife = _lives < MAX_LIVES;
        _lives = System.Math.Min(_lives + 1, MAX_LIVES);
        SaveGame(new List<int>(), 0, false);
    }

    /// <summary>
    /// The level complete screen: the knight finishing any jump, the stars lighting up, and its
    /// buttons
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateLevelComplete(GameTime gameTime)
    {
        _knight.Update(gameTime, _tilemap);
        UpdateStarReveal(gameTime);

        if (Clicked(_nextLevelButton))
        {
            LoadLevel(_level);
            _gameState = State.Story;
        }
        else if (Clicked(_mainMenuButton))
        {
            ReturnToTitle();
        }
    }

    /// <summary>
    /// Lights up the last level's stars one at a time, with a chime for each one earned
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateStarReveal(GameTime gameTime)
    {
        int shownBefore = StarsShown;
        _resultTimer += gameTime.ElapsedGameTime.TotalSeconds;

        if (StarsShown > shownBefore && _lastResult.EarnedStars[StarsShown - 1])
            _rescueSound.Play(0.6f, 0.2f * StarsShown, 0);
    }

    /// <summary>
    /// Takes a life, ending the game if it was the last one
    /// </summary>
    /// <returns>Whether the knight has lives left</returns>
    private bool LoseLife()
    {
        _lostLifeThisLevel = true;
        _lives--;
        if (_lives > 0) return true;

        LoseGame();
        return false;
    }

    /// <summary>
    /// Ends the game after the last life is lost
    /// </summary>
    private void LoseGame()
    {
        MediaPlayer.Volume = MUSIC_DUCKED_VOLUME;
        ZoomInOnKnight();
        _gameState = State.GameOver;
        SaveData.Delete();
    }

    /// <summary>
    /// Zooms the camera in on the knight
    /// </summary>
    private void ZoomInOnKnight()
    {
        _camera.ZoomFocus = _knight.Bounds.Center - _camera.Position;
        _camera.TargetZoom = RESULT_ZOOM;
    }
}
