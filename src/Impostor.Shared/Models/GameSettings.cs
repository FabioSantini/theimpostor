namespace Impostor.Shared.Models;

/// <summary>
/// Configuration settings for a game session.
/// </summary>
public class GameSettings
{
    /// <summary>
    /// Maximum number of players allowed in the game.
    /// </summary>
    public int MaxPlayers { get; set; } = 6;

    /// <summary>
    /// Number of rounds before the game ends.
    /// Ignored if IsInfinite is true.
    /// </summary>
    public int NumberOfRounds { get; set; } = 5;

    /// <summary>
    /// If true, the game continues until players decide to end it.
    /// </summary>
    public bool IsInfinite { get; set; } = false;

    /// <summary>
    /// If true, the impostor can be selected as the first player.
    /// </summary>
    public bool ImpostorCanBeFirst { get; set; } = false;

    /// <summary>
    /// If true, the impostor sees a hint word related to the secret word.
    /// </summary>
    public bool ImpostorSeesHint { get; set; } = true;

    /// <summary>
    /// Selected categories for word generation.
    /// </summary>
    public List<string> Categories { get; set; } = new();

    /// <summary>
    /// Language code for word generation and validation (e.g., "en", "it", "es").
    /// </summary>
    public string Language { get; set; } = "en";
}
