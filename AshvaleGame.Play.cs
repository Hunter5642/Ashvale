using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ashvale;

/// <summary>
/// A level in play: the opening eruption, the knight's controls, the falling rocks, rescuing
/// villagers and the shield power-up
/// </summary>
public partial class AshvaleGame
{
    /// <summary>
    /// How many rocks the opening eruption throws, and the time between them
    /// </summary>
    private const int ERUPTION_COUNT = 5;
    private const double ERUPTION_INTERVAL = 0.25;

    /// <summary>
    /// Rocks falling at the start of the first level, extra rocks for each level after it, and
    /// the most at once
    /// </summary>
    private const int STARTING_ROCKS = 3;
    private const int ROCKS_PER_LEVEL = 1;
    private const int MAX_ROCKS = 8;

    /// <summary>
    /// Time before the first rock falls, and between the rocks after it
    /// </summary>
    private const double DROP_DELAY = 1.0;
    private const double DROP_INTERVAL = 0.75;

    /// <summary>
    /// Villagers through the gate before the shield power-up first appears
    /// </summary>
    private const int SHIELD_AFTER_RESCUES = 2;

    /// <summary>
    /// Where the knight starts, in the castle gate's doorway or at the foot of the volcano, and
    /// his size in play
    /// </summary>
    private const float KNIGHT_START_X = 155;
    private const float PLAY_SCALE = 0.375f;

    /// <summary>
    /// Camera zoom on the volcano for the opening eruption
    /// </summary>
    private const float INTRO_ZOOM = 1.4f;

    /// <summary>
    /// The rocks that fall from the sky, and the ones thrown out in the opening eruption
    /// </summary>
    private BoulderSprite[] _boulders;
    private EruptionSprite[] _eruptions;

    /// <summary>
    /// The shield power-up the knight can pick up partway through a level
    /// </summary>
    private ShieldPickup _shield;

    /// <summary>
    /// A message near the top of the screen, like a reminder to carry villagers to the gate
    /// </summary>
    private readonly Announcement _announcement = new();

    /// <summary>
    /// Rocks thrown in the opening eruption so far, and the timer between throws
    /// </summary>
    private int _eruptedRocks;
    private double _eruptionTimer;

    /// <summary>
    /// Time the knight has been free to move, and the timer between rock drops
    /// </summary>
    private double _playTimer;
    private double _dropTimer;

    /// <summary>
    /// Whether the knight has moved yet this level, to swap the goal for the status at the top
    /// </summary>
    private bool _hasMoved;

    /// <summary>
    /// Rocks falling at the start of this level
    /// </summary>
    private int LevelStartingRocks => IsClimbLevel ? CLIMB_START_ROCKS : STARTING_ROCKS + _level * ROCKS_PER_LEVEL;

    /// <summary>
    /// Updates a level in progress
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdatePlaying(GameTime gameTime)
    {
        double seconds = gameTime.ElapsedGameTime.TotalSeconds;
        bool shieldWasRaised = _knight.Shield.Raised;
        bool shieldWasLockedOut = _knight.Shield.LockedOut;

        // each villager carried slows him down, and so does the heavy seal stone
        _knight.Carrying = _knight.HoldingStone ? STONE_WEIGHT : _villagers.CarriedCount;
        _announcement.Update(seconds);

        // the knight can't move until the climb's opening or the opening eruption is over
        if (_climbIntroTimer > 0) UpdateClimbIntro(gameTime);
        else if (_eruptedRocks < _eruptions.Length) UpdateEruption(seconds);
        else UpdateFreePlay(gameTime);

        DropRocks(seconds);
        UpdateWorld(gameTime);

        // the gate, the power-up and the rocks can each end the level
        HandleTouches();
        if (_gameState != State.Playing) return;

        PlayShieldSounds(shieldWasRaised, shieldWasLockedOut);
    }

    /// <summary>
    /// Throws the opening eruption's rocks out of the volcano one at a time, then zooms out
    /// </summary>
    /// <param name="seconds">Seconds since the last update</param>
    private void UpdateEruption(double seconds)
    {
        _eruptionTimer += seconds;
        if (_eruptionTimer <= ERUPTION_INTERVAL) return;

        _eruptions[_eruptedRocks].Erupt();
        _embers.Burst(ParallaxBackground.VolcanoMouths[0]);
        _camera.Shake(3, 0.25f);
        _eruptionSound.Play();
        _eruptedRocks++;
        _eruptionTimer -= ERUPTION_INTERVAL;

        if (_eruptedRocks == _eruptions.Length) _camera.TargetZoom = 1;
    }

