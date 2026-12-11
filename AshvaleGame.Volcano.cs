using System.Linq;
using Microsoft.Xna.Framework;

namespace Ashvale;

/// <summary>
/// The volcano: the climb with the seal stone, sealing the crater, and the volcano cooling
/// </summary>
public partial class AshvaleGame
{
    /// <summary>
    /// How heavy the seal stone is, counted in villagers. Two lowers his jump to about 150 and
    /// his run to 210, enough for the climb's steps but not its cliffs
    /// </summary>
    private const int STONE_WEIGHT = 2;

    /// <summary>
    /// Rocks falling at the bottom of the climb, and how many more join by the top
    /// </summary>
    private const int CLIMB_START_ROCKS = 5;
    private const int CLIMB_EXTRA_ROCKS = 3;

    /// <summary>
    /// How long the climb's opening shows the crater before the camera pans down to the knight,
    /// and how long the pan takes
    /// </summary>
    private const double CLIMB_INTRO_HOLD = 1.4;
    private const double CLIMB_INTRO_PAN = 1.4;

    /// <summary>
    /// Sealing the crater: how long the stone takes to fly into it, then to sink as the slab closes
    /// over the lake, how long the volcano takes to cool after that, how long the white flash
    /// lasts, and how long it all takes before the ending
    /// </summary>
    private const double SEAL_FLIGHT_TIME = 0.6;
    private const double SEAL_SINK_TIME = 0.4;
    private const double COOL_TIME = 3.0;
    private const double FLASH_TIME = 0.8;
    private const double SEALED_TIME = 5.0;

    /// <summary>
    /// The seal stone the knight carries, and the crater at the top
    /// </summary>
    private SealStone _stone;
    private Crater _crater;

    /// <summary>
    /// The view from the volcano, behind the climb
    /// </summary>
    private SkyBackground _sky;

    /// <summary>
    /// Time left in the climb's opening, showing the crater and panning down to the knight
    /// </summary>
    private double _climbIntroTimer;

    /// <summary>
    /// Where the stone was when he set it in, how far the slab has closed over the lake, and the
    /// time since the crater was sealed
    /// </summary>
    private Vector2 _sealFrom;
    private float _lidClosed;
    private double _sealedTimer;

    /// <summary>
    /// The white flash's time left, when the crater slams shut and when the ending starts
    /// </summary>
    private double _flashTimer;

    /// <summary>
    /// How hot the volcano is, from 1 down to 0 as it cools after sealing
    /// </summary>
    private float _volcanoHeat = 1;

    /// <summary>
    /// How far up the volcano the knight has climbed, from 0 at the bottom to 1 at the crater
    /// </summary>
    private float ClimbProgress
    {
        get
        {
            float bottom = _tilemap.GroundAt(KNIGHT_START_X);
            float top = _crater.Rim.Y;
            return MathHelper.Clamp((bottom - _knight.Bounds.Bottom) / (bottom - top), 0, 1);
        }
    }

    /// <summary>
    /// How strong the crater's fire and glow are: as hot as the volcano, and gone once the slab
    /// closes over the lake
    /// </summary>
    private float FireStrength => _volcanoHeat * (1 - _lidClosed);

    /// <summary>
    /// Gets the climb ready: a whole stone over his head, and the camera on the crater for the opening
    /// </summary>
    private void StartClimb()
    {
        _stone.Repair();
        _lidClosed = 0;
        _knight.HoldingStone = true;

        // the climb opens on the crater instead of an eruption
        _eruptedRocks = _eruptions.Length;
        _climbIntroTimer = CLIMB_INTRO_HOLD + CLIMB_INTRO_PAN;
        _camera.SnapTo(_crater.LakeMiddle);
        _embers.Burst(_crater.LakeMiddle);
        _eruptionSound.Play();
        _camera.Shake(3, 0.5f);
    }

    /// <summary>
    /// The climb's opening: the crater pouring fire, then the camera panning down to the knight
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateClimbIntro(GameTime gameTime)
    {
        _climbIntroTimer -= gameTime.ElapsedGameTime.TotalSeconds;
        if (_climbIntroTimer < CLIMB_INTRO_PAN) _camera.Follow(_knight.Bounds.Center, gameTime, 3);
    }

    /// <summary>
    /// Sets the seal stone into the crater, if the knight has reached its rim
    /// </summary>
    private void TrySealCrater()
    {
        if (_crater.InReach(_knight.Bounds)) CompleteLevel();
    }

    /// <summary>
    /// Chips the seal stone with any rock that hits it or the knight
    /// </summary>
    private void CheckStoneHits()
    {
        BoulderSprite hit = _boulders.FirstOrDefault(boulder => boulder.Active
            && (_stone.Bounds.CollidesWith(boulder.Bounds) || _knight.Bounds.CollidesWith(boulder.Bounds)));

        if (hit != null) ChipStone(hit);
    }

    /// <summary>
    /// Takes a chip out of the seal stone, or breaks it if that was all it could take
    /// </summary>
    /// <param name="boulder">The rock that hit it</param>
    private void ChipStone(BoulderSprite boulder)
    {
        _stone.Chip();
        SmashRock(boulder);
        _debris.Burst(_stone.Center);
        _camera.Shake(4, 0.3f);

        if (_stone.Broken)
        {
            BreakStone();
            return;
        }

        _hitSound.Play(0.6f, 0.4f, 0);
        _knight.StartInvulnerability();
    }

