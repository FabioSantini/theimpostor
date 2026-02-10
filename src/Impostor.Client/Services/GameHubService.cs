using Impostor.Shared.DTOs.Requests;
using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Hub;
using Impostor.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;

namespace Impostor.Client.Services;

/// <summary>
/// SignalR client service for communicating with the game server.
/// </summary>
public class GameHubService : IGameHubService
{
    private readonly HubConnection _hubConnection;
    private readonly ILogger<GameHubService> _logger;
    private bool _disposed;

    public bool IsConnected => _hubConnection.State == HubConnectionState.Connected;

    public event Action<Player>? OnPlayerJoined;
    public event Action<string>? OnPlayerLeft;
    public event Action<string>? OnPlayerReconnected;
    public event Action<string>? OnPlayerDisconnected;
    public event Action<Player>? OnAIPlayerAdded;
    public event Action<string>? OnAIPlayerRemoved;
    public event Action<GameStartedPayload>? OnGameStarted;
    public event Action<string, int, int>? OnTurnChanged;
    public event Action<ChatMessage>? OnWordSubmitted;
    public event Action<string, string>? OnWordRejected;
    public event Action? OnVotingStarted;
    public event Action<Vote>? OnVoteReceived;
    public event Action<string>? OnImpostorNotCaught;
    public event Action<string>? OnImpostorMustGuess;
    public event Action<GameEndedResponse>? OnGameEnded;
    public event Action<string>? OnNewGameCreated;
    public event Action? OnSessionEnded;
    public event Action<Session>? OnSyncState;
    public event Action<string>? OnError;
    public event Action? OnReconnecting;
    public event Action? OnReconnected;