    /// <summary>
    /// The knight is free to move: the clock runs, the keys move him, and the camera follows
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateFreePlay(GameTime gameTime)
    {
        double seconds = gameTime.ElapsedGameTime.TotalSeconds;
        _playTimer += seconds;
        _levelTime += seconds;

        HandlePlayerInput((float)seconds);
        if (IsClimbLevel) _knight.StopAt(_crater.Rim.X);
        _camera.Follow(_knight.Bounds.Center, gameTime);
    }

    /// <summary>
    /// Drops rocks from the sky until as many are falling as the volcano wants
    /// </summary>
    /// <param name="seconds">Seconds since the last update</param>
    private void DropRocks(double seconds)
    {
        int rocksFalling = _boulders.Count(boulder => boulder.Active);
        if (_playTimer <= DROP_DELAY || rocksFalling >= RocksAllowed()) return;

        _dropTimer += seconds;
        if (rocksFalling > 0 && _dropTimer <= DROP_INTERVAL) return;

        _boulders.First(boulder => !boulder.Active).FallFromSky(_camera.ViewLeft, _camera.ViewRight, _camera.ViewTop);
        _dropTimer = 0;

        // rocks added by deliveries come with a rumble
        if (rocksFalling >= LevelStartingRocks)
        {
            _embers.Burst(NearestVolcanoMouth());
            _eruptionSound.Play(0.5f, 0, 0);
            _camera.Shake(3, 0.25f);
        }
    }

    /// <summary>
    /// Moves the knight, the villagers and the rocks, and smashes the rocks that landed
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateWorld(GameTime gameTime)
    {
        _knight.Update(gameTime, _tilemap);
        UpdateCrumblingLedges(gameTime);
        _villagers.Update(gameTime, _knight.CarryPoint);
        _stone.Position = _knight.OverheadPoint;
        foreach (var boulder in _boulders) boulder.Update(gameTime, _tilemap);
        foreach (var eruption in _eruptions) eruption.Update(gameTime);
        _shield.Update(gameTime);

        if (_knight.JustLanded) _dust.Burst(new Vector2(_knight.Position.X, _knight.Bounds.Bottom));

        foreach (var boulder in _boulders)
            if (boulder.Landed) SmashRock(boulder);
    }

    /// <summary>
    /// Runs, jumps, drops, raises the shield and picks up villagers from the keyboard, or seals
    /// the crater on the volcano
    /// </summary>
    /// <param name="t">Seconds since the last update</param>
    private void HandlePlayerInput(float t)
    {
        if (EitherDown(_currentKeyboardState, Keys.Left, Keys.A))
        {
            _knight.Walk(-_knight.RunSpeed * t, _tilemap);
            _hasMoved = true;
        }

        if (EitherDown(_currentKeyboardState, Keys.Right, Keys.D))
        {
            _knight.Walk(_knight.RunSpeed * t, _tilemap);
            _hasMoved = true;
        }

        if (Pressed(Keys.Space))
        {
            if (_knight.Jump()) _jumpSound.Play();
            _hasMoved = true;
        }

        // drop through a ledge
        if (EitherDown(_currentKeyboardState, Keys.Down, Keys.S) && !EitherDown(_priorKeyboardState, Keys.Down, Keys.S))
        {
            _knight.DropThrough(_tilemap);
            _hasMoved = true;
        }

        // hold the shield over his head, unless the seal stone is already up there
        bool shieldHeld = !_knight.HoldingStone && EitherDown(_currentKeyboardState, Keys.Up, Keys.W);
        _knight.Shield.Update(t, shieldHeld);
        if (shieldHeld) _hasMoved = true;

        if (Pressed(Keys.E))
        {
            if (IsClimbLevel) TrySealCrater();
            else PickUpVillager();
            _hasMoved = true;
        }
    }

    /// <summary>
    /// Lets carried villagers through the gate, picks up the shield power-up, and checks for rocks
    /// hitting the knight
    /// </summary>
    private void HandleTouches()
    {
        if (_villagers.CarriedCount > 0 && _knight.Bounds.CollidesWith(_gate.Bounds))
        {
            DeliverVillagers();
            if (_gameState != State.Playing) return;
        }

        // the power-up comes back a while after it is picked up
        if (_shield.Waiting && _knight.Bounds.CollidesWith(_shield.Bounds)) PickUpShieldPowerUp();
        if (_shield.ReadyToReturn) ShowShieldPickup();

        // rocks pass through him while he flashes after a hit
        if (_knight.Invulnerable) return;

        if (IsClimbLevel) CheckStoneHits();
        else CheckRockHits();
    }

