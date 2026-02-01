using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Models;

namespace Impostor.Server.Services;

/// <summary>
/// Service for persisting game data to Azure Table Storage.
/// </summary>
public interface IStorageService
{
    #region Session Operations

    /// <summary>
    /// Creates a new session in storage.
    /// </summary>
    Task<Session> CreateSessionAsync(Session session);

    /// <summary>
    /// Gets a session by ID.
    /// </summary>
    Task<Session?> GetSessionAsync(string sessionId);

    /// <summary>
    /// Updates an existing session.
    /// Uses optimistic concurrency - will retry on conflict.
    /// </summary>
    Task<Session> UpdateSessionAsync(Session session);

    /// <summary>
    /// Deletes a session.
    /// </summary>
    Task DeleteSessionAsync(string sessionId);

    #endregion

    #region Open Games (Lobby)

    /// <summary>
    /// Adds a game to the lobby.
    /// </summary>
    Task AddOpenGameAsync(
        string sessionId,
        string gameId,
        string creatorNickname,
        int maxPlayers,
        List<string> categories,
        string language);

    /// <summary>
    /// Updates the player count for an open game.
    /// </summary>
    Task UpdateOpenGamePlayerCountAsync(string gameId, int playerCount);

    /// <summary>
    /// Removes a game from the lobby (when it starts or expires).
    /// </summary>
    Task RemoveOpenGameAsync(string gameId);

    /// <summary>
    /// Gets all open games for the lobby display.
    /// </summary>
    Task<List<OpenGameInfo>> GetOpenGamesAsync();

    #endregion

    #region Cleanup

    /// <summary>
    /// Removes expired sessions and open games.
    /// </summary>
    Task CleanupExpiredAsync();

    #endregion
}
