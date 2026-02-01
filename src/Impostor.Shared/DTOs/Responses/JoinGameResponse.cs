using Impostor.Shared.Models;

namespace Impostor.Shared.DTOs.Responses;

/// <summary>
/// Response after joining a game.
/// </summary>
public class JoinGameResponse
{
    /// <summary>
    /// Whether the join was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message if join failed.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// The current session state.
    /// </summary>
    public Session? Session { get; set; }

    public static JoinGameResponse Succeeded(Session session) => new()
    {
        Success = true,
        Session = session
    };

    public static JoinGameResponse Failed(string error) => new()
    {
        Success = false,
        Error = error
    };
}