    /// <summary>
    /// Puts the villager the knight is touching on his back, if he has room
    /// </summary>
    private void PickUpVillager()
    {
        VillagerSprite villager = _villagers.FindInReach(_knight.Bounds);
        if (villager == null) return;

        if (!_villagers.PickUp(villager))
        {
            // hands full
            _clickSound.Play(0.5f, -1f, 0);
            return;
        }

        _sparkles.Burst(villager.Center, Color.Gold);
        _rescueSound.Play(0.6f, -0.3f, 0);

        // remind him where they go at the start of a trip and when he can't carry more
        if (_villagers.HandsFull) _announcement.Show("Hands full! Carry them to the castle gate", Color.Gold);
        else if (_villagers.CarriedCount == 1) _announcement.Show("Carry them back to the castle gate!", Color.Gold);
    }

    /// <summary>
    /// Lets the carried villagers through the gate, and clears the level once everyone is safe
    /// </summary>
    private void DeliverVillagers()
    {
        _villagers.DeliverCarried();
        _sparkles.Burst(_gate.Center, Color.Gold);
        _announcement.Clear();

        if (_villagers.AllSafe)
        {
            CompleteLevel();
            return;
        }

        _rescueSound.Play();
        if (!_shield.HasAppeared && _villagers.SafeCount >= SHIELD_AFTER_RESCUES) ShowShieldPickup();
        SaveProgress();
    }

    /// <summary>
    /// Puts the shield power-up over a ledge, with a sparkle so it gets noticed
    /// </summary>
    private void ShowShieldPickup()
    {
        _shield.Appear(_knight.Bounds, _tilemap);
        _sparkles.Burst(_shield.Position, Color.LightSkyBlue);
    }

    /// <summary>
    /// Takes the shield power-up, filling the shield's energy
    /// </summary>
    private void PickUpShieldPowerUp()
    {
        _shield.PickUp();
        _sparkles.Burst(_shield.Position, Color.Gold);
        _rescueSound.Play(0.7f, 0.5f, 0);
        _knight.Shield.Refill();
        _sparkles.Burst(_knight.ShieldCenter, Color.LightSkyBlue);
    }

    /// <summary>
    /// Smashes rocks on the raised shield, and costs a life for a rock that hits the knight
    /// </summary>
    private void CheckRockHits()
    {
        foreach (var boulder in _boulders)
        {
            if (!boulder.Active) continue;

            // only the knight himself can be hit, so rocks pass through the villagers on his back
            bool hitsKnight = _knight.Bounds.CollidesWith(boulder.Bounds);
            bool inShieldReach = hitsKnight || _knight.RaisedShieldBounds.CollidesWith(boulder.Bounds);
            if (inShieldReach && _knight.Shield.TryBlock())
            {
                BlockRock(boulder);
                continue;
            }

            if (hitsKnight)
            {
                HitKnight(boulder);
                return;
            }
        }
    }

    /// <summary>
    /// Smashes a rock on the raised shield with a clang
    /// </summary>
    /// <param name="boulder">The rock that hit the shield</param>
    private void BlockRock(BoulderSprite boulder)
    {
        _sparkles.Burst(boulder.Position, Color.LightSkyBlue);
        _camera.Shake(4, 0.3f);
        _hitSound.Play(0.6f, 0.6f, 0);
        SmashRock(boulder);
    }

    /// <summary>
    /// Costs a life, sends the carried villagers back and takes away the rocks they added, or
    /// ends the game on the last life
    /// </summary>
    /// <param name="boulder">The rock that hit him</param>
    private void HitKnight(BoulderSprite boulder)
    {
        _hitSound.Play();

        Vector2 knightCenter = _knight.Bounds.Center;
        _explosions.PlaceExplosion(knightCenter);
        _debris.Burst(knightCenter);
        _camera.Shake(6, 0.4f);

        // anyone he was carrying is knocked off his back and runs back to where they were found
        if (_villagers.CarriedCount > 0) _sparkles.Burst(_knight.CarryPoint, Color.Gold);
        List<VillagerSprite> dropped = _villagers.SendCarriedHome();
        foreach (VillagerSprite villager in dropped) _sparkles.Burst(villager.Center, Color.Gold);
        if (dropped.Count > 0) _announcement.Show(DroppedMessage(dropped.Count), Color.OrangeRed);

        SmashRock(boulder);
        RemoveExtraRocks();

        if (!LoseLife()) return;

        _knight.StartInvulnerability();
        SaveProgress();
    }

