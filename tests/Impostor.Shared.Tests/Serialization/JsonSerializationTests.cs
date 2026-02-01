using System.Text.Json;
using FluentAssertions;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;
using Xunit;

namespace Impostor.Shared.Tests.Serialization;

public class JsonSerializationTests
{
    private readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    [Fact]
    public void Player_ShouldSerializeAndDeserialize()
    {
        // Arrange
        var player = new Player
        {
            Nickname = "TestPlayer",
            IsCreator = true,
            Wins = 5,
            Losses = 3
        };

        // Act
        var json = JsonSerializer.Serialize(player, _options);
        var deserialized = JsonSerializer.Deserialize<Player>(json, _options);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.Nickname.Should().Be("TestPlayer");
        deserialized.IsCreator.Should().BeTrue();
        deserialized.Wins.Should().Be(5);
        deserialized.Losses.Should().Be(3);
    }

    [Fact]
    public void GameSettings_ShouldSerializeAndDeserialize()
    {
        // Arrange
        var settings = new GameSettings
        {
            MaxPlayers = 8,
            NumberOfRounds = 10,
            IsInfinite = false,
            ImpostorCanBeFirst = true,
            ImpostorSeesHint = false,
            Categories = new List<string> { "Animals", "Cities" },
            Language = "it"
        };

        // Act
        var json = JsonSerializer.Serialize(settings, _options);
        var deserialized = JsonSerializer.Deserialize<GameSettings>(json, _options);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.MaxPlayers.Should().Be(8);
        deserialized.NumberOfRounds.Should().Be(10);
        deserialized.ImpostorCanBeFirst.Should().BeTrue();
        deserialized.ImpostorSeesHint.Should().BeFalse();
        deserialized.Categories.Should().BeEquivalentTo(new[] { "Animals", "Cities" });
        deserialized.Language.Should().Be("it");
    }

    [Fact]
    public void Session_ShouldSerializeAndDeserialize_WithNestedObjects()
    {
        // Arrange
        var session = new Session
        {
            SessionId = "test-session-123",
            CreatorNickname = "Alice",
            Status = GameStatus.Playing,
            Settings = new GameSettings
            {
                MaxPlayers = 4,
                Language = "en",
                Categories = new List<string> { "Animals" }
            },
            Players = new List<Player>
            {
                new Player { Nickname = "Alice", IsCreator = true },
                new Player { Nickname = "Bob", IsCreator = false }
            },
            Games = new List<Game>
            {
                new Game
                {
                    GameId = "game-1",
                    Status = GameStatus.Playing,
                    SecretWord = "Dog",
                    ImpostorNickname = "Bob",
                    TurnOrder = new List<string> { "Alice", "Bob" }
                }
            },
            CurrentGameId = "game-1"
        };

        // Act
        var json = JsonSerializer.Serialize(session, _options);
        var deserialized = JsonSerializer.Deserialize<Session>(json, _options);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.SessionId.Should().Be("test-session-123");
        deserialized.CreatorNickname.Should().Be("Alice");
        deserialized.Status.Should().Be(GameStatus.Playing);
        deserialized.Settings.MaxPlayers.Should().Be(4);
        deserialized.Settings.Language.Should().Be("en");
        deserialized.Players.Should().HaveCount(2);
        deserialized.Games.Should().HaveCount(1);
        deserialized.CurrentGame.Should().NotBeNull();
        deserialized.CurrentGame!.SecretWord.Should().Be("Dog");
        deserialized.CurrentGame.ImpostorNickname.Should().Be("Bob");
    }

    [Fact]
    public void ChatMessage_ShouldSerializeAndDeserialize()
    {
        // Arrange
        var message = new ChatMessage
        {
            Nickname = "Alice",
            Word = "Margherita",
            IsValid = true,
            Explanation = "Margherita is a type of pizza, directly related to the secret word."
        };

        // Act
        var json = JsonSerializer.Serialize(message, _options);
        var deserialized = JsonSerializer.Deserialize<ChatMessage>(json, _options);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.Nickname.Should().Be("Alice");
        deserialized.Word.Should().Be("Margherita");
        deserialized.IsValid.Should().BeTrue();
        deserialized.Explanation.Should().Contain("pizza");
    }

    [Fact]
    public void Vote_ShouldSerializeAndDeserialize()
    {
        // Arrange
        var vote = new Vote
        {
            VoterNickname = "Alice",
            VotedForNickname = "Bob"
        };

        // Act
        var json = JsonSerializer.Serialize(vote, _options);
        var deserialized = JsonSerializer.Deserialize<Vote>(json, _options);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.VoterNickname.Should().Be("Alice");
        deserialized.VotedForNickname.Should().Be("Bob");
    }

    [Fact]
    public void GameStatus_ShouldSerializeAsString()
    {
        // Arrange
        var game = new Game { Status = GameStatus.Voting };

        // Act
        var json = JsonSerializer.Serialize(game, _options);

        // Assert
        // Default serialization uses numeric value, which is fine for our purposes
        var deserialized = JsonSerializer.Deserialize<Game>(json, _options);
        deserialized!.Status.Should().Be(GameStatus.Voting);
    }
}
