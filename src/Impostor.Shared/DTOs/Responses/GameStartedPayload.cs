namespace Impostor.Shared.DTOs.Responses;

/// <summary>
/// Payload sent to each player when the game starts.
/// Contains role-specific information.
/// </summary>
public class GameStartedPayload
{
    /// <summary>
    /// Whether this player is the impostor.
    /// </summary>
    public bool IsImpostor { get; set; }

    /// <summary>
    /// The secret word.
    /// - For non-impostors: the actual word
    /// - For impostors: null (unless hint is enabled)
    /// </summary>
    public string? Word { get; set; }

    /// <summary>
    /// A hint word for the impostor.
    /// Only set if ImpostorSeesHint is enabled and player is impostor.
    /// </summary>
    public string? HintWord { get; set; }

    /// <summary>
    /// Order in which players take turns.
    /// </summary>
    public List<string> TurnOrder { get; set; } = new();

    /// <summary>
    /// Nickname of the first player.
    /// </summary>
    public string FirstPlayer { get; set; } = string.Empty;

    /// <summary>
    /// Total number of rounds in this game.
    /// </summary>
    public int TotalRounds { get; set; }

    /// <summary>
    /// Whether the game is infinite (no round limit).
    /// </summary>
    public bool IsInfinite { get; set; }

    /// <summary>
    /// The language being used for this game.
    /// </summary>
    public string Language { get; set; } = string.Empty;

    /// <summary>
    /// Creates payload for a non-impostor player.
    /// </summary>
    public static GameStartedPayload ForPlayer(
        string word,
        List<string> turnOrder,
        int totalRounds,
        bool isInfinite,
        string language) => new()
    {
        IsImpostor = false,
        Word = word,
        HintWord = null,
        TurnOrder = turnOrder,
        FirstPlayer = turnOrder.FirstOrDefault() ?? string.Empty,
        TotalRounds = totalRounds,
        IsInfinite = isInfinite,
        Language = language
    };

    /// <summary>
    /// Creates payload for the impostor.
    /// </summary>
    public static GameStartedPayload ForImpostor(
        string? hintWord,
        List<string> turnOrder,
        int totalRounds,
        bool isInfinite,
        string language) => new()
    {
        IsImpostor = true,
        Word = null,
        HintWord = hintWord,
        TurnOrder = turnOrder,
        FirstPlayer = turnOrder.FirstOrDefault() ?? string.Empty,
        TotalRounds = totalRounds,
        IsInfinite = isInfinite,
        Language = language
    };
}
