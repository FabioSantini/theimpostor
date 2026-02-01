using System.Text.Json;
using Azure;
using Azure.Data.Tables;
using Impostor.Shared.Models;

namespace Impostor.Server.Storage;

/// <summary>
/// Azure Table Storage entity for game sessions.
/// Stores the complete session state as JSON.
/// </summary>
public class SessionEntity : ITableEntity
{
    /// <summary>
    /// Partition key - fixed value for easy querying.
    /// </summary>
    public string PartitionKey { get; set; } = "SESSION";

    /// <summary>
    /// Row key - the Session ID (GUID).
    /// </summary>
    public string RowKey { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp for optimistic concurrency.
    /// </summary>
    public DateTimeOffset? Timestamp { get; set; }

    /// <summary>
    /// ETag for optimistic concurrency control.
    /// </summary>
    public ETag ETag { get; set; }

    /// <summary>
    /// The complete session state serialized as JSON.
    /// </summary>
    public string SessionJson { get; set; } = string.Empty;

    /// <summary>
    /// Creator nickname for quick lookup.
    /// </summary>
    public string CreatorNickname { get; set; } = string.Empty;

    /// <summary>
    /// Current player count for lobby display.
    /// </summary>
    public int PlayerCount { get; set; }

    /// <summary>
    /// Whether the game has started.
    /// </summary>
    public bool HasStarted { get; set; }

    /// <summary>
    /// Last activity timestamp for cleanup.
    /// </summary>
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Creates an empty entity.
    /// </summary>
    public SessionEntity() { }

    /// <summary>
    /// Creates an entity from a Session model.
    /// </summary>
    public SessionEntity(Session session)
    {
        PartitionKey = "SESSION";
        RowKey = session.SessionId;
        CreatorNickname = session.CreatorNickname;
        PlayerCount = session.Players.Count;
        HasStarted = session.Status != Shared.Enums.GameStatus.Waiting;
        LastActivityAt = session.LastActivityAt;
        SessionJson = JsonSerializer.Serialize(session, JsonOptions);
    }

    /// <summary>
    /// Converts the entity back to a Session model.
    /// </summary>
    public Session ToSession()
    {
        return JsonSerializer.Deserialize<Session>(SessionJson, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize session");
    }

    /// <summary>
    /// Updates the entity from a Session model.
    /// </summary>
    public void UpdateFrom(Session session)
    {
        CreatorNickname = session.CreatorNickname;
        PlayerCount = session.Players.Count;
        HasStarted = session.Status != Shared.Enums.GameStatus.Waiting;
        LastActivityAt = session.LastActivityAt;
        SessionJson = JsonSerializer.Serialize(session, JsonOptions);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };
}
