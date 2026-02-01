using FluentAssertions;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;
using Xunit;

namespace Impostor.Shared.Tests.Models;

public class GameTests
{
    [Fact]
    public void Game_ShouldHaveDefaultValues()
    {
        // Arrange & Act
        var game = new Game();

        // Assert
        game.GameId.Should().NotBeNullOrEmpty();
        game.Status.Should().Be(GameStatus.Waiting);
        game.SecretWord.Should().BeNull();
        game.HintWord.Should().BeNull();
        game.ImpostorNickname.Should().BeNull();
        game.TurnOrder.Should().BeEmpty();
        game.CurrentTurnIndex.Should().Be(0);
        game.CurrentRound.Should().Be(1);
        game.Chat.Should().BeEmpty();
        game.Votes.Should().BeEmpty();
        game.Winner.Should().BeNull();
    }

    [Fact]
    public void CurrentPlayerNickname_ShouldReturnCorrectPlayer()
    {
        // Arrange
        var game = new Game
        {
            TurnOrder = new List<string> { "Alice", "Bob", "Charlie" },
            CurrentTurnIndex = 1
        };

        // Act & Assert
        game.CurrentPlayerNickname.Should().Be("Bob");
    }

    [Fact]
    public void CurrentPlayerNickname_ShouldReturnNull_WhenIndexOutOfRange()
    {
        // Arrange
        var game = new Game
        {
            TurnOrder = new List<string> { "Alice", "Bob" },
            CurrentTurnIndex = 5
        };

        // Act & Assert
        game.CurrentPlayerNickname.Should().BeNull();
    }

    [Fact]
    public void IsRoundComplete_ShouldReturnTrue_WhenAllPlayersHavePlayed()
    {
        // Arrange
        var game = new Game
        {
            TurnOrder = new List<string> { "Alice", "Bob", "Charlie" },
            CurrentTurnIndex = 3
        };

        // Act & Assert
        game.IsRoundComplete.Should().BeTrue();
    }

    [Fact]
    public void IsRoundComplete_ShouldReturnFalse_WhenNotAllPlayersHavePlayed()
    {
        // Arrange
        var game = new Game
        {
            TurnOrder = new List<string> { "Alice", "Bob", "Charlie" },
            CurrentTurnIndex = 1
        };

        // Act & Assert
        game.IsRoundComplete.Should().BeFalse();
    }

    [Fact]
    public void AdvanceTurn_ShouldIncrementTurnIndex()
    {
        // Arrange
        var game = new Game
        {
            TurnOrder = new List<string> { "Alice", "Bob", "Charlie" },
            CurrentTurnIndex = 0
        };

        // Act
        var roundComplete = game.AdvanceTurn();

        // Assert
        game.CurrentTurnIndex.Should().Be(1);
        roundComplete.Should().BeFalse();
    }

    [Fact]
    public void AdvanceTurn_ShouldResetIndexAndIncrementRound_WhenRoundComplete()
    {
        // Arrange
        var game = new Game
        {
            TurnOrder = new List<string> { "Alice", "Bob", "Charlie" },
            CurrentTurnIndex = 2,
            CurrentRound = 1
        };

        // Act
        var roundComplete = game.AdvanceTurn();

        // Assert
        game.CurrentTurnIndex.Should().Be(0);
        game.CurrentRound.Should().Be(2);
        roundComplete.Should().BeTrue();
    }
}
