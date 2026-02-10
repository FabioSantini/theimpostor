using Impostor.Shared.DTOs.Requests;
using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Client.Services;

/// <summary>
/// Service for communicating with the game server via SignalR.
/// </summary>
public interface IGameHubService : IAsyncDisposable
{
    /// <summary>
    /// Whether the connection to the hub is established.
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Connect to the game hub.
    /// </summary>
    Task ConnectAsync();

    /// <summary>
    /// Disconnect from the game hub.
    /// </summary>
    Task DisconnectAsync();

    // Game Actions
    Task<CreateGameResponse> CreateGameAsync(CreateGameRequest request);
    Task<JoinGameResponse> JoinGameAsync(JoinGameRequest request);
    Task LeaveGameAsync(string sessionId, string nickname);
    Task StartGameAsync(string sessionId);
    Task<WordValidationResponse> SubmitWordAsync(SubmitWordRequest request);
    Task VoteAsync(VoteRequest request);
    Task<GuessWordResponse> GuessWordAsync(GuessWordRequest request);
    Task StartNewGameAsync(string sessionId);
    Task EndSessionAsync(string sessionId);
    Task<List<OpenGameInfo>> GetOpenGamesAsync();
    Task<Session?> ReconnectAsync(string sessionId, string gameId, string nickname);
    Task EndRoundsAndVoteAsync(string sessionId);
    Task<Player?> AddAIPlayerAsync(string sessionId, AIDifficulty difficulty);
    Task<bool> RemoveAIPlayerAsync(string sessionId, string nickname);

    // Player Events
    event Action<Player>? OnPlayerJoined;
    event Action<string>? OnPlayerLeft;
    event Action<string>? OnPlayerReconnected;
    event Action<string>? OnPlayerDisconnected;
    event Action<Player>? OnAIPlayerAdded;
    event Action<string>? OnAIPlayerRemoved;

    // Game Events
    event Action<GameStartedPayload>? OnGameStarted;
    event Action<string, int, int>? OnTurnChanged;
    event Action<ChatMessage>? OnWordSubmitted;
    event Action<string, string>? OnWordRejected;

    // Voting Events
    event Action? OnVotingStarted;
    event Action<Vote>? OnVoteReceived;
    event Action<string>? OnImpostorNotCaught;
    event Action<string>? OnImpostorMustGuess;

    // Game End Events
    event Action<GameEndedResponse>? OnGameEnded;
    event Action<string>? OnNewGameCreated;
    event Action? OnSessionEnded;

    // Sync Events
    event Action<Session>? OnSyncState;
    event Action<string>? OnError;

    // Connection Events
    event Action? OnReconnecting;
    event Action? OnReconnected;
}