    public GameHubService(ILogger<GameHubService> logger, NavigationManager? navigationManager = null)
    {
        _logger = logger;

        var baseUrl = navigationManager?.BaseUri ?? "https://localhost:5001/";

        _hubConnection = new HubConnectionBuilder()
            .WithUrl($"{baseUrl}gamehub")
            .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10) })
            .AddMessagePackProtocol()
            .Build();

        RegisterHandlers();
    }

    private void RegisterHandlers()
    {
        // Player events
        _hubConnection.On<Player>(nameof(IGameHubClient.PlayerJoined), player =>
        {
            _logger.LogInformation(">>> SignalR EVENT RECEIVED: Player joined: {Nickname}", player.Nickname);
            Console.WriteLine($">>> SignalR EVENT: PlayerJoined - {player.Nickname}");
            var handlers = OnPlayerJoined;
            if (handlers != null)
            {
                _logger.LogInformation(">>> Invoking {Count} handler(s)", handlers.GetInvocationList().Length);
                handlers.Invoke(player);
            }
            else
            {
                _logger.LogWarning(">>> NO HANDLERS registered for OnPlayerJoined!");
            }
        });

        _hubConnection.On<string>(nameof(IGameHubClient.PlayerLeft), nickname =>
        {
            _logger.LogInformation("Player left: {Nickname}", nickname);
            OnPlayerLeft?.Invoke(nickname);
        });

        _hubConnection.On<string>(nameof(IGameHubClient.PlayerReconnected), nickname =>
        {
            _logger.LogInformation("Player reconnected: {Nickname}", nickname);
            OnPlayerReconnected?.Invoke(nickname);
        });

        _hubConnection.On<string>(nameof(IGameHubClient.PlayerDisconnected), nickname =>
        {
            _logger.LogInformation("Player disconnected: {Nickname}", nickname);
            OnPlayerDisconnected?.Invoke(nickname);
        });

        _hubConnection.On<Player>(nameof(IGameHubClient.AIPlayerAdded), player =>
        {
            _logger.LogInformation("AI player added: {Nickname}", player.Nickname);
            OnAIPlayerAdded?.Invoke(player);
        });

        _hubConnection.On<string>(nameof(IGameHubClient.AIPlayerRemoved), nickname =>
        {
            _logger.LogInformation("AI player removed: {Nickname}", nickname);
            OnAIPlayerRemoved?.Invoke(nickname);
        });

        // Game events
        _hubConnection.On<GameStartedPayload>(nameof(IGameHubClient.GameStarted), payload =>
        {
            _logger.LogInformation("Game started. IsImpostor: {IsImpostor}", payload.IsImpostor);
            OnGameStarted?.Invoke(payload);
        });

        _hubConnection.On<string, int, int>(nameof(IGameHubClient.TurnChanged), (currentPlayer, currentRound, totalRounds) =>
        {
            _logger.LogInformation("Turn changed to {Player}, Round {Current}/{Total}", currentPlayer, currentRound, totalRounds);
            OnTurnChanged?.Invoke(currentPlayer, currentRound, totalRounds);
        });

        _hubConnection.On<ChatMessage>(nameof(IGameHubClient.WordSubmitted), message =>
        {
            _logger.LogInformation("Word submitted by {Nickname}: {Word}", message.Nickname, message.Word);
            OnWordSubmitted?.Invoke(message);
        });

        _hubConnection.On<string, string>(nameof(IGameHubClient.WordRejected), (word, reason) =>
        {
            _logger.LogInformation("Word rejected: {Word}, Reason: {Reason}", word, reason);
            OnWordRejected?.Invoke(word, reason);
        });

        // Voting events
        _hubConnection.On(nameof(IGameHubClient.VotingStarted), () =>
        {
            _logger.LogInformation("Voting started");
            OnVotingStarted?.Invoke();
        });

        _hubConnection.On<Vote>(nameof(IGameHubClient.VoteReceived), vote =>
        {
            _logger.LogInformation("Vote received from {Voter}", vote.VoterNickname);
            OnVoteReceived?.Invoke(vote);
        });

        _hubConnection.On<string>(nameof(IGameHubClient.ImpostorNotCaught), votedPlayer =>
        {
            _logger.LogInformation("Impostor not caught, voted player: {Player}", votedPlayer);
            OnImpostorNotCaught?.Invoke(votedPlayer);
        });

        _hubConnection.On<string>(nameof(IGameHubClient.ImpostorMustGuess), impostorNickname =>
        {
            _logger.LogInformation("Impostor must guess: {Nickname}", impostorNickname);
            OnImpostorMustGuess?.Invoke(impostorNickname);
        });

        _hubConnection.On<GameEndedResponse>(nameof(IGameHubClient.GameEnded), result =>
        {
            _logger.LogInformation("Game ended. Winner: {Winner}", result.Winner);
            OnGameEnded?.Invoke(result);
        });

        // Session events
        _hubConnection.On<string>(nameof(IGameHubClient.NewGameCreated), gameId =>
        {
            _logger.LogInformation("New game created: {GameId}", gameId);
            OnNewGameCreated?.Invoke(gameId);
        });

        _hubConnection.On(nameof(IGameHubClient.SessionEnded), () =>
        {
            _logger.LogInformation("Session ended");
            OnSessionEnded?.Invoke();
        });

        // Sync events
        _hubConnection.On<Session>(nameof(IGameHubClient.SyncState), session =>
        {
            _logger.LogInformation("State synced");
            OnSyncState?.Invoke(session);
        });

        _hubConnection.On<string>(nameof(IGameHubClient.Error), message =>
        {
            _logger.LogError("Server error: {Message}", message);
            OnError?.Invoke(message);
        });

        // Connection events
        _hubConnection.Reconnecting += error =>
        {
            _logger.LogWarning(error, "Connection lost. Reconnecting...");
            OnReconnecting?.Invoke();
            return Task.CompletedTask;
        };

        _hubConnection.Reconnected += connectionId =>
        {
            _logger.LogInformation("Reconnected with ID: {ConnectionId}", connectionId);
            OnReconnected?.Invoke();
            return Task.CompletedTask;
        };

        _hubConnection.Closed += error =>
        {
            if (error != null)
            {
                _logger.LogError(error, "Connection closed with error");
                OnError?.Invoke(error.Message);
            }
            return Task.CompletedTask;
        };
    }

    public async Task ConnectAsync()
    {
        if (_hubConnection.State == HubConnectionState.Disconnected)
        {
            try
            {
                await _hubConnection.StartAsync();
                _logger.LogInformation("Connected to game hub");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to connect to game hub");
                throw;
            }
        }
    }

    public async Task DisconnectAsync()
    {
        if (_hubConnection.State != HubConnectionState.Disconnected)
        {
            await _hubConnection.StopAsync();
            _logger.LogInformation("Disconnected from game hub");
        }
    }

    public async Task<CreateGameResponse> CreateGameAsync(CreateGameRequest request)
    {
        await EnsureConnected();
        return await _hubConnection.InvokeAsync<CreateGameResponse>(
            nameof(IGameHubServer.CreateGame), request);
    }

    public async Task<JoinGameResponse> JoinGameAsync(JoinGameRequest request)
    {
        await EnsureConnected();
        return await _hubConnection.InvokeAsync<JoinGameResponse>(
            nameof(IGameHubServer.JoinGame), request);
    }

    public async Task LeaveGameAsync(string sessionId, string nickname)
    {
        await EnsureConnected();
        await _hubConnection.InvokeAsync(
            nameof(IGameHubServer.LeaveGame), sessionId, nickname);
    }

    public async Task StartGameAsync(string sessionId)
    {
        await EnsureConnected();
        await _hubConnection.InvokeAsync(
            nameof(IGameHubServer.StartGame), sessionId);
    }

    public async Task<WordValidationResponse> SubmitWordAsync(SubmitWordRequest request)
    {
        await EnsureConnected();
        return await _hubConnection.InvokeAsync<WordValidationResponse>(
            nameof(IGameHubServer.SubmitWord), request);
    }

    public async Task VoteAsync(VoteRequest request)
    {
        await EnsureConnected();
        await _hubConnection.InvokeAsync(
            nameof(IGameHubServer.Vote), request);
    }

    public async Task<GuessWordResponse> GuessWordAsync(GuessWordRequest request)
    {
        await EnsureConnected();
        return await _hubConnection.InvokeAsync<GuessWordResponse>(
            nameof(IGameHubServer.GuessWord), request);
    }

    public async Task StartNewGameAsync(string sessionId)
    {
        await EnsureConnected();
        await _hubConnection.InvokeAsync(
            nameof(IGameHubServer.StartNewGame), sessionId);
    }

    public async Task EndSessionAsync(string sessionId)
    {
        await EnsureConnected();
        await _hubConnection.InvokeAsync(
            nameof(IGameHubServer.EndSession), sessionId);
    }

    public async Task<List<OpenGameInfo>> GetOpenGamesAsync()
    {
        await EnsureConnected();
        return await _hubConnection.InvokeAsync<List<OpenGameInfo>>(
            nameof(IGameHubServer.GetOpenGames));
    }

    public async Task<Session?> ReconnectAsync(string sessionId, string gameId, string nickname)
    {
        await EnsureConnected();
        return await _hubConnection.InvokeAsync<Session?>(
            nameof(IGameHubServer.Reconnect), sessionId, gameId, nickname);
    }

    public async Task EndRoundsAndVoteAsync(string sessionId)
    {
        await EnsureConnected();
        await _hubConnection.InvokeAsync(
            nameof(IGameHubServer.EndRoundsAndVote), sessionId);
    }

    public async Task<Player?> AddAIPlayerAsync(string sessionId, AIDifficulty difficulty)
    {
        await EnsureConnected();
        return await _hubConnection.InvokeAsync<Player?>(
            nameof(IGameHubServer.AddAIPlayer), sessionId, difficulty);
    }

    public async Task<bool> RemoveAIPlayerAsync(string sessionId, string nickname)
    {
        await EnsureConnected();
        return await _hubConnection.InvokeAsync<bool>(
            nameof(IGameHubServer.RemoveAIPlayer), sessionId, nickname);
    }

    private async Task EnsureConnected()
    {
        if (_hubConnection.State == HubConnectionState.Disconnected)
        {
            await ConnectAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;

        await _hubConnection.DisposeAsync();
    }
}
