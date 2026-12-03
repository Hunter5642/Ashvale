using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Xunit;
using Ashvale.Collisions;

namespace Ashvale.Tests;

/// <summary>
/// Tests for picking up, carrying and delivering villagers
/// </summary>
public class VillagerGroupTests
{
    /// <summary>
    /// Five villagers on the road, 100 pixels apart
    /// </summary>
    private static readonly Vector2[] SPOTS =
    {
        new Vector2(100, 560), new Vector2(200, 560), new Vector2(300, 560),
        new Vector2(400, 560), new Vector2(500, 560)
    };

    /// <summary>
    /// Makes a group of five waiting villagers that the knight can carry three of
    /// </summary>
    /// <returns>The group</returns>
    private static VillagerGroup MakeGroup()
    {
        var group = new VillagerGroup(3);
        group.Place(SPOTS);
        return group;
    }

    /// <summary>
    /// A knight-sized box standing at a spot on the road
    /// </summary>
    /// <param name="x">Where he stands</param>
    /// <returns>His bounding box</returns>
    private static BoundingRectangle KnightAt(float x)
    {
        return new BoundingRectangle(x - 10, 420, 20, 140);
    }

    /// <summary>
    /// Picks up the villager standing at a spot
    /// </summary>
    /// <param name="group">The group</param>
    /// <param name="x">Where the villager stands</param>
    /// <returns>Whether they were picked up</returns>
    private static bool PickUpAt(VillagerGroup group, float x)
    {
        return group.PickUp(group.FindInReach(KnightAt(x)));
    }

    [Fact]
    public void PlaceMakesEveryoneWait()
    {
        VillagerGroup group = MakeGroup();

        Assert.Equal(5, group.Count);
        Assert.Equal(5, group.Waiting.Count());
        Assert.Equal(0, group.SafeCount);
        Assert.Equal(0, group.CarriedCount);
    }

    [Fact]
    public void FindsOnlyTheVillagerInReach()
    {
        VillagerGroup group = MakeGroup();

        Assert.Equal(SPOTS[2], group.FindInReach(KnightAt(300)).Home);
        Assert.Null(group.FindInReach(KnightAt(150)));
    }

    [Fact]
    public void CarriesNoMoreThanTheMost()
    {
        VillagerGroup group = MakeGroup();

        Assert.True(PickUpAt(group, 100));
        Assert.True(PickUpAt(group, 200));
        Assert.True(PickUpAt(group, 300));
        Assert.True(group.HandsFull);
        Assert.False(PickUpAt(group, 400));
        Assert.Equal(3, group.CarriedCount);
    }

    [Fact]
    public void CarriedVillagersAreOutOfReach()
    {
        VillagerGroup group = MakeGroup();
        PickUpAt(group, 100);

        Assert.Null(group.FindInReach(KnightAt(100)));
    }

    [Fact]
    public void DeliveringMakesTheCarriedSafe()
    {
        VillagerGroup group = MakeGroup();
        PickUpAt(group, 100);
        PickUpAt(group, 300);

        group.DeliverCarried();

        Assert.Equal(2, group.SafeCount);
        Assert.Equal(0, group.CarriedCount);
        Assert.Equal(new[] { 0, 2 }, group.SafeIndices);
    }

    [Fact]
    public void AHitSendsTheCarriedHome()
    {
        VillagerGroup group = MakeGroup();
        PickUpAt(group, 100);
        PickUpAt(group, 200);
        group.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60)), new Vector2(900, 500));

        var sent = group.SendCarriedHome();

        Assert.Equal(2, sent.Count);
        Assert.Equal(0, group.CarriedCount);
        Assert.Equal(5, group.Waiting.Count());
        Assert.All(sent, villager => Assert.Equal(villager.Home, villager.Position));
    }

    [Fact]
    public void AHitKeepsDeliveredVillagersSafe()
    {
        VillagerGroup group = MakeGroup();
        PickUpAt(group, 100);
        group.DeliverCarried();
        PickUpAt(group, 200);

        group.SendCarriedHome();

        Assert.Equal(1, group.SafeCount);
    }

    [Fact]
    public void ARockOnTheCarriedVillagersHitsThem()
    {
        VillagerGroup group = MakeGroup();
        PickUpAt(group, 100);
        group.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60)), new Vector2(900, 500));

        Assert.True(group.CarriedHitBy(new BoundingCircle(new Vector2(900, 480), 20)));
        Assert.False(group.CarriedHitBy(new BoundingCircle(new Vector2(700, 480), 20)));
    }

    [Fact]
    public void ARockOnAWaitingVillagerIsNotAHit()
    {
        VillagerGroup group = MakeGroup();

        Assert.False(group.CarriedHitBy(new BoundingCircle(new Vector2(200, 540), 20)));
    }

    [Fact]
    public void EveryoneDeliveredIsAllSafe()
    {
        VillagerGroup group = MakeGroup();

        foreach (Vector2 spot in SPOTS)
        {
            PickUpAt(group, spot.X);
            group.DeliverCarried();
        }

        Assert.True(group.AllSafe);
    }

    [Fact]
    public void MarkSafeSkipsNumbersOutOfRange()
    {
        VillagerGroup group = MakeGroup();

        group.MarkSafe(new[] { 1, 7, -1 });

        Assert.Equal(1, group.SafeCount);
        Assert.Equal(new[] { 1 }, group.SafeIndices);
    }

    [Fact]
    public void NearestWaitingSkipsSafeVillagers()
    {
        VillagerGroup group = MakeGroup();
        group.MarkSafe(new[] { 0 });

        Assert.Equal(SPOTS[1], group.NearestWaiting(90).Home);
    }

    [Fact]
    public void NeedsRoomForAtLeastOne()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VillagerGroup(0));
    }
}
