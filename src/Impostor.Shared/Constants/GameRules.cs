namespace Impostor.Shared.Constants;

/// <summary>
/// Game rules and constraints.
/// </summary>
public static class GameRules
{
    /// <summary>
    /// Minimum number of players required to start a game.
    /// </summary>
    public const int MinPlayers = 3;

    /// <summary>
    /// Maximum number of players allowed in a game.
    /// </summary>
    public const int MaxPlayers = 12;

    /// <summary>
    /// Default maximum players when creating a game.
    /// </summary>
    public const int DefaultMaxPlayers = 6;

    /// <summary>
    /// Minimum number of rounds.
    /// </summary>
    public const int MinRounds = 1;

    /// <summary>
    /// Maximum number of rounds.
    /// </summary>
    public const int MaxRounds = 20;

    /// <summary>
    /// Default number of rounds.
    /// </summary>
    public const int DefaultRounds = 5;

    /// <summary>
    /// Minimum nickname length.
    /// </summary>
    public const int MinNicknameLength = 2;

    /// <summary>
    /// Maximum nickname length.
    /// </summary>
    public const int MaxNicknameLength = 20;

    /// <summary>
    /// Maximum word length for submissions.
    /// </summary>
    public const int MaxWordLength = 50;

    /// <summary>
    /// Timeout for player reconnection in seconds.
    /// </summary>
    public const int ReconnectionTimeoutSeconds = 60;

    /// <summary>
    /// Session expiration time in hours (for cleanup).
    /// </summary>
    public const int SessionExpirationHours = 24;

    /// <summary>
    /// Open game expiration time in hours (for lobby cleanup).
    /// </summary>
    public const int OpenGameExpirationHours = 2;
}
