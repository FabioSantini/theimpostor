using Impostor.Shared.Models;

namespace Impostor.Shared.DTOs.Responses;

/// <summary>
/// Response after creating a new game.
/// </summary>
public class CreateGameResponse
{
    /// <summary>
    /// Whether the operation was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message if operation failed.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Session ID for the created game.
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Game ID within the session.
    /// </summary>
    public string GameId { get; set; } = string.Empty;

    /// <summary>
    /// Full URL for sharing via WhatsApp/messaging.
    /// </summary>
    public string ShareUrl { get; set; } = string.Empty;

    /// <summary>
    /// The created session state.
    /// </summary>
    public Session? Session { get; set; }

    public static CreateGameResponse Succeeded(Session session, string shareUrl) => new()
    {
        Success = true,
        SessionId = session.SessionId,
        GameId = session.CurrentGameId ?? string.Empty,
        ShareUrl = shareUrl,
        Session = session
    };

    public static CreateGameResponse Failed(string error) => new()
    {
        Success = false,
        Error = error
    };
}
