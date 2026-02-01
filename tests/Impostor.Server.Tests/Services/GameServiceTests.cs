using FluentAssertions;
using Impostor.Server.Services;
using Impostor.Shared.DTOs.Requests;
using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Impostor.Server.Tests.Services;

public class GameServiceTests
{
    private readonly Mock<IStorageService> _storageMock;
    private readonly Mock<IOpenAIService> _openAIMock;
    private readonly Mock<ILogger<GameService>> _loggerMock;
    private readonly GameService _gameService;

    public GameServiceTests()
    {
        _storageMock = new Mock<IStorageService>();
        _openAIMock = new Mock<IOpenAIService>();
        _loggerMock = new Mock<ILogger<GameService>>();

        _gameService = new GameService(
            _storageMock.Object,
            _openAIMock.Object,
            _loggerMock.Object);
    }

    #region CreateGame Tests

    [Fact]
    public async Task CreateGame_ShouldCreateSession_WithValidRequest()
    {
        // Arrange
        var request = new CreateGameRequest
        {
            Nickname = "TestPlayer",
            Settings = new GameSettings
            {
                MaxPlayers = 4,
                Categories = new List<string> { "Animals" },
                Language = "en"
            }
        };

        _storageMock
            .Setup(x => x.CreateSessionAsync(It.IsAny<Session>()))
            .ReturnsAsync((Session s) => s);

        _storageMock
            .Setup(x => x.AddOpenGameAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<List<string>>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var response = await _gameService.CreateGameAsync(request, "https://test.com");

        // Assert
        response.Success.Should().BeTrue();
        response.SessionId.Should().NotBeEmpty();
        response.GameId.Should().NotBeEmpty();
        response.ShareUrl.Should().Contain("https://test.com");
        response.Session.Should().NotBeNull();
        response.Session!.Players.Should().ContainSingle();
        response.Session.Players[0].Nickname.Should().Be("TestPlayer");
        response.Session.Players[0].IsCreator.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("ThisNicknameIsWayTooLongForTheGame")]
    public async Task CreateGame_ShouldFail_WithInvalidNickname(string nickname)
    {
        // Arrange
        var request = new CreateGameRequest
        {
            Nickname = nickname,
            Settings = new GameSettings
            {
                Categories = new List<string> { "Animals" }
            }
        };

        // Act
        var response = await _gameService.CreateGameAsync(request, "https://test.com");

        // Assert
        response.Success.Should().BeFalse();
        response.Error.Should().Contain("Nickname");
    }

    [Fact]
    public async Task CreateGame_ShouldFail_WithNoCategories()
    {
        // Arrange
        var request = new CreateGameRequest
        {
            Nickname = "TestPlayer",
            Settings = new GameSettings
            {
                Categories = new List<string>()
            }
        };

        // Act
        var response = await _gameService.CreateGameAsync(request, "https://test.com");

        // Assert
        response.Success.Should().BeFalse();
        response.Error.Should().Contain("category");
    }

    #endregion

    #region JoinGame Tests

    [Fact]
    public async Task JoinGame_ShouldAddPlayer_WhenSessionExists()
    {
        // Arrange
        var existingSession = CreateTestSession();

        _storageMock
            .Setup(x => x.GetSessionAsync(existingSession.SessionId))
            .ReturnsAsync(existingSession);

        _storageMock
            .Setup(x => x.UpdateSessionAsync(It.IsAny<Session>()))
            .ReturnsAsync((Session s) => s);

        var request = new JoinGameRequest
        {
            SessionId = existingSession.SessionId,
            GameId = existingSession.CurrentGameId!,
            Nickname = "NewPlayer"
        };

        // Act
        var response = await _gameService.JoinGameAsync(request);

        // Assert
        response.Success.Should().BeTrue();
        response.Session!.Players.Should().HaveCount(2);
        response.Session.Players.Should().Contain(p => p.Nickname == "NewPlayer");
    }

    [Fact]
    public async Task JoinGame_ShouldFail_WhenSessionNotFound()
    {
        // Arrange
        _storageMock
            .Setup(x => x.GetSessionAsync(It.IsAny<string>()))
            .ReturnsAsync((Session?)null);

        var request = new JoinGameRequest
        {
            SessionId = "non-existent",
            GameId = "game-id",
            Nickname = "NewPlayer"
        };

        // Act
        var response = await _gameService.JoinGameAsync(request);

        // Assert
        response.Success.Should().BeFalse();
        response.Error.Should().Be("Game not found");
    }

    [Fact]
    public async Task JoinGame_ShouldFail_WhenNicknameTaken()
    {
        // Arrange
        var existingSession = CreateTestSession();

        _storageMock
            .Setup(x => x.GetSessionAsync(existingSession.SessionId))
            .ReturnsAsync(existingSession);

        var request = new JoinGameRequest
        {
            SessionId = existingSession.SessionId,
            GameId = existingSession.CurrentGameId!,
            Nickname = "Creator" // Same as existing player
        };

        // Act
        var response = await _gameService.JoinGameAsync(request);

        // Assert
        response.Success.Should().BeFalse();
        response.Error.Should().Contain("already taken");
    }

    [Fact]
    public async Task JoinGame_ShouldFail_WhenGameIsFull()
    {
        // Arrange
        var existingSession = CreateTestSession();
        existingSession.Settings.MaxPlayers = 1; // Already has 1 player

        _storageMock
            .Setup(x => x.GetSessionAsync(existingSession.SessionId))
            .ReturnsAsync(existingSession);

        var request = new JoinGameRequest
        {
            SessionId = existingSession.SessionId,
            GameId = existingSession.CurrentGameId!,
            Nickname = "NewPlayer"
        };

        // Act
        var response = await _gameService.JoinGameAsync(request);

        // Assert
        response.Success.Should().BeFalse();
        response.Error.Should().Contain("full");
    }

    #endregion

    #region StartGame Tests

    [Fact]
    public async Task StartGame_ShouldInitializeGame_WithEnoughPlayers()
    {
        // Arrange
        var session = CreateTestSessionWithPlayers(3);

        _storageMock
            .Setup(x => x.GetSessionAsync(session.SessionId))
            .ReturnsAsync(session);

        _storageMock
            .Setup(x => x.UpdateSessionAsync(It.IsAny<Session>()))
            .ReturnsAsync((Session s) => s);

        _openAIMock
            .Setup(x => x.GenerateWordAsync(It.IsAny<List<string>>(), It.IsAny<string>()))
            .ReturnsAsync("Dog");

        _openAIMock
            .Setup(x => x.GenerateHintWordAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync("Four legs");

        // Act
        var result = await _gameService.StartGameAsync(session.SessionId, "Creator");

        // Assert
        result.Should().NotBeNull();

        var (updatedSession, payloads) = result!.Value;

        updatedSession.Status.Should().Be(GameStatus.Playing);
        updatedSession.CurrentGame!.SecretWord.Should().Be("Dog");
        updatedSession.CurrentGame.ImpostorNickname.Should().NotBeNullOrEmpty();
        updatedSession.CurrentGame.TurnOrder.Should().HaveCount(3);

        payloads.Should().HaveCount(3);

        // Check that exactly one player is impostor
        var impostorPayloads = payloads.Values.Count(p => p.IsImpostor);
        impostorPayloads.Should().Be(1);

        // Check non-impostors see the word
        var nonImpostorPayloads = payloads.Values.Where(p => !p.IsImpostor).ToList();
        nonImpostorPayloads.Should().AllSatisfy(p => p.Word.Should().Be("Dog"));

        // Check impostor sees hint (if enabled)
        var impostorPayload = payloads.Values.First(p => p.IsImpostor);
        impostorPayload.Word.Should().BeNull();
        impostorPayload.HintWord.Should().Be("Four legs");
    }

    [Fact]
    public async Task StartGame_ShouldFail_WhenNotCreator()
    {
        // Arrange
        var session = CreateTestSessionWithPlayers(3);

        _storageMock
            .Setup(x => x.GetSessionAsync(session.SessionId))
            .ReturnsAsync(session);

        // Act
        var result = await _gameService.StartGameAsync(session.SessionId, "NotTheCreator");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task StartGame_ShouldFail_WhenNotEnoughPlayers()
    {
        // Arrange
        var session = CreateTestSession(); // Only 1 player

        _storageMock
            .Setup(x => x.GetSessionAsync(session.SessionId))
            .ReturnsAsync(session);

        // Act
        var result = await _gameService.StartGameAsync(session.SessionId, "Creator");

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region SubmitWord Tests

    [Fact]
    public async Task SubmitWord_ShouldAcceptValidWord()
    {
        // Arrange
        var session = CreatePlayingSession();

        _storageMock
            .Setup(x => x.GetSessionAsync(session.SessionId))
            .ReturnsAsync(session);

        _storageMock
            .Setup(x => x.UpdateSessionAsync(It.IsAny<Session>()))
            .ReturnsAsync((Session s) => s);

        _openAIMock
            .Setup(x => x.ValidateWordAsync("Dog", "Pet", "en"))
            .ReturnsAsync(WordValidationResponse.Valid("Dogs are common pets"));

        var currentPlayer = session.CurrentGame!.TurnOrder[0];

        var request = new SubmitWordRequest
        {
            SessionId = session.SessionId,
            GameId = session.CurrentGameId!,
            Nickname = currentPlayer,
            Word = "Pet"
        };

        // Act
        var result = await _gameService.SubmitWordAsync(request);

        // Assert
        result.Should().NotBeNull();
        result!.Value.Message.IsValid.Should().BeTrue();
        result.Value.Message.Explanation.Should().Contain("pets");
    }

    [Fact]
    public async Task SubmitWord_ShouldRejectInvalidWord()
    {
        // Arrange
        var session = CreatePlayingSession();

        _storageMock
            .Setup(x => x.GetSessionAsync(session.SessionId))
            .ReturnsAsync(session);

        _storageMock
            .Setup(x => x.UpdateSessionAsync(It.IsAny<Session>()))
            .ReturnsAsync((Session s) => s);

        _openAIMock
            .Setup(x => x.ValidateWordAsync("Dog", "Skyscraper", "en"))
            .ReturnsAsync(WordValidationResponse.Invalid("No connection between a dog and a skyscraper"));

        var currentPlayer = session.CurrentGame!.TurnOrder[0];

        var request = new SubmitWordRequest
        {
            SessionId = session.SessionId,
            GameId = session.CurrentGameId!,
            Nickname = currentPlayer,
            Word = "Skyscraper"
        };

        // Act
        var result = await _gameService.SubmitWordAsync(request);

        // Assert
        result.Should().NotBeNull();
        result!.Value.Message.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task SubmitWord_ShouldFail_WhenNotPlayerTurn()
    {
        // Arrange
        var session = CreatePlayingSession();

        _storageMock
            .Setup(x => x.GetSessionAsync(session.SessionId))
            .ReturnsAsync(session);

        // Get a player who is NOT the current player
        var wrongPlayer = session.CurrentGame!.TurnOrder[1];

        var request = new SubmitWordRequest
        {
            SessionId = session.SessionId,
            GameId = session.CurrentGameId!,
            Nickname = wrongPlayer,
            Word = "Pet"
        };

        // Act
        var result = await _gameService.SubmitWordAsync(request);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region Helper Methods

    private Session CreateTestSession()
    {
        var session = new Session
        {
            CreatorNickname = "Creator",
            Status = GameStatus.Waiting,
            Settings = new GameSettings
            {
                MaxPlayers = 6,
                Categories = new List<string> { "Animals" },
                Language = "en",
                ImpostorSeesHint = true
            }
        };

        session.Players.Add(new Player
        {
            Nickname = "Creator",
            IsCreator = true
        });

        var game = new Game();
        session.Games.Add(game);
        session.CurrentGameId = game.GameId;

        return session;
    }

    private Session CreateTestSessionWithPlayers(int count)
    {
        var session = CreateTestSession();

        for (int i = 1; i < count; i++)
        {
            session.Players.Add(new Player
            {
                Nickname = $"Player{i}"
            });
        }

        return session;
    }

    private Session CreatePlayingSession()
    {
        var session = CreateTestSessionWithPlayers(3);

        session.Status = GameStatus.Playing;

        var game = session.CurrentGame!;
        game.Status = GameStatus.Playing;
        game.SecretWord = "Dog";
        game.HintWord = "Four legs";
        game.ImpostorNickname = "Player1";
        game.TurnOrder = session.Players.Select(p => p.Nickname).ToList();
        game.CurrentTurnIndex = 0;

        return session;
    }

    #endregion
}
