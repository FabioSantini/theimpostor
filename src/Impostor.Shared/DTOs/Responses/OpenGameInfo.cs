namespace Impostor.Shared.DTOs.Responses;

/// <summary>
/// Information about an open game in the lobby.
/// </summary>
public class OpenGameInfo
{
    /// <summary>
    /// Session ID.
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Game ID.
    /// </summary>
    public string GameId { get; set; } = string.Empty;

    /// <summary>
    /// Nickname of the game creator.
    /// </summary>
    public string CreatorNickname { get; set; } = string.Empty;

    /// <summary>
    /// Current number of players.
    /// </summary>
    public int CurrentPlayers { get; set; }

    /// <summary>
    /// Maximum number of players.
    /// </summary>
    public int MaxPlayers { get; set; }

    /// <summary>
    /// Selected categories for this game.
    /// </summary>
    public List<string> Categories { get; set; } = new();

    /// <summary>
    /// Language for this game.
    /// </summary>
    public string Language { get; set; } = string.Empty;

    /// <summary>
    /// When the game was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Display string for player count (e.g., "3/6").
    /// </summary>
    public string PlayerCountDisplay => $"{CurrentPlayers}/{MaxPlayers}";

    /// <summary>
    /// Whether the game is full.
    /// </summary>
    public bool IsFull => CurrentPlayers >= MaxPlayers;

    /// <summary>
    /// Game name combining creator nickname and timestamp.
    /// Format: "Nickname_MMSSHHddMM" (minutes, seconds, hour, day, month)
    /// </summary>
    public string GameName => $"{CreatorNickname}_{CreatedAt:mmssHHddMM}";
}
