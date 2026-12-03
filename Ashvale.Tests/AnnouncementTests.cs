using System;
using Microsoft.Xna.Framework;
using Xunit;

namespace Ashvale.Tests;

/// <summary>
/// Tests for the on-screen messages
/// </summary>
public class AnnouncementTests
{
    [Fact]
    public void NothingShowsAtFirst()
    {
        var announcement = new Announcement();

        Assert.False(announcement.Showing);
        Assert.Equal(0, announcement.Opacity);
    }

    [Fact]
    public void StaysSolidThenGoesAway()
    {
        var announcement = new Announcement();
        announcement.Show("Carry them back to the castle gate!", Color.Gold);

        announcement.Update(2);
        Assert.True(announcement.Showing);
        Assert.Equal(1, announcement.Opacity);

        announcement.Update(2);
        Assert.False(announcement.Showing);
    }

    [Fact]
    public void FadesOutAtTheEnd()
    {
        var announcement = new Announcement();
        announcement.Show("Carry them back to the castle gate!", Color.Gold);

        announcement.Update(2.75);

        Assert.Equal(0.5f, announcement.Opacity, 3);
    }

    [Fact]
    public void ANewMessageReplacesTheOldOne()
    {
        var announcement = new Announcement();
        announcement.Show("Carry them back to the castle gate!", Color.Gold);
        announcement.Update(2.5);

        announcement.Show("You dropped a villager! Go back and get them", Color.OrangeRed);

        Assert.Equal("You dropped a villager! Go back and get them", announcement.Text);
        Assert.Equal(Color.OrangeRed, announcement.Color);
        Assert.Equal(1, announcement.Opacity);
    }

    [Fact]
    public void ClearTakesItDown()
    {
        var announcement = new Announcement();
        announcement.Show("Carry them back to the castle gate!", Color.Gold);

        announcement.Clear();

        Assert.False(announcement.Showing);
    }

    [Fact]
    public void NeedsText()
    {
        var announcement = new Announcement();

        Assert.Throws<ArgumentException>(() => announcement.Show(" ", Color.White));
    }
}