    /// <summary>
    /// The message for villagers knocked off the knight's back
    /// </summary>
    /// <param name="count">How many he dropped</param>
    /// <returns>The message</returns>
    private static string DroppedMessage(int count)
    {
        return count == 1
            ? "You dropped a villager! Go back and get them"
            : $"You dropped {count} villagers! Go back and get them";
    }

    /// <summary>
    /// Plays a sound when the shield goes up, and another when its energy runs out
    /// </summary>
    /// <param name="wasRaised">Whether it was up at the start of the update</param>
    /// <param name="wasLockedOut">Whether it was locked at the start of the update</param>
    private void PlayShieldSounds(bool wasRaised, bool wasLockedOut)
    {
        if (_knight.Shield.Raised && !wasRaised) _clickSound.Play(0.6f, -0.5f, 0);
        if (_knight.Shield.LockedOut && !wasLockedOut) _hitSound.Play(0.4f, -0.8f, 0);
    }

    /// <summary>
    /// Cracks the crumbling ledge he is standing on, and breaks up the ones that fall
    /// </summary>
    /// <param name="gameTime">The game time</param>
    private void UpdateCrumblingLedges(GameTime gameTime)
    {
        double seconds = gameTime.ElapsedGameTime.TotalSeconds;
        var (cracked, fell) = _tilemap.UpdateCrumblingLedges(seconds, _knight.Bounds, _knight.OnGround);

        if (cracked.Count > 0) _hitSound.Play(0.35f, 0.6f, 0);
        foreach (var ledge in fell)
        {
            _debris.Burst(ledge.Center);
            _dust.Burst(ledge.Center);
            _camera.Shake(1.5f, 0.15f);
        }
    }

    /// <summary>
    /// Smashes a rock into chips and dust, then drops it again, or takes it out of play if more
    /// rocks are falling than the volcano wants (after a hit sends villagers back)
    /// </summary>
    /// <param name="boulder">The rock to smash</param>
    private void SmashRock(BoulderSprite boulder)
    {
        _debris.Burst(boulder.Position);
        _dust.Burst(boulder.Position);
        _camera.Shake(1.5f, 0.15f);

        int otherRocksFalling = _boulders.Count(other => other.Active && other != boulder);
        if (otherRocksFalling < RocksAllowed()) boulder.FallFromSky(_camera.ViewLeft, _camera.ViewRight, _camera.ViewTop);
        else boulder.Reset();
    }

    /// <summary>
    /// Breaks up rocks in the sky, highest first, until no more are falling than the volcano wants
    /// </summary>
    private void RemoveExtraRocks()
    {
        int extraRocks = _boulders.Count(boulder => boulder.Active) - RocksAllowed();
        var highestFirst = _boulders.Where(boulder => boulder.Active).OrderBy(boulder => boulder.Position.Y);

        foreach (var boulder in highestFirst.Take(extraRocks))
        {
            _dust.Burst(boulder.Position);
            boulder.Reset();
        }
    }

    /// <summary>
    /// How many rocks should be falling right now: one more for every two villagers who are safe,
    /// and half as many for the ones being carried. On the volcano, more the higher he climbs
    /// </summary>
    /// <returns>The number of rocks</returns>
    private int RocksAllowed()
    {
        if (IsClimbLevel) return System.Math.Min(CLIMB_START_ROCKS + (int)(CLIMB_EXTRA_ROCKS * ClimbProgress), MAX_ROCKS);

        // a safe villager is worth 2 points, a carried one 1, and every 4 points adds a rock
        int points = _villagers.SafeCount * 2 + _villagers.CarriedCount;
        return System.Math.Min(LevelStartingRocks + points / 4, MAX_ROCKS);
    }

    /// <summary>
    /// Finds the volcano nearest the middle of the screen, or the crater on the volcano level
    /// </summary>
    /// <returns>Its mouth, in background coordinates, or the crater's in the world</returns>
    private Vector2 NearestVolcanoMouth()
    {
        if (IsClimbLevel) return _crater.LakeMiddle;

        // the middle of the screen in background coordinates
        float middle = _camera.Position.X * ParallaxBackground.PARALLAX + WINDOW_WIDTH / 2f;

        return ParallaxBackground.VolcanoMouths.OrderBy(mouth => System.Math.Abs(mouth.X - middle)).First();
    }
}
