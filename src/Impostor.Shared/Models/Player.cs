using Impostor.Shared.Enums;

namespace Impostor.Shared.Models;

/// <summary>
/// Represents a player in a game session.
/// </summary>
public class Player
{
    /// <summary>
    /// The player's display name (unique within a session).
    /// </summary>
    public string Nickname { get; set; } = string.Empty;

    /// <summary>
    /// Whether this player created the session.
    /// </summary>
    public bool IsCreator { get; set; }

    /// <summary>
    /// Whether the player is currently connected via SignalR.
    /// </summary>
    public bool IsConnected { get; set; } = true;

    /// <summary>
    /// Number of games won in this session.
    /// </summary>
    public int Wins { get; set; }

    /// <summary>
    /// Number of games lost in this session.
    /// </summary>
    public int Losses { get; set; }

    /// <summary>
    /// When the player joined the session.
    /// </summary>
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last activity timestamp (for disconnect detection).
    /// </summary>
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Whether this player is controlled by AI.
    /// </summary>
    public bool IsAI { get; set; } = false;

    /// <summary>
    /// AI difficulty level (only applicable if IsAI is true).
    /// </summary>
    public AIDifficulty? Difficulty { get; set; }
}
