namespace Impostor.Shared.DTOs.Requests;

/// <summary>
/// Request to join an existing game.
/// </summary>
public class JoinGameRequest
{
    /// <summary>
    /// Session ID to join.
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Game ID within the session.
    /// </summary>
    public string GameId { get; set; } = string.Empty;

    /// <summary>
    /// Nickname for the joining player.
    /// </summary>
    public string Nickname { get; set; } = string.Empty;
}
