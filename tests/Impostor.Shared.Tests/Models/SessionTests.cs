using FluentAssertions;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;
using Xunit;

namespace Impostor.Shared.Tests.Models;

public class SessionTests
{
    [Fact]
    public void Session_ShouldHaveDefaultValues()
    {
        // Arrange & Act
        var session = new Session();

        // Assert
        session.SessionId.Should().NotBeNullOrEmpty();
        session.CreatorNickname.Should().BeEmpty();
        session.Status.Should().Be(GameStatus.Waiting);
        session.Players.Should().BeEmpty();
        session.Games.Should().BeEmpty();
        session.CurrentGameId.Should().BeNull();
    }

    [Fact]
    public void CurrentGame_ShouldReturnCorrectGame()
    {
        // Arrange
        var game1 = new Game { GameId = "game-1" };
        var game2 = new Game { GameId = "game-2" };
        var session = new Session
        {
            Games = new List<Game> { game1, game2 },
            CurrentGameId = "game-2"
        };

        // Act & Assert
        session.CurrentGame.Should().Be(game2);
    }

    [Fact]
    public void CurrentGame_ShouldReturnNull_WhenNoCurrentGameId()
    {
        // Arrange
        var session = new Session
        {
            Games = new List<Game> { new Game() },
            CurrentGameId = null
        };

        // Act & Assert
        session.CurrentGame.Should().BeNull();
    }

    [Fact]
    public void GetPlayer_ShouldFindPlayerCaseInsensitive()
    {
        // Arrange
        var player = new Player { Nickname = "TestPlayer" };
        var session = new Session
        {
            Players = new List<Player> { player }
        };

        // Act & Assert
        session.GetPlayer("testplayer").Should().Be(player);
        session.GetPlayer("TESTPLAYER").Should().Be(player);
        session.GetPlayer("TestPlayer").Should().Be(player);
    }

    [Fact]
    public void GetPlayer_ShouldReturnNull_WhenNotFound()
    {
        // Arrange
        var session = new Session
        {
            Players = new List<Player> { new Player { Nickname = "Alice" } }
        };

        // Act & Assert
        session.GetPlayer("Bob").Should().BeNull();
    }

    [Fact]
    public void IsNicknameTaken_ShouldReturnTrue_WhenNicknameExists()
    {
        // Arrange
        var session = new Session
        {
            Players = new List<Player> { new Player { Nickname = "Alice" } }
        };

        // Act & Assert
        session.IsNicknameTaken("alice").Should().BeTrue();
        session.IsNicknameTaken("ALICE").Should().BeTrue();
    }

    [Fact]
    public void IsNicknameTaken_ShouldReturnFalse_WhenNicknameNotExists()
    {
        // Arrange
        var session = new Session
        {
            Players = new List<Player> { new Player { Nickname = "Alice" } }
        };

        // Act & Assert
        session.IsNicknameTaken("Bob").Should().BeFalse();
    }

    [Fact]
    public void ConnectedPlayerCount_ShouldCountOnlyConnectedPlayers()
    {
        // Arrange
        var session = new Session
        {
            Players = new List<Player>
            {
                new Player { Nickname = "Alice", IsConnected = true },
                new Player { Nickname = "Bob", IsConnected = false },
                new Player { Nickname = "Charlie", IsConnected = true }
            }
        };

        // Act & Assert
        session.ConnectedPlayerCount.Should().Be(2);
    }

    [Fact]
    public void CanStart_ShouldReturnTrue_WhenEnoughPlayersAndWaiting()
    {
        // Arrange
        var session = new Session
        {
            Status = GameStatus.Waiting,
            Players = new List<Player>
            {
                new Player { Nickname = "Alice" },
                new Player { Nickname = "Bob" },
                new Player { Nickname = "Charlie" }
            }
        };

        // Act & Assert
        session.CanStart.Should().BeTrue();
    }

    [Fact]
    public void CanStart_ShouldReturnFalse_WhenNotEnoughPlayers()
    {
        // Arrange
        var session = new Session
        {
            Status = GameStatus.Waiting,
            Players = new List<Player>
            {
                new Player { Nickname = "Alice" },
                new Player { Nickname = "Bob" }
            }
        };

        // Act & Assert
        session.CanStart.Should().BeFalse();
    }

    [Fact]
    public void CanStart_ShouldReturnFalse_WhenNotWaiting()
    {
        // Arrange
        var session = new Session
        {
            Status = GameStatus.Playing,
            Players = new List<Player>
            {
                new Player { Nickname = "Alice" },
                new Player { Nickname = "Bob" },
                new Player { Nickname = "Charlie" }
            }
        };

        // Act & Assert
        session.CanStart.Should().BeFalse();
    }

    [Fact]
    public void CanJoin_ShouldReturnTrue_WhenNotFullAndWaiting()
    {
        // Arrange
        var session = new Session
        {
            Status = GameStatus.Waiting,
            Settings = new GameSettings { MaxPlayers = 4 },
            Players = new List<Player>
            {
                new Player { Nickname = "Alice" },
                new Player { Nickname = "Bob" }
            }
        };

        // Act & Assert
        session.CanJoin.Should().BeTrue();
    }

    [Fact]
    public void CanJoin_ShouldReturnFalse_WhenFull()
    {
        // Arrange
        var session = new Session
        {
            Status = GameStatus.Waiting,
            Settings = new GameSettings { MaxPlayers = 2 },
            Players = new List<Player>
            {
                new Player { Nickname = "Alice" },
                new Player { Nickname = "Bob" }
            }
        };

        // Act & Assert
        session.CanJoin.Should().BeFalse();
    }

    [Fact]
    public void Touch_ShouldUpdateLastActivityAt()
    {
        // Arrange
        var session = new Session
        {
            LastActivityAt = DateTime.UtcNow.AddHours(-1)
        };
        var beforeTouch = session.LastActivityAt;

        // Act
        session.Touch();

        // Assert
        session.LastActivityAt.Should().BeAfter(beforeTouch);
        session.LastActivityAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }
}
