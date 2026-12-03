using System;
using Xunit;

namespace Ashvale.Tests;

/// <summary>
/// Tests for the raised shield's energy bar
/// </summary>
public class ShieldEnergyTests
{
    /// <summary>
    /// One frame at 60 frames a second
    /// </summary>
    private const float FRAME = 1f / 60;

    /// <summary>
    /// Updates the bar a frame at a time, the way the game does
    /// </summary>
    /// <param name="energy">The bar to update</param>
    /// <param name="seconds">How long to run</param>
    /// <param name="held">Whether the shield key is held the whole time</param>
    private static void Run(ShieldEnergy energy, float seconds, bool held)
    {
        for (float time = 0; time < seconds - FRAME / 2; time += FRAME)
            energy.Update(FRAME, held);
    }

    [Fact]
    public void StartsFullAndLowered()
    {
        var energy = new ShieldEnergy();

        Assert.Equal(ShieldEnergy.MAX_ENERGY, energy.Energy);
        Assert.False(energy.Raised);
        Assert.False(energy.LockedOut);
    }

    [Fact]
    public void HoldingDrainsTwentyFivePerSecond()
    {
        var energy = new ShieldEnergy();

        Run(energy, 1, held: true);

        Assert.True(energy.Raised);
        Assert.Equal(75, energy.Energy, 1);
    }

    [Fact]
    public void BlockCostsThirty()
    {
        var energy = new ShieldEnergy();
        energy.Update(0, true);

        Assert.True(energy.TryBlock());
        Assert.Equal(70, energy.Energy, 1);
    }

    [Fact]
    public void CannotBlockWithShieldDown()
    {
        var energy = new ShieldEnergy();

        Assert.False(energy.TryBlock());
        Assert.Equal(ShieldEnergy.MAX_ENERGY, energy.Energy);
    }

    [Fact]
    public void NoRefillUntilShieldIsDownForASecond()
    {
        var energy = new ShieldEnergy();
        Run(energy, 1, held: true);

        Run(energy, 0.9f, held: false);

        Assert.Equal(75, energy.Energy, 1);
    }

    [Fact]
    public void WorkedExampleRefillsInAboutFourAndAHalfSeconds()
    {
        // hold 1.5 s and block one rock: 100 - 37.5 - 30 = 32.5
        var energy = new ShieldEnergy();
        Run(energy, 1.5f, held: true);
        energy.TryBlock();
        Assert.Equal(32.5, energy.Energy, 1);

        // 1 s wait, then 67.5 / 20 = 3.4 s of refilling
        Run(energy, 4.2f, held: false);
        Assert.True(energy.Energy < ShieldEnergy.MAX_ENERGY);

        Run(energy, 0.3f, held: false);
        Assert.Equal(ShieldEnergy.MAX_ENERGY, energy.Energy);
    }

    [Fact]
    public void EmptyBarDropsAndLocksTheShield()
    {
        var energy = new ShieldEnergy();

        Run(energy, 4.1f, held: true);

        Assert.Equal(0, energy.Energy);
        Assert.False(energy.Raised);
        Assert.True(energy.LockedOut);
    }

    [Fact]
    public void LockLiftsOnceTheBarRefillsToForty()
    {
        var energy = new ShieldEnergy();
        Run(energy, 4.1f, held: true);

        // 1 s wait, then 40 / 20 = 2 s, even with the key held down
        Run(energy, 2.7f, held: true);
        Assert.True(energy.LockedOut);

        Run(energy, 0.4f, held: true);
        Assert.False(energy.LockedOut);
        Assert.True(energy.Raised);
    }

    [Fact]
    public void RefillFillsTheBarAndUnlocks()
    {
        var energy = new ShieldEnergy();
        Run(energy, 4.1f, held: true);

        energy.Refill();

        Assert.Equal(ShieldEnergy.MAX_ENERGY, energy.Energy);
        Assert.False(energy.LockedOut);
    }

    [Fact]
    public void NegativeTimeIsRejected()
    {
        var energy = new ShieldEnergy();

        Assert.Throws<ArgumentOutOfRangeException>(() => energy.Update(-1, false));
    }
}
