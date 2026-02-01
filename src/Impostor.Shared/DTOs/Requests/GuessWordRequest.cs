namespace Impostor.Shared.DTOs.Requests;

/// <summary>
/// Request for the impostor to guess the secret word.
/// </summary>
public class GuessWordRequest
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
    /// Nickname of the impostor.
    /// </summary>
    public string Nickname { get; set; } = string.Empty;

    /// <summary>
    /// The word the impostor is guessing.
    /// </summary>
    public string GuessedWord { get; set; } = string.Empty;
}
