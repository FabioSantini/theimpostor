using Impostor.Shared.Enums;

namespace Impostor.Shared.Models;

/// <summary>
/// Represents a game session containing multiple games with the same players.
/// </summary>
public class Session
{
    /// <summary>
    /// Unique identifier for this session.
    /// </summary>
    public string SessionId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Nickname of the player who created the session.
    /// </summary>
    public string CreatorNickname { get; set; } = string.Empty;

    /// <summary>
    /// Current status of the active game.
    /// </summary>
    public GameStatus Status { get; set; } = GameStatus.Waiting;

    /// <summary>
    /// Game configuration settings.
    /// </summary>
    public GameSettings Settings { get; set; } = new();

    /// <summary>
    /// All players in this session.
    /// </summary>
    public List<Player> Players { get; set; } = new();

    /// <summary>
    /// All games played in this session.
    /// </summary>
    public List<Game> Games { get; set; } = new();

    /// <summary>
    /// ID of the currently active game.
    /// </summary>
    public string? CurrentGameId { get; set; }

    /// <summary>
    /// When the session was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last activity timestamp (for cleanup of abandoned sessions).
    /// </summary>
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets the currently active game.
    /// </summary>
    public Game? CurrentGame => Games.FirstOrDefault(g => g.GameId == CurrentGameId);

    /// <summary>
    /// Gets a player by nickname.
    /// </summary>
    public Player? GetPlayer(string nickname) =>
        Players.FirstOrDefault(p => p.Nickname.Equals(nickname, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Checks if a nickname is already taken in this session.
    /// </summary>
    public bool IsNicknameTaken(string nickname) =>
        Players.Any(p => p.Nickname.Equals(nickname, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Gets the number of connected players.
    /// </summary>
    public int ConnectedPlayerCount => Players.Count(p => p.IsConnected);

    /// <summary>
    /// Checks if the session has enough players to start.
    /// </summary>
    public bool CanStart => Players.Count >= 3 && Status == GameStatus.Waiting;

    /// <summary>
    /// Checks if more players can join.
    /// </summary>
    public bool CanJoin => Players.Count < Settings.MaxPlayers && Status == GameStatus.Waiting;

    /// <summary>
    /// Updates the last activity timestamp.
    /// </summary>
    public void Touch() => LastActivityAt = DateTime.UtcNow;
}