    /// <summary>
    /// The seal stone breaks: a life is lost, and the climb starts over from the bottom with a
    /// new stone, or the game ends on the last life
    /// </summary>
    private void BreakStone()
    {
        _hitSound.Play();
        _explosions.PlaceExplosion(_stone.Center);
        _dust.Burst(_stone.Center);
        _camera.Shake(6, 0.4f);

        if (!LoseLife())
        {
            _knight.HoldingStone = false;
            return;
        }

        // a new stone at the bottom
        _knight.PlaceOnGround(KNIGHT_START_X, _tilemap.GroundAt(KNIGHT_START_X));
        _knight.FacingRight = true;
        _knight.StartInvulnerability();
        _stone.Repair();
        _stone.Position = _knight.OverheadPoint;
        _camera.SnapTo(_knight.Bounds.Center);
        _sparkles.Burst(_stone.Center, Color.Gold);
        RemoveExtraRocks();

        _announcement.Show("The seal stone broke! Back to the bottom", Color.OrangeRed);
        SaveProgress();
    }

    /// <summary>
    /// Sends the seal stone from the knight's hands into the crater, and breaks up the rocks in the
    /// sky so nothing hits him now
    /// </summary>
    private void SealVolcano()
    {
        _gameState = State.Sealed;
        _sealedTimer = 0;
        _flashTimer = 0;
        _lidClosed = 0;
        _sealFrom = _stone.Position;
        SaveData.Delete();

        // the stone leaves his hands, the shield is down and the power-up gone
        _knight.ClearStatus();
        _shield.Reset();

        _ash.Falling = false;
        foreach (var boulder in _boulders.Where(boulder => boulder.Active))
        {
            _dust.Burst(boulder.Position);
            boulder.Reset();
        }
    }

    /// <summary>
    /// The stone flies into the crater and grows into a slab that closes over the lake, it slams
    /// shut, and the volcano cools, then the ending. Space, Enter or a click skips it
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateSealed(GameTime gameTime)
    {
        double seconds = gameTime.ElapsedGameTime.TotalSeconds;
        _sealedTimer += seconds;
        _flashTimer = System.Math.Max(_flashTimer - seconds, 0);

        _knight.Update(gameTime, _tilemap);

        double closedAt = SEAL_FLIGHT_TIME + SEAL_SINK_TIME;
        _lidClosed = MathHelper.Clamp((float)((_sealedTimer - SEAL_FLIGHT_TIME) / SEAL_SINK_TIME), 0, 1);
        if (_sealedTimer >= closedAt && _sealedTimer - seconds < closedAt) SlamCrater();
        SetVolcanoHeat(MathHelper.Clamp((float)(1 - (_sealedTimer - closedAt) / COOL_TIME), 0, 1));

        if (_sealedTimer >= SEALED_TIME || SkipPressed()) FinishSealing();
    }

    /// <summary>
    /// The slab slams shut over the lake: a flash, a big shake, and one last burst of embers
    /// before the volcano goes quiet
    /// </summary>
    private void SlamCrater()
    {
        _flashTimer = FLASH_TIME;
        _camera.Shake(8, 1.2f);
        _hitSound.Play(1, -0.7f, 0);
        _sparkles.Burst(_crater.LakeMiddle, Color.Gold);
        _sparkles.Burst(_crater.LakeMiddle, Color.OrangeRed);
        _dust.Burst(_crater.LakeMiddle);
        _embers.Burst(NearestVolcanoMouth());
        _embers.Glowing = false;
    }

    /// <summary>
    /// Closes the crater for good and cools the volcano, then starts the ending
    /// </summary>
    private void FinishSealing()
    {
        _lidClosed = 1;
        _embers.Glowing = false;
        SetVolcanoHeat(0);
        StartEnding();
    }

    /// <summary>
    /// Wakes the volcano: the painting erupting, the ash falling, the embers rising and the lava glowing
    /// </summary>
    private void WakeVolcano()
    {
        _background.Calm = false;
        _ash.Falling = true;
        _embers.Glowing = true;
        SetVolcanoHeat(1);
    }

    /// <summary>
    /// Sets how hot the volcano is, glowing in its sky and its rock
    /// </summary>
    /// <param name="heat">From 1, erupting, down to 0, sealed and cool</param>
    private void SetVolcanoHeat(float heat)
    {
        _volcanoHeat = heat;
        _sky.Heat = heat;
        if (_tilemap.Terrain != null) _tilemap.Terrain.Heat = heat;
    }

    /// <summary>
    /// Draws the seal stone flying from the knight's hands into the crater, growing as it goes,
    /// then spreading out flat and sinking into the lake as the slab closes over it
    /// </summary>
    private void DrawSealStoneFlight()
    {
        if (_sealedTimer >= SEAL_FLIGHT_TIME + SEAL_SINK_TIME) return;

        float arcHeight = 40;
        float flight = MathHelper.Clamp((float)(_sealedTimer / SEAL_FLIGHT_TIME), 0, 1);
        float sink = MathHelper.Clamp((float)((_sealedTimer - SEAL_FLIGHT_TIME) / SEAL_SINK_TIME), 0, 1);

        Vector2 position = Vector2.Lerp(_sealFrom, _crater.LakeMiddle, flight)
                         - new Vector2(0, arcHeight * System.MathF.Sin(flight * System.MathF.PI));
        float size = MathHelper.Lerp(0.75f, 2f, flight);
        var scale = new Vector2(size * (1 + 2 * sink), size * (1 - 0.8f * sink));
        _stone.DrawAt(_spriteBatch, position, scale, Color.White * (1 - sink));
    }
}
