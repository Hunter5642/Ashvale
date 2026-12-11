using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Xunit;

namespace Ashvale.Tests;

/// <summary>
/// Tests for the volcano's rock: its slopes, its cliffs, and landing on it
/// </summary>
public class TerrainTests
{
    /// <summary>
    /// Flat ground, a ramp up, then a cliff 200 pixels tall at X 400
    /// </summary>
    private static Terrain MakeTerrain()
    {
        return new Terrain(Terrain.ParsePoints("0,1000 100,1000 400,900 400,700 600,700"), "volcano_ground");
    }

    [Fact]
    public void ReadsTheGroundLine()
    {
        var points = Terrain.ParsePoints("0,1360 260,1360  760,1240");

        Assert.Equal(new[] { new Vector2(0, 1360), new Vector2(260, 1360), new Vector2(760, 1240) }, points);
    }

    [Fact]
    public void ReadsDecimalPointsTheSameInEveryLanguage()
    {
        CultureInfo original = CultureInfo.CurrentCulture;

        try
        {
            // German writes 12,5 for twelve and a half
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var points = Terrain.ParsePoints("12.5,1360 260,1360.5");

            Assert.Equal(new[] { new Vector2(12.5f, 1360), new Vector2(260, 1360.5f) }, points);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void FollowsTheRampBetweenPoints()
    {
        Terrain terrain = MakeTerrain();

        Assert.Equal(1000, terrain.HeightAt(50));
        Assert.Equal(950, terrain.HeightAt(250));
    }

    [Fact]
    public void TheCliffTopStartsAtTheCliff()
    {
        Terrain terrain = MakeTerrain();

        Assert.Equal(900, terrain.HeightAt(399.9f), 1);
        Assert.Equal(700, terrain.HeightAt(400));
    }

    [Fact]
    public void KeepsTheEndHeightsPastTheEnds()
    {
        Terrain terrain = MakeTerrain();

        Assert.Equal(1000, terrain.HeightAt(-50));
        Assert.Equal(700, terrain.HeightAt(5000));
    }

    [Fact]
    public void ACliffIsAWallFromBelowButNotFromAbove()
    {
        Terrain terrain = MakeTerrain();

        Assert.True(terrain.IsWall(405, 900));
        Assert.False(terrain.IsWall(405, 690));
    }

    [Fact]
    public void ARampIsNotAWall()
    {
        Terrain terrain = MakeTerrain();

        Assert.False(terrain.IsWall(260, terrain.HeightAt(230)));
    }

    [Fact]
    public void SomethingFallingLandsOnTop()
    {
        Terrain terrain = MakeTerrain();

        Assert.True(terrain.TryLand(500, 690, 710, out float top));
        Assert.Equal(700, top);
    }

    [Fact]
    public void SomethingRisingDoesNotLand()
    {
        Terrain terrain = MakeTerrain();

        Assert.False(terrain.TryLand(500, 710, 690, out _));
    }

    [Fact]
    public void SomethingDriftingIntoACliffStopsWhereItIs()
    {
        Terrain terrain = MakeTerrain();

        Assert.True(terrain.TryLand(405, 850, 855, out float top));
        Assert.Equal(855, top);
    }

    [Fact]
    public void FollowsTheGroundDownASlopeButNotOffACliff()
    {
        Terrain terrain = MakeTerrain();

        Assert.True(terrain.TryFollow(250, terrain.HeightAt(250) - 5, out float top));
        Assert.Equal(950, top);
        Assert.False(terrain.TryFollow(390, 700, out _));
    }

    [Fact]
    public void NeedsTwoPoints()
    {
        Assert.Throws<ArgumentException>(() => new Terrain(new[] { Vector2.Zero }, "volcano_ground"));
    }
}
