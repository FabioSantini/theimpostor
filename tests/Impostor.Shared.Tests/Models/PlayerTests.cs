using FluentAssertions;
using Impostor.Shared.Models;
using Xunit;

namespace Impostor.Shared.Tests.Models;

public class PlayerTests
{
    [Fact]
    public void Player_ShouldHaveDefaultValues()
    {
        // Arrange & Act
        var player = new Player();

        // Assert
        player.Nickname.Should().BeEmpty();
        player.IsCreator.Should().BeFalse();
        player.IsConnected.Should().BeTrue();
        player.Wins.Should().Be(0);
        player.Losses.Should().Be(0);
        player.JoinedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        player.LastSeenAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Player_ShouldSetPropertiesCorrectly()
    {
        // Arrange
        var joinedAt = DateTime.UtcNow.AddHours(-1);

        // Act
        var player = new Player
        {
            Nickname = "TestPlayer",
            IsCreator = true,
            IsConnected = false,
            Wins = 5,
            Losses = 3,
            JoinedAt = joinedAt
        };

        // Assert
        player.Nickname.Should().Be("TestPlayer");
        player.IsCreator.Should().BeTrue();
        player.IsConnected.Should().BeFalse();
        player.Wins.Should().Be(5);
        player.Losses.Should().Be(3);
        player.JoinedAt.Should().Be(joinedAt);
    }
}
