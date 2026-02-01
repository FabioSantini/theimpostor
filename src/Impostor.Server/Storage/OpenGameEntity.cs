using System.Text.Json;
using Azure;
using Azure.Data.Tables;
using Impostor.Shared.DTOs.Responses;

namespace Impostor.Server.Storage;

/// <summary>
/// Azure Table Storage entity for open games in the lobby.
/// Only contains games that haven't started yet.
/// </summary>
public class OpenGameEntity : ITableEntity
{
    /// <summary>
    /// Partition key - fixed value for easy querying all open games.
    /// </summary>
    public string PartitionKey { get; set; } = "LOBBY";

    /// <summary>
    /// Row key - the Game ID (GUID).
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
    /// The Session ID this game belongs to.
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Nickname of the player who created the game.
    /// </summary>
    public string CreatorNickname { get; set; } = string.Empty;

    /// <summary>
    /// Current number of players in the game.
    /// </summary>
    public int CurrentPlayers { get; set; }

    /// <summary>
    /// Maximum number of players allowed.
    /// </summary>
    public int MaxPlayers { get; set; }

    /// <summary>
    /// Selected categories as JSON array.
    /// </summary>
    public string CategoriesJson { get; set; } = "[]";

    /// <summary>
    /// Language code for this game.
    /// </summary>
    public string Language { get; set; } = "en";

    /// <summary>
    /// When the game was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the game expires (for cleanup).
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Creates an empty entity.
    /// </summary>
    public OpenGameEntity() { }

    /// <summary>
    /// Creates an entity from game info.
    /// </summary>
    public OpenGameEntity(
        string sessionId,
        string gameId,
        string creatorNickname,
        int maxPlayers,
        List<string> categories,
        string language)
    {
        PartitionKey = "LOBBY";
        RowKey = gameId;
        SessionId = sessionId;
        CreatorNickname = creatorNickname;
        CurrentPlayers = 1; // Creator is the first player
        MaxPlayers = maxPlayers;
        CategoriesJson = JsonSerializer.Serialize(categories);
        Language = language;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.AddHours(2); // Games expire after 2 hours
    }

    /// <summary>
    /// Converts to OpenGameInfo DTO for client display.
    /// </summary>
    public OpenGameInfo ToOpenGameInfo()
    {
        return new OpenGameInfo
        {
            SessionId = SessionId,
            GameId = RowKey,
            CreatorNickname = CreatorNickname,
            CurrentPlayers = CurrentPlayers,
            MaxPlayers = MaxPlayers,
            Categories = JsonSerializer.Deserialize<List<string>>(CategoriesJson) ?? new(),
            Language = Language,
            CreatedAt = CreatedAt
        };
    }
}
