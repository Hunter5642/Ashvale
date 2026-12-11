using System;
using Xunit;

namespace Ashvale.Tests;

/// <summary>
/// Tests for scoring a cleared level's stars
/// </summary>
public class LevelResultTests
{
    [Fact]
    public void ACleanRunInTheGoalTimeEarnsAllThree()
    {
        var result = new LevelResult(50, 60, false);

        Assert.Equal(3, result.Stars);
        Assert.Equal(new[] { true, true, true }, result.EarnedStars);
    }

    [Fact]
    public void FinishingRightOnTheGoalTimeBeatsIt()
    {
        var result = new LevelResult(60, 60, false);

        Assert.True(result.BeatGoalTime);
        Assert.Equal(3, result.Stars);
    }

    [Fact]
    public void LosingALifeCostsTheSecondStar()
    {
        var result = new LevelResult(50, 60, true);

        Assert.Equal(2, result.Stars);
        Assert.Equal(new[] { true, false, true }, result.EarnedStars);
    }

    [Fact]
    public void ClearingEarnsAtLeastOneStar()
    {
        var result = new LevelResult(90, 60, true);

        Assert.Equal(1, result.Stars);
        Assert.Equal(new[] { true, false, false }, result.EarnedStars);
    }

    [Fact]
    public void RejectsANegativeTime()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LevelResult(-1, 60, false));
    }

    [Fact]
    public void RejectsAGoalTimeOfZero()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LevelResult(30, 0, false));
    }
}
