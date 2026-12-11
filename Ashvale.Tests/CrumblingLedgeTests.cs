using Xunit;

namespace Ashvale.Tests;

/// <summary>
/// Tests for the ledges that fall away a moment after the knight lands on them
/// </summary>
public class CrumblingLedgeTests
{
    /// <summary>
    /// A two-tile ledge from x 100 to 180, with its top at y 400
    /// </summary>
    /// <returns>The ledge</returns>
    private static CrumblingLedge MakeLedge()
    {
        return new CrumblingLedge(100, 400, 2, 40);
    }

    /// <summary>
    /// A new ledge is solid and not cracking
    /// </summary>
    [Fact]
    public void StartsWhole()
    {
        var ledge = MakeLedge();

        Assert.True(ledge.IsSolid);
        Assert.False(ledge.IsCracking);
        Assert.Equal(180, ledge.Right);
    }

    /// <summary>
    /// It never falls if nobody lands on it
    /// </summary>
    [Fact]
    public void StaysUpUntilTriggered()
    {
        var ledge = MakeLedge();

        Assert.False(ledge.Update(10));
        Assert.True(ledge.IsSolid);
    }

    /// <summary>
    /// Once triggered, it holds until its crumble time is up
    /// </summary>
    [Fact]
    public void HoldsForTheCrumbleTime()
    {
        var ledge = MakeLedge();

        Assert.True(ledge.Trigger());
        Assert.False(ledge.Update(CrumblingLedge.CRUMBLE_TIME - 0.05));

        Assert.True(ledge.IsSolid);
        Assert.True(ledge.IsCracking);
    }

    /// <summary>
    /// It falls once, when its crumble time is up
    /// </summary>
    [Fact]
    public void FallsOnceWhenTimeIsUp()
    {
        var ledge = MakeLedge();
        ledge.Trigger();

        Assert.True(ledge.Update(CrumblingLedge.CRUMBLE_TIME));
        Assert.False(ledge.Update(0.1));

        Assert.False(ledge.IsSolid);
        Assert.False(ledge.IsCracking);
    }

    /// <summary>
    /// It comes back once it has been gone long enough
    /// </summary>
    [Fact]
    public void ComesBack()
    {
        var ledge = MakeLedge();
        ledge.Trigger();
        ledge.Update(CrumblingLedge.CRUMBLE_TIME);

        ledge.Update(CrumblingLedge.GONE_TIME - 0.1);
        Assert.False(ledge.IsSolid);

        ledge.Update(0.2);
        Assert.True(ledge.IsSolid);
    }

    /// <summary>
    /// Landing on it again while it cracks doesn't give it more time
    /// </summary>
    [Fact]
    public void TriggeringAgainDoesNotRestartIt()
    {
        var ledge = MakeLedge();
        ledge.Trigger();
        ledge.Update(CrumblingLedge.CRUMBLE_TIME - 0.1);

        Assert.False(ledge.Trigger());
        Assert.True(ledge.Update(0.1));
    }

    /// <summary>
    /// Something falling onto it lands on its top, but not once it has fallen
    /// </summary>
    [Fact]
    public void CatchesThingsOnlyWhileSolid()
    {
        var ledge = MakeLedge();

        Assert.True(ledge.TryLand(120, 160, 395, 405, out float top));
        Assert.Equal(400, top);

        ledge.Trigger();
        ledge.Update(CrumblingLedge.CRUMBLE_TIME);
        Assert.False(ledge.TryLand(120, 160, 395, 405, out _));
    }

    /// <summary>
    /// Something passing up through it, or falling beside it, doesn't land
    /// </summary>
    [Fact]
    public void OnlyCatchesThingsFallingOntoIt()
    {
        var ledge = MakeLedge();

        Assert.False(ledge.TryLand(120, 160, 405, 395, out _));
        Assert.False(ledge.TryLand(200, 240, 395, 405, out _));
    }

    /// <summary>
    /// Standing on it means feet on its top and over it
    /// </summary>
    [Fact]
    public void KnowsWhatIsStandingOnIt()
    {
        var ledge = MakeLedge();

        Assert.True(ledge.IsUnder(150, 190, 400));
        Assert.False(ledge.IsUnder(150, 190, 440));
        Assert.False(ledge.IsUnder(200, 240, 400));
    }

    /// <summary>
    /// Resetting it makes it whole again
    /// </summary>
    [Fact]
    public void ResetMakesItWhole()
    {
        var ledge = MakeLedge();
        ledge.Trigger();
        ledge.Update(CrumblingLedge.CRUMBLE_TIME);

        ledge.Reset();

        Assert.True(ledge.IsSolid);
        Assert.False(ledge.IsCracking);
    }
}
