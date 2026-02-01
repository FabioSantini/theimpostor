namespace Impostor.Shared.DTOs.Requests;

/// <summary>
/// Request to submit a word during a player's turn.
/// </summary>
public class SubmitWordRequest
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
    /// Nickname of the player submitting.
    /// </summary>
    public string Nickname { get; set; } = string.Empty;

    /// <summary>
    /// The word being submitted.
    /// </summary>
    public string Word { get; set; } = string.Empty;
}
