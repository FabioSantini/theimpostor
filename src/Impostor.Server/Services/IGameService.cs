using Impostor.Shared.DTOs.Requests;
using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Server.Services;

/// <summary>
/// Service for core game logic.
/// </summary>
public interface IGameService
{
    #region Session Management

    /// <summary>
    /// Creates a new game session.
    /// </summary>
    Task<CreateGameResponse> CreateGameAsync(CreateGameRequest request, string baseUrl);

    /// <summary>
    /// Joins an existing game.
    /// </summary>
    Task<JoinGameResponse> JoinGameAsync(JoinGameRequest request);

    /// <summary>
    /// Leaves a game.
    /// </summary>
    Task<Session?> LeaveGameAsync(string sessionId, string nickname);

    /// <summary>
    /// Gets a session by ID.
    /// </summary>
    Task<Session?> GetSessionAsync(string sessionId);

    /// <summary>
    /// Reconnects a player to an existing game.
    /// </summary>
    Task<Session?> ReconnectAsync(string sessionId, string gameId, string nickname);

    /// <summary>
    /// Gets all open games for the lobby.
    /// </summary>
    Task<List<OpenGameInfo>> GetOpenGamesAsync();

    #endregion

    #region Game Flow

    /// <summary>
    /// Starts the game (creator only).
    /// </summary>
    Task<(Session Session, Dictionary<string, GameStartedPayload> PlayerPayloads)?> StartGameAsync(
        string sessionId,
        string requestingNickname);

    /// <summary>
    /// Submits a word during a player's turn.
    /// </summary>
    Task<(Session Session, ChatMessage Message)?> SubmitWordAsync(SubmitWordRequest request);

    #endregion

    #region Voting

    /// <summary>
    /// Casts a vote for who the player thinks is the impostor.
    /// </summary>
    Task<(Session Session, Vote Vote, bool AllVoted)?> VoteAsync(VoteRequest request);

    /// <summary>
    /// Calculates the voting result.
    /// Returns the most voted player and whether they are the impostor.
    /// </summary>
    Task<(Session Session, string MostVotedPlayer, int VoteCount, bool IsImpostor)?> CalculateVoteResultAsync(
        string sessionId);

    /// <summary>
    /// Impostor's attempt to guess the secret word.
    /// </summary>
    Task<(Session Session, GameEndedResponse Result)?> GuessWordAsync(GuessWordRequest request);

    #endregion

    #region Session Control

    /// <summary>
    /// Starts a new game in the same session.
    /// </summary>
    Task<Session?> StartNewGameAsync(string sessionId, string requestingNickname);

    /// <summary>
    /// Ends the entire session.
    /// </summary>
    Task EndSessionAsync(string sessionId, string requestingNickname);

    /// <summary>
    /// Updates player connection status.
    /// </summary>
    Task<Session?> UpdatePlayerConnectionAsync(string sessionId, string nickname, bool isConnected);

    /// <summary>
    /// Updates a session.
    /// </summary>
    Task<Session> UpdateSessionAsync(Session session);

    #endregion

    #region AI Players

    /// <summary>
    /// Adds an AI player to the session.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="difficulty">The AI difficulty level.</param>
    /// <returns>The created AI player, or null if failed.</returns>
    Task<Player?> AddAIPlayerAsync(string sessionId, AIDifficulty difficulty);

    /// <summary>
    /// Removes an AI player from the session.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="nickname">The AI player's nickname.</param>
    /// <returns>True if removed successfully.</returns>
    Task<bool> RemoveAIPlayerAsync(string sessionId, string nickname);

    #endregion
}
