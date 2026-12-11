using System;
using Xunit;

namespace Ashvale.Tests;

/// <summary>
/// Tests for keeping each level's best stars and time
/// </summary>
public class RecordsTests
{
    [Fact]
    public void AFirstClearIsKeptButIsNotANewBest()
    {
        var records = new Records();

        bool newBest = records.Submit(0, new LevelResult(70, 60, true));

        Assert.False(newBest);
        Assert.Equal(1, records.For(0).Stars);
        Assert.Equal(70, records.For(0).BestTime);
    }

    [Fact]
    public void MoreStarsIsANewBest()
    {
        var records = new Records();
        records.Submit(0, new LevelResult(50, 60, true));

        bool newBest = records.Submit(0, new LevelResult(55, 60, false));

        Assert.True(newBest);
        Assert.Equal(3, records.For(0).Stars);
        Assert.Equal(50, records.For(0).BestTime);
    }

    [Fact]
    public void AFasterTimeIsKeptWithoutLosingStars()
    {
        var records = new Records();
        records.Submit(0, new LevelResult(55, 60, false));

        bool newBest = records.Submit(0, new LevelResult(40, 60, true));

        Assert.True(newBest);
        Assert.Equal(3, records.For(0).Stars);
        Assert.Equal(40, records.For(0).BestTime);
    }

    [Fact]
    public void AWorseRunChangesNothing()
    {
        var records = new Records();
        records.Submit(0, new LevelResult(50, 60, false));

        Assert.False(records.Submit(0, new LevelResult(80, 60, true)));
        Assert.Equal(3, records.For(0).Stars);
        Assert.Equal(50, records.For(0).BestTime);
    }

    [Fact]
    public void LevelsCanBeClearedOutOfOrder()
    {
        var records = new Records();

        records.Submit(2, new LevelResult(50, 60, false));

        Assert.Null(records.For(0));
        Assert.Null(records.For(1));
        Assert.Equal(3, records.For(2).Stars);
        Assert.Equal(3, records.TotalStars);
    }

    [Fact]
    public void TotalStarsAddsUpEveryLevel()
    {
        var records = new Records();
        records.Submit(0, new LevelResult(50, 60, false));
        records.Submit(1, new LevelResult(90, 60, true));

        Assert.Equal(4, records.TotalStars);
    }

    [Fact]
    public void ANegativeLevelIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Records().Submit(-1, new LevelResult(50, 60, false)));
    }
}
