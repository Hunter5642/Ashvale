using Xunit;

namespace Ashvale.Tests;

/// <summary>
/// Tests for chipping, breaking and repairing the seal stone
/// </summary>
public class SealStoneTests
{
    [Fact]
    public void StartsWhole()
    {
        var stone = new SealStone();

        Assert.Equal(SealStone.MAX_HEALTH, stone.Health);
        Assert.False(stone.Broken);
        Assert.Equal(0, stone.DamageFrame);
    }

    [Fact]
    public void EachRockTakesOneChip()
    {
        var stone = new SealStone();

        stone.Chip();
        stone.Chip();

        Assert.Equal(SealStone.MAX_HEALTH - 2, stone.Health);
        Assert.False(stone.Broken);
    }

    [Fact]
    public void BreaksWhenTheLastChipIsTaken()
    {
        var stone = new SealStone();

        for (int i = 0; i < SealStone.MAX_HEALTH; i++) stone.Chip();

        Assert.True(stone.Broken);
        Assert.Equal(0, stone.Health);
    }

    [Fact]
    public void ABrokenStoneCannotGoBelowZero()
    {
        var stone = new SealStone();
        for (int i = 0; i < SealStone.MAX_HEALTH + 3; i++) stone.Chip();

        Assert.Equal(0, stone.Health);
    }

    [Fact]
    public void LooksMoreCrackedAsItLosesHealth()
    {
        var stone = new SealStone();
        int lastFrame = stone.DamageFrame;

        for (int i = 0; i < SealStone.MAX_HEALTH - 1; i++)
        {
            stone.Chip();
            Assert.True(stone.DamageFrame >= lastFrame);
            lastFrame = stone.DamageFrame;
        }

        Assert.Equal(3, stone.DamageFrame);
    }

    [Fact]
    public void RepairMakesItWholeAgain()
    {
        var stone = new SealStone();
        stone.Chip();
        stone.Chip();

        stone.Repair();

        Assert.Equal(SealStone.MAX_HEALTH, stone.Health);
    }
}
