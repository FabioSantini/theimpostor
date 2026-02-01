using Azure;
using Azure.Data.Tables;
using Impostor.Server.Storage;
using Impostor.Shared.Constants;
using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Models;

namespace Impostor.Server.Services;

/// <summary>
/// Azure Table Storage implementation of IStorageService.
/// </summary>
public class StorageService : IStorageService
{
    private readonly TableClient _sessionsTable;
    private readonly TableClient _openGamesTable;
    private readonly ILogger<StorageService> _logger;

    private const int MaxRetries = 3;

    public StorageService(
        TableServiceClient tableServiceClient,
        ILogger<StorageService> logger)
    {
        _logger = logger;

        // Get or create tables
        _sessionsTable = tableServiceClient.GetTableClient("Sessions");
        _openGamesTable = tableServiceClient.GetTableClient("OpenGames");

        // Ensure tables exist
        _sessionsTable.CreateIfNotExists();
        _openGamesTable.CreateIfNotExists();
    }

    #region Session Operations

    public async Task<Session> CreateSessionAsync(Session session)
    {
        var entity = new SessionEntity(session);

        await _sessionsTable.AddEntityAsync(entity);

        _logger.LogInformation("Created session {SessionId}", session.SessionId);

        return session;
    }

    public async Task<Session?> GetSessionAsync(string sessionId)
    {
        try
        {
            var response = await _sessionsTable.GetEntityAsync<SessionEntity>("SESSION", sessionId);
            return response.Value.ToSession();
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task<Session> UpdateSessionAsync(Session session)
    {
        session.Touch(); // Update last activity timestamp

        for (int attempt = 0; attempt < MaxRetries; attempt++)
        {
            try
            {
                // Get current entity to get ETag
                var response = await _sessionsTable.GetEntityAsync<SessionEntity>("SESSION", session.SessionId);
                var entity = response.Value;

                // Update entity
                entity.UpdateFrom(session);

                // Try to update with ETag check
                await _sessionsTable.UpdateEntityAsync(entity, entity.ETag, TableUpdateMode.Replace);

                _logger.LogDebug("Updated session {SessionId}", session.SessionId);

                return session;
            }
            catch (RequestFailedException ex) when (ex.Status == 412)
            {
                // Precondition failed - ETag mismatch, retry
                _logger.LogWarning("Concurrency conflict updating session {SessionId}, attempt {Attempt}",
                    session.SessionId, attempt + 1);

                if (attempt == MaxRetries - 1)
                    throw;

                await Task.Delay(50 * (attempt + 1)); // Exponential backoff
            }
        }

        throw new InvalidOperationException("Failed to update session after max retries");
    }

    public async Task DeleteSessionAsync(string sessionId)
    {
        try
        {
            await _sessionsTable.DeleteEntityAsync("SESSION", sessionId);
            _logger.LogInformation("Deleted session {SessionId}", sessionId);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Already deleted, ignore
        }
    }

    #endregion

    #region Open Games (Lobby)

    public async Task AddOpenGameAsync(
        string sessionId,
        string gameId,
        string creatorNickname,
        int maxPlayers,
        List<string> categories,
        string language)
    {
        var entity = new OpenGameEntity(
            sessionId,
            gameId,
            creatorNickname,
            maxPlayers,
            categories,
            language);

        await _openGamesTable.AddEntityAsync(entity);

        _logger.LogInformation("Added open game {GameId} to lobby", gameId);
    }

    public async Task UpdateOpenGamePlayerCountAsync(string gameId, int playerCount)
    {
        try
        {
            var response = await _openGamesTable.GetEntityAsync<OpenGameEntity>("LOBBY", gameId);
            var entity = response.Value;

            entity.CurrentPlayers = playerCount;

            await _openGamesTable.UpdateEntityAsync(entity, entity.ETag, TableUpdateMode.Replace);

            _logger.LogDebug("Updated open game {GameId} player count to {Count}", gameId, playerCount);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Game not in lobby anymore, ignore
        }
    }

    public async Task RemoveOpenGameAsync(string gameId)
    {
        try
        {
            await _openGamesTable.DeleteEntityAsync("LOBBY", gameId);
            _logger.LogInformation("Removed open game {GameId} from lobby", gameId);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Already removed, ignore
        }
    }

    public async Task<List<OpenGameInfo>> GetOpenGamesAsync()
    {
        var openGames = new List<OpenGameInfo>();

        await foreach (var entity in _openGamesTable.QueryAsync<OpenGameEntity>(
            filter: $"PartitionKey eq 'LOBBY'"))
        {
            // Skip expired games
            if (entity.ExpiresAt > DateTime.UtcNow)
            {
                openGames.Add(entity.ToOpenGameInfo());
            }
        }

        // Sort by creation time (newest first)
        return openGames.OrderByDescending(g => g.CreatedAt).ToList();
    }

    #endregion

    #region Cleanup

    public async Task CleanupExpiredAsync()
    {
        var now = DateTime.UtcNow;

        // Cleanup expired open games
        await foreach (var entity in _openGamesTable.QueryAsync<OpenGameEntity>(
            filter: $"PartitionKey eq 'LOBBY'"))
        {
            if (entity.ExpiresAt < now)
            {
                await _openGamesTable.DeleteEntityAsync(entity.PartitionKey, entity.RowKey);
                _logger.LogInformation("Cleaned up expired open game {GameId}", entity.RowKey);
            }
        }

        // Cleanup old sessions (older than 24 hours)
        var cutoff = now.AddHours(-GameRules.SessionExpirationHours);

        await foreach (var entity in _sessionsTable.QueryAsync<SessionEntity>(
            filter: $"PartitionKey eq 'SESSION'"))
        {
            if (entity.LastActivityAt < cutoff)
            {
                await _sessionsTable.DeleteEntityAsync(entity.PartitionKey, entity.RowKey);
                _logger.LogInformation("Cleaned up expired session {SessionId}", entity.RowKey);
            }
        }
    }

    #endregion
}
