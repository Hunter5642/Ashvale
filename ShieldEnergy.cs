using System;

namespace Ashvale;

/// <summary>
/// The energy bar behind the knight's raised shield
/// </summary>
public class ShieldEnergy
{
    /// <summary>
    /// A full bar
    /// </summary>
    public const float MAX_ENERGY = 100;

    /// <summary>
    /// Energy used each second the shield is up, and by each rock it blocks
    /// </summary>
    private const float DRAIN_PER_SECOND = 25;
    private const float BLOCK_COST = 30;

    /// <summary>
    /// Energy regained each second once the shield has been down for the delay
    /// </summary>
    private const float REFILL_PER_SECOND = 20;
    private const float REFILL_DELAY = 1;

    /// <summary>
    /// After the bar runs out, the shield stays locked until it refills this far
    /// </summary>
    private const float UNLOCK_ENERGY = 40;

    /// <summary>
    /// Seconds since the shield was last lowered
    /// </summary>
    private float _timeLowered;

    /// <summary>
    /// The energy left, from 0 to MAX_ENERGY
    /// </summary>
    public float Energy { get; private set; } = MAX_ENERGY;

    /// <summary>
    /// How full the bar is, from 0 to 1
    /// </summary>
    public float Fraction => Energy / MAX_ENERGY;

    /// <summary>
    /// Whether the shield is up
    /// </summary>
    public bool Raised { get; private set; }

    /// <summary>
    /// Whether the bar ran out and the shield can't go up yet
    /// </summary>
    public bool LockedOut { get; private set; }

    /// <summary>
    /// Raises or lowers the shield, and drains or refills the bar
    /// </summary>
    /// <param name="seconds">Seconds since the last update</param>
    /// <param name="wantsRaised">Whether the player is holding the shield key</param>
    public void Update(float seconds, bool wantsRaised)
    {
        if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));

        Raised = wantsRaised && !LockedOut;

        if (Raised)
        {
            _timeLowered = 0;
            Spend(DRAIN_PER_SECOND * seconds);
        }
        else
        {
            _timeLowered += seconds;
            if (_timeLowered >= REFILL_DELAY) Energy = Math.Min(MAX_ENERGY, Energy + REFILL_PER_SECOND * seconds);
        }

        if (LockedOut && Energy >= UNLOCK_ENERGY) LockedOut = false;
    }

    /// <summary>
    /// Blocks a rock with the raised shield
    /// </summary>
    /// <returns>Whether the shield was up to block it</returns>
    public bool TryBlock()
    {
        if (!Raised) return false;

        Spend(BLOCK_COST);
        return true;
    }

    /// <summary>
    /// Fills the bar, from the shield power-up
    /// </summary>
    public void Refill()
    {
        Energy = MAX_ENERGY;
        LockedOut = false;
    }

    /// <summary>
    /// Lowers the shield and fills the bar, for a new level
    /// </summary>
    public void Reset()
    {
        Refill();
        Raised = false;
        _timeLowered = 0;
    }

    /// <summary>
    /// Uses up energy, dropping the shield and locking it if the bar runs out
    /// </summary>
    /// <param name="amount">The energy to use</param>
    private void Spend(float amount)
    {
        Energy = Math.Max(0, Energy - amount);
        if (Energy > 0) return;

        Raised = false;
        LockedOut = true;
        _timeLowered = 0;
    }
}
