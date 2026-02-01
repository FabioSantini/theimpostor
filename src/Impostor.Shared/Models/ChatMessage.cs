namespace Impostor.Shared.Models;

/// <summary>
/// Represents a word submitted by a player during their turn.
/// </summary>
public class ChatMessage
{
    /// <summary>
    /// The player who submitted the word.
    /// </summary>
    public string Nickname { get; set; } = string.Empty;

    /// <summary>
    /// The word submitted by the player.
    /// </summary>
    public string Word { get; set; } = string.Empty;

    /// <summary>
    /// Whether the word was validated as related to the secret word.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// LLM explanation of why the word is or isn't valid.
    /// </summary>
    public string Explanation { get; set; } = string.Empty;

    /// <summary>
    /// When the word was submitted.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
